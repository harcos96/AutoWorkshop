namespace AutoWorkshop.Api.Domain.Exceptions;

/// <summary>
/// Thrown when a requested domain entity cannot be found by its identifier.
/// </summary>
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
