using SiOpp.Core.Models;

namespace SiOpp.Core.Validation;

/// <summary>
/// The single source of truth for a valid project opportunity. Used before every save and
/// whenever opportunities are loaded for matching, so an invalid stored record is never matched.
/// </summary>
public sealed class OpportunityValidator
{
    /// <summary>Maximum opportunity name length (matches the design's varchar(50)).</summary>
    public const int MaxNameLength = 50;

    /// <summary>Maximum description length.</summary>
    public const int MaxDescriptionLength = 500;

    /// <summary>Validates an opportunity.</summary>
    /// <param name="opportunity">The opportunity to check.</param>
    /// <returns>Every problem found; empty when the opportunity is valid.</returns>
    public ValidationResult Validate(Opportunity opportunity)
    {
        ArgumentNullException.ThrowIfNull(opportunity);

        var result = new ValidationResult();

        ValidationRules.Text(result, ValidationFields.OppName, "Opportunity name", opportunity.OppName, MaxNameLength,
            required: true, ValidationRules.FreeTextCharacters, "printable characters (no < or >)");
        ValidationRules.Choice(result, ValidationFields.Language, "Programming language",
            opportunity.PreferredLanguage, ChoiceLists.ProgrammingLanguages);
        ValidationRules.Choice(result, ValidationFields.ProjectType, "Project type",
            opportunity.Type, ChoiceLists.ProjectTypes);
        ValidationRules.Choice(result, ValidationFields.ProjectSubType, "Project sub-type",
            opportunity.SubType, ChoiceLists.ProjectSubTypes);
        ValidationRules.Text(result, ValidationFields.Description, "Description", opportunity.Description,
            MaxDescriptionLength, required: true, ValidationRules.FreeTextCharacters, "printable characters (no < or >)");

        return result;
    }
}
