using System.Text.RegularExpressions;
using SiOpp.Core.Text;

namespace SiOpp.Core.Validation;

/// <summary>
/// Reusable validation building blocks shared by every validator in SiOpp (and carried over
/// from JobMatch). Each rule adds errors to a <see cref="ValidationResult"/> instead of throwing,
/// so all problems are reported together. Rules use allow-lists of characters, per the OWASP
/// Secure Coding Practices input validation checklist.
/// </summary>
public static class ValidationRules
{
    /// <summary>Letters (any language), accents, digits, spaces and . , ' - for people's names.</summary>
    public static readonly Regex NameCharacters =
        new(@"^[\p{L}\p{M}\p{N} .,'\-]+$", RegexOptions.Compiled);

    /// <summary>Any printable text except angle brackets, for titles and descriptions.</summary>
    public static readonly Regex FreeTextCharacters =
        new(@"^[^\p{C}<>]+$", RegexOptions.Compiled);

    /// <summary>Digits, spaces, parentheses, plus, hyphen and period, for phone numbers.</summary>
    public static readonly Regex PhoneCharacters =
        new(@"^[0-9 ()+\-.]+$", RegexOptions.Compiled);

    /// <summary>A simple, practical email shape: something@something.something with no spaces or brackets.</summary>
    public static readonly Regex EmailShape =
        new(@"^[^@\s<>]+@[^@\s<>]+\.[^@\s<>]+$", RegexOptions.Compiled);

    /// <summary>Checks required-ness, maximum length and allowed characters of a text value.</summary>
    /// <param name="result">Where errors are recorded.</param>
    /// <param name="field">Field name for the error.</param>
    /// <param name="label">Field label used in messages, such as "Name".</param>
    /// <param name="value">The value to check (trimmed before checking).</param>
    /// <param name="maxLength">Maximum allowed length.</param>
    /// <param name="required">Whether an empty value is an error.</param>
    /// <param name="allowed">Optional allow-list pattern.</param>
    /// <param name="allowedDescription">Plain description of the allowed characters, used in the message.</param>
    public static void Text(
        ValidationResult result,
        string field,
        string label,
        string? value,
        int maxLength,
        bool required,
        Regex? allowed = null,
        string? allowedDescription = null)
    {
        var text = value?.Trim() ?? string.Empty;

        if (text.Length == 0)
        {
            if (required)
            {
                result.Add(field, "REQUIRED", $"{label} is required.");
            }

            return;
        }

        if (text.Length > maxLength)
        {
            result.Add(field, "TOO_LONG", $"{label} must be {maxLength} characters or fewer (currently {text.Length}).");
            return;
        }

        if (allowed is not null && !allowed.IsMatch(text))
        {
            result.Add(field, "INVALID_CHARACTERS",
                $"{label} can only contain {allowedDescription ?? "standard characters"}.");
        }
    }

    /// <summary>Checks that a value is one of an allowed list (case-insensitive).</summary>
    /// <param name="result">Where errors are recorded.</param>
    /// <param name="field">Field name for the error.</param>
    /// <param name="label">Field label used in messages.</param>
    /// <param name="value">The value to check.</param>
    /// <param name="choices">The allowed values.</param>
    public static void Choice(
        ValidationResult result, string field, string label, string? value, IReadOnlyList<string> choices)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result.Add(field, "REQUIRED", $"Choose a {label.ToLowerInvariant()}.");
            return;
        }

        if (!choices.Any(c => string.Equals(c, value.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            result.Add(field, "INVALID_CHOICE", $"{label} must be one of: {string.Join(", ", choices)}.");
        }
    }

    /// <summary>Checks a phone number's characters and that it has 10 to 15 digits.</summary>
    /// <param name="result">Where errors are recorded.</param>
    /// <param name="field">Field name for the error.</param>
    /// <param name="value">The phone number as entered.</param>
    public static void Phone(ValidationResult result, string field, string? value)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            result.Add(field, "REQUIRED", "Phone is required.");
            return;
        }

        if (text.Length > 20 || !PhoneCharacters.IsMatch(text))
        {
            result.Add(field, "INVALID_FORMAT", "Phone can only contain digits, spaces, ( ) + - and periods (up to 20 characters).");
            return;
        }

        var digits = TextNormalizer.DigitsOnly(text).Length;
        if (digits < 10 || digits > 15)
        {
            result.Add(field, "INVALID_FORMAT", $"Phone must have 10 to 15 digits (it has {digits}).");
        }
    }

    /// <summary>Checks that an email address is present, short enough and shaped like name@domain.tld.</summary>
    /// <param name="result">Where errors are recorded.</param>
    /// <param name="field">Field name for the error.</param>
    /// <param name="value">The email address.</param>
    /// <param name="maxLength">Maximum allowed length.</param>
    public static void Email(ValidationResult result, string field, string? value, int maxLength)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            result.Add(field, "REQUIRED", "Email is required.");
            return;
        }

        if (text.Length > maxLength)
        {
            result.Add(field, "TOO_LONG", $"Email must be {maxLength} characters or fewer.");
            return;
        }

        if (!EmailShape.IsMatch(text))
        {
            result.Add(field, "INVALID_FORMAT", "Enter an email address like name@example.com.");
        }
    }

    /// <summary>
    /// Checks a date of birth: required, not in the future, and an age within the given range.
    /// The current date is passed in so the rule gives the same answer in tests every day.
    /// </summary>
    /// <param name="result">Where errors are recorded.</param>
    /// <param name="field">Field name for the error.</param>
    /// <param name="dateOfBirth">The date to check.</param>
    /// <param name="today">Today's date.</param>
    /// <param name="minAge">Youngest allowed age in years.</param>
    /// <param name="maxAge">Oldest allowed age in years.</param>
    public static void DateOfBirth(
        ValidationResult result, string field, DateOnly? dateOfBirth, DateOnly today, int minAge, int maxAge)
    {
        if (dateOfBirth is not DateOnly dob)
        {
            result.Add(field, "REQUIRED", "Date of birth is required.");
            return;
        }

        if (dob > today)
        {
            result.Add(field, "IN_FUTURE", "Date of birth can't be in the future.");
            return;
        }

        var age = today.Year - dob.Year;
        if (dob > today.AddYears(-age))
        {
            age--;
        }

        if (age < minAge || age > maxAge)
        {
            result.Add(field, "OUT_OF_RANGE", $"Candidates must be between {minAge} and {maxAge} years old (this date gives {age}).");
        }
    }
}
