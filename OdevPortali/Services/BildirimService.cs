using Microsoft.AspNetCore.SignalR;
using OdevPortali.Hubs;

namespace OdevPortali.Services;

/// <summary>
/// Controller'ların SignalR ile canlı bildirim göndermesi için aracı servis.
/// IHubContext sayesinde hub dışından (ör. bir controller action'ından) bağlı tarayıcılara mesaj gönderilir.
/// Bildirim gönderilemezse (ör. bağlantı yok) asıl işlem etkilenmez; hata yalnızca loglanır.
/// </summary>
public interface IBildirimService
{
    /// <summary>Öğrenci ödev yükledi: dersin öğretmenine ve tüm dersleri görenlere bildirim + panel sayaçları.</summary>
    Task YeniTeslimAsync(int ogretmenId, int teslimId, int odevId, string odevBaslik, string ogrenciAdi, bool gec, bool yenidenYukleme);

    /// <summary>Teslim notlandırıldı veya iade edildi: öğrenciye bildirim + panel sayaçları.</summary>
    Task TeslimDegerlendirildiAsync(int ogrenciId, int odevId, string odevBaslik, bool iade, int? puan, int maksPuan);

    /// <summary>Duyuru yayınlandı: ders duyurusu derse kayıtlı öğrencilere, genel duyuru bütün öğrencilere.</summary>
    Task YeniDuyuruAsync(IEnumerable<int>? ogrenciIdleri, string baslik, string? dersKodu);
}

public class BildirimService : IBildirimService
{
    private readonly IHubContext<BildirimHub> _hub;
    private readonly ILogger<BildirimService> _log;

    public BildirimService(IHubContext<BildirimHub> hub, ILogger<BildirimService> log)
    {
        _hub = hub;
        _log = log;
    }

    public Task YeniTeslimAsync(int ogretmenId, int teslimId, int odevId, string odevBaslik, string ogrenciAdi, bool gec, bool yenidenYukleme) =>
        GuvenliAsync(async () =>
        {
            var veri = new
            {
                // Aynı kişi hem dersin öğretmeni hem tüm-dersler grubunda olabilir; tarayıcı aynı id'yi ikinci kez göstermez
                id = $"teslim-{teslimId}-{DateTime.Now.Ticks}",
                odevId,
                odevBaslik,
                ogrenciAdi,
                gec,
                yenidenYukleme,
                url = $"/Admin/Teslim/Odev/{odevId}"
            };
            await _hub.Clients.User(ogretmenId.ToString()).SendAsync("yeniTeslim", veri);
            await _hub.Clients.Group(BildirimHub.TumDerslerGrubu).SendAsync("yeniTeslim", veri);
            await _hub.Clients.Group(BildirimHub.PanelGrubu).SendAsync("sayacGuncelle");
        });

    public Task TeslimDegerlendirildiAsync(int ogrenciId, int odevId, string odevBaslik, bool iade, int? puan, int maksPuan) =>
        GuvenliAsync(async () =>
        {
            await _hub.Clients.User(ogrenciId.ToString()).SendAsync("teslimDegerlendirildi", new
            {
                odevId,
                odevBaslik,
                iade,
                puan,
                maksPuan,
                url = $"/Ogrenci/Odev/{odevId}"
            });
            await _hub.Clients.Group(BildirimHub.PanelGrubu).SendAsync("sayacGuncelle");
        });

    public Task YeniDuyuruAsync(IEnumerable<int>? ogrenciIdleri, string baslik, string? dersKodu) =>
        GuvenliAsync(async () =>
        {
            var veri = new { baslik, dersKodu, url = "/" };
            if (ogrenciIdleri is null)
                await _hub.Clients.Group(BildirimHub.OgrenciGrubu).SendAsync("yeniDuyuru", veri);
            else
                await _hub.Clients.Users(ogrenciIdleri.Select(i => i.ToString()).ToList()).SendAsync("yeniDuyuru", veri);
        });

    private async Task GuvenliAsync(Func<Task> is_)
    {
        try { await is_(); }
        catch (Exception ex) { _log.LogWarning(ex, "Canlı bildirim gönderilemedi."); }
    }
}
