namespace AutoWorkshop.Contracts.Enums;

/// <summary>
/// Forward-only workflow transition helpers for <see cref="RepairStatus"/>.
/// </summary>
public static class RepairStatusExtensions
{
    private static readonly RepairStatus[] AllStatuses =
    [
        RepairStatus.Registered,
        RepairStatus.InProgress,
        RepairStatus.Completed
    ];

    /// <summary>
    /// Returns true if transitioning from <paramref name="current"/> to <paramref name="target"/>
    /// stays in the same state or advances forward along the workflow.
    /// </summary>
    public static bool CanTransitionTo(this RepairStatus current, RepairStatus target) =>
        Enum.IsDefined(current) && Enum.IsDefined(target) && target >= current;

    /// <summary>
    /// Returns all valid current and forward target statuses reachable from <paramref name="current"/>.
    /// </summary>
    public static IReadOnlyList<RepairStatus> GetAllowedStatuses(this RepairStatus current)
    {
        if (!Enum.IsDefined(current))
        {
            throw new ArgumentOutOfRangeException(nameof(current), current, "Ismeretlen munka állapot.");
        }

        return AllStatuses.Where(status => status >= current).ToArray();
    }

    /// <summary>
    /// Returns true when the job counts toward active workshop workload (not yet completed).
    /// </summary>
    public static bool IsActive(this RepairStatus status) =>
        Enum.IsDefined(status) && status != RepairStatus.Completed;
}
