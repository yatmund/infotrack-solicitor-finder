using InfoTrack.Core.SemanticSearch;
using InfoTrack.Infrastructure.Persistence;

namespace InfoTrack.IntegrationTests.Infrastructure;

/// <summary>
/// Deterministic, dependency-free embedding generator for tests: a hashed bag-of-words vector
/// (L2-normalised). Texts that share words end up close in cosine space, so nearest-neighbour
/// search behaves sensibly — without loading a real model or touching the network.
/// </summary>
public sealed class StubEmbeddingGenerator : IEmbeddingGenerator
{
    public bool IsAvailable => true;

    public int Dimensions => SolicitorDbContext.EmbeddingDimensions;

    public ValueTask<float[]> EmbedAsync(string text, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(Embed(text));

    public ValueTask<IReadOnlyList<float[]>> EmbedBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default) =>
        ValueTask.FromResult<IReadOnlyList<float[]>>([.. texts.Select(Embed)]);

    private float[] Embed(string text)
    {
        var vector = new float[Dimensions];
        foreach (var token in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var word = new string([.. token.Where(char.IsLetterOrDigit)]).ToLowerInvariant();
            if (word.Length <= 1)
            {
                continue;
            }

            vector[(int)(Fnv1a(word) % (uint)Dimensions)] += 1;
        }

        Normalise(vector);
        return vector;
    }

    private static uint Fnv1a(string value)
    {
        const uint offset = 2166136261;
        const uint prime = 16777619;
        var hash = offset;
        foreach (var ch in value)
        {
            hash = (hash ^ ch) * prime;
        }

        return hash;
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
}
