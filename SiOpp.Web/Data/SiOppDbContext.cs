using Microsoft.EntityFrameworkCore;
using SiOpp.Core.Models;

namespace SiOpp.Web.Data;

/// <summary>
/// Entity Framework Core mapping for the SiOpp SQL Server database. It follows the Project Design:
/// one database, with Employee and CandidateProfile in an "Employee" schema and Opportunities in an
/// "Opportunity" schema, using the design's column names. EF Core sends every query as parameterized
/// SQL, so user input is never concatenated into SQL text.
/// </summary>
public class SiOppDbContext : DbContext
{
    /// <summary>Creates the context with options from dependency injection.</summary>
    public SiOppDbContext(DbContextOptions<SiOppDbContext> options)
        : base(options)
    {
    }

    /// <summary>Intern candidates (Employee.Employee table).</summary>
    public DbSet<Employee> Employees => Set<Employee>();

    /// <summary>Candidate preferences and saved rankings (Employee.CandidateProfile table).</summary>
    public DbSet<CandidateProfile> CandidateProfiles => Set<CandidateProfile>();

    /// <summary>Project opportunities (Opportunity.Opportunities table).</summary>
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();

    /// <summary>Maps classes to the design's schemas, tables and columns.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employee", "Employee");
            entity.HasKey(e => e.EmployeeId);
            entity.Property(e => e.EmployeeId).HasColumnName("EmployeeID");
            entity.Property(e => e.Name).HasColumnName("Name").HasMaxLength(50).IsRequired();
            entity.Property(e => e.DateOfBirth).HasColumnName("DOB");
            // The design listed Phone as int; text keeps leading zeros and formatting and fits 10+ digits.
            entity.Property(e => e.Phone).HasColumnName("Phone").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Email).HasColumnName("Email").HasMaxLength(50).IsRequired();

            // One employee has at most one candidate profile; deleting an employee deletes the profile.
            entity.HasOne(e => e.Profile)
                .WithOne(p => p.Candidate)
                .HasForeignKey<CandidateProfile>(p => p.CandidateId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CandidateProfile>(entity =>
        {
            entity.ToTable("CandidateProfile", "Employee", table =>
            {
                // Database-level safeguards behind the validators.
                table.HasCheckConstraint("CK_CandidateProfile_Match1Score", "[Match_1_Score] BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_CandidateProfile_Match2Score", "[Match_2_Score] BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_CandidateProfile_Match3Score", "[Match_3_Score] BETWEEN 0 AND 100");
            });
            entity.HasKey(p => p.ProfileId);
            entity.Property(p => p.ProfileId).HasColumnName("ProfileID");
            entity.Property(p => p.CandidateId).HasColumnName("P_CandidateID");
            entity.HasIndex(p => p.CandidateId).IsUnique();
            entity.Property(p => p.PreferredProgrammingLanguage).HasColumnName("Preferred_Programming_Language").HasMaxLength(50).IsRequired();
            entity.Property(p => p.PreferredProjectType).HasColumnName("Preferred_Project_Type").HasMaxLength(50).IsRequired();
            entity.Property(p => p.PreferredProjectSubType).HasColumnName("Preferred_Project_Sub_Type").HasMaxLength(50).IsRequired();

            // Saved top-three ranking. Restrict (NO ACTION) avoids multiple cascade paths to Opportunities.
            entity.Property(p => p.Match1OpportunityId).HasColumnName("Match_1_OppID");
            entity.Property(p => p.Match1Score).HasColumnName("Match_1_Score");
            entity.Property(p => p.Match2OpportunityId).HasColumnName("Match_2_OppID");
            entity.Property(p => p.Match2Score).HasColumnName("Match_2_Score");
            entity.Property(p => p.Match3OpportunityId).HasColumnName("Match_3_OppID");
            entity.Property(p => p.Match3Score).HasColumnName("Match_3_Score");
            entity.Property(p => p.LastMatchedUtc).HasColumnName("Last_Matched_Utc");

            entity.HasOne(p => p.Match1Opportunity).WithMany().HasForeignKey(p => p.Match1OpportunityId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Match2Opportunity).WithMany().HasForeignKey(p => p.Match2OpportunityId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Match3Opportunity).WithMany().HasForeignKey(p => p.Match3OpportunityId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Opportunity>(entity =>
        {
            entity.ToTable("Opportunities", "Opportunity");
            entity.HasKey(o => o.OppId);
            entity.Property(o => o.OppId).HasColumnName("OppID");
            entity.Property(o => o.OppName).HasColumnName("OppName").HasMaxLength(50).IsRequired();
            entity.Property(o => o.PreferredLanguage).HasColumnName("Preferred_Language").HasMaxLength(50).IsRequired();
            entity.Property(o => o.Type).HasColumnName("Type").HasMaxLength(50).IsRequired();
            entity.Property(o => o.SubType).HasColumnName("SubType").HasMaxLength(50).IsRequired();
            // The design listed Description as varchar(50); 500 leaves room for a useful summary.
            entity.Property(o => o.Description).HasColumnName("Description").HasMaxLength(500).IsRequired();
        });
    }
}
