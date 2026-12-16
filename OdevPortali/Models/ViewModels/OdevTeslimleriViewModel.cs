using OdevPortali.Models.Entities;

namespace OdevPortali.Models.ViewModels;

/// <summary>
/// Bir ödevin teslim durumu, sınıf sınıf (teslim etmeyenler dahil). Öğretmen ödevin verildiği sınıflardan
/// birini seçer ve yalnızca o sınıfın öğrencilerini görür.
/// </summary>
public class OdevTeslimleriViewModel
{
    public Assignment Odev { get; set; } = null!;
    public List<TeslimSatiri> Satirlar { get; set; } = new();

    /// <summary>Ödevin verildiği sınıflar: (Id, ad, öğrenci sayısı).</summary>
    public List<(int Id, string Ad, int OgrenciSayisi)> Siniflar { get; set; } = new();

    /// <summary>Seçili sınıf; null ise ödevin bütün sınıfları birlikte listelenir.</summary>
    public int? SeciliSinifId { get; set; }

    public int TeslimEden => Satirlar.Count(s => s.Teslim is not null);
    public int TeslimEtmeyen => Satirlar.Count(s => s.Teslim is null);
    public int Notlanan => Satirlar.Count(s => s.Teslim?.Status == SubmissionStatus.Graded);
}

public class TeslimSatiri
{
    public int OgrenciId { get; set; }
    public string AdSoyad { get; set; } = null!;
    public string? OgrenciNo { get; set; }
    public string SinifAdi { get; set; } = "";
    public Submission? Teslim { get; set; }
}
