using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OdevPortali.Extensions;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Controllers;

/// <summary>
/// Bildirimlerim sayfası: SignalR ile anlık gelen bildirimlerin kalıcı kaydı.
/// Her kullanıcı (öğrenci, öğretmen, yönetici) yalnızca kendi bildirimlerini görür.
/// </summary>
[Authorize]
public class BildirimController : Controller
{
    private const int SayfaBoyutu = 15;
    private readonly IUnitOfWork _uow;

    public BildirimController(IUnitOfWork uow) => _uow = uow;

    private int KullaniciId => User.GetUserId();

    public async Task<IActionResult> Index(int sayfa = 1)
    {
        var id = KullaniciId;
        ViewBag.Okunmamis = await _uow.Notifications.CountAsync(n => n.UserId == id && !n.IsRead);
        var liste = await _uow.Notifications.GetPagedAsync(sayfa, SayfaBoyutu, q => q
            .Where(n => n.UserId == id)
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id));
        return View(liste);
    }

    /// <summary>Bildirime tıklanınca: okundu işaretlenir ve bildirimin adresine gidilir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ac(int id)
    {
        var b = await _uow.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == KullaniciId);
        if (b is null) return NotFound();
        if (!b.IsRead)
        {
            b.IsRead = true;
            await _uow.SaveAsync();
        }
        // Yalnızca site içi adreslere yönlendirilir (açık yönlendirme açığına karşı)
        return !string.IsNullOrEmpty(b.Url) && Url.IsLocalUrl(b.Url) ? LocalRedirect(b.Url) : RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TumunuOku()
    {
        var id = KullaniciId;
        var okunmamislar = await _uow.Notifications.GetAllAsync(n => n.UserId == id && !n.IsRead);
        foreach (var b in okunmamislar) b.IsRead = true;
        await _uow.SaveAsync();
        TempData["Basari"] = okunmamislar.Count > 0 ? $"{okunmamislar.Count} bildirim okundu olarak işaretlendi." : "Okunmamış bildirim yok.";
        return RedirectToAction(nameof(Index));
    }
}
