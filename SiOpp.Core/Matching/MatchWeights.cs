namespace SiOpp.Core.Matching;

/// <summary>
/// How much each profile attribute counts toward a match. Values are relative to each other:
/// 40/35/25 ranks opportunities the same way as 8/7/5.
/// </summary>
public sealed class MatchWeights
{
    /// <summary>Weight of the programming language match (default 40).</summary>
    public int Language { get; set; } = 40;

    /// <summary>Weight of the project type match (default 35).</summary>
    public int ProjectType { get; set; } = 35;

    /// <summary>Weight of the project sub-type match (default 25).</summary>
    public int SubType { get; set; } = 25;

    /// <summary>Sum of all weights.</summary>
    public int Total => Language + ProjectType + SubType;

    /// <summary>True if any weight is below zero.</summary>
    public bool HasNegative => Language < 0 || ProjectType < 0 || SubType < 0;
}
