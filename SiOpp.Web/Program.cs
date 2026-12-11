// SiOpp application entry point: configures logging, services and the request pipeline,
// prepares the database, then starts the web server.

using System.Text;
using Microsoft.EntityFrameworkCore;
using SiOpp.Core.Matching;
using SiOpp.Core.Validation;
using SiOpp.Web.Components;
using SiOpp.Web.Data;
using SiOpp.Web.Logging;
using SiOpp.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Logging: console/debug output plus warnings and errors written to logs\siopp-YYYYMMDD.log,
// as the design's maintenance features call for ("Errors will be exported to log for review").
var logDirectory = Path.Combine(builder.Environment.ContentRootPath, "logs");
builder.Logging.AddProvider(new FileLoggerProvider(logDirectory, LogLevel.Warning));

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// The connection string comes from configuration (appsettings.json, environment variables or
// User Secrets), never from code. Fail fast with a clear message if it's missing.
var connectionString = builder.Configuration.GetConnectionString("SiOpp");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'SiOpp' was not found. Add it to appsettings.json or User Secrets (see README.md).");
}

// A DbContext factory gives each operation its own short-lived context (recommended for Blazor
// Server). Retry-on-failure absorbs brief SQL Server connection problems.
builder.Services.AddDbContextFactory<SiOppDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(3)));

// Core logic (stateless, so one shared instance each).
builder.Services.AddSingleton<CandidateValidator>();
builder.Services.AddSingleton<OpportunityValidator>();
builder.Services.AddSingleton<OpportunityMatcher>();
builder.Services.AddSingleton(TimeProvider.System);

// Application services.
builder.Services.AddSingleton<DatabaseStatus>();
builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddScoped<CandidateService>();
builder.Services.AddScoped<OpportunityService>();
builder.Services.AddScoped<ReportService>();

var app = builder.Build();

// Create the database on first run, seed sample data, and verify every stored record.
// If SQL Server can't be reached the app still starts and explains the problem on screen.
await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync();

if (!app.Environment.IsDevelopment())
{
    // Production: a generic error page; exception details go to the log, never to the browser.
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

// CSV export of the saved Opportunity Ranking report.
app.MapGet("/report/export", async (ReportService reports, ILogger<Program> logger) =>
{
    try
    {
        var csv = await reports.ExportCsvAsync();
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return Results.File(bytes, "text/csv", $"SiOpp_Opportunity_Ranking_{DateTime.Now:yyyyMMdd}.csv");
    }
    catch (ServiceException ex)
    {
        logger.LogWarning(ex, "CSV export failed.");
        return Results.Redirect("/report?exportFailed=true");
    }
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
