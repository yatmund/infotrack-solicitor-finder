using InfoTrack.Core.Diagnostics;
using InfoTrack.Core.SemanticSearch;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;

namespace InfoTrack.Infrastructure.SemanticSearch;

/// <summary>
/// Local, CPU-only embedding generator backed by an ONNX sentence-transformer
/// (all-MiniLM-L6-v2 by default). Tokenises with a WordPiece <see cref="BertTokenizer"/>,
/// runs the model, then mean-pools and L2-normalises the token embeddings.
/// </summary>
/// <remarks>
/// Initialisation (which may download the model on first use) is lazy and attempted at most once.
/// If it fails, <see cref="IsAvailable"/> stays false and callers fall back to keyword search.
/// </remarks>
public sealed partial class OnnxEmbeddingGenerator : IEmbeddingGenerator, IDisposable
{
    internal const string EmbeddingDownloadClient = "embedding-model-download";

    private readonly OnnxEmbeddingOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<OnnxEmbeddingGenerator> _logger;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    private InferenceSession? _session;
    private BertTokenizer? _tokenizer;
    private string[] _modelInputNames = [];
    private volatile bool _initialised;
    private volatile bool _available;

    public OnnxEmbeddingGenerator(
        IOptions<OnnxEmbeddingOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<OnnxEmbeddingGenerator> logger)
    {
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public bool IsAvailable => _available;

    public int Dimensions => _options.Dimensions;

    public async ValueTask<float[]> EmbedAsync(string text, CancellationToken cancellationToken = default)
    {
        await EnsureInitialisedAsync(cancellationToken);
        EnsureAvailable();

        using var activity = InfoTrackDiagnostics.ActivitySource.StartActivity("embed");
        activity?.SetTag("embed.char_count", text.Length);
        activity?.SetTag("embed.dimensions", _options.Dimensions);
        return Embed(text);
    }

    public async ValueTask<IReadOnlyList<float[]>> EmbedBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        await EnsureInitialisedAsync(cancellationToken);
        EnsureAvailable();

        using var activity = InfoTrackDiagnostics.ActivitySource.StartActivity("embed-batch");
        activity?.SetTag("embed.batch_size", texts.Count);
        activity?.SetTag("embed.dimensions", _options.Dimensions);

        var vectors = new float[texts.Count][];
        for (var i = 0; i < texts.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            vectors[i] = Embed(texts[i]);
        }

        return vectors;
    }

    public void Dispose()
    {
        _session?.Dispose();
        _initLock.Dispose();
    }

    private void EnsureAvailable()
    {
        if (!_available)
        {
            throw new InvalidOperationException("The local embedding model is not available.");
        }
    }

