# SiOpp: Opportunity Insight Solution

SiOpp matches **new software development intern candidates** with **internal project opportunities** from new
business partnerships, based on each candidate's most fluent programming language, preferred project type
(front-end, back-end, full-stack) and sub-type (web application, data analysis, API development and more).
Senior developers and managers select candidates, press **Generate Opportunity Selection Report**, and get each
candidate's **top three opportunities, ranked 1 to 3**. The results are saved to the candidate's profile and can
be exported to CSV.

SDEV-435 Applied Software Practice I project by Colin Chavez. Built with **C#, ASP.NET Core 8 (Blazor),
Entity Framework Core and Microsoft SQL Server**, following the SiOpp Project Design.

---

## Run it (Visual Studio 2022)

**Prerequisites:** Visual Studio 2022 with the **ASP.NET and web development** workload, which includes the
.NET 8 SDK and **SQL Server LocalDB**.

1. Open `SiOpp.sln`.
2. Make sure **SiOpp.Web** is the startup project (right-click it, then **Set as Startup Project**).
3. Press **F5**. The first build downloads NuGet packages. If asked to trust the development certificate,
   choose **Yes**.
4. The browser opens at `https://localhost:7180`.

On first run SiOpp **creates the `SiOpp` database (with the Employee and Opportunity schemas), loads 6 sample
candidates and 12 sample opportunities from the design mockups, and verifies every stored record**.

### Try it

1. On the **Candidates** page, all valid candidates are selected. Select **Generate Opportunity Selection Report**.
2. The **Report** page shows each candidate's top three opportunities with scores. Select **Export CSV** to download it.
3. Close the app and start it again: each candidate card still shows its top match, and the report is still
   there, because the results are stored in the database.
4. Use **Add candidate**, **Edit**, and the **Opportunities** page to create, update and delete records. Try invalid
   input (a future date of birth, a short phone number, `<script>` in a name) to see validation.
5. To delete, open a record with **Edit** and select **Delete candidate** or **Delete opportunity**, then confirm.
   Deleting a candidate also removes their preferences and saved ranking. Deleting an opportunity clears the
   saved ranking of any candidate it appeared in (the confirmation says how many), so generate the report again
   afterward.

### Run the tests

**Test > Run All Tests**. 44 unit tests cover the validators, matching, CSV export and text helpers.

### Using SQL Server Express instead of LocalDB

The design specifies SQL Server Express. Change `ConnectionStrings:SiOpp` in `SiOpp.Web/appsettings.json` to:

```
Server=.\\SQLEXPRESS;Database=SiOpp;Trusted_Connection=True;TrustServerCertificate=True
```

---

## How the architectural requirements are met

| Requirement | Where |
|---|---|
| **Data stored when the program isn't running** | SQL Server database `SiOpp`. Candidates, profiles and opportunities persist, and each report run saves the top three to `Employee.CandidateProfile` (`Match_1/2/3_OppID`, scores, `Last_Matched_Utc`). On restart, the candidate cards and the Report page read those saved results. |
| **Validation of user input** | `CandidateValidator` and `OpportunityValidator` check every field on the server before saving (required fields, lengths, allowed characters, phone and email format, date of birth range, allowed choices). All problems are shown at once, next to their fields. |
| **Validation of stored data** | The same validators check records **read from the database**: at startup (all records, summary shown on the Candidates page and in the log), when lists load (invalid records are flagged), and before matching (invalid records are skipped and reported). |
| **Verification** | After every save, the stored copy is read back and compared with what was submitted. After every delete, the database is checked to confirm the record is gone and nothing still points to it. After a report run, the saved rankings are read back and compared with the calculated ones. 44 unit tests verify the rules. |
| **Reusable code (3+)** | See **Reusable code** below. |
| **In-code documentation** | XML doc comments on every class and public member (SiOpp.Core builds an XML documentation file and warns if any public member is undocumented), plus comments on each Razor page and on non-obvious logic. |

---

## Reusable code

1. **`ValidationRules`** (`SiOpp.Core/Validation`): shared rule methods (`Text`, `Choice`, `Phone`, `Email`,
   `DateOfBirth`) used by both validators. Carried over from the JobMatch project.
2. **`CandidateValidator` / `OpportunityValidator`**: one validator per record type, reused for user input,
   stored data at startup, list loading and report generation.
3. **`OpportunityMatcher`** (`SiOpp.Core/Matching`): pure scoring logic with no UI or database code, used by the
   report service and the unit tests.
4. **`CsvWriter`** (`SiOpp.Core/Reporting`): dependency-free CSV builder with formula-injection protection.
5. **`TextNormalizer`** (`SiOpp.Core/Text`): whitespace, Unicode and digit clean-up. Carried over from JobMatch.
6. **`ChoiceLists`** (`SiOpp.Core/Models`): one list of allowed values feeds both the dropdowns and the validators.
7. **`FileLoggerProvider`** (`SiOpp.Web/Logging`): plugs into standard .NET logging to write daily log files.
8. **Blazor components** `ChoiceSelect`, `FieldErrors` and `SafeContent` (`SiOpp.Web/Components/Shared`): reused
   on every form and interactive page.
9. **`OperationResult`** (`SiOpp.Web/Services`): one save-result type shared by the candidate and opportunity services.

---

## Error handling and logging

- **Logs:** warnings and errors are written to `SiOpp.Web\logs\siopp-YYYYMMDD.log`, as the design specifies.
  Logs record record IDs and rule codes, never personal values.
- **Database unavailable:** the app still starts and shows a banner with **Try again**. Brief failures are retried.
- **Services** catch database errors, log the details and show plain messages. No stack traces or SQL reach the browser.
- **Unexpected page errors:** `SafeContent` shows a friendly message with **Reset the page**. Outside Development,
  a generic error page is shown (try the **https (Production errors)** launch profile).
- **Output encoding:** all text is shown through Razor's HTML encoding. **SQL injection:** EF Core parameterizes all queries.

---

## Project structure

```
SiOpp.sln
SiOpp.Core/        Models, validation, matching, CSV and text helpers (no web or database code)
SiOpp.Web/         Blazor web app: pages, components, EF Core data layer, services, file logging
SiOpp.Tests/       xUnit tests for SiOpp.Core
database/          schema.sql (documentation and demo queries; the app creates the database itself)
```

## Demonstrating stored-data validation

In SSMS, connect to `(localdb)\MSSQLLocalDB`, open the SiOpp database and run:

```sql
UPDATE Employee.CandidateProfile SET Preferred_Programming_Language = 'COBOL' WHERE P_CandidateID = 1;
```

Reload the Candidates page: John Smith is flagged "Stored data needs attention" and can't be selected for
matching. Restart the app to see it counted in the startup check and written to the log file. Fix it with
**Edit**, or undo the change with the query at the bottom of `database/schema.sql`.

## Troubleshooting

| Problem | Fix |
|---|---|
| **Database unavailable** banner | Run `sqllocaldb info` and `sqllocaldb start MSSQLLocalDB`, then select **Try again**. If LocalDB isn't installed, add it in the Visual Studio Installer or point the connection string at SQL Server Express. |
| Build error about the .NET SDK | Update Visual Studio 2022 or install the .NET 8 SDK. |
| Certificate warning | Run `dotnet dev-certs https --trust`, or use the **http** profile. |
| `.sql` file opens in MySQL Workbench | Open it from inside SSMS (File > Open). |
