using Microsoft.EntityFrameworkCore;
using SiOpp.Core.Validation;
using SiOpp.Web.Services;

namespace SiOpp.Web.Data;

/// <summary>
/// Runs at startup (and when the user selects Try again):
/// 1. creates the database and schemas if they don't exist,
/// 2. seeds sample data into empty tables,
/// 3. verifies every stored record with the validators and records a summary.
/// Failures are logged and recorded in <see cref="DatabaseStatus"/> instead of crashing the app.
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly IDbContextFactory<SiOppDbContext> _factory;
    private readonly DatabaseStatus _status;
    private readonly CandidateValidator _candidateValidator;
    private readonly OpportunityValidator _opportunityValidator;
    private readonly TimeProvider _clock;
    private readonly ILogger<DatabaseInitializer> _logger;

    /// <summary>Creates the initializer with its dependencies.</summary>
    public DatabaseInitializer(
        IDbContextFactory<SiOppDbContext> factory,
        DatabaseStatus status,
        CandidateValidator candidateValidator,
        OpportunityValidator opportunityValidator,
        TimeProvider clock,
        ILogger<DatabaseInitializer> logger)
    {
        _factory = factory;
        _status = status;
        _candidateValidator = candidateValidator;
        _opportunityValidator = opportunityValidator;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>Prepares and verifies the database.</summary>
    /// <returns>True if the database is ready.</returns>
    public async Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var created = await db.Database.EnsureCreatedAsync(cancellationToken);

            var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
            await SeedData.EnsureSeededAsync(db, _candidateValidator, _opportunityValidator, today, cancellationToken);

            var report = await VerifyStoredDataAsync(db, today, cancellationToken);
            _status.MarkAvailable(report);

            _logger.LogInformation(
                "Database ready ({State}). Verified {Candidates} candidates and {Opportunities} opportunities; {Problems} record(s) need attention.",
                created ? "created and seeded" : "already existed",
                report.CandidatesChecked,
                report.OpportunitiesChecked,
                report.CandidateProblems + report.OpportunityProblems);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Full details go to the log file only; the user sees a plain message.
            _logger.LogError(ex, "Database initialization failed.");
            _status.MarkUnavailable(
                "SiOpp can't reach its database right now. Check that SQL Server (LocalDB or Express) is installed and running, then select Try again.");
            return false;
        }
    }

    /// <summary>
    /// Validates every stored candidate and opportunity (verification of stored data).
    /// Problems are logged as warnings with record IDs and rule codes, never personal values.
    /// </summary>
    private async Task<DataVerificationReport> VerifyStoredDataAsync(
        SiOppDbContext db, DateOnly today, CancellationToken cancellationToken)
    {
        var employees = await db.Employees.AsNoTracking().Include(e => e.Profile).ToListAsync(cancellationToken);
        var candidateProblems = 0;
        foreach (var employee in employees)
        {
            var check = _candidateValidator.Validate(employee, employee.Profile, today);
            if (!check.IsValid)
            {
                candidateProblems++;
                _logger.LogWarning("Stored candidate {EmployeeId} failed validation: {Problems}", employee.EmployeeId, check.ToLogSummary());
            }
        }

        var opportunities = await db.Opportunities.AsNoTracking().ToListAsync(cancellationToken);
        var opportunityProblems = 0;
        foreach (var opportunity in opportunities)
        {
            var check = _opportunityValidator.Validate(opportunity);
            if (!check.IsValid)
            {
                opportunityProblems++;
                _logger.LogWarning("Stored opportunity {OppId} failed validation: {Problems}", opportunity.OppId, check.ToLogSummary());
            }
        }

        return new DataVerificationReport(
            employees.Count, candidateProblems, opportunities.Count, opportunityProblems, _clock.GetUtcNow().UtcDateTime);
    }
}
