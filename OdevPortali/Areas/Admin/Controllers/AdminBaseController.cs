using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OdevPortali.Extensions;
using OdevPortali.Models;

namespace OdevPortali.Areas.Admin.Controllers;

/// <summary>
/// Yönetim panelindeki tüm controller'ların atası.
/// Panele girmek için "Panel.Giris" yetkisi gerekir; her controller ayrıca kendi yetkisini ister
/// (ör. DersController -> "Ders.Yonet"). İki [Authorize] birlikte uygulanır (ikisi de sağlanmalı).
/// </summary>
[Area("Admin")]
[Authorize(Policy = Yetkiler.PanelGiris)]
public abstract class AdminBaseController : Controller
{
    protected int AktifKullaniciId => User.GetUserId();
    /// <summary>"Tüm derslere erişim" yetkisi (Admin'de hep var). Yoksa kullanıcı yalnızca kendi derslerini görür.</summary>
    protected bool TumDerslereErisim => User.YetkisiVar(Yetkiler.TumDersler);

    /// <summary>Öğretmen ise yalnızca kendi verilerini görsün diye filtre id'si döner; Admin için null.</summary>
    protected int? OgretmenFiltresi => TumDerslereErisim ? null : AktifKullaniciId;

    protected void Basari(string mesaj) => TempData["Basari"] = mesaj;
    protected void Hata(string mesaj) => TempData["Hata"] = mesaj;
}
