using System.ComponentModel.DataAnnotations;
using AutoWorkshop.Contracts.Validation;

namespace AutoWorkshop.Contracts.Customers;

/// <summary>
/// Request payload for updating an existing customer's profile details.
/// </summary>
public sealed class UpdateCustomerRequest
{
    [Display(Name = "Ügyfél neve")]
    [NotWhiteSpace(ErrorMessage = "Az ügyfél nevének megadása kötelező.")]
    [StringLength(200, ErrorMessage = "Az ügyfél neve legfeljebb 200 karakter lehet.")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Lakcím")]
    [NotWhiteSpace(ErrorMessage = "A lakcím megadása kötelező.")]
    [StringLength(300, ErrorMessage = "A lakcím legfeljebb 300 karakter lehet.")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "E-mail cím")]
    [NotWhiteSpace(ErrorMessage = "Az e-mail cím megadása kötelező.")]
    [StringLength(254, ErrorMessage = "Az e-mail cím legfeljebb 254 karakter lehet.")]
    [ValidEmail(ErrorMessage = "Érvényes e-mail címet adjon meg (pl. nev@pelda.hu).")]
    public string Email { get; set; } = string.Empty;
}
