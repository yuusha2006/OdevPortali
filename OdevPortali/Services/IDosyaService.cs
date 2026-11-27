namespace OdevPortali.Services;

/// <summary>
/// Yüklenen dosyaları wwwroot DIŞINDA (App_Data/uploads) saklar.
/// Böylece dosyalara URL ile doğrudan erişilemez; yalnızca yetki kontrolü
/// yapan controller action'ları üzerinden indirilebilir.
/// </summary>
public interface IDosyaService
{
    /// <returns>App_Data/uploads altına göre göreli yol (ör: "teslimler/abc.pdf")</returns>
    Task<string> KaydetAsync(IFormFile dosya, string klasor);
    void Sil(string? goreliYol);
    string? TamYol(string goreliYol);
    bool UzantiGecerli(string dosyaAdi, string izinliUzantilar);
}
