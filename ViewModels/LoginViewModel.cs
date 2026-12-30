using System.ComponentModel.DataAnnotations;
using Login_Mvc.Services;

namespace Login_Mvc.ViewModels;

public class LoginViewModel
{
    [Display(Name = "E-poçt")]
    [Required(ErrorMessage = EmailRules.Message)]
    [StringLength(254, ErrorMessage = "E-poçt çox uzundur.")]
    [RegularExpression(EmailRules.Pattern, ErrorMessage = EmailRules.Message)]
    public string? Email { get; set; }

    [Display(Name = "Şifrə")]
    [Required(ErrorMessage = "Əvvəlcə şifrəni yaz.")]
    [StringLength(PasswordStrength.MaxLength, ErrorMessage = "Şifrə ən çoxu 64 simvol ola bilər.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    public string? ReturnUrl { get; set; }
}
