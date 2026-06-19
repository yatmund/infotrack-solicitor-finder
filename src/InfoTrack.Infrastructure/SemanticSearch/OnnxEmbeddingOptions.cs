namespace InfoTrack.Infrastructure.SemanticSearch;

/// <summary>
/// Configuration for the local ONNX embedding model (bound from "SemanticSearch:Embedding").
/// Defaults target all-MiniLM-L6-v2 (384-dim), fetched once into a local cache.
/// </summary>
public sealed class OnnxEmbeddingOptions
{
    public const string SectionName = "SemanticSearch:Embedding";

    /// <summary>Explicit path to the .onnx model. When set and present, used as-is (no download).</summary>
    public string? ModelPath { get; set; }

    /// <summary>Explicit path to the WordPiece vocab.txt. When set and present, used as-is.</summary>
    public string? VocabPath { get; set; }

    /// <summary>
    /// Directory used to cache the downloaded model/vocab. Empty ⇒ "models/all-MiniLM-L6-v2"
    /// under the app base directory.
    /// </summary>
    public string CacheDirectory { get; set; } = string.Empty;

    /// <summary>Source URL for the ONNX model when it isn't already cached.</summary>
    public string ModelUrl { get; set; } =
        "https://huggingface.co/Xenova/all-MiniLM-L6-v2/resolve/main/onnx/model.onnx";

    /// <summary>Source URL for the WordPiece vocabulary when it isn't already cached.</summary>
    public string VocabUrl { get; set; } =
        "https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2/resolve/main/vocab.txt";

    /// <summary>When false, the model is only used if already present locally (no network fetch).</summary>
    public bool AllowDownload { get; set; } = true;

    /// <summary>Expected embedding dimensionality; must match the database vector column.</summary>
    public int Dimensions { get; set; } = 384;

    /// <summary>Maximum tokens per document fed to the model (longer text is truncated).</summary>
    public int MaxTokens { get; set; } = 256;
}
