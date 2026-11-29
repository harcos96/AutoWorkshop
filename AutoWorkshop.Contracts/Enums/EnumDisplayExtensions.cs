namespace AutoWorkshop.Contracts.Enums;

// Magyar megjelenítési nevek az enumokhoz (a UI és a hibaüzenetek is ezt használják)
public static class EnumDisplayExtensions
{
    public static string ToDisplayName(this RepairCategory category) => category switch
    {
        RepairCategory.Bodywork => "Karosszéria",
        RepairCategory.Engine => "Motor",
        RepairCategory.Suspension => "Futómű",
        RepairCategory.Brakes => "Fékberendezés",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Ismeretlen munka kategória.")
    };

    public static string ToDisplayName(this RepairStatus status) => status switch
    {
        RepairStatus.Registered => "Felvett Munka",
        RepairStatus.InProgress => "Elvégzés alatt",
        RepairStatus.Completed => "Befejezett",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Ismeretlen munka állapot.")
    };
}
