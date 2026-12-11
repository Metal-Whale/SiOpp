using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SiOpp.Core.Matching;
using SiOpp.Core.Models;
using SiOpp.Core.Reporting;
using SiOpp.Core.Validation;
using SiOpp.Web.Data;

namespace SiOpp.Web.Services;

/// <summary>One ranked opportunity in a candidate's report row.</summary>
/// <param name="Rank">1, 2 or 3.</param>
/// <param name="OpportunityName">Opportunity name.</param>
/// <param name="Score">Match score from 0 to 100.</param>
/// <param name="Summary">Language, type and sub-type of the opportunity.</param>
public sealed record RankedOpportunity(int Rank, string OpportunityName, int Score, string Summary);

/// <summary>One candidate's row in the Opportunity Ranking report.</summary>
/// <param name="CandidateName">Candidate name.</param>
/// <param name="Preferences">Language, type and sub-type preferences.</param>
/// <param name="Rankings">Top opportunities, best first.</param>
/// <param name="MatchedUtc">When the ranking was generated.</param>
public sealed record ReportRow(string CandidateName, string Preferences, IReadOnlyList<RankedOpportunity> Rankings, DateTime MatchedUtc);

/// <summary>A candidate left out of a report run, and why.</summary>
/// <param name="CandidateName">Candidate name (or ID if the name is unusable).</param>
/// <param name="Reasons">Validation messages explaining what needs fixing.</param>
public sealed record SkippedCandidate(string CandidateName, IReadOnlyList<string> Reasons);

/// <summary>Outcome of generating the Opportunity Ranking report.</summary>
/// <param name="GeneratedCount">Candidates ranked and saved.</param>
/// <param name="Skipped">Candidates left out because their stored data failed validation.</param>
/// <param name="SkippedOpportunities">Opportunities left out because their stored data failed validation.</param>
public sealed record ReportGenerationResult(int GeneratedCount, IReadOnlyList<SkippedCandidate> Skipped, int SkippedOpportunities);

/// <summary>
/// Generates, saves, reads and exports the "Opportunity Ranking" report from the Project Design:
/// for each selected candidate, the top three matching opportunities ranked 1-3. Results are saved
/// to the candidate's profile so they are still there the next time the program starts.
/// </summary>
public sealed class ReportService
{
    private readonly IDbContextFactory<SiOppDbContext> _factory;
    private readonly CandidateValidator _candidateValidator;
    private readonly OpportunityValidator _opportunityValidator;
    private readonly OpportunityMatcher _matcher;
    private readonly TimeProvider _clock;
    private readonly ILogger<ReportService> _logger;

