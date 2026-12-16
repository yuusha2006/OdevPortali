using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using OdevPortali.Hubs;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Services;

/// <summary>
/// Controller'ların bildirim göndermesi için aracı servis. Her bildirim iki iş yapar:
/// 1) Bildirimler tablosuna kaydedilir (kullanıcı çevrimdışıysa sonra Bildirimlerim sayfasında görür),
/// 2) SignalR ile o an bağlı olan alıcıların tarayıcısına anında gönderilir (IHubContext ile hub dışından).
/// Bildirim gönderilemezse asıl işlem (teslim, not, duyuru) etkilenmez; hata yalnızca loglanır.
/// </summary>
public interface IBildirimService
{
    /// <summary>Öğrenci ödev yükledi: dersin öğretmenine ve tüm dersleri yöneten değerlendiricilere bildirim + panel sayaçları.</summary>
    Task YeniTeslimAsync(int ogretmenId, int odevId, string odevBaslik, string ogrenciAdi, bool gec, bool yenidenYukleme);

    /// <summary>Teslim notlandırıldı veya iade edildi: öğrenciye bildirim + panel sayaçları.</summary>
    Task TeslimDegerlendirildiAsync(int ogrenciId, int odevId, string odevBaslik, bool iade, int? puan, int maksPuan);

    /// <summary>Duyuru yayınlandı: ders duyurusu derse kayıtlı öğrencilere, genel duyuru bütün öğrencilere.</summary>
    Task YeniDuyuruAsync(IEnumerable<int>? ogrenciIdleri, string baslik, string? dersKodu);

    /// <summary>Ödev yayınlandı: yalnızca ödevin verildiği sınıflardaki öğrencilere bildirim.</summary>
    Task YeniOdevAsync(IEnumerable<int> ogrenciIdleri, int odevId, string odevBaslik, string dersKodu);
}

public class BildirimService : IBildirimService
{
    private readonly IHubContext<BildirimHub> _hub;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<BildirimService> _log;

    public BildirimService(IHubContext<BildirimHub> hub, IUnitOfWork uow, ILogger<BildirimService> log)
    {
        _hub = hub;
        _uow = uow;
        _log = log;
    }

    public Task YeniTeslimAsync(int ogretmenId, int odevId, string odevBaslik, string ogrenciAdi, bool gec, bool yenidenYukleme) =>
        GuvenliAsync(async () =>
        {
            // Alıcılar: dersin öğretmeni + bütün dersleri görüp teslim değerlendirebilenler (ör. Admin)
            var tumDersler = await _uow.Users.GetIdsWithPermissionAsync(Yetkiler.TumDersler);
            var degerlendirici = await _uow.Users.GetIdsWithPermissionAsync(Yetkiler.TeslimNotlandir);
            var alicilar = tumDersler.Intersect(degerlendirici).Append(ogretmenId).Distinct().ToList();

            var mesaj = $"{ogrenciAdi}, \"{odevBaslik}\" ödevini teslim etti"
                      + (yenidenYukleme ? " (yeniden yükledi)" : "") + "." + (gec ? " Geç teslim." : "");
            await GonderAsync(alicilar, gec ? "gec" : "teslim", mesaj, $"/Admin/Teslim/Odev/{odevId}", odevId);
            await _hub.Clients.Group(BildirimHub.PanelGrubu).SendAsync("sayacGuncelle");
        });

    public Task TeslimDegerlendirildiAsync(int ogrenciId, int odevId, string odevBaslik, bool iade, int? puan, int maksPuan) =>
        GuvenliAsync(async () =>
        {
            var mesaj = iade
                ? $"\"{odevBaslik}\" ödevin iade edildi. Geri bildirimi okuyup yeniden yükleyebilirsin."
                : $"\"{odevBaslik}\" ödevin notlandırıldı: {puan} / {maksPuan}.";
            await GonderAsync(new[] { ogrenciId }, iade ? "iade" : "not", mesaj, $"/Ogrenci/Odev/{odevId}", odevId);
            await _hub.Clients.Group(BildirimHub.PanelGrubu).SendAsync("sayacGuncelle");
        });

    public Task YeniDuyuruAsync(IEnumerable<int>? ogrenciIdleri, string baslik, string? dersKodu) =>
        GuvenliAsync(async () =>
        {
            // Genel duyuru: bütün aktif öğrenciler
            var alicilar = ogrenciIdleri?.ToList()
                ?? await _uow.Users.QueryInRole(Role.Student).Where(u => u.IsActive).Select(u => u.Id).ToListAsync();
            var mesaj = $"Yeni duyuru{(dersKodu is null ? "" : $" ({dersKodu})")}: {baslik}";
            await GonderAsync(alicilar, "duyuru", mesaj, "/", null);
        });

    public Task YeniOdevAsync(IEnumerable<int> ogrenciIdleri, int odevId, string odevBaslik, string dersKodu) =>
        GuvenliAsync(() => GonderAsync(ogrenciIdleri.ToList(), "odev",
            $"Yeni ödev ({dersKodu}): {odevBaslik}", $"/Ogrenci/Odev/{odevId}", null));

    /// <summary>Bildirimi her alıcı için tabloya kaydeder, sonra SignalR ile bu kullanıcılara gönderir.</summary>
    private async Task GonderAsync(IReadOnlyCollection<int> alicilar, string tur, string mesaj, string url, int? odevId)
    {
        if (alicilar.Count == 0) return;

        foreach (var id in alicilar)
            await _uow.Notifications.AddAsync(new Notification { UserId = id, Type = tur, Message = mesaj, Url = url });
        await _uow.SaveAsync();

        // SignalR kullanıcıyı cookie'deki NameIdentifier (kullanıcı Id) ile tanır
        await _hub.Clients.Users(alicilar.Select(i => i.ToString()).ToList())
            .SendAsync("bildirim", new { tur, mesaj, url, odevId });
    }

    private async Task GuvenliAsync(Func<Task> is_)
    {
        try { await is_(); }
        catch (Exception ex) { _log.LogWarning(ex, "Bildirim gönderilemedi."); }
    }
}
