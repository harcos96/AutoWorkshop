namespace AutoWorkshop.Contracts.Enums;

// Állapotgép segédmetódusok a munkákhoz
public static class RepairStatusExtensions
{
    private static readonly RepairStatus[] AllStatuses =
    [
        RepairStatus.Registered,
        RepairStatus.InProgress,
        RepairStatus.Completed
    ];

    // Csak azonos állapotban maradás vagy előrelépés engedélyezett, visszalépés tilos
    public static bool CanTransitionTo(this RepairStatus current, RepairStatus target) =>
        Enum.IsDefined(current) && Enum.IsDefined(target) && target >= current;

    // A lenyíló menübe csak az aktuális és a későbbi állapotok kerülnek
    public static IReadOnlyList<RepairStatus> GetAllowedStatuses(this RepairStatus current)
    {
        if (!Enum.IsDefined(current))
        {
            throw new ArgumentOutOfRangeException(nameof(current), current, "Ismeretlen munka állapot.");
        }

        return AllStatuses.Where(status => status >= current).ToArray();
    }

    // Aktívnak számít minden nem befejezett munka (ez kell a leterheltség számításához)
    public static bool IsActive(this RepairStatus status) =>
        Enum.IsDefined(status) && status != RepairStatus.Completed;
}
