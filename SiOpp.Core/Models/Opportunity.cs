namespace SiOpp.Core.Models;

/// <summary>
/// A new project opportunity from a business partnership (Opportunity schema, Opportunities table).
/// </summary>
public class Opportunity
{
    /// <summary>Primary key (OppID column).</summary>
    public int OppId { get; set; }

    /// <summary>Project name, up to 50 characters (OppName column).</summary>
    public string OppName { get; set; } = string.Empty;

    /// <summary>Main programming language the project uses (Preferred_Language column).</summary>
    public string PreferredLanguage { get; set; } = string.Empty;

    /// <summary>Front-End, Back-End or Full-Stack (Type column).</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Kind of project, such as API Development (SubType column).</summary>
    public string SubType { get; set; } = string.Empty;

    /// <summary>Short description of the work, up to 500 characters.</summary>
    public string Description { get; set; } = string.Empty;
}
