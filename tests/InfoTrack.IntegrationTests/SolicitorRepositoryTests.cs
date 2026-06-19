using InfoTrack.Core.Solicitors;
using InfoTrack.Infrastructure.Persistence;
using InfoTrack.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace InfoTrack.IntegrationTests;

[ClassDataSource<PostgresFixture>(Shared = SharedType.PerAssembly)]
public class SolicitorRepositoryTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset T0 = new(2026, 6, 19, 9, 0, 0, TimeSpan.Zero);

    private async Task<SolicitorDbContext> CreateContextAsync()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<SolicitorDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.UseVector())
            .Options;
        return new SolicitorDbContext(options);
    }

    [Test]
    public async Task Upsert_InsertsNewFirms_AndRoundTrips()
    {
        await using var context = await CreateContextAsync();
        await context.Database.EnsureCreatedAsync();
        var repository = new SolicitorRepository(context);

        var firm = new Solicitor
        {
            Name = "Testopolis Law",
            Location = "Testopolis",
            PhoneNumber = "01000 000000",
            Website = "https://example.test",
            Rating = new Rating(4.5, 99),
            QualityMarks = ["Lexcel", "CQS"],
        };

        var newFirms = await repository.UpsertAsync([firm], T0);

        await Assert.That(newFirms.Count).IsEqualTo(1);
        await Assert.That(await repository.HasAnyAsync()).IsTrue();

        var stored = await context.Solicitors.SingleAsync();
        await Assert.That(stored.Name).IsEqualTo("Testopolis Law");
        await Assert.That(stored.Stars).IsEqualTo(4.5);
        await Assert.That(stored.QualityMarks).Contains("CQS");
        await Assert.That(stored.FirstSeenAt).IsEqualTo(T0);
    }

    [Test]
    public async Task Upsert_SameFirmAgain_UpdatesInPlace_NoDuplicate_NoNewFirms()
    {
        await using var context = await CreateContextAsync();
        await context.Database.EnsureCreatedAsync();
        var repository = new SolicitorRepository(context);

        var first = new Solicitor { Name = "Acme Law", Location = "Duptown", Rating = new Rating(3.0, 5) };
        await repository.UpsertAsync([first], T0);

        var updated = new Solicitor { Name = "Acme Law", Location = "Duptown", Rating = new Rating(4.0, 12) };
        var newFirms = await repository.UpsertAsync([updated], T0.AddHours(1));

        await Assert.That(newFirms).IsEmpty();
        await Assert.That(await context.Solicitors.CountAsync()).IsEqualTo(1);

        var stored = await context.Solicitors.SingleAsync();
        await Assert.That(stored.Stars).IsEqualTo(4.0);
        await Assert.That(stored.ReviewCount).IsEqualTo(12);
        await Assert.That(stored.LastSeenAt).IsEqualTo(T0.AddHours(1));
        await Assert.That(stored.FirstSeenAt).IsEqualTo(T0);
    }

    [Test]
    public async Task Upsert_OnlyReturnsGenuinelyNewFirms()
    {
        await using var context = await CreateContextAsync();
        await context.Database.EnsureCreatedAsync();
        var repository = new SolicitorRepository(context);

        var existing = new Solicitor { Name = "Old Firm", Location = "Leadsville" };
        await repository.UpsertAsync([existing], T0);

        var newcomer = new Solicitor { Name = "New Firm", Location = "Leadsville" };
        var newFirms = await repository.UpsertAsync([existing, newcomer], T0.AddHours(1));

        await Assert.That(newFirms.Select(f => f.Name)).IsEquivalentTo(["New Firm"]);
        await Assert.That(await context.Solicitors.CountAsync()).IsEqualTo(2);
    }

    [Test]
    public async Task Upsert_ClearsEmbedding_WhenDocumentChanges()
    {
        await using var context = await CreateContextAsync();
        await context.Database.EnsureCreatedAsync();
        var repository = new SolicitorRepository(context);

        var firm = new Solicitor { Name = "Embed Law", Location = "Vectorville", Description = "original blurb" };
        await repository.UpsertAsync([firm], T0);

        // Simulate the indexer having embedded the row.
        var entity = await context.Solicitors.SingleAsync();
        entity.Embedding = new Vector(new float[SolicitorDbContext.EmbeddingDimensions]);
        entity.IndexedAt = T0;
        await context.SaveChangesAsync();

        // Same description ⇒ embedding kept.
        await repository.UpsertAsync([firm], T0.AddHours(1));
        await Assert.That((await context.Solicitors.SingleAsync()).Embedding).IsNotNull();

        // Changed description ⇒ embedding cleared for re-indexing.
        var changed = firm with { Description = "a completely new blurb" };
        await repository.UpsertAsync([changed], T0.AddHours(2));
        var afterChange = await context.Solicitors.SingleAsync();
        await Assert.That(afterChange.Embedding).IsNull();
        await Assert.That(afterChange.IndexedAt).IsNull();
    }
}
