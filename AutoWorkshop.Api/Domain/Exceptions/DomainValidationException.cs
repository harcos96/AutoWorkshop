namespace AutoWorkshop.Api.Domain.Exceptions;

/// <summary>
/// Thrown when service-layer domain validation fails, carrying structured field-level errors.
/// </summary>
public sealed class DomainValidationException : WorkshopException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public DomainValidationException(string message)
        : base(message)
    {
        Errors = new Dictionary<string, string[]>
        {
            [string.Empty] = [message]
        };
    }

    public DomainValidationException(string fieldName, string errorMessage)
        : base(errorMessage)
    {
        Errors = new Dictionary<string, string[]>
        {
            [fieldName] = [errorMessage]
        };
    }

    public DomainValidationException(IDictionary<string, string[]> errors, string? message = null)
        : base(message ?? "A megadott adatok nem érvényesek.")
    {
        Errors = errors.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.ToArray(),
            StringComparer.Ordinal);
    }
}
