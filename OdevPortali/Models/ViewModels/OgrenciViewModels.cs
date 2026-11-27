using OdevPortali.Models.Entities;

namespace OdevPortali.Models.ViewModels;

/// <summary>Öğrencinin bir ödev için durumu.</summary>
public enum OgrenciOdevDurumu
{
    TeslimEdilmedi,
    SuresiDoldu,
    TeslimEdildi,
    Notlandirildi
}

public class OgrenciOdevItem
{
    public Odev Odev { get; set; } = null!;
    public Teslim? Teslim { get; set; }

    public OgrenciOdevDurumu Durum =>
        Teslim?.Durum == TeslimDurumu.Notlandirildi ? OgrenciOdevDurumu.Notlandirildi
        : Teslim is not null ? OgrenciOdevDurumu.TeslimEdildi
        : Odev.SuresiDolduMu && !Odev.GecTeslimeIzin ? OgrenciOdevDurumu.SuresiDoldu
        : OgrenciOdevDurumu.TeslimEdilmedi;

    /// <summary>Listede sol kenar rengini belirleyen CSS sınıfı.</summary>
    public string DurumCss => Durum switch
    {
        OgrenciOdevDurumu.Notlandirildi => "durum-notlu",
        OgrenciOdevDurumu.TeslimEdildi => "durum-teslim",
        OgrenciOdevDurumu.SuresiDoldu => "durum-kacti",
        _ => Odev.SuresiDolduMu ? "durum-gecikti" : "durum-bekliyor"
    };

    /// <summary>Yeni teslim veya dosya değiştirme yapılabilir mi?</summary>
    public bool YuklemeYapilabilir =>
        Teslim?.Durum != TeslimDurumu.Notlandirildi && (!Odev.SuresiDolduMu || Odev.GecTeslimeIzin);
}

public class OgrenciOdevlerViewModel
{
    public List<OgrenciOdevItem> Odevler { get; set; } = new();
    public string Filtre { get; set; } = "hepsi";
}

public class OgrenciDersItem
{
    public Ders Ders { get; set; } = null!;
    public int OdevSayisi { get; set; }
    public int TeslimSayisi { get; set; }
}

public class OgrenciAnaSayfaViewModel
{
    public List<Duyuru> Duyurular { get; set; } = new();
    public List<OgrenciOdevItem> YaklasanOdevler { get; set; } = new();
    public List<OgrenciOdevItem> SonNotlar { get; set; } = new();
}
