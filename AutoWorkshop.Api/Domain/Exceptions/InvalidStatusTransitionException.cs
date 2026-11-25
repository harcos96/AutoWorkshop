using AutoWorkshop.Contracts.Enums;

namespace AutoWorkshop.Api.Domain.Exceptions;

/// <summary>
/// Thrown when attempting a forbidden or undefined repair status transition (e.g., moving backward).
/// </summary>
public sealed class InvalidStatusTransitionException : WorkshopException
{
    public RepairStatus CurrentStatus { get; }

    public RepairStatus AttemptedStatus { get; }

    public InvalidStatusTransitionException(RepairStatus currentStatus, RepairStatus attemptedStatus)
        : base(BuildMessage(currentStatus, attemptedStatus))
    {
        CurrentStatus = currentStatus;
        AttemptedStatus = attemptedStatus;
    }

    private static string BuildMessage(RepairStatus currentStatus, RepairStatus attemptedStatus)
    {
        string currentLabel = Enum.IsDefined(currentStatus)
            ? currentStatus.ToDisplayName()
            : currentStatus.ToString();

        string attemptedLabel = Enum.IsDefined(attemptedStatus)
            ? attemptedStatus.ToDisplayName()
            : attemptedStatus.ToString();

        return $"A munka állapota nem módosítható '{currentLabel}' állapotból '{attemptedLabel}' állapotba. Az állapot csak előre léptethető.";
    }
}
