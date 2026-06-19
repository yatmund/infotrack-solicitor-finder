namespace InfoTrack.Core.SemanticSearch;

/// <summary>
/// Turns text into a dense embedding vector for semantic similarity search.
/// Implementations run locally (CPU); when the model cannot be loaded,
/// <see cref="IsAvailable"/> is <c>false</c> and callers fall back to keyword search.
/// </summary>
public interface IEmbeddingGenerator
{
    /// <summary>Whether the underlying model is loaded and ready to produce embeddings.</summary>
    bool IsAvailable { get; }

    /// <summary>Dimensionality of the vectors this generator produces.</summary>
    int Dimensions { get; }

    /// <summary>Embeds a single piece of text.</summary>
    ValueTask<float[]> EmbedAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>Embeds a batch of texts, preserving order.</summary>
    ValueTask<IReadOnlyList<float[]>> EmbedBatchAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default);
}
