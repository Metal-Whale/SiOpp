using Microsoft.EntityFrameworkCore;
using SiOpp.Core.Models;
using SiOpp.Core.Text;
using SiOpp.Core.Validation;
using SiOpp.Web.Data;

namespace SiOpp.Web.Services;

/// <summary>A candidate as shown on the landing page, with the result of validating its stored data.</summary>
/// <param name="Employee">Personal details, with Profile and saved match opportunities loaded.</param>
/// <param name="StoredDataCheck">Validation of the record as stored in the database.</param>
public sealed record CandidateListItem(Employee Employee, ValidationResult StoredDataCheck)
{
    /// <summary>True if the stored record passed validation and can be matched.</summary>
    public bool IsValid => StoredDataCheck.IsValid;
}

/// <summary>
/// Reads and saves candidates (Employee + CandidateProfile). Every save is validated on the server
/// first, and after saving the stored copy is read back and compared (verification). Database errors
/// are logged and turned into user-safe messages.
/// </summary>
public sealed class CandidateService
{
    private readonly IDbContextFactory<SiOppDbContext> _factory;
    private readonly CandidateValidator _validator;
    private readonly TimeProvider _clock;
    private readonly ILogger<CandidateService> _logger;

    /// <summary>Creates the service with its dependencies.</summary>
    public CandidateService(
        IDbContextFactory<SiOppDbContext> factory,
        CandidateValidator validator,
        TimeProvider clock,
        ILogger<CandidateService> logger)
    {
        _factory = factory;
        _validator = validator;
        _clock = clock;
        _logger = logger;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    /// <summary>
    /// Loads every candidate with its profile and saved top match, validating each stored record.
    /// Invalid records are still listed (flagged) so they can be fixed, but are excluded from matching.
    /// </summary>
    public async Task<IReadOnlyList<CandidateListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var employees = await db.Employees
                .AsNoTracking()
                .Include(e => e.Profile).ThenInclude(p => p!.Match1Opportunity)
                .OrderBy(e => e.Name)
                .ToListAsync(cancellationToken);

            var today = Today;
            return employees
                .Select(e => new CandidateListItem(e, CheckStored(e, today)))
                .ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load candidates.");
            throw new ServiceException("We couldn't load the candidate list right now. Please try again in a moment.", ex);
        }
    }

    /// <summary>Loads one candidate for editing, with the validation result of its stored data.</summary>
    /// <param name="employeeId">The candidate's EmployeeID.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The candidate, or null if it doesn't exist.</returns>
    public async Task<CandidateListItem?> GetAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var employee = await db.Employees
                .AsNoTracking()
                .Include(e => e.Profile)
                .FirstOrDefaultAsync(e => e.EmployeeId == employeeId, cancellationToken);

            return employee is null ? null : new CandidateListItem(employee, CheckStored(employee, Today));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load candidate {EmployeeId}.", employeeId);
            throw new ServiceException("We couldn't load that candidate right now. Please try again in a moment.", ex);
        }
    }

    /// <summary>
    /// Validates and saves a candidate. Creates a new record when EmployeeId is 0, otherwise updates.
    /// If the candidate's preferences change, saved match results are cleared because they no longer apply.
    /// </summary>
    /// <param name="input">Personal details as entered.</param>
    /// <param name="inputProfile">Project preferences as entered.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public async Task<OperationResult> SaveAsync(
        Employee input, CandidateProfile inputProfile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(inputProfile);

        // Canonicalize before validating, so equivalent input is checked and stored the same way.
        var employee = new Employee
        {
            EmployeeId = input.EmployeeId,
            Name = TextNormalizer.Normalize(input.Name),
            DateOfBirth = input.DateOfBirth,
            Phone = TextNormalizer.Normalize(input.Phone),
            Email = TextNormalizer.Normalize(input.Email).ToLowerInvariant()
        };
        var profile = new CandidateProfile
        {
            PreferredProgrammingLanguage = ChoiceLists.Canonical(ChoiceLists.ProgrammingLanguages, inputProfile.PreferredProgrammingLanguage) ?? inputProfile.PreferredProgrammingLanguage,
            PreferredProjectType = ChoiceLists.Canonical(ChoiceLists.ProjectTypes, inputProfile.PreferredProjectType) ?? inputProfile.PreferredProjectType,
            PreferredProjectSubType = ChoiceLists.Canonical(ChoiceLists.ProjectSubTypes, inputProfile.PreferredProjectSubType) ?? inputProfile.PreferredProjectSubType
        };

        var validation = _validator.Validate(employee, profile, Today);
        if (!validation.IsValid)
        {
            // Log which rules failed, not the values, so the log never holds personal data.
            _logger.LogInformation("Candidate save rejected by validation: {Problems}", validation.ToLogSummary());
            return OperationResult.Invalid(validation);
        }

        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            Employee saved;

            if (employee.EmployeeId == 0)
            {
                employee.Profile = profile;
                db.Employees.Add(employee);
                saved = employee;
            }
            else
            {
                var existing = await db.Employees
                    .Include(e => e.Profile)
                    .FirstOrDefaultAsync(e => e.EmployeeId == employee.EmployeeId, cancellationToken);
                if (existing is null)
                {
                    return OperationResult.Failure("That candidate no longer exists. Go back to the candidate list and add them again.");
                }

                existing.Name = employee.Name;
                existing.DateOfBirth = employee.DateOfBirth;
                existing.Phone = employee.Phone;
                existing.Email = employee.Email;

                if (existing.Profile is null)
                {
                    existing.Profile = profile;
                }
                else
                {
                    var preferencesChanged =
                        existing.Profile.PreferredProgrammingLanguage != profile.PreferredProgrammingLanguage
                        || existing.Profile.PreferredProjectType != profile.PreferredProjectType
                        || existing.Profile.PreferredProjectSubType != profile.PreferredProjectSubType;

                    existing.Profile.PreferredProgrammingLanguage = profile.PreferredProgrammingLanguage;
                    existing.Profile.PreferredProjectType = profile.PreferredProjectType;
                    existing.Profile.PreferredProjectSubType = profile.PreferredProjectSubType;

                    if (preferencesChanged)
                    {
                        existing.Profile.ClearMatches();
                    }
                }

                saved = existing;
            }

            await db.SaveChangesAsync(cancellationToken);

            // Verification: read the stored copy back and confirm it matches what was submitted.
            if (!await VerifyStoredAsync(db, saved.EmployeeId, employee, profile, cancellationToken))
            {
                _logger.LogError("Candidate {EmployeeId} was saved but the stored copy did not match.", saved.EmployeeId);
                return OperationResult.Failure("The candidate was saved, but the stored copy couldn't be verified. Please open the candidate and check the details.");
            }

            _logger.LogInformation("Saved and verified candidate {EmployeeId}.", saved.EmployeeId);
            return OperationResult.Success(saved.EmployeeId, $"Saved {saved.Name}.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database rejected a candidate save.");
            return OperationResult.Failure("The database rejected the change. Check the entries and try again.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error saving a candidate.");
            return OperationResult.Failure("We couldn't save the candidate right now. Please try again in a moment.");
        }
    }

    /// <summary>
    /// Permanently deletes a candidate. The candidate's profile and saved ranking are removed with it
    /// (cascade delete, in the same database transaction). Afterward the database is checked to confirm
    /// that nothing for the candidate remains (verification).
    /// </summary>
    /// <param name="employeeId">The candidate's EmployeeID.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public async Task<OperationResult> DeleteAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        if (employeeId <= 0)
        {
            return OperationResult.Failure("That candidate couldn't be found. Go back to the candidate list.");
        }

        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var existing = await db.Employees
                .Include(e => e.Profile)
                .FirstOrDefaultAsync(e => e.EmployeeId == employeeId, cancellationToken);
            if (existing is null)
            {
                return OperationResult.Failure("That candidate has already been deleted. Go back to the candidate list.");
            }

            var name = existing.Name;
            db.Employees.Remove(existing);
            await db.SaveChangesAsync(cancellationToken);

            // Verification: neither the employee nor the profile should still be stored.
            var remains = await db.Employees.AnyAsync(e => e.EmployeeId == employeeId, cancellationToken)
                || await db.CandidateProfiles.AnyAsync(p => p.CandidateId == employeeId, cancellationToken);
            if (remains)
            {
                _logger.LogError("Candidate {EmployeeId} was deleted but is still stored.", employeeId);
                return OperationResult.Failure("The delete couldn't be verified. Refresh the candidate list and check whether the candidate is still there.");
            }

            _logger.LogInformation("Deleted and verified candidate {EmployeeId}.", employeeId);
            return OperationResult.Success(employeeId, $"Deleted {name}.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database rejected deleting candidate {EmployeeId}.", employeeId);
            return OperationResult.Failure("The database rejected the delete. Please try again.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error deleting candidate {EmployeeId}.", employeeId);
            return OperationResult.Failure("We couldn't delete the candidate right now. Please try again in a moment.");
        }
    }

    private ValidationResult CheckStored(Employee employee, DateOnly today)
    {
        var check = _validator.Validate(employee, employee.Profile, today);
        if (!check.IsValid)
        {
            _logger.LogWarning("Stored candidate {EmployeeId} failed validation: {Problems}", employee.EmployeeId, check.ToLogSummary());
        }

        return check;
    }

    private static async Task<bool> VerifyStoredAsync(
        SiOppDbContext db, int employeeId, Employee expected, CandidateProfile expectedProfile, CancellationToken cancellationToken)
    {
        var stored = await db.Employees
            .AsNoTracking()
            .Include(e => e.Profile)
            .FirstOrDefaultAsync(e => e.EmployeeId == employeeId, cancellationToken);

        return stored is not null
            && stored.Profile is not null
            && stored.Name == expected.Name
            && stored.DateOfBirth == expected.DateOfBirth
            && stored.Phone == expected.Phone
            && stored.Email == expected.Email
            && stored.Profile.PreferredProgrammingLanguage == expectedProfile.PreferredProgrammingLanguage
            && stored.Profile.PreferredProjectType == expectedProfile.PreferredProjectType
            && stored.Profile.PreferredProjectSubType == expectedProfile.PreferredProjectSubType;
    }
}
