using Microsoft.EntityFrameworkCore;
using SiOpp.Core.Models;
using SiOpp.Core.Validation;

namespace SiOpp.Web.Data;

/// <summary>
/// Sample candidates and opportunities, using the names from the Project Design mockups.
/// All people, phone numbers (555-01xx) and email addresses (example.com) are fictional.
/// Seeding runs only when a table is empty, so it never overwrites saved data, and every
/// sample record is validated first so bad sample data can't reach the database.
/// </summary>
public static class SeedData
{
    /// <summary>Adds the sample data to any empty table.</summary>
    /// <param name="db">Open database context.</param>
    /// <param name="candidateValidator">Validator for sample candidates.</param>
    /// <param name="opportunityValidator">Validator for sample opportunities.</param>
    /// <param name="today">Today's date, for the age check.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public static async Task EnsureSeededAsync(
        SiOppDbContext db,
        CandidateValidator candidateValidator,
        OpportunityValidator opportunityValidator,
        DateOnly today,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Opportunities.AnyAsync(cancellationToken))
        {
            foreach (var opportunity in SampleOpportunities())
            {
                var check = opportunityValidator.Validate(opportunity);
                if (!check.IsValid)
                {
                    throw new InvalidOperationException($"Sample opportunity '{opportunity.OppName}' is invalid: {check.ToLogSummary()}");
                }

                db.Opportunities.Add(opportunity);
            }
        }

        if (!await db.Employees.AnyAsync(cancellationToken))
        {
            foreach (var employee in SampleCandidates())
            {
                var check = candidateValidator.Validate(employee, employee.Profile, today);
                if (!check.IsValid)
                {
                    throw new InvalidOperationException($"Sample candidate '{employee.Name}' is invalid: {check.ToLogSummary()}");
                }

                db.Employees.Add(employee);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static IEnumerable<Opportunity> SampleOpportunities() => new[]
    {
        Opp("Manhattan Project", "C#", "Back-End", "API Development", "Build the order-processing API for a new logistics partner."),
        Opp("Project Red", "C#", "Full-Stack", "Web Application", "Partner portal for invoices, shipment status and support requests."),
        Opp("River Works", "Java", "Back-End", "API Development", "Service integrations for a regional water utility partner."),
        Opp("IoT Transport", "Python", "Back-End", "Data Analysis", "Analyze sensor data from a fleet of delivery trucks to cut fuel costs."),
        Opp("Network Run", "Python", "Back-End", "Machine Learning", "Predict network outages from router logs for a telecom partner."),
        Opp("Evermore", "JavaScript", "Front-End", "Web Application", "Customer-facing booking site for a hospitality partner."),
        Opp("Radio Wave", "TypeScript", "Front-End", "Web Application", "Scheduling dashboard for a broadcast media partner."),
        Opp("Space Walk", "Java", "Full-Stack", "Web Application", "Online training portal with progress tracking for an aerospace partner."),
        Opp("Database Q", "SQL", "Back-End", "Data Analysis", "Reporting queries and a data warehouse for a retail partner."),
        Opp("Solid Stone", "C#", "Full-Stack", "API Development", "Inventory API with a small admin interface for a construction supplier."),
        Opp("Blue Harbor", "Swift", "Front-End", "Mobile Application", "iPhone app for field inspectors at a shipping port."),
        Opp("Lantern", "Kotlin", "Front-End", "Mobile Application", "Android companion app for a home security partner.")
    };

    private static IEnumerable<Employee> SampleCandidates() => new[]
    {
        Candidate("John Smith", new DateOnly(2002, 4, 12), "(903) 555-0101", "john.smith@example.com", "C#", "Back-End", "API Development"),
        Candidate("Sally Jones", new DateOnly(2001, 9, 3), "(903) 555-0102", "sally.jones@example.com", "Python", "Back-End", "Data Analysis"),
        Candidate("Edgar Samson", new DateOnly(2003, 1, 27), "(214) 555-0103", "edgar.samson@example.com", "JavaScript", "Front-End", "Web Application"),
        Candidate("Elias Caldwell", new DateOnly(2000, 11, 15), "(214) 555-0104", "elias.caldwell@example.com", "Java", "Full-Stack", "Web Application"),
        Candidate("Evelyn Tidwell", new DateOnly(2002, 6, 30), "(972) 555-0105", "evelyn.tidwell@example.com", "C#", "Full-Stack", "API Development"),
        Candidate("Jon Jones", new DateOnly(2003, 3, 8), "(972) 555-0106", "jon.jones@example.com", "Swift", "Front-End", "Mobile Application")
    };

    private static Opportunity Opp(string name, string language, string type, string subType, string description) => new()
    {
        OppName = name,
        PreferredLanguage = language,
        Type = type,
        SubType = subType,
        Description = description
    };

    private static Employee Candidate(
        string name, DateOnly dob, string phone, string email, string language, string type, string subType) => new()
    {
        Name = name,
        DateOfBirth = dob,
        Phone = phone,
        Email = email,
        Profile = new CandidateProfile
        {
            PreferredProgrammingLanguage = language,
            PreferredProjectType = type,
            PreferredProjectSubType = subType
        }
    };
}
