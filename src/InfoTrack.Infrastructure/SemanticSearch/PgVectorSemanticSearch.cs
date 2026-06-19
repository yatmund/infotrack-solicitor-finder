using InfoTrack.Core.Diagnostics;
using InfoTrack.Core.SemanticSearch;
using InfoTrack.Infrastructure.Persistence;
using InfoTrack.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace InfoTrack.Infrastructure.SemanticSearch;

/// <summary>
/// Ranks stored solicitors with pgvector cosine similarity over locally-generated embeddings.
/// When embeddings are unavailable (or no rows are indexed yet) it falls back to a keyword filter,
/// so the endpoint always returns ranked matches.
/// </summary>
public sealed partial class PgVectorSemanticSearch(
    SolicitorDbContext dbContext,
    IEmbeddingGenerator embeddingGenerator,
    IOptions<SemanticSearchOptions> options,
    ILogger<PgVectorSemanticSearch> logger) : ISemanticSearch
{
    private readonly SemanticSearchOptions _options = options.Value;

    public async Task<SemanticSearchResult> SearchAsync(
        SemanticSearchQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var limit = Math.Clamp(
            query.Limit <= 0 ? _options.DefaultLimit : query.Limit,
            1,
            _options.MaxLimit);
        var location = string.IsNullOrWhiteSpace(query.Location) ? null : query.Location.Trim();
        var minRating = query.MinRating;
        var maxRating = query.MaxRating;

        using var activity = InfoTrackDiagnostics.ActivitySource.StartActivity("semantic-search");
        activity?.SetTag("search.limit", limit);
        activity?.SetTag("search.has_location", location is not null);
        activity?.SetTag("search.has_rating_filter", minRating is not null || maxRating is not null);

        try
        {
            var embedding = await embeddingGenerator.EmbedAsync(query.Query, cancellationToken);
            var target = new Vector(embedding);

            var rows = await BaseQuery(location, minRating, maxRating)
                .Where(s => s.Embedding != null)
                .OrderBy(s => s.Embedding!.CosineDistance(target))
                .Take(limit)
                .Select(s => new { Entity = s, Distance = s.Embedding!.CosineDistance(target) })
                .ToListAsync(cancellationToken);

            if (rows.Count > 0)
            {
                var matches = rows
                    .Select(row => new SemanticMatch(SolicitorMapper.ToDomain(row.Entity), ToScore(row.Distance)))
                    .ToList();
                activity?.SetTag("search.used_vector", true);
                activity?.SetTag("search.match_count", matches.Count);
                return new SemanticSearchResult(matches, UsedVectorSearch: true);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.VectorSearchFailed(logger, ex.Message);
        }

        var keyword = await KeywordSearchAsync(query.Query, location, minRating, maxRating, limit, cancellationToken);
        activity?.SetTag("search.used_vector", false);
        activity?.SetTag("search.match_count", keyword.Count);
        return new SemanticSearchResult(keyword, UsedVectorSearch: false);
    }

    private IQueryable<SolicitorRecordEntity> BaseQuery(string? location, double? minRating, double? maxRating)
    {
        var queryable = dbContext.Solicitors.AsNoTracking();

        if (location is not null)
        {
            queryable = queryable.Where(s => EF.Functions.ILike(s.Location, $"%{location}%"));
        }

        // Rating bounds are inclusive; unrated firms are excluded when any bound is set.
        if (minRating is { } min)
        {
            queryable = queryable.Where(s => s.Stars != null && s.Stars >= min);
        }

        if (maxRating is { } max)
        {
            queryable = queryable.Where(s => s.Stars != null && s.Stars <= max);
        }

        return queryable;
    }

    private async Task<IReadOnlyList<SemanticMatch>> KeywordSearchAsync(
        string query,
        string? location,
        double? minRating,
        double? maxRating,
        int limit,
        CancellationToken cancellationToken)
    {
        var tokens = Tokenise(query);

        // No usable terms: surface the best-rated firms (optionally within the filters).
        if (tokens.Count == 0)
        {
            var topRated = await BaseQuery(location, minRating, maxRating)
                .OrderByDescending(s => s.Stars ?? 0)
                .ThenByDescending(s => s.ReviewCount ?? 0)
                .Take(limit)
                .ToListAsync(cancellationToken);

            return [.. topRated.Select(entity => new SemanticMatch(SolicitorMapper.ToDomain(entity), 0))];
        }

        // OR the per-token ILIKE filters via UNION (translates server-side and de-duplicates).
        IQueryable<SolicitorRecordEntity>? union = null;
        foreach (var token in tokens)
        {
            var pattern = $"%{token}%";
            var subset = BaseQuery(location, minRating, maxRating).Where(s =>
                EF.Functions.ILike(s.Name, pattern)
                || EF.Functions.ILike(s.Description ?? string.Empty, pattern)
                || EF.Functions.ILike(s.Location, pattern));
            union = union is null ? subset : union.Union(subset);
        }

        var candidates = await union!
            .Take(limit * 4)
            .ToListAsync(cancellationToken);

        return [.. candidates
            .Select(entity => new SemanticMatch(SolicitorMapper.ToDomain(entity), KeywordScore(entity, tokens)))
            .OrderByDescending(match => match.Score)
            .ThenByDescending(match => match.Solicitor.Rating?.Stars ?? 0)
            .Take(limit)];
    }

    /// <summary>Cosine distance in [0, 2] → similarity in [0, 1].</summary>
    private static double ToScore(double distance) => Math.Clamp(1 - distance, 0, 1);

    private static double KeywordScore(SolicitorRecordEntity entity, List<string> tokens)
    {
        var document = SemanticDocument
            .Compose(entity.Name, entity.Location, entity.Description, entity.QualityMarks)
            .ToLowerInvariant();
        var matched = tokens.Count(document.Contains);
        return tokens.Count == 0 ? 0 : (double)matched / tokens.Count;
    }

    private static List<string> Tokenise(string query)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tokens = new List<string>();
        foreach (var raw in query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var token = new string([.. raw.Where(char.IsLetterOrDigit)]).ToLowerInvariant();
            if (token.Length > 1 && seen.Add(token))
            {
                tokens.Add(token);
            }
        }

        return tokens;
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Warning,
            Message = "Vector search failed ({Reason}); falling back to keyword search.")]
        public static partial void VectorSearchFailed(ILogger logger, string reason);
    }
}
