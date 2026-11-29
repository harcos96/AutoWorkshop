using System.ComponentModel.DataAnnotations;

namespace AutoWorkshop.Contracts.Enums;

// A szervizben vállalt munkakategóriák
public enum RepairCategory
{
    [Display(Name = "Karosszéria")]
    Bodywork = 0,

    [Display(Name = "Motor")]
    Engine = 1,

    [Display(Name = "Futómű")]
    Suspension = 2,

    [Display(Name = "Fékberendezés")]
    Brakes = 3
}
