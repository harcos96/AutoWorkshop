using System.Net;

namespace AutoWorkshop.Web.Services;

/// <summary>
/// Represents a structured error returned by the AutoWorkshop REST API or a network failure.
/// </summary>
public sealed class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public IReadOnlyDictionary<string, string[]> ValidationErrors { get; }

    public ApiException(
        HttpStatusCode statusCode,
        string message,
        IReadOnlyDictionary<string, string[]>? validationErrors = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ValidationErrors = validationErrors ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<string> GetAllErrorMessages()
    {
        if (ValidationErrors.Count == 0)
        {
            return [Message];
        }

        List<string> messages = [];
        foreach (string[] fieldErrors in ValidationErrors.Values)
        {
            foreach (string error in fieldErrors)
            {
                if (!string.IsNullOrWhiteSpace(error) && !messages.Contains(error, StringComparer.Ordinal))
                {
                    messages.Add(error);
                }
            }
        }

        return messages.Count > 0 ? messages : [Message];
    }
}
