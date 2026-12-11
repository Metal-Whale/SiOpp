using SiOpp.Core.Models;

namespace SiOpp.Core.Validation;

/// <summary>
/// The single source of truth for a valid candidate (Employee plus CandidateProfile).
/// Used for user input before every save, and for stored data whenever candidates are loaded
/// from the database, so bad records are caught no matter how they got there.
/// </summary>
public sealed class CandidateValidator
{
    /// <summary>Maximum name length (matches the design's varchar(50)).</summary>
    public const int MaxNameLength = 50;

    /// <summary>Maximum email length (matches the design's varchar(50)).</summary>
    public const int MaxEmailLength = 50;

    /// <summary>Youngest allowed candidate age.</summary>
    public const int MinAge = 16;

    /// <summary>Oldest allowed candidate age.</summary>
    public const int MaxAge = 100;

    /// <summary>Validates a candidate's personal details and project preferences.</summary>
    /// <param name="employee">Personal details.</param>
    /// <param name="profile">Project preferences; null is reported as a whole-record problem.</param>
    /// <param name="today">Today's date, used for the age check.</param>
    /// <returns>Every problem found; empty when the candidate is valid.</returns>
    public ValidationResult Validate(Employee employee, CandidateProfile? profile, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(employee);

        var result = new ValidationResult();

        ValidationRules.Text(result, ValidationFields.Name, "Name", employee.Name, MaxNameLength, required: true,
            ValidationRules.NameCharacters, "letters, numbers, spaces, periods, commas, apostrophes and hyphens");
        ValidationRules.DateOfBirth(result, ValidationFields.DateOfBirth, employee.DateOfBirth, today, MinAge, MaxAge);
        ValidationRules.Phone(result, ValidationFields.Phone, employee.Phone);
        ValidationRules.Email(result, ValidationFields.Email, employee.Email, MaxEmailLength);

        if (profile is null)
        {
            result.Add(ValidationFields.Record, "MISSING_PROFILE", "This candidate has no project preferences yet.");
            return result;
        }

        ValidationRules.Choice(result, ValidationFields.Language, "Programming language",
            profile.PreferredProgrammingLanguage, ChoiceLists.ProgrammingLanguages);
        ValidationRules.Choice(result, ValidationFields.ProjectType, "Project type",
            profile.PreferredProjectType, ChoiceLists.ProjectTypes);
        ValidationRules.Choice(result, ValidationFields.ProjectSubType, "Project sub-type",
            profile.PreferredProjectSubType, ChoiceLists.ProjectSubTypes);

        return result;
    }
}
