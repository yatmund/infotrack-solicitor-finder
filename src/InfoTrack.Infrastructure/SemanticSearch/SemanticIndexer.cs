using InfoTrack.Core.Diagnostics;
using InfoTrack.Core.SemanticSearch;
using InfoTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pgvector;

namespace InfoTrack.Infrastructure.SemanticSearch;

/// <summary>
/// Backfills embeddings for solicitor rows that don't yet have a vector. Processes in batches and is
/// safe to re-run — it only touches rows with a null embedding.
/// </summary>
public sealed partial class SemanticIndexer(
    SolicitorDbContext dbContext,
    IEmbeddingGenerator embeddingGenerator,
    IOptions<SemanticSearchOptions> searchOptions,
    TimeProvider timeProvider,
    ILogger<SemanticIndexer> logger) : ISemanticIndexer
{
    private readonly SemanticSearchOptions _search = searchOptions.Value;

    public async Task<IndexingResult> IndexPendingAsync(
        int? maxRows = null,
        CancellationToken cancellationToken = default)
    {
        using var activity = InfoTrackDiagnostics.ActivitySource.StartActivity("semantic-index");

        if (!await IsEmbedderReadyAsync(cancellationToken))
        {
            Log.EmbedderUnavailable(logger);
            activity?.SetTag("index.available", false);
            return new IndexingResult(0, 0, 0);
        }

        var batchSize = Math.Max(1, _search.IndexingBatchSize);
        var remaining = maxRows;
        var processed = 0;
        var embedded = 0;

        while (remaining is not { } left || left > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var take = remaining is { } r ? Math.Min(batchSize, r) : batchSize;
            var rows = await dbContext.Solicitors
                .Where(s => s.Embedding == null)
                .OrderBy(s => s.Id)
                .Take(take)
                .ToListAsync(cancellationToken);

            if (rows.Count == 0)
            {
                break;
            }

            processed += rows.Count;

            var documents = new string[rows.Count];
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                documents[i] = SemanticDocument.Compose(row.Name, row.Location, row.Description, row.QualityMarks);
            }

            var vectors = await embeddingGenerator.EmbedBatchAsync(documents, cancellationToken);

            var now = timeProvider.GetUtcNow();
            for (var i = 0; i < rows.Count; i++)
            {
                rows[i].Embedding = new Vector(vectors[i]);
                rows[i].IndexedAt = now;
                embedded++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            if (remaining is { } current)
            {
                remaining = current - rows.Count;
            }
        }

        activity?.SetTag("index.available", true);
        activity?.SetTag("index.processed", processed);
        activity?.SetTag("index.embedded", embedded);

        Log.IndexingCompleted(logger, processed, embedded);
        return new IndexingResult(processed, embedded, processed - embedded);
    }

    private async Task<bool> IsEmbedderReadyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await embeddingGenerator.EmbedAsync("ready", cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.ProbeFailed(logger, ex.Message);
            return false;
        }
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Information,
            Message = "Semantic indexing complete: {Processed} processed, {Embedded} embedded.")]
        public static partial void IndexingCompleted(ILogger logger, int processed, int embedded);

        [LoggerMessage(Level = LogLevel.Warning,
            Message = "Embedding model unavailable; skipping semantic indexing.")]
        public static partial void EmbedderUnavailable(ILogger logger);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Embedder readiness probe failed: {Reason}")]
        public static partial void ProbeFailed(ILogger logger, string reason);
    }
}
