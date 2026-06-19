using InfoTrack.Core.SemanticSearch;
using InfoTrack.Core.Solicitors;

namespace InfoTrack.UnitTests.SemanticSearch;

public class SemanticDocumentTests
{
    [Test]
    public async Task Compose_IncludesAllSections()
    {
        var document = SemanticDocument.Compose(
            "HCR Law",
            "London",
            "A friendly conveyancing firm",
            ["Lexcel", "CQS"]);

        await Assert.That(document).Contains("HCR Law — London.");
        await Assert.That(document).Contains("A friendly conveyancing firm.");
        await Assert.That(document).Contains("Accreditations: Lexcel, CQS.");
    }

    [Test]
    public async Task Compose_OmitsEmptySections()
    {
        var document = SemanticDocument.Compose("Solo Law", "Leeds", null, []);

        await Assert.That(document).IsEqualTo("Solo Law — Leeds.");
    }

    [Test]
    public async Task Compose_FromSolicitor_UsesFields()
    {
        var solicitor = new Solicitor
        {
            Name = "Acme Legal",
            Location = "Bristol",
            Description = "Property specialists",
            QualityMarks = ["CQS"],
        };

        var document = SemanticDocument.Compose(solicitor);

        await Assert.That(document).Contains("Acme Legal — Bristol.");
        await Assert.That(document).Contains("Property specialists.");
        await Assert.That(document).Contains("Accreditations: CQS.");
    }
}
