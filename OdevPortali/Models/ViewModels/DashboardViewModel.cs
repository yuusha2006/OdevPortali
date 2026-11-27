namespace OdevPortali.Models.ViewModels;

public class DashboardViewModel
{
    public int ToplamOgrenci { get; set; }
    public int ToplamOgretmen { get; set; }
    public int ToplamDers { get; set; }
    public int ToplamOdev { get; set; }
    public int BekleyenTeslim { get; set; }
    public int GecTeslim { get; set; }
    public List<SonTeslimItem> SonTeslimler { get; set; } = new();
}

public class SonTeslimItem
{
    public int TeslimId { get; set; }
    public string OgrenciAdi { get; set; } = null!;
    public string OdevBaslik { get; set; } = null!;
    public string DersAdi { get; set; } = null!;
    public DateTime TeslimTarihi { get; set; }
    public bool GecMi { get; set; }
}
