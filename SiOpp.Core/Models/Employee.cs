namespace SiOpp.Core.Models;

/// <summary>
/// A software development intern candidate (Employee schema, Employee table in the design).
/// Personal details live here; matching preferences live in <see cref="CandidateProfile"/>.
/// </summary>
public class Employee
{
    /// <summary>Primary key (EmployeeID column).</summary>
    public int EmployeeId { get; set; }

    /// <summary>Full name, up to 50 characters.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Date of birth (DOB column). Required by validation; stored as a SQL date.</summary>
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>Phone number as entered, for example "(903) 555-0101".</summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>Email address, up to 50 characters.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>The candidate's matching preferences and latest match results (one-to-one).</summary>
    public CandidateProfile? Profile { get; set; }
}
