namespace SiOpp.Core.Validation;

/// <summary>One problem with one field.</summary>
public sealed class ValidationError
{
    /// <summary>Creates a validation error.</summary>
    /// <param name="field">Field name from <see cref="ValidationFields"/>.</param>
    /// <param name="code">Stable code such as REQUIRED, for programs and tests.</param>
    /// <param name="message">Plain-language message that is safe to show users.</param>
    public ValidationError(string field, string code, string message)
    {
        Field = field;
        Code = code;
        Message = message;
    }

    /// <summary>Field name from <see cref="ValidationFields"/>.</summary>
    public string Field { get; }

    /// <summary>Stable code such as REQUIRED, TOO_LONG or INVALID_CHOICE.</summary>
    public string Code { get; }

    /// <summary>Plain-language message that is safe to show users.</summary>
    public string Message { get; }
}

/// <summary>Field names shared by the validators and the UI, so errors appear next to the right input.</summary>
public static class ValidationFields
{
    /// <summary>Candidate name.</summary>
    public const string Name = "Name";

    /// <summary>Candidate date of birth.</summary>
    public const string DateOfBirth = "DateOfBirth";

    /// <summary>Candidate phone number.</summary>
    public const string Phone = "Phone";

    /// <summary>Candidate email address.</summary>
    public const string Email = "Email";

    /// <summary>Preferred or required programming language.</summary>
    public const string Language = "Language";

    /// <summary>Project type (Front-End, Back-End, Full-Stack).</summary>
    public const string ProjectType = "ProjectType";

    /// <summary>Project sub-type.</summary>
    public const string ProjectSubType = "ProjectSubType";

    /// <summary>Opportunity name.</summary>
    public const string OppName = "OppName";

    /// <summary>Opportunity description.</summary>
    public const string Description = "Description";

    /// <summary>Whole-record problems, such as a candidate with no profile.</summary>
    public const string Record = "Record";
}

/// <summary>
/// Collects every validation problem so the user can fix them all at once, instead of one at a time.
/// </summary>
public sealed class ValidationResult
{
    private readonly List<ValidationError> _errors = new();

    /// <summary>All problems found.</summary>
    public IReadOnlyList<ValidationError> Errors => _errors;

    /// <summary>True when no problems were found.</summary>
    public bool IsValid => _errors.Count == 0;

    /// <summary>Records a problem.</summary>
    /// <param name="field">Field name from <see cref="ValidationFields"/>.</param>
    /// <param name="code">Stable error code.</param>
    /// <param name="message">User-safe message.</param>
    public void Add(string field, string code, string message) =>
        _errors.Add(new ValidationError(field, code, message));

    /// <summary>Messages for one field, for display next to that input.</summary>
    /// <param name="field">Field name from <see cref="ValidationFields"/>.</param>
    public IReadOnlyList<string> MessagesFor(string field) =>
        _errors.Where(e => e.Field == field).Select(e => e.Message).ToList();

    /// <summary>True if the given field has an error with the given code.</summary>
    /// <param name="field">Field name.</param>
    /// <param name="code">Error code.</param>
    public bool HasError(string field, string code) =>
        _errors.Any(e => e.Field == field && e.Code == code);

    /// <summary>Compact "Field:CODE" summary for log messages. Never includes the submitted values.</summary>
    public string ToLogSummary() =>
        string.Join(", ", _errors.Select(e => $"{e.Field}:{e.Code}"));
}
