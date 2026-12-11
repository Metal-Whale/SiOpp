using SiOpp.Core.Validation;

namespace SiOpp.Web.Services;

/// <summary>
/// Thrown by services when an operation fails for a technical reason, such as the database being
/// unreachable. Message is always safe to show users; the original exception is kept as
/// InnerException and written to the log, never displayed.
/// </summary>
public sealed class ServiceException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="userMessage">Plain-language message for the user.</param>
    /// <param name="innerException">The technical cause, for the log.</param>
    public ServiceException(string userMessage, Exception? innerException = null)
        : base(userMessage, innerException)
    {
    }
}

/// <summary>
/// Reusable outcome of a save or delete: success with the record's ID, validation problems for the form,
/// or a user-safe failure message. Shared by the candidate and opportunity services.
/// </summary>
public sealed class OperationResult
{
    private OperationResult(bool succeeded, int? id, ValidationResult? validation, string message, int relatedChanges = 0)
    {
        Succeeded = succeeded;
        Id = id;
        Validation = validation;
        Message = message;
        RelatedChanges = relatedChanges;
    }

    /// <summary>True if the record was saved and verified.</summary>
    public bool Succeeded { get; }

    /// <summary>ID of the saved or deleted record.</summary>
    public int? Id { get; }

    /// <summary>
    /// Number of other records the operation had to change, for example candidate rankings cleared
    /// when an opportunity is deleted. Zero for a plain save.
    /// </summary>
    public int RelatedChanges { get; }

    /// <summary>Validation problems, when the input was rejected.</summary>
    public ValidationResult? Validation { get; }

    /// <summary>Message to show the user.</summary>
    public string Message { get; }

    /// <summary>The record was saved (or deleted) and the result verified in the database.</summary>
    public static OperationResult Success(int id, string message, int relatedChanges = 0) =>
        new(true, id, null, message, relatedChanges);

    /// <summary>The input failed validation; nothing was saved.</summary>
    public static OperationResult Invalid(ValidationResult validation) =>
        new(false, null, validation, "Please fix the highlighted fields and try again.");

    /// <summary>The save failed for a technical reason.</summary>
    public static OperationResult Failure(string message) => new(false, null, null, message);
}
