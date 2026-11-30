using OdevPortali.Models.Entities;

namespace OdevPortali.Models.ViewModels;

/// <summary>Bir ödevin tüm kayıtlı öğrencilere göre teslim durumu (teslim etmeyenler dahil).</summary>
public class OdevTeslimleriViewModel
{
    public Assignment Odev { get; set; } = null!;
    public List<TeslimSatiri> Satirlar { get; set; } = new();

    public int TeslimEden => Satirlar.Count(s => s.Teslim is not null);
    public int TeslimEtmeyen => Satirlar.Count(s => s.Teslim is null);
    public int Notlanan => Satirlar.Count(s => s.Teslim?.Status == SubmissionStatus.Graded);
}

public class TeslimSatiri
{
    public int OgrenciId { get; set; }
    public string AdSoyad { get; set; } = null!;
    public string? OgrenciNo { get; set; }
    public Submission? Teslim { get; set; }
}
