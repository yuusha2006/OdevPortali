using Microsoft.AspNetCore.Identity;

namespace OdevPortali.Services;

/// <summary>Identity'nin İngilizce hata mesajlarını Türkçeye çevirir (kayıt, şifre ve rol işlemlerinde görünür).</summary>
public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    private static IdentityError Hata(string kod, string mesaj) => new() { Code = kod, Description = mesaj };

    public override IdentityError DefaultError() => Hata(nameof(DefaultError), "Beklenmeyen bir hata oluştu.");
    public override IdentityError ConcurrencyFailure() => Hata(nameof(ConcurrencyFailure), "Kayıt başka biri tarafından değiştirildi. Sayfayı yenileyip tekrar deneyin.");
    public override IdentityError PasswordMismatch() => Hata(nameof(PasswordMismatch), "Şifre hatalı.");
    public override IdentityError InvalidUserName(string? userName) => Hata(nameof(InvalidUserName), $"'{userName}' geçerli bir kullanıcı adı değil.");
    public override IdentityError InvalidEmail(string? email) => Hata(nameof(InvalidEmail), $"'{email}' geçerli bir e-posta adresi değil.");
    public override IdentityError DuplicateUserName(string userName) => Hata(nameof(DuplicateUserName), $"'{userName}' zaten kayıtlı.");
    public override IdentityError DuplicateEmail(string email) => Hata(nameof(DuplicateEmail), $"'{email}' e-posta adresi zaten kayıtlı.");
    public override IdentityError InvalidRoleName(string? role) => Hata(nameof(InvalidRoleName), $"'{role}' geçerli bir rol adı değil.");
    public override IdentityError DuplicateRoleName(string role) => Hata(nameof(DuplicateRoleName), $"'{role}' adında bir rol zaten var.");
    public override IdentityError UserAlreadyHasPassword() => Hata(nameof(UserAlreadyHasPassword), "Kullanıcının zaten bir şifresi var.");
    public override IdentityError UserAlreadyInRole(string role) => Hata(nameof(UserAlreadyInRole), $"Kullanıcı zaten '{role}' rolünde.");
    public override IdentityError UserNotInRole(string role) => Hata(nameof(UserNotInRole), $"Kullanıcı '{role}' rolünde değil.");
    public override IdentityError PasswordTooShort(int length) => Hata(nameof(PasswordTooShort), $"Şifre en az {length} karakter olmalıdır.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Hata(nameof(PasswordRequiresNonAlphanumeric), "Şifre en az bir simge (ör. ! . *) içermelidir.");
    public override IdentityError PasswordRequiresDigit() => Hata(nameof(PasswordRequiresDigit), "Şifre en az bir rakam içermelidir.");
    public override IdentityError PasswordRequiresLower() => Hata(nameof(PasswordRequiresLower), "Şifre en az bir küçük harf içermelidir.");
    public override IdentityError PasswordRequiresUpper() => Hata(nameof(PasswordRequiresUpper), "Şifre en az bir büyük harf içermelidir.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Hata(nameof(PasswordRequiresUniqueChars), $"Şifre en az {uniqueChars} farklı karakter içermelidir.");
}
