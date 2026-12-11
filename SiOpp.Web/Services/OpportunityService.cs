using Microsoft.EntityFrameworkCore;
using SiOpp.Core.Models;
using SiOpp.Core.Text;
using SiOpp.Core.Validation;
using SiOpp.Web.Data;

namespace SiOpp.Web.Services;

/// <summary>An opportunity with the result of validating its stored data.</summary>
/// <param name="Opportunity">The opportunity as stored.</param>
/// <param name="StoredDataCheck">Validation of the stored record.</param>
public sealed record OpportunityListItem(Opportunity Opportunity, ValidationResult StoredDataCheck)
{
    /// <summary>True if the stored record passed validation and can be matched.</summary>
    public bool IsValid => StoredDataCheck.IsValid;
}

/// <summary>
/// Reads and saves project opportunities with the same pattern as <see cref="CandidateService"/>:
/// validate on the server, save, read back to verify, and log technical errors.
/// </summary>
public sealed class OpportunityService
{
    private readonly IDbContextFactory<SiOppDbContext> _factory;
    private readonly OpportunityValidator _validator;
    private readonly ILogger<OpportunityService> _logger;

    /// <summary>Creates the service with its dependencies.</summary>
    public OpportunityService(
        IDbContextFactory<SiOppDbContext> factory,
        OpportunityValidator validator,
        ILogger<OpportunityService> logger)
    {
        _factory = factory;
        _validator = validator;
        _logger = logger;
    }

    /// <summary>Loads every opportunity, validating each stored record.</summary>
    public async Task<IReadOnlyList<OpportunityListItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var opportunities = await db.Opportunities
                .AsNoTracking()
                .OrderBy(o => o.OppName)
                .ToListAsync(cancellationToken);

            return opportunities.Select(o => new OpportunityListItem(o, CheckStored(o))).ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load opportunities.");
            throw new ServiceException("We couldn't load the opportunities right now. Please try again in a moment.", ex);
        }
    }

    /// <summary>Loads one opportunity for editing.</summary>
    /// <param name="oppId">The opportunity's OppID.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The opportunity, or null if it doesn't exist.</returns>
    public async Task<OpportunityListItem?> GetAsync(int oppId, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var opportunity = await db.Opportunities
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OppId == oppId, cancellationToken);

            return opportunity is null ? null : new OpportunityListItem(opportunity, CheckStored(opportunity));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load opportunity {OppId}.", oppId);
            throw new ServiceException("We couldn't load that opportunity right now. Please try again in a moment.", ex);
        }
    }

    /// <summary>Validates and saves an opportunity. Creates a new record when OppId is 0, otherwise updates.</summary>
    /// <param name="input">The opportunity as entered.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public async Task<OperationResult> SaveAsync(Opportunity input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var opportunity = new Opportunity
        {
            OppId = input.OppId,
            OppName = TextNormalizer.Normalize(input.OppName),
            PreferredLanguage = ChoiceLists.Canonical(ChoiceLists.ProgrammingLanguages, input.PreferredLanguage) ?? input.PreferredLanguage,
            Type = ChoiceLists.Canonical(ChoiceLists.ProjectTypes, input.Type) ?? input.Type,
            SubType = ChoiceLists.Canonical(ChoiceLists.ProjectSubTypes, input.SubType) ?? input.SubType,
            Description = TextNormalizer.Normalize(input.Description)
        };

        var validation = _validator.Validate(opportunity);
        if (!validation.IsValid)
        {
            _logger.LogInformation("Opportunity save rejected by validation: {Problems}", validation.ToLogSummary());
            return OperationResult.Invalid(validation);
        }

        try
        {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            Opportunity saved;

            if (opportunity.OppId == 0)
            {
                db.Opportunities.Add(opportunity);
                saved = opportunity;
            }
            else
            {
                var existing = await db.Opportunities.FirstOrDefaultAsync(o => o.OppId == opportunity.OppId, cancellationToken);
                if (existing is null)
                {
                    return OperationResult.Failure("That opportunity no longer exists. Go back to the list and add it again.");
                }

                existing.OppName = opportunity.OppName;
                existing.PreferredLanguage = opportunity.PreferredLanguage;
                existing.Type = opportunity.Type;
                existing.SubType = opportunity.SubType;
                existing.Description = opportunity.Description;
                saved = existing;
            }

            await db.SaveChangesAsync(cancellationToken);

            // Verification: read the stored copy back and compare.
            var stored = await db.Opportunities.AsNoTracking().FirstOrDefaultAsync(o => o.OppId == saved.OppId, cancellationToken);
            var verified = stored is not null
                && stored.OppName == opportunity.OppName
                && stored.PreferredLanguage == opportunity.PreferredLanguage
                && stored.Type == opportunity.Type
                && stored.SubType == opportunity.SubType
                && stored.Description == opportunity.Description;
            if (!verified)
            {
                _logger.LogError("Opportunity {OppId} was saved but the stored copy did not match.", saved.OppId);
                return OperationResult.Failure("The opportunity was saved, but the stored copy couldn't be verified. Please open it and check the details.");
            }

            _logger.LogInformation("Saved and verified opportunity {OppId}.", saved.OppId);
            return OperationResult.Success(saved.OppId, $"Saved {saved.OppName}.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database rejected an opportunity save.");
            return OperationResult.Failure("The database rejected the change. Check the entries and try again.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error saving an opportunity.");
            return OperationResult.Failure("We couldn't save the opportunity right now. Please try again in a moment.");
        }
    }

    private ValidationResult CheckStored(Opportunity opportunity)
    {
        var check = _validator.Validate(opportunity);
        if (!check.IsValid)
        {
            _logger.LogWarning("Stored opportunity {OppId} failed validation: {Problems}", opportunity.OppId, check.ToLogSummary());
        }

        return check;
    }
}
