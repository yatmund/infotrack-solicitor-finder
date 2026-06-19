using System.Text;
using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.SemanticSearch;

/// <summary>
/// Builds the single text document that represents a firm for embedding. Kept pure and in Core
/// so the exact composition is unit-testable and identical for indexing and any future re-index.
/// </summary>
public static class SemanticDocument
{
    /// <summary>Composes the embedding document from a firm's fields.</summary>
    public static string Compose(
        string name,
        string location,
        string? description,
        IReadOnlyList<string> qualityMarks)
    {
        var builder = new StringBuilder();

        builder.Append(name.Trim());
        builder.Append(" — ");
        builder.Append(location.Trim());
        builder.Append('.');

        AppendSection(builder, description);

        if (qualityMarks.Count > 0)
        {
            builder.Append(" Accreditations: ");
            builder.Append(string.Join(", ", qualityMarks.Select(mark => mark.Trim())));
            builder.Append('.');
        }

        return builder.ToString();
    }

    /// <summary>Composes the embedding document from a domain <see cref="Solicitor"/>.</summary>
    public static string Compose(Solicitor solicitor) =>
        Compose(solicitor.Name, solicitor.Location, solicitor.Description, solicitor.QualityMarks);

    private static void AppendSection(StringBuilder builder, string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return;
        }

        builder.Append(' ');
        builder.Append(trimmed);
        if (!trimmed.EndsWith('.') && !trimmed.EndsWith('!') && !trimmed.EndsWith('?'))
        {
            builder.Append('.');
        }
    }
}
