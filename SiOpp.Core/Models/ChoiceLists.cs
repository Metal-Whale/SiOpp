namespace SiOpp.Core.Models;

/// <summary>
/// The allowed values for languages, project types and sub-types. One list feeds both the
/// dropdowns in the UI and the validators, so the two can never disagree (reusable code).
/// </summary>
public static class ChoiceLists
{
    /// <summary>The Full-Stack project type, which partly matches Front-End and Back-End work.</summary>
    public const string FullStack = "Full-Stack";

    /// <summary>Programming languages a candidate or opportunity can name.</summary>
    public static readonly IReadOnlyList<string> ProgrammingLanguages = new[]
    {
        "C#", "C++", "Go", "Java", "JavaScript", "Kotlin", "PHP", "Python", "R", "Ruby", "SQL", "Swift", "TypeScript"
    };

    /// <summary>Project types from the design: front-end, back-end and full-stack.</summary>
    public static readonly IReadOnlyList<string> ProjectTypes = new[]
    {
        "Front-End", "Back-End", FullStack
    };

    /// <summary>Project sub-types: the design's three plus mobile and machine learning work.</summary>
    public static readonly IReadOnlyList<string> ProjectSubTypes = new[]
    {
        "Web Application", "Data Analysis", "API Development", "Mobile Application", "Machine Learning"
    };

    /// <summary>
    /// Returns the list's own spelling of a value (case-insensitive), or null if the value isn't allowed.
    /// For example, "c#" becomes "C#".
    /// </summary>
    /// <param name="choices">The list to search.</param>
    /// <param name="value">The value to look up.</param>
    public static string? Canonical(IReadOnlyList<string> choices, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return choices.FirstOrDefault(c => string.Equals(c, trimmed, StringComparison.OrdinalIgnoreCase));
    }
}