    /// <summary>Creates the service with its dependencies.</summary>
    public ReportService(
        IDbContextFactory<SiOppDbContext> factory,
        CandidateValidator candidateValidator,
        OpportunityValidator opportunityValidator,
        OpportunityMatcher matcher,
        TimeProvider clock,
        ILogger<ReportService> logger)
    {
        _factory = factory;
        _candidateValidator = candidateValidator;
        _opportunityValidator = opportunityValidator;
        _matcher = matcher;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>
    /// Ranks the selected candidates against all valid opportunities and saves each top three
    /// to the candidate's profile. Stored records that fail validation are skipped and reported,
    /// and the saved results are read back and verified.
    /// </summary>
    /// <param name="employeeIds">The selected candidates' EmployeeIDs.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public async Task<ReportGenerationResult> GenerateAsync(
        IReadOnlyCollection<int> employeeIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(employeeIds);
        if (employeeIds.Count == 0)
        {
            return new ReportGenerationResult(0, Array.Empty<SkippedCandidate>(), 0);
        }

        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
            var now = _clock.GetUtcNow().UtcDateTime;

            // Validate stored opportunities: only valid ones are matched.
            var allOpportunities = await db.Opportunities.AsNoTracking().ToListAsync(cancellationToken);
            var validOpportunities = new List<Opportunity>();
            foreach (var opportunity in allOpportunities)
            {
                var check = _opportunityValidator.Validate(opportunity);
                if (check.IsValid)
                {
                    validOpportunities.Add(opportunity);
                }
                else
                {
                    _logger.LogWarning("Opportunity {OppId} skipped in report: {Problems}", opportunity.OppId, check.ToLogSummary());
                }
            }

            if (validOpportunities.Count == 0)
            {
                throw new ServiceException("There are no valid opportunities to match against. Add or fix opportunities first.");
            }

            var selectedIds = employeeIds.Distinct().ToList();
            var employees = await db.Employees
                .Include(e => e.Profile)
                .Where(e => selectedIds.Contains(e.EmployeeId))
                .ToListAsync(cancellationToken);

            var skipped = new List<SkippedCandidate>();
            var expected = new Dictionary<int, IReadOnlyList<OpportunityMatch>>();
            var weights = new MatchWeights();

            foreach (var employee in employees)
            {
                // Validate stored candidate data: invalid candidates are skipped, not matched.
                var check = _candidateValidator.Validate(employee, employee.Profile, today);
                if (!check.IsValid || employee.Profile is null)
                {
                    _logger.LogWarning("Candidate {EmployeeId} skipped in report: {Problems}", employee.EmployeeId, check.ToLogSummary());
                    var displayName = string.IsNullOrWhiteSpace(employee.Name) ? $"Candidate #{employee.EmployeeId}" : employee.Name;
                    skipped.Add(new SkippedCandidate(displayName, check.Errors.Select(e => e.Message).ToList()));
                    continue;
                }

                var top = _matcher.TopMatches(employee.Profile, validOpportunities, weights);
                ApplyMatches(employee.Profile, top, now);
                expected[employee.EmployeeId] = top;
            }

            await db.SaveChangesAsync(cancellationToken);
            await VerifySavedRankingsAsync(db, expected, cancellationToken);

            _logger.LogInformation("Opportunity Ranking generated for {Count} candidate(s); {Skipped} skipped.", expected.Count, skipped.Count);
            return new ReportGenerationResult(expected.Count, skipped, allOpportunities.Count - validOpportunities.Count);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ServiceException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate the Opportunity Ranking report.");
            throw new ServiceException("We couldn't generate the report right now. Please try again in a moment.", ex);
        }
    }

    /// <summary>Reads the saved Opportunity Ranking for every candidate that has been matched.</summary>
    public async Task<IReadOnlyList<ReportRow>> GetReportAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var profiles = await db.CandidateProfiles
                .AsNoTracking()
                .Include(p => p.Candidate)
                .Include(p => p.Match1Opportunity)
                .Include(p => p.Match2Opportunity)
                .Include(p => p.Match3Opportunity)
                .Where(p => p.LastMatchedUtc != null)
                .ToListAsync(cancellationToken);

            return profiles
                .OrderBy(p => p.Candidate?.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Select(ToRow)
                .ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read the Opportunity Ranking report.");
            throw new ServiceException("We couldn't load the report right now. Please try again in a moment.", ex);
        }
    }

    /// <summary>Builds the saved report as CSV text: one line per candidate per rank.</summary>
    public async Task<string> ExportCsvAsync(CancellationToken cancellationToken = default)
    {
        var rows = await GetReportAsync(cancellationToken);
        var lines = rows.SelectMany(row => row.Rankings.Select(r => new[]
        {
            row.CandidateName,
            row.Preferences,
            r.Rank.ToString(CultureInfo.InvariantCulture),
            r.OpportunityName,
            r.Score.ToString(CultureInfo.InvariantCulture),
            r.Summary,
            row.MatchedUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture)
        }));

        return CsvWriter.Build(
            new[] { "Candidate", "Preferences", "Rank", "Opportunity", "Score", "Opportunity Details", "Generated" },
            lines);
    }

    private static void ApplyMatches(CandidateProfile profile, IReadOnlyList<OpportunityMatch> top, DateTime now)
    {
        profile.ClearMatches();
        if (top.Count > 0)
        {
            profile.Match1OpportunityId = top[0].Opportunity.OppId;
            profile.Match1Score = top[0].Score;
        }

        if (top.Count > 1)
        {
            profile.Match2OpportunityId = top[1].Opportunity.OppId;
            profile.Match2Score = top[1].Score;
        }

        if (top.Count > 2)
        {
            profile.Match3OpportunityId = top[2].Opportunity.OppId;
            profile.Match3Score = top[2].Score;
        }

        profile.LastMatchedUtc = now;
    }

    /// <summary>Verification: re-reads saved rankings and confirms they match what was calculated.</summary>
    private async Task VerifySavedRankingsAsync(
        SiOppDbContext db, Dictionary<int, IReadOnlyList<OpportunityMatch>> expected, CancellationToken cancellationToken)
    {
        var ids = expected.Keys.ToList();
        var stored = await db.CandidateProfiles
            .AsNoTracking()
            .Where(p => ids.Contains(p.CandidateId))
            .ToListAsync(cancellationToken);

        foreach (var profile in stored)
        {
            var top = expected[profile.CandidateId];
            var storedIds = new[] { profile.Match1OpportunityId, profile.Match2OpportunityId, profile.Match3OpportunityId }
                .Take(top.Count);
            if (!storedIds.SequenceEqual(top.Select(m => (int?)m.Opportunity.OppId)))
            {
                _logger.LogError("Saved ranking for candidate {EmployeeId} did not match the calculated ranking.", profile.CandidateId);
                throw new ServiceException("The report was generated, but the saved results couldn't be verified. Please generate it again.");
            }
        }
    }

    private static ReportRow ToRow(CandidateProfile profile)
    {
        var rankings = new List<RankedOpportunity>();
        AddRanking(rankings, 1, profile.Match1Opportunity, profile.Match1Score);
        AddRanking(rankings, 2, profile.Match2Opportunity, profile.Match2Score);
        AddRanking(rankings, 3, profile.Match3Opportunity, profile.Match3Score);

        return new ReportRow(
            profile.Candidate?.Name ?? $"Candidate #{profile.CandidateId}",
            $"{profile.PreferredProgrammingLanguage} / {profile.PreferredProjectType} / {profile.PreferredProjectSubType}",
            rankings,
            profile.LastMatchedUtc ?? DateTime.MinValue);
    }

    private static void AddRanking(List<RankedOpportunity> rankings, int rank, Opportunity? opportunity, int? score)
    {
        if (opportunity is not null)
        {
            rankings.Add(new RankedOpportunity(
                rank,
                opportunity.OppName,
                score ?? 0,
                $"{opportunity.PreferredLanguage} / {opportunity.Type} / {opportunity.SubType}"));
        }
    }
}
