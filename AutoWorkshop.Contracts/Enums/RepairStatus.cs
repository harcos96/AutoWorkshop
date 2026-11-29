using System.ComponentModel.DataAnnotations;

namespace AutoWorkshop.Contracts.Enums;

// Munka állapotai – csak előre léptethető (0 -> 1 -> 2)
public enum RepairStatus
{
    [Display(Name = "Felvett Munka")]
    Registered = 0,

    [Display(Name = "Elvégzés alatt")]
    InProgress = 1,

    [Display(Name = "Befejezett")]
    Completed = 2
}
