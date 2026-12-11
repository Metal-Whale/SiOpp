namespace SiOpp.Web.Services;

/// <summary>Summary of the startup check of every stored record.</summary>
/// <param name="CandidatesChecked">Number of candidates validated.</param>
/// <param name="CandidateProblems">Candidates that failed validation.</param>
/// <param name="OpportunitiesChecked">Number of opportunities validated.</param>
/// <param name="OpportunityProblems">Opportunities that failed validation.</param>
/// <param name="CheckedAtUtc">When the check ran.</param>
public sealed record DataVerificationReport(
    int CandidatesChecked,
    int CandidateProblems,
    int OpportunitiesChecked,
    int OpportunityProblems,
    DateTime CheckedAtUtc)
{
    /// <summary>True if any stored record failed validation.</summary>
    public bool HasProblems => CandidateProblems + OpportunityProblems > 0;
}

/// <summary>
/// Shared, thread-safe record of whether the database is reachable and what the startup
/// data verification found. Pages read it to show friendly banners.
/// </summary>
public sealed class DatabaseStatus
{
    private readonly object _lock = new();
    private bool _isAvailable;
    private string? _message;
    private DataVerificationReport? _verification;

    /// <summary>True once the database has been created, seeded and verified.</summary>
    public bool IsAvailable
    {
        get { lock (_lock) { return _isAvailable; } }
    }

    /// <summary>User-safe explanation when the database is unavailable.</summary>
    public string? Message
    {
        get { lock (_lock) { return _message; } }
    }

    /// <summary>Result of the latest stored-data verification, if it has run.</summary>
    public DataVerificationReport? Verification
    {
        get { lock (_lock) { return _verification; } }
    }

    /// <summary>Records that the database is ready, with its verification summary.</summary>
    public void MarkAvailable(DataVerificationReport verification)
    {
        lock (_lock)
        {
            _isAvailable = true;
            _message = null;
            _verification = verification;
        }
    }

    /// <summary>Records that the database can't be used, with a message safe to show users.</summary>
    public void MarkUnavailable(string message)
    {
        lock (_lock)
        {
            _isAvailable = false;
            _message = message;
        }
    }
}
