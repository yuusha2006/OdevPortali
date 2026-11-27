using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = null!;

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    public string? ReturnUrl { get; set; }
}
