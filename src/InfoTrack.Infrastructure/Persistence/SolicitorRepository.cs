using InfoTrack.Core.Persistence;
using InfoTrack.Core.Solicitors;
using InfoTrack.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infrastructure.Persistence;

/// <summary>EF Core-backed <see cref="ISolicitorRepository"/> with upsert-by-(location, name).</summary>
public sealed class SolicitorRepository(SolicitorDbContext dbContext) : ISolicitorRepository
{
    public async Task<IReadOnlyList<Solicitor>> UpsertAsync(
        IReadOnlyList<Solicitor> scraped,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken = default)
    {
        var locations = scraped
            .Select(s => s.Location)
            .Distinct()
            .ToList();

        var existing = await dbContext.Solicitors
            .Where(s => locations.Contains(s.Location))
            .ToListAsync(cancellationToken);

        var byIdentity = new Dictionary<string, SolicitorRecordEntity>(StringComparer.Ordinal);
        foreach (var entity in existing)
        {
            byIdentity[Identity(entity.Location, entity.Name)] = entity;
        }

        var newFirms = new List<Solicitor>();
        foreach (var firm in scraped)
        {
            var key = Identity(firm.Location, firm.Name);
            if (byIdentity.TryGetValue(key, out var entity))
            {
                Apply(entity, firm, timestamp);
            }
            else
            {
                var inserted = SolicitorMapper.ToEntity(firm);
                inserted.FirstSeenAt = timestamp;
                inserted.LastSeenAt = timestamp;
                dbContext.Solicitors.Add(inserted);
                byIdentity[key] = inserted; // guard against the same firm appearing twice in one scrape
                newFirms.Add(firm);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return newFirms;
    }

    public Task<bool> HasAnyAsync(CancellationToken cancellationToken = default) =>
        dbContext.Solicitors.AnyAsync(cancellationToken);

    public async Task<IReadOnlyList<Solicitor>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Solicitors
            .AsNoTracking()
            .OrderBy(s => s.Location)
            .ThenByDescending(s => s.ReviewCount ?? 0)
            .ToListAsync(cancellationToken);

        return [.. entities.Select(SolicitorMapper.ToDomain)];
    }

    private static string Identity(string location, string name) =>
        $"{location.Trim().ToLowerInvariant()}|{name.Trim().ToLowerInvariant()}";

    private static void Apply(SolicitorRecordEntity entity, Solicitor firm, DateTimeOffset timestamp)
    {
        // Clear the embedding only when the embedded document actually changed, so the indexer
        // re-embeds just the firms that need it (rather than the whole table every cycle).
        var documentChanged =
            !string.Equals(entity.Description ?? string.Empty, firm.Description ?? string.Empty, StringComparison.Ordinal)
            || !entity.QualityMarks.SequenceEqual(firm.QualityMarks, StringComparer.Ordinal);

        entity.Address = firm.Address;
        entity.PhoneNumber = firm.PhoneNumber;
        entity.Website = firm.Website;
        entity.ProfilePath = firm.ProfilePath;
        entity.Description = firm.Description;
        entity.Stars = firm.Rating?.Stars;
        entity.ReviewCount = firm.Rating?.ReviewCount;
        entity.QualityMarks = [.. firm.QualityMarks];
        entity.LastSeenAt = timestamp;

        if (documentChanged)
        {
            entity.Embedding = null;
            entity.IndexedAt = null;
        }
    }
}
