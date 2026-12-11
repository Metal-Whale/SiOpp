using System.Text;
using System.Text.RegularExpressions;

namespace SiOpp.Core.Text;

/// <summary>
/// Reusable text clean-up applied before validation (canonicalization), so equivalent input is
/// checked and stored the same way. Nothing here is specific to SiOpp; it was carried over from
/// the JobMatch project and can be reused in any C# project.
/// </summary>
public static class TextNormalizer
{
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    /// <summary>Applies Unicode NFC normalization, collapses runs of whitespace and trims.</summary>
    /// <param name="value">Text to clean; null becomes an empty string.</param>
    public static string Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return Whitespace.Replace(value.Normalize(NormalizationForm.FormC), " ").Trim();
    }

    /// <summary>Returns only the digits in a value, for example "(903) 555-0101" becomes "9035550101".</summary>
    /// <param name="value">Text such as a phone number.</param>
    public static string DigitsOnly(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (char.IsAsciiDigit(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }
}
