using SiOpp.Core.Models;
using SiOpp.Core.Validation;

namespace SiOpp.Tests;

/// <summary>Verifies the rules for candidate input and stored candidate records.</summary>
public class CandidateValidatorTests
{
    // A fixed "today" keeps the age rules repeatable no matter when the tests run.
    private static readonly DateOnly Today = new(2026, 12, 11);
    private readonly CandidateValidator _validator = new();

    private static Employee ValidEmployee() => new()
    {
        Name = "Sally Jones",
        DateOfBirth = new DateOnly(2001, 9, 3),
        Phone = "(903) 555-0102",
        Email = "sally.jones@example.com"
    };

    private static CandidateProfile ValidProfile() => new()
    {
        PreferredProgrammingLanguage = "Python",
        PreferredProjectType = "Back-End",
        PreferredProjectSubType = "Data Analysis"
    };

    [Fact]
    public void ValidCandidate_Passes()
    {
        var result = _validator.Validate(ValidEmployee(), ValidProfile(), Today);

        Assert.True(result.IsValid, string.Join("; ", result.Errors.Select(e => e.Message)));
    }

    [Fact]
    public void ChoiceValues_AreCaseInsensitive()
    {
        var profile = ValidProfile();
        profile.PreferredProgrammingLanguage = "python";

        var result = _validator.Validate(ValidEmployee(), profile, Today);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void MissingName_IsRejected()
    {
        var employee = ValidEmployee();
        employee.Name = "  ";

        var result = _validator.Validate(employee, ValidProfile(), Today);

        Assert.True(result.HasError(ValidationFields.Name, "REQUIRED"));
    }

    [Fact]
    public void NameWithScriptTag_IsRejected()
    {
        var employee = ValidEmployee();
        employee.Name = "<script>alert(1)</script>";

        var result = _validator.Validate(employee, ValidProfile(), Today);

        Assert.True(result.HasError(ValidationFields.Name, "INVALID_CHARACTERS"));
    }

    [Fact]
    public void NameOver50Characters_IsRejected()
    {
        var employee = ValidEmployee();
        employee.Name = new string('a', CandidateValidator.MaxNameLength + 1);

        var result = _validator.Validate(employee, ValidProfile(), Today);

        Assert.True(result.HasError(ValidationFields.Name, "TOO_LONG"));
    }

    [Fact]
    public void FutureDateOfBirth_IsRejected()
    {
        var employee = ValidEmployee();
        employee.DateOfBirth = Today.AddDays(1);

        var result = _validator.Validate(employee, ValidProfile(), Today);

        Assert.True(result.HasError(ValidationFields.DateOfBirth, "IN_FUTURE"));
    }

    [Fact]
    public void UnderMinimumAge_IsRejected()
    {
        var employee = ValidEmployee();
        employee.DateOfBirth = Today.AddYears(-15);

        var result = _validator.Validate(employee, ValidProfile(), Today);

        Assert.True(result.HasError(ValidationFields.DateOfBirth, "OUT_OF_RANGE"));
    }

    [Fact]
    public void MissingDateOfBirth_IsRejected()
    {
        var employee = ValidEmployee();
        employee.DateOfBirth = null;

        var result = _validator.Validate(employee, ValidProfile(), Today);

        Assert.True(result.HasError(ValidationFields.DateOfBirth, "REQUIRED"));
    }

    [Theory]
    [InlineData("555-0102")]
    [InlineData("call me")]
    [InlineData("1234567890123456")]
    public void BadPhone_IsRejected(string phone)
    {
        var employee = ValidEmployee();
        employee.Phone = phone;

        var result = _validator.Validate(employee, ValidProfile(), Today);

        Assert.True(result.HasError(ValidationFields.Phone, "INVALID_FORMAT"));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("name@domain")]
    [InlineData("a b@example.com")]
    public void BadEmail_IsRejected(string email)
    {
        var employee = ValidEmployee();
        employee.Email = email;

        var result = _validator.Validate(employee, ValidProfile(), Today);

        Assert.True(result.HasError(ValidationFields.Email, "INVALID_FORMAT"));
    }

    [Fact]
    public void LanguageNotInList_IsRejected()
    {
        var profile = ValidProfile();
        profile.PreferredProgrammingLanguage = "COBOL";

        var result = _validator.Validate(ValidEmployee(), profile, Today);

        Assert.True(result.HasError(ValidationFields.Language, "INVALID_CHOICE"));
    }

    [Fact]
    public void MissingProfile_IsReported()
    {
        var result = _validator.Validate(ValidEmployee(), null, Today);

        Assert.True(result.HasError(ValidationFields.Record, "MISSING_PROFILE"));
    }

    [Fact]
    public void MultipleProblems_AreAllReported()
    {
        var employee = ValidEmployee();
        employee.Name = string.Empty;
        employee.Email = "bad";
        var profile = ValidProfile();
        profile.PreferredProjectType = string.Empty;

        var result = _validator.Validate(employee, profile, Today);

        Assert.Equal(3, result.Errors.Count);
    }
}
