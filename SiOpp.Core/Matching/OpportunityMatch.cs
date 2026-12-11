using SiOpp.Core.Models;

namespace SiOpp.Core.Matching;

/// <summary>How well one opportunity fits one candidate profile, with the reasons behind the score.</summary>
public sealed class OpportunityMatch
{
    /// <summary>The opportunity that was scored.</summary>
    public required Opportunity Opportunity { get; init; }

    /// <summary>Overall fit from 0 to 100.</summary>
    public required int Score { get; init; }

    /// <summary>Language factor from 0.0 to 1.0.</summary>
    public required double LanguageScore { get; init; }

    /// <summary>Project type factor from 0.0 to 1.0.</summary>
    public required double ProjectTypeScore { get; init; }

    /// <summary>Sub-type factor from 0.0 to 1.0.</summary>
    public required double SubTypeScore { get; init; }

    /// <summary>Plain-language explanation of each factor.</summary>
    public required IReadOnlyList<string> Reasons { get; init; }
}
