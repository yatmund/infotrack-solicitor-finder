using InfoTrack.Api.Hosting;
using InfoTrack.Core.Search;

namespace InfoTrack.IntegrationTests;

/// <summary>Pure generator tests — no database or web host required.</summary>
public class DemoSolicitorGeneratorTests
{
    [Test]
    public async Task Create_WithZeroOrNegativeCount_ReturnsEmpty()
    {
        await Assert.That(DemoSolicitorGenerator.Create(0, 0)).IsEmpty();
        await Assert.That(DemoSolicitorGenerator.Create(-5, 0)).IsEmpty();
    }

    [Test]
    public async Task Create_ReturnsRequestedCount_WithValidFields()
    {
        var firms = DemoSolicitorGenerator.Create(3, 0);

        await Assert.That(firms.Count).IsEqualTo(3);
        foreach (var firm in firms)
        {
            await Assert.That(firm.Name).IsNotEmpty();
            await Assert.That(DefaultLocations.All).Contains(firm.Location);
            await Assert.That(firm.Rating).IsNotNull();
        }
    }

    [Test]
    public async Task Create_GivesEachFirmAUniqueIdentity()
    {
        var firms = DemoSolicitorGenerator.Create(10, 0);

        var identities = firms.Select(f => f.Identity).Distinct().Count();
        await Assert.That(identities).IsEqualTo(10);
    }

    [Test]
    public async Task Create_AcrossSequentialBatches_DoesNotCollide()
    {
        // Mirrors how the seeder advances its counter cycle-to-cycle.
        var first = DemoSolicitorGenerator.Create(5, 0);
        var second = DemoSolicitorGenerator.Create(5, 5);

        var allKeys = first.Concat(second).Select(f => f.FirmKey).Distinct().Count();
        await Assert.That(allKeys).IsEqualTo(10);
    }
}
