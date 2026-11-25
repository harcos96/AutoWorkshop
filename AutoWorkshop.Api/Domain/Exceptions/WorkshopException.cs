namespace AutoWorkshop.Api.Domain.Exceptions;

/// <summary>
/// Base exception for domain and business-rule failures in the AutoWorkshop API.
/// </summary>
public abstract class WorkshopException : Exception
{
    protected WorkshopException(string message)
        : base(message)
    {
    }

    protected WorkshopException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
