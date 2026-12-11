/*
    SiOpp database schema for Microsoft SQL Server (open in SSMS, not MySQL Workbench).

    You do NOT need to run this: SiOpp creates the database, schemas and tables and loads the
    sample data automatically the first time it starts. This script documents the design and
    lets you create the empty tables by hand if you prefer. It matches what Entity Framework
    Core creates from SiOppDbContext.

    Design (from the SiOpp Project Design):
      - One MSSQL database.
      - Employee schema: Employee and CandidateProfile, linked by P_CandidateID.
      - Opportunity schema: Opportunities.
      - The top three ranked opportunities are appended to the candidate's profile
        (Match_1/2/3 columns) so results are kept between runs.

    Changes from the original design, and why:
      - Employee.Phone is NVARCHAR(20), not INT: phone numbers have 10+ digits (too large for INT
        in many cases), can start with 0, and are usually entered with formatting.
      - Employee.DOB is DATE, not VARCHAR(50): lets the app check age and prevents invalid dates.
      - Opportunities.Description is NVARCHAR(500), not VARCHAR(50): room for a useful summary.
      - NVARCHAR instead of VARCHAR so names with accents are stored correctly.
*/

IF DB_ID(N'SiOpp') IS NULL
BEGIN
    CREATE DATABASE [SiOpp];
END
GO

USE [SiOpp];
GO

IF SCHEMA_ID(N'Employee') IS NULL EXEC(N'CREATE SCHEMA [Employee];');
GO
IF SCHEMA_ID(N'Opportunity') IS NULL EXEC(N'CREATE SCHEMA [Opportunity];');
GO

IF OBJECT_ID(N'[Opportunity].[Opportunities]', N'U') IS NULL
BEGIN
    CREATE TABLE [Opportunity].[Opportunities] (
        [OppID]              INT            IDENTITY (1, 1) NOT NULL,
        [OppName]            NVARCHAR (50)  NOT NULL,
        [Preferred_Language] NVARCHAR (50)  NOT NULL,
        [Type]               NVARCHAR (50)  NOT NULL,
        [SubType]            NVARCHAR (50)  NOT NULL,
        [Description]        NVARCHAR (500) NOT NULL,
        CONSTRAINT [PK_Opportunities] PRIMARY KEY ([OppID])
    );
END
GO

IF OBJECT_ID(N'[Employee].[Employee]', N'U') IS NULL
BEGIN
    CREATE TABLE [Employee].[Employee] (
        [EmployeeID] INT           IDENTITY (1, 1) NOT NULL,
        [Name]       NVARCHAR (50) NOT NULL,
        [DOB]        DATE          NULL,
        [Phone]      NVARCHAR (20) NOT NULL,
        [Email]      NVARCHAR (50) NOT NULL,
        CONSTRAINT [PK_Employee] PRIMARY KEY ([EmployeeID])
    );
END
GO

IF OBJECT_ID(N'[Employee].[CandidateProfile]', N'U') IS NULL
BEGIN
    CREATE TABLE [Employee].[CandidateProfile] (
        [ProfileID]                      INT           IDENTITY (1, 1) NOT NULL,
        [P_CandidateID]                  INT           NOT NULL,
        [Preferred_Programming_Language] NVARCHAR (50) NOT NULL,
        [Preferred_Project_Type]         NVARCHAR (50) NOT NULL,
        [Preferred_Project_Sub_Type]     NVARCHAR (50) NOT NULL,
        [Match_1_OppID]                  INT           NULL,
        [Match_1_Score]                  INT           NULL,
        [Match_2_OppID]                  INT           NULL,
        [Match_2_Score]                  INT           NULL,
        [Match_3_OppID]                  INT           NULL,
        [Match_3_Score]                  INT           NULL,
        [Last_Matched_Utc]               DATETIME2     NULL,
        CONSTRAINT [PK_CandidateProfile] PRIMARY KEY ([ProfileID]),
        CONSTRAINT [FK_CandidateProfile_Employee_P_CandidateID] FOREIGN KEY ([P_CandidateID])
            REFERENCES [Employee].[Employee] ([EmployeeID]) ON DELETE CASCADE,
        CONSTRAINT [FK_CandidateProfile_Opportunities_Match_1_OppID] FOREIGN KEY ([Match_1_OppID])
            REFERENCES [Opportunity].[Opportunities] ([OppID]),
        CONSTRAINT [FK_CandidateProfile_Opportunities_Match_2_OppID] FOREIGN KEY ([Match_2_OppID])
            REFERENCES [Opportunity].[Opportunities] ([OppID]),
        CONSTRAINT [FK_CandidateProfile_Opportunities_Match_3_OppID] FOREIGN KEY ([Match_3_OppID])
            REFERENCES [Opportunity].[Opportunities] ([OppID]),
        CONSTRAINT [CK_CandidateProfile_Match1Score] CHECK ([Match_1_Score] BETWEEN 0 AND 100),
        CONSTRAINT [CK_CandidateProfile_Match2Score] CHECK ([Match_2_Score] BETWEEN 0 AND 100),
        CONSTRAINT [CK_CandidateProfile_Match3Score] CHECK ([Match_3_Score] BETWEEN 0 AND 100)
    );

    CREATE UNIQUE INDEX [IX_CandidateProfile_P_CandidateID] ON [Employee].[CandidateProfile] ([P_CandidateID]);
END
GO

/* ---------------------------------------------------------------------------------------
   Useful queries for the database walk-through
   --------------------------------------------------------------------------------------- */

-- Each candidate with their saved top-three ranking (survives restarts):
-- SELECT e.Name, p.Preferred_Programming_Language, p.Preferred_Project_Type, p.Preferred_Project_Sub_Type,
--        o1.OppName AS Rank1, p.Match_1_Score, o2.OppName AS Rank2, p.Match_2_Score,
--        o3.OppName AS Rank3, p.Match_3_Score, p.Last_Matched_Utc
-- FROM Employee.Employee e
-- JOIN Employee.CandidateProfile p ON p.P_CandidateID = e.EmployeeID
-- LEFT JOIN Opportunity.Opportunities o1 ON o1.OppID = p.Match_1_OppID
-- LEFT JOIN Opportunity.Opportunities o2 ON o2.OppID = p.Match_2_OppID
-- LEFT JOIN Opportunity.Opportunities o3 ON o3.OppID = p.Match_3_OppID
-- ORDER BY e.Name;

-- Demonstrate stored-data validation: corrupt a record directly in the database, then
-- restart SiOpp (or reload the page). The record is flagged and left out of matching.
-- UPDATE Employee.CandidateProfile SET Preferred_Programming_Language = 'COBOL' WHERE P_CandidateID = 1;
-- UPDATE Opportunity.Opportunities SET OppName = '' WHERE OppID = 1;

-- Undo the demonstration:
-- UPDATE Employee.CandidateProfile SET Preferred_Programming_Language = 'C#' WHERE P_CandidateID = 1;
-- UPDATE Opportunity.Opportunities SET OppName = 'Manhattan Project' WHERE OppID = 1;
