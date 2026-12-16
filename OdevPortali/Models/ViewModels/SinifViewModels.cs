using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.ViewModels;

/// <summary>Sınıf ekleme/düzenleme formu.</summary>
public class SinifFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Sınıf adı zorunludur.")]
    [StringLength(60, ErrorMessage = "Sınıf adı en fazla 60 karakter olabilir.")]
    [Display(Name = "Sınıf adı")]
    public string Ad { get; set; } = "";

    [StringLength(200)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }
}

/// <summary>Sınıflar listesindeki bir satır.</summary>
public class SinifListeItem
{
    public int Id { get; set; }
    public string Ad { get; set; } = null!;
    public string? Aciklama { get; set; }
    public int OgrenciSayisi { get; set; }
    public List<string> Dersler { get; set; } = new();
}

/// <summary>Bir sınıfın öğrencileri ve sınıfa açık dersler.</summary>
public class SinifDetayViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = null!;
    public string? Aciklama { get; set; }
    public List<(int Id, string AdSoyad, string? OgrenciNo, string Email, bool Aktif)> Ogrenciler { get; set; } = new();
    public List<(string Kod, string Ad, string Ogretmen)> Dersler { get; set; } = new();
}
