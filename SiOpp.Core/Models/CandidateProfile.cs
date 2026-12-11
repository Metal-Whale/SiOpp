namespace SiOpp.Core.Models;

/// <summary>
/// A candidate's project preferences (Employee schema, CandidateProfile table in the design).
/// The three Match columns hold the latest top-three opportunity ranking, which is
/// "appended to the employee's profile" as the design describes, so results are kept
/// in the database between runs of the program.
/// </summary>
public class CandidateProfile
{
    /// <summary>Primary key (ProfileID column).</summary>
    public int ProfileId { get; set; }

    /// <summary>Foreign key to <see cref="Employee"/> (P_CandidateID column).</summary>
    public int CandidateId { get; set; }

    /// <summary>The employee this profile belongs to.</summary>
    public Employee? Candidate { get; set; }

    /// <summary>Most fluent programming language, from <see cref="ChoiceLists.ProgrammingLanguages"/>.</summary>
    public string PreferredProgrammingLanguage { get; set; } = string.Empty;

    /// <summary>Front-End, Back-End or Full-Stack, from <see cref="ChoiceLists.ProjectTypes"/>.</summary>
    public string PreferredProjectType { get; set; } = string.Empty;

    /// <summary>Kind of project, such as Web Application, from <see cref="ChoiceLists.ProjectSubTypes"/>.</summary>
    public string PreferredProjectSubType { get; set; } = string.Empty;

    /// <summary>Rank 1 opportunity from the latest report, or null if never matched.</summary>
    public int? Match1OpportunityId { get; set; }

    /// <summary>Navigation to the rank 1 opportunity.</summary>
    public Opportunity? Match1Opportunity { get; set; }

    /// <summary>Score (0-100) of the rank 1 opportunity.</summary>
    public int? Match1Score { get; set; }

    /// <summary>Rank 2 opportunity from the latest report.</summary>
    public int? Match2OpportunityId { get; set; }

    /// <summary>Navigation to the rank 2 opportunity.</summary>
    public Opportunity? Match2Opportunity { get; set; }

    /// <summary>Score (0-100) of the rank 2 opportunity.</summary>
    public int? Match2Score { get; set; }

    /// <summary>Rank 3 opportunity from the latest report.</summary>
    public int? Match3OpportunityId { get; set; }

    /// <summary>Navigation to the rank 3 opportunity.</summary>
    public Opportunity? Match3Opportunity { get; set; }

    /// <summary>Score (0-100) of the rank 3 opportunity.</summary>
    public int? Match3Score { get; set; }

    /// <summary>When the latest ranking was generated (UTC), or null if never matched.</summary>
    public DateTime? LastMatchedUtc { get; set; }

    /// <summary>Removes saved match results, for example after the candidate's preferences change.</summary>
    public void ClearMatches()
    {
        Match1OpportunityId = null;
        Match1Score = null;
        Match2OpportunityId = null;
        Match2Score = null;
        Match3OpportunityId = null;
        Match3Score = null;
        LastMatchedUtc = null;
    }
}
