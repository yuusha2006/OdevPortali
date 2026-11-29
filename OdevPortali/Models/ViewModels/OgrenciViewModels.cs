using OdevPortali.Models.Entities;

namespace OdevPortali.Models.ViewModels;

/// <summary>Öğrencinin bir ödev için durumu.</summary>
public enum OgrenciOdevDurumu
{
    TeslimEdilmedi,
    SuresiDoldu,
    TeslimEdildi,
    Notlandirildi,
    IadeEdildi
}

public class OgrenciOdevItem
{
    public Odev Odev { get; set; } = null!;
    public Teslim? Teslim { get; set; }

    public OgrenciOdevDurumu Durum =>
        Teslim?.Durum == TeslimDurumu.Notlandirildi ? OgrenciOdevDurumu.Notlandirildi
        : Teslim?.Durum == TeslimDurumu.IadeEdildi ? OgrenciOdevDurumu.IadeEdildi
        : Teslim is not null ? OgrenciOdevDurumu.TeslimEdildi
        : Odev.SuresiDolduMu && !Odev.GecTeslimeIzin ? OgrenciOdevDurumu.SuresiDoldu
        : OgrenciOdevDurumu.TeslimEdilmedi;

    /// <summary>Listede sol kenar rengini belirleyen CSS sınıfı.</summary>
    public string DurumCss => Durum switch
    {
        OgrenciOdevDurumu.Notlandirildi => "durum-notlu",
        OgrenciOdevDurumu.IadeEdildi => "durum-gecikti",
        OgrenciOdevDurumu.TeslimEdildi => "durum-teslim",
        OgrenciOdevDurumu.SuresiDoldu => "durum-kacti",
        _ => Odev.SuresiDolduMu ? "durum-gecikti" : "durum-bekliyor"
    };

    /// <summary>
    /// Yeni teslim veya dosya değiştirme yapılabilir mi?
    /// İade edilen teslim, süre dolmuş olsa bile yeniden yüklenebilir.
    /// </summary>
    public bool YuklemeYapilabilir =>
        Teslim?.Durum == TeslimDurumu.IadeEdildi
        || (Teslim?.Durum != TeslimDurumu.Notlandirildi && (!Odev.SuresiDolduMu || Odev.GecTeslimeIzin));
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

/// <summary>Notlarım sayfasında bir dersin satırları ve ortalaması.</summary>
public class DersNotlariItem
{
    public Ders Ders { get; set; } = null!;
    public List<OgrenciOdevItem> Odevler { get; set; } = new();

    public IEnumerable<OgrenciOdevItem> Notlananlar => Odevler.Where(x => x.Durum == OgrenciOdevDurumu.Notlandirildi);
    public int ToplamPuan => Notlananlar.Sum(x => x.Teslim!.Puan ?? 0);
    public int ToplamMaks => Notlananlar.Sum(x => x.Odev.MaksPuan);

    /// <summary>
    /// Ödevlerin maksimum puanları farklı olabileceği için ortalama yüzde olarak hesaplanır:
    /// alınan puanlar toplamı / maksimum puanlar toplamı. Notlanan ödev yoksa null.
    /// </summary>
    public double? Ortalama => ToplamMaks == 0 ? null : ToplamPuan * 100.0 / ToplamMaks;
}

public class NotlarimViewModel
{
    public List<DersNotlariItem> Dersler { get; set; } = new();

    public int NotlananSayisi => Dersler.Sum(d => d.Notlananlar.Count());
    public int DegerlendirmeBekleyen => Dersler.Sum(d => d.Odevler.Count(x => x.Durum == OgrenciOdevDurumu.TeslimEdildi));

    /// <summary>Tüm derslerdeki notlu ödevler üzerinden genel yüzde ortalama.</summary>
    public double? GenelOrtalama
    {
        get
        {
            var maks = Dersler.Sum(d => d.ToplamMaks);
            return maks == 0 ? null : Dersler.Sum(d => d.ToplamPuan) * 100.0 / maks;
        }
    }
}
