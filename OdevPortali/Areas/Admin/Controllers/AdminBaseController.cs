using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OdevPortali.Extensions;
using OdevPortali.Models.Entities;

namespace OdevPortali.Areas.Admin.Controllers;

/// <summary>
/// Yönetim panelindeki tüm controller'ların atası.
/// Admin ve Öğretmen rolleri erişebilir; yalnızca Admin'e özel sayfalarda
/// ayrıca [Authorize(Policy = "AdminPolicy")] kullanılır.
/// </summary>
[Area("Admin")]
[Authorize(Policy = "PanelPolicy")]
public abstract class AdminBaseController : Controller
{
    protected int AktifKullaniciId => User.GetUserId();
    protected bool AdminMi => User.IsInRole(nameof(Role.Admin));

    /// <summary>Öğretmen ise yalnızca kendi verilerini görsün diye filtre id'si döner; Admin için null.</summary>
    protected int? OgretmenFiltresi => AdminMi ? null : AktifKullaniciId;

    protected void Basari(string mesaj) => TempData["Basari"] = mesaj;
    protected void Hata(string mesaj) => TempData["Hata"] = mesaj;
}
