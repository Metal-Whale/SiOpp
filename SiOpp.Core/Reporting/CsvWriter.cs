using System.Text;

namespace SiOpp.Core.Reporting;

/// <summary>
/// Reusable, dependency-free CSV builder used for the Opportunity Ranking export.
/// It quotes values that contain commas, quotes or line breaks, and guards against
/// spreadsheet formula injection by prefixing values that start with = + - @ with an apostrophe.
/// </summary>
public static class CsvWriter
{
    private static readonly char[] CharactersNeedingQuotes = { ',', '"', '\n', '\r' };
    private const string FormulaStarters = "=+-@\t";

    /// <summary>Builds CSV text from a header row and data rows.</summary>
    /// <param name="headers">Column names.</param>
    /// <param name="rows">Data rows; each row's values are written in order.</param>
    public static string Build(IEnumerable<string> headers, IEnumerable<IEnumerable<string?>> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);

        var builder = new StringBuilder();
        AppendRow(builder, headers);
        foreach (var row in rows)
        {
            AppendRow(builder, row);
        }

        return builder.ToString();
    }

    /// <summary>Escapes one value for safe use in a CSV cell.</summary>
    /// <param name="value">The raw value; null becomes an empty cell.</param>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var text = value;
        if (FormulaStarters.IndexOf(text[0]) >= 0)
        {
            text = "'" + text;
        }

        if (text.IndexOfAny(CharactersNeedingQuotes) >= 0)
        {
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        return text;
    }

    private static void AppendRow(StringBuilder builder, IEnumerable<string?> values)
    {
        builder.Append(string.Join(",", values.Select(Escape)));
        builder.Append("\r\n");
    }
}
