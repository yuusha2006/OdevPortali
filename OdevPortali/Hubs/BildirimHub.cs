using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OdevPortali.Extensions;
using OdevPortali.Models;
using OdevPortali.Models.Entities;

namespace OdevPortali.Hubs;

/// <summary>
/// SignalR hub'ı: tarayıcılar giriş yaptıktan sonra /hubs/bildirim adresine WebSocket ile bağlanır.
/// Sunucu bu bağlantı üzerinden sayfa yenilenmeden bildirim gönderir (yeni teslim, not, duyuru, sayaç, çevrimiçi sayısı).
/// Kullanıcıya özel mesajlar Clients.User(id) ile gider; SignalR kullanıcıyı cookie'deki NameIdentifier claim'inden tanır.
/// </summary>
[Authorize]
public class BildirimHub : Hub
{
    // Gruplar: aynı gruptaki bütün bağlantılara tek seferde mesaj gönderilir
    public const string PanelGrubu = "panel";             // yönetim paneline girebilenler
    public const string TumDerslerGrubu = "tum-dersler";  // bütün derslerin teslimlerini görenler (ör. Admin)
    public const string OgrenciGrubu = "ogrenci";         // bütün öğrenciler (genel duyurular)

    /// <summary>
    /// Çevrimiçi kullanıcılar: kullanıcı Id -> (tür, açık sekme sayısı). Aynı kişi birden fazla sekme açabildiği için
    /// bağlantılar sayılır; son sekme kapanınca kullanıcı çevrimdışı olur. Uygulama tek sunucuda çalıştığı için bellekte tutulur.
    /// </summary>
    private static readonly ConcurrentDictionary<int, (string Tur, int Baglanti)> Cevrimici = new();

    public override async Task OnConnectedAsync()
    {
        var kullanici = Context.User!;
        var id = kullanici.GetUserId();
        var panel = kullanici.YetkisiVar(Yetkiler.PanelGiris);

        if (panel)
            await Groups.AddToGroupAsync(Context.ConnectionId, PanelGrubu);
        if (panel && kullanici.YetkisiVar(Yetkiler.TumDersler))
            await Groups.AddToGroupAsync(Context.ConnectionId, TumDerslerGrubu);
        if (kullanici.IsInRole(nameof(Role.Student)))
            await Groups.AddToGroupAsync(Context.ConnectionId, OgrenciGrubu);

        var tur = kullanici.IsInRole(nameof(Role.Student)) ? "ogrenci" : panel ? "personel" : "diger";
        Cevrimici.AddOrUpdate(id, (tur, 1), (_, eski) => (eski.Tur, eski.Baglanti + 1));

        await CevrimiciDuyurAsync();
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var id = Context.User!.GetUserId();
        // Bağlantı sayısını bir azalt; sıfıra inerse kullanıcıyı listeden çıkar
        while (Cevrimici.TryGetValue(id, out var eski))
        {
            if (eski.Baglanti <= 1)
            {
                if (Cevrimici.TryRemove(new KeyValuePair<int, (string, int)>(id, eski))) break;
            }
            else if (Cevrimici.TryUpdate(id, (eski.Tur, eski.Baglanti - 1), eski)) break;
        }

        await CevrimiciDuyurAsync();
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Panelde gösterilen çevrimiçi sayılarını panel grubundaki herkese gönderir.</summary>
    private Task CevrimiciDuyurAsync()
    {
        var liste = Cevrimici.Values.ToList();
        return Clients.Group(PanelGrubu).SendAsync("cevrimici", new
        {
            toplam = liste.Count,
            ogrenci = liste.Count(x => x.Tur == "ogrenci"),
            personel = liste.Count(x => x.Tur == "personel")
        });
    }
}
