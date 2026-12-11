using SiOpp.Core.Models;
using SiOpp.Core.Validation;

namespace SiOpp.Tests;

/// <summary>Verifies the rules for opportunity input and stored opportunity records.</summary>
public class OpportunityValidatorTests
{
    private readonly OpportunityValidator _validator = new();

    private static Opportunity ValidOpportunity() => new()
    {
        OppName = "Manhattan Project",
        PreferredLanguage = "C#",
        Type = "Back-End",
        SubType = "API Development",
        Description = "Build the order-processing API for a new logistics partner."
    };

    [Fact]
    public void ValidOpportunity_Passes()
    {
        var result = _validator.Validate(ValidOpportunity());

        Assert.True(result.IsValid, string.Join("; ", result.Errors.Select(e => e.Message)));
    }

    [Fact]
    public void MissingName_IsRejected()
    {
        var opportunity = ValidOpportunity();
        opportunity.OppName = string.Empty;

        var result = _validator.Validate(opportunity);

        Assert.True(result.HasError(ValidationFields.OppName, "REQUIRED"));
    }

    [Fact]
    public void NameWithAngleBrackets_IsRejected()
    {
        var opportunity = ValidOpportunity();
        opportunity.OppName = "<b>Red</b>";

        var result = _validator.Validate(opportunity);

        Assert.True(result.HasError(ValidationFields.OppName, "INVALID_CHARACTERS"));
    }

    [Fact]
    public void DescriptionOverLimit_IsRejected()
    {
        var opportunity = ValidOpportunity();
        opportunity.Description = new string('x', OpportunityValidator.MaxDescriptionLength + 1);

        var result = _validator.Validate(opportunity);

        Assert.True(result.HasError(ValidationFields.Description, "TOO_LONG"));
    }

    [Fact]
    public void UnknownSubType_IsRejected()
    {
        var opportunity = ValidOpportunity();
        opportunity.SubType = "Game Development";

        var result = _validator.Validate(opportunity);

        Assert.True(result.HasError(ValidationFields.ProjectSubType, "INVALID_CHOICE"));
    }

    [Fact]
    public void UnknownType_IsRejected()
    {
        var opportunity = ValidOpportunity();
        opportunity.Type = "Middle-End";

        var result = _validator.Validate(opportunity);

        Assert.True(result.HasError(ValidationFields.ProjectType, "INVALID_CHOICE"));
    }
}
