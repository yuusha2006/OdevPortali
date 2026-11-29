namespace OdevPortali.Models;

/// <summary>Sayfalama bilgisi; _Sayfalama partial'ı listenin tipini bilmeden bunu kullanır.</summary>
public interface ISayfaBilgisi
{
    int Sayfa { get; }
    int SayfaBoyutu { get; }
    int ToplamKayit { get; }
    int ToplamSayfa { get; }
    bool OncekiVar { get; }
    bool SonrakiVar { get; }
}

/// <summary>
/// Bir sayfalık kayıt + sayfalama bilgisi. List&lt;T&gt;'den türediği için view'larda normal liste gibi dönülebilir.
/// </summary>
public class SayfaliListe<T> : List<T>, ISayfaBilgisi
{
    public int Sayfa { get; }
    public int SayfaBoyutu { get; }
    public int ToplamKayit { get; }
    public int ToplamSayfa => Math.Max(1, (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu));
    public bool OncekiVar => Sayfa > 1;
    public bool SonrakiVar => Sayfa < ToplamSayfa;

    public SayfaliListe(IEnumerable<T> ogeler, int sayfa, int sayfaBoyutu, int toplamKayit) : base(ogeler)
    {
        Sayfa = sayfa;
        SayfaBoyutu = sayfaBoyutu;
        ToplamKayit = toplamKayit;
    }
}