    private async ValueTask EnsureInitialisedAsync(CancellationToken cancellationToken)
    {
        if (_initialised)
        {
            return;
        }

        await _initLock.WaitAsync(cancellationToken);
        try
        {
            if (_initialised)
            {
                return;
            }

            try
            {
                var (modelPath, vocabPath) = await EnsureModelFilesAsync(cancellationToken);

                await using var vocabStream = File.OpenRead(vocabPath);
                _tokenizer = BertTokenizer.Create(vocabStream);
                _session = new InferenceSession(modelPath);
                _modelInputNames = [.. _session.InputMetadata.Keys];

                // Probe once so a dimension/shape mismatch surfaces here rather than on DB insert.
                var probe = Embed("probe");
                if (probe.Length != _options.Dimensions)
                {
                    throw new InvalidOperationException(
                        $"Model produced {probe.Length}-dim vectors, expected {_options.Dimensions}.");
                }

                _available = true;
                Log.ModelLoaded(_logger, modelPath, _options.Dimensions);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _available = false;
                _session?.Dispose();
                _session = null;
                _tokenizer = null;
                Log.ModelUnavailable(_logger, ex);
            }
            finally
            {
                _initialised = true;
            }
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task<(string ModelPath, string VocabPath)> EnsureModelFilesAsync(
        CancellationToken cancellationToken)
    {
        var cacheDirectory = string.IsNullOrWhiteSpace(_options.CacheDirectory)
            ? Path.Combine(AppContext.BaseDirectory, "models", "all-MiniLM-L6-v2")
            : _options.CacheDirectory;
        Directory.CreateDirectory(cacheDirectory);

        var modelPath = _options.ModelPath ?? Path.Combine(cacheDirectory, "model.onnx");
        var vocabPath = _options.VocabPath ?? Path.Combine(cacheDirectory, "vocab.txt");

        await EnsureFileAsync(modelPath, _options.ModelUrl, cancellationToken);
        await EnsureFileAsync(vocabPath, _options.VocabUrl, cancellationToken);

        return (modelPath, vocabPath);
    }

    private async Task EnsureFileAsync(string path, string url, CancellationToken cancellationToken)
    {
        if (File.Exists(path))
        {
            return;
        }

        if (!_options.AllowDownload)
        {
            throw new FileNotFoundException(
                $"Embedding asset not found and downloads are disabled: {path}", path);
        }

        Log.Downloading(_logger, url, path);
        var client = _httpClientFactory.CreateClient(EmbeddingDownloadClient);
        var temporaryPath = path + ".download";

        using (var response = await client.GetAsync(
            url, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
        {
            response.EnsureSuccessStatusCode();
            await using var destination = File.Create(temporaryPath);
            await response.Content.CopyToAsync(destination, cancellationToken);
        }

        File.Move(temporaryPath, path, overwrite: true);
        Log.Downloaded(_logger, path);
    }

    private float[] Embed(string text)
    {
        var ids = _tokenizer!.EncodeToIds(text);
        var length = Math.Min(ids.Count, _options.MaxTokens);
        if (length == 0)
        {
            return new float[_options.Dimensions];
        }

        var inputIds = new long[length];
        var attentionMask = new long[length];
        var tokenTypeIds = new long[length];
        for (var i = 0; i < length; i++)
        {
            inputIds[i] = ids[i];
            attentionMask[i] = 1;
            tokenTypeIds[i] = 0;
        }

        var dimensions = new[] { 1, length };
        var inputs = new List<NamedOnnxValue>(_modelInputNames.Length);
        foreach (var name in _modelInputNames)
        {
            var values = name switch
            {
                "attention_mask" => attentionMask,
                "token_type_ids" => tokenTypeIds,
                _ => inputIds,
            };
            inputs.Add(NamedOnnxValue.CreateFromTensor(name, new DenseTensor<long>(values, dimensions)));
        }

        using var results = _session!.Run(inputs);
        var tokenEmbeddings = SelectTokenEmbeddings(results);
        var pooled = MeanPool(tokenEmbeddings, attentionMask);
        Normalise(pooled);
        return pooled;
    }

    /// <summary>Prefer a rank-3 [batch, sequence, dim] output (token embeddings); else the first output.</summary>
    private static Tensor<float> SelectTokenEmbeddings(
        IDisposableReadOnlyCollection<DisposableNamedOnnxValue> results)
    {
        foreach (var value in results)
        {
            var tensor = value.AsTensor<float>();
            if (tensor.Dimensions.Length == 3)
            {
                return tensor;
            }
        }

        return results[0].AsTensor<float>();
    }

    private static float[] MeanPool(Tensor<float> tensor, long[] attentionMask)
    {
        // Already-pooled rank-2 output: [batch, dim].
        if (tensor.Dimensions.Length == 2)
        {
            var width = tensor.Dimensions[1];
            var direct = new float[width];
            for (var d = 0; d < width; d++)
            {
                direct[d] = tensor[0, d];
            }

            return direct;
        }

        var sequence = tensor.Dimensions[1];
        var dim = tensor.Dimensions[2];
        var pooled = new float[dim];
        long counted = 0;

        for (var t = 0; t < sequence; t++)
        {
            if (t < attentionMask.Length && attentionMask[t] == 0)
            {
                continue;
            }

            counted++;
            for (var d = 0; d < dim; d++)
            {
                pooled[d] += tensor[0, t, d];
            }
        }

        if (counted > 0)
        {
            for (var d = 0; d < dim; d++)
            {
                pooled[d] /= counted;
            }
        }

        return pooled;
    }

    private static void Normalise(float[] vector)
    {
        double sumOfSquares = 0;
        foreach (var value in vector)
        {
            sumOfSquares += value * value;
        }

        if (sumOfSquares <= 0)
        {
            return;
        }

        var magnitude = (float)Math.Sqrt(sumOfSquares);
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= magnitude;
        }
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Information,
            Message = "Loaded ONNX embedding model from {ModelPath} ({Dimensions}-dim).")]
        public static partial void ModelLoaded(ILogger logger, string modelPath, int dimensions);

        [LoggerMessage(Level = LogLevel.Warning,
            Message = "Local embedding model unavailable; semantic search will fall back to keyword search.")]
        public static partial void ModelUnavailable(ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Information, Message = "Downloading embedding asset {Url} to {Path}.")]
        public static partial void Downloading(ILogger logger, string url, string path);

        [LoggerMessage(Level = LogLevel.Information, Message = "Downloaded embedding asset to {Path}.")]
        public static partial void Downloaded(ILogger logger, string path);
    }
}
