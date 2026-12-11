using SiOpp.Core.Models;

namespace SiOpp.Core.Matching;

/// <summary>
/// Scores project opportunities against a candidate profile and picks the top three.
/// Each attribute is scored from 0 to 1 and combined with <see cref="MatchWeights"/>:
///
///   score = 100 x (wLanguage*language + wType*type + wSubType*subType) / (wLanguage + wType + wSubType)
///
/// - Language: 1 for the same language, 0.5 for a closely related one (for example Java and C#), otherwise 0.
/// - Project type: 1 for the same type, 0.5 when either side is Full-Stack and the other is
///   Front-End or Back-End, otherwise 0.
/// - Sub-type: 1 for the same sub-type, otherwise 0.
///
/// Ties are broken alphabetically by opportunity name so results are always repeatable.
/// The matcher has no UI or database code, so it is reused by the report service and the unit tests.
/// </summary>
public sealed class OpportunityMatcher
{
    /// <summary>Number of opportunities in each candidate's ranking (the design's "top three").</summary>
    public const int DefaultTopCount = 3;

    // Languages in the same family share enough concepts that a candidate can ramp up quickly.
    private static readonly Dictionary<string, string> LanguageFamilies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["C#"] = "managed",
        ["Java"] = "managed",
        ["Kotlin"] = "managed",
        ["JavaScript"] = "web-script",
        ["TypeScript"] = "web-script",
        ["PHP"] = "server-script",
        ["Ruby"] = "server-script",
        ["Python"] = "data",
        ["R"] = "data",
        ["C++"] = "systems",
        ["Go"] = "systems",
        ["Swift"] = "mobile",
        ["SQL"] = "query"
    };

    /// <summary>Returns the best-fitting opportunities for a profile, highest score first.</summary>
    /// <param name="profile">The candidate's preferences.</param>
    /// <param name="opportunities">Opportunities to consider (already validated).</param>
    /// <param name="weights">Factor weights.</param>
    /// <param name="count">How many to return (default 3). Fewer are returned if fewer exist.</param>
    public IReadOnlyList<OpportunityMatch> TopMatches(
        CandidateProfile profile,
        IEnumerable<Opportunity> opportunities,
        MatchWeights weights,
        int count = DefaultTopCount)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(weights);
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Count must be at least 1.");
        }

        EnsureValid(weights);

        return opportunities
            .Select(o => Score(profile, o, weights))
            .OrderByDescending(m => m.Score)
            .ThenBy(m => m.Opportunity.OppName, StringComparer.OrdinalIgnoreCase)
            .Take(count)
            .ToList();
    }

    /// <summary>Scores one opportunity against one profile.</summary>
    /// <param name="profile">The candidate's preferences.</param>
    /// <param name="opportunity">The opportunity to score.</param>
    /// <param name="weights">Factor weights.</param>
    public OpportunityMatch Score(CandidateProfile profile, Opportunity opportunity, MatchWeights weights)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(opportunity);
        ArgumentNullException.ThrowIfNull(weights);
        EnsureValid(weights);

        var (languageScore, languageReason) = ScoreLanguage(profile.PreferredProgrammingLanguage, opportunity.PreferredLanguage);
        var (typeScore, typeReason) = ScoreProjectType(profile.PreferredProjectType, opportunity.Type);
        var (subTypeScore, subTypeReason) = ScoreSubType(profile.PreferredProjectSubType, opportunity.SubType);

        // Decimal math keeps halves exact (57.5 stays 57.5), so rounding is always correct;
        // double math can turn 57.5 into 57.4999... and round it down.
        decimal weighted =
            ((decimal)languageScore * weights.Language
             + (decimal)typeScore * weights.ProjectType
             + (decimal)subTypeScore * weights.SubType) / weights.Total;

        return new OpportunityMatch
        {
            Opportunity = opportunity,
            Score = Math.Clamp((int)Math.Round(weighted * 100m, MidpointRounding.AwayFromZero), 0, 100),
            LanguageScore = languageScore,
            ProjectTypeScore = typeScore,
            SubTypeScore = subTypeScore,
            Reasons = new[] { languageReason, typeReason, subTypeReason }
        };
    }

    private static void EnsureValid(MatchWeights weights)
    {
        if (weights.HasNegative)
        {
            throw new ArgumentException("Match weights cannot be negative.", nameof(weights));
        }

        if (weights.Total <= 0)
        {
            throw new ArgumentException("At least one match weight must be greater than zero.", nameof(weights));
        }
    }

    private static (double Score, string Reason) ScoreLanguage(string candidate, string opportunity)
    {
        if (Same(candidate, opportunity))
        {
            return (1.0, $"Language: {opportunity} matches the candidate's most fluent language.");
        }

        if (LanguageFamilies.TryGetValue(candidate.Trim(), out var candidateFamily)
            && LanguageFamilies.TryGetValue(opportunity.Trim(), out var opportunityFamily)
            && candidateFamily == opportunityFamily)
        {
            return (0.5, $"Language: {candidate} is closely related to the project's {opportunity}.");
        }

        return (0.0, $"Language: the project uses {opportunity}; the candidate prefers {candidate}.");
    }

    private static (double Score, string Reason) ScoreProjectType(string candidate, string opportunity)
    {
        if (Same(candidate, opportunity))
        {
            return (1.0, $"Project type: {opportunity} matches the candidate's preference.");
        }

        if (Same(candidate, ChoiceLists.FullStack) || Same(opportunity, ChoiceLists.FullStack))
        {
            return (0.5, $"Project type: {candidate} interest partly fits a {opportunity} project.");
        }

        return (0.0, $"Project type: the project is {opportunity}; the candidate prefers {candidate}.");
    }

    private static (double Score, string Reason) ScoreSubType(string candidate, string opportunity)
    {
        return Same(candidate, opportunity)
            ? (1.0, $"Sub-type: {opportunity} matches the candidate's preference.")
            : (0.0, $"Sub-type: the project is {opportunity}; the candidate prefers {candidate}.");
    }

    private static bool Same(string? a, string? b) =>
        string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}
