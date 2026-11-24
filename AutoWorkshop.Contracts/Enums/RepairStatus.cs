using System.ComponentModel.DataAnnotations;

namespace AutoWorkshop.Contracts.Enums;

/// <summary>
/// Lifecycle status of a repair job. Transitions are strictly forward-only.
/// </summary>
public enum RepairStatus
{
    [Display(Name = "Felvett Munka")]
    Registered = 0,

    [Display(Name = "Elvégzés alatt")]
    InProgress = 1,

    [Display(Name = "Befejezett")]
    Completed = 2
}
