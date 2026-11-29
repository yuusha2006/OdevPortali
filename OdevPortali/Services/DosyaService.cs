namespace OdevPortali.Services;

public class DosyaService : IDosyaService
{
    private readonly string _kok;

    public DosyaService(IWebHostEnvironment env)
    {
        // GetFullPath: TamYol'daki karşılaştırma için kök de aynı biçimde (normalize) tutulur
        _kok = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "uploads"));
        Directory.CreateDirectory(_kok);
    }

    public async Task<string> KaydetAsync(IFormFile dosya, string klasor)
    {
        var hedefKlasor = Path.Combine(_kok, klasor);
        Directory.CreateDirectory(hedefKlasor);

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        var yeniAd = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(hedefKlasor, yeniAd);

        await using var stream = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(stream);

        return $"{klasor}/{yeniAd}";
    }

    public void Sil(string? goreliYol)
    {
        var yol = goreliYol is null ? null : TamYol(goreliYol);
        if (yol is not null && File.Exists(yol)) File.Delete(yol);
    }

    public string? TamYol(string goreliYol)
    {
        var tam = Path.GetFullPath(Path.Combine(_kok, goreliYol));
        // Path traversal koruması: yol, uploads klasörünün İÇİNDE olmalı ("uploads2" gibi komşu klasörler de reddedilir)
        return tam.StartsWith(_kok + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? tam : null;
    }

    public bool UzantiGecerli(string dosyaAdi, string izinliUzantilar)
    {
        var uzanti = Path.GetExtension(dosyaAdi).ToLowerInvariant();
        return izinliUzantilar
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(u => u.ToLowerInvariant() == uzanti);
    }
}
