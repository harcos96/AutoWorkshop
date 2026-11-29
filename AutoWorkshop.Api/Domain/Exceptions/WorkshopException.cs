namespace AutoWorkshop.Api.Domain.Exceptions;

// Közös absztrakt ősosztály a saját üzleti hibáinknak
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
