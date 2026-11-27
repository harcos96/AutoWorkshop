using System.Net;
using System.Text.Json;

namespace AutoWorkshop.Web.Services;

/// <summary>
/// Parses RFC 7807 ProblemDetails and ValidationProblemDetails payloads into <see cref="ApiException"/>.
/// </summary>
public static class ProblemDetailsParser
{
    public static async Task<ApiException> ParseAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken = default)
    {
        string rawBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(rawBody))
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(rawBody);
                JsonElement root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    string? detail = TryGetString(root, "detail");
                    string? title = TryGetString(root, "title");
                    Dictionary<string, string[]> validationErrors = ParseValidationErrors(root);

                    string message = !string.IsNullOrWhiteSpace(detail)
                        ? detail
                        : !string.IsNullOrWhiteSpace(title) &&
                          !string.Equals(title.Trim(), "One or more validation errors occurred.", StringComparison.OrdinalIgnoreCase)
                            ? title
                            : GetDefaultMessage(response.StatusCode);

                    return new ApiException(response.StatusCode, message, validationErrors);
                }
            }
            catch (JsonException)
            {
                // Fall back to status-based message when response is not JSON.
            }
        }

        return new ApiException(response.StatusCode, GetDefaultMessage(response.StatusCode));
    }

    private static Dictionary<string, string[]> ParseValidationErrors(JsonElement root)
    {
        Dictionary<string, string[]> result = new(StringComparer.OrdinalIgnoreCase);

        if (!TryGetPropertyIgnoreCase(root, "errors", out JsonElement errorsElement) ||
            errorsElement.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        foreach (JsonProperty property in errorsElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Array)
            {
                string[] messages = property.Value.EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.String)
                    .Select(item => item.GetString() ?? string.Empty)
                    .Where(text => !string.IsNullOrWhiteSpace(text))
                    .ToArray();

                if (messages.Length > 0)
                {
                    result[property.Name] = messages;
                }
            }
            else if (property.Value.ValueKind == JsonValueKind.String)
            {
                string? text = property.Value.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    result[property.Name] = [text];
                }
            }
        }

        return result;
    }

    private static string? TryGetString(JsonElement root, string propertyName)
    {
        if (TryGetPropertyIgnoreCase(root, propertyName, out JsonElement element) &&
            element.ValueKind == JsonValueKind.String)
        {
            return element.GetString();
        }

        return null;
    }

    private static bool TryGetPropertyIgnoreCase(
        JsonElement element,
        string propertyName,
        out JsonElement value)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string GetDefaultMessage(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.BadRequest => "A megadott adatok érvénytelenek.",
        HttpStatusCode.NotFound => "A keresett adat nem található.",
        HttpStatusCode.Conflict => "A művelet ütközés miatt nem hajtható végre.",
        >= HttpStatusCode.InternalServerError => "Szerverhiba történt a kérés feldolgozása közben.",
        _ => $"A művelet sikertelen (HTTP {(int)statusCode})."
    };
}
