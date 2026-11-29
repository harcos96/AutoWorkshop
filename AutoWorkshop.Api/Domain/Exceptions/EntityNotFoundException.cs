namespace AutoWorkshop.Api.Domain.Exceptions;

// Akkor dobjuk, ha az adott ID-val nem létezik ügyfél vagy munka (404-re fordul)
public sealed class EntityNotFoundException : WorkshopException
{
    public string EntityName { get; }

    public object EntityId { get; }

    public EntityNotFoundException(string entityName, object entityId)
        : base($"A(z) {entityName} (azonosító: {entityId}) nem található.")
    {
        EntityName = entityName;
        EntityId = entityId;
    }

    public EntityNotFoundException(string entityName, object entityId, string message)
        : base(message)
    {
        EntityName = entityName;
        EntityId = entityId;
    }
}
