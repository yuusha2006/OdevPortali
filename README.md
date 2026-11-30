# Ödev Dağıtım Portalı

Öğretmenlerin ödev yayınladığı, öğrencilerin dosyalarını yüklediği ve notlarını takip ettiği bir web uygulaması.
İnternet Programcılığı dersi proje ödevi (konu 8) olarak **ASP.NET Core MVC (.NET 8)** ile geliştirildi.

![Karşılama sayfası](docs/ekranlar/karsilama.jpg)

## İçindekiler

- [Özellikler](#özellikler)
- [Kullanılan teknolojiler](#kullanılan-teknolojiler)
- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Demo hesaplar](#demo-hesaplar)
- [Proje yapısı](#proje-yapısı)
- [Veritabanı tasarımı](#veritabanı-tasarımı)
- [İş paketleri](#iş-paketleri)
- [Ekran görüntüleri](#ekran-görüntüleri)

## Özellikler

Projede üç rol var. Admin ve Öğretmen **yönetim panelini**, Öğrenci **genel arayüzü** kullanır.

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Kullanıcıları yönetir: öğretmen hesabı açar, rol atar, hesabı aktif/pasif yapar. Bütün dersleri, ödevleri ve duyuruları yönetir. Siteye genel duyuru yayınlar. |
| **Öğretmen** | Yalnızca kendi derslerini yönetir. Ödev yayınlar (açıklama, ek dosya, teslim tarihi, kabul edilen dosya türleri, boyut sınırı, geç teslim izni). Teslimleri indirir, teslim etmeyen öğrencileri görür, puan ve geri bildirim verir. Eksik bir teslimi açıklamasıyla birlikte öğrenciye iade edebilir. Ders duyurusu yayınlar. |
| **Öğrenci** | Kayıt olur, öğretmenin verdiği ders koduyla derse katılır. Ödevlerini filtreler (bekleyen, teslim edilen, kaçırılan) ve kalan süreyi görür. Dosyasını sürükle-bırak ile yükler, not verilene kadar değiştirebilir. İade edilen teslimi düzeltip yeniden yükler. **Notlarım** sayfasında bütün notlarını, ders ortalamalarını ve genel ortalamasını görür. |

Bütün roller **Profilim** sayfasından adlarını güncelleyebilir ve mevcut şifrelerini doğrulayarak şifrelerini değiştirebilir. Yönetim panelinin genel bakış sayfasında ders başına teslim durumu ve teslimlerin dağılımı grafiklerle (Chart.js) gösterilir.

Piyasadaki örneklerden (Google Classroom, Moodle, Canvas) alınan özellikler:

- Ders koduyla derse katılma (Classroom'daki sınıf kodu gibi)
- Teslim etmeyen öğrenci listesi ve teslim oranı (Moodle)
- Geç teslim işareti ve isteğe bağlı geç teslim izni
- Dosya türü ve boyut sınırı
- Not verilene kadar teslimi yeniden yükleyebilme
- Teslimi iade etme ve öğrencinin düzeltip yeniden yüklemesi (Classroom'daki "Return")
- Teslim tarihine canlı geri sayım

### AJAX kullanılan yerler

| Ekran | İşlem |
|---|---|
| Admin → Teslimler | Değerlendirme penceresi. Notlandırma veya iade kararı, puan ve geri bildirim sayfa yenilenmeden kaydedilir, tablo ve "Notlanan" sayacı yerinde güncellenir. |
| Admin → Kullanıcılar | Yazdıkça filtrelenen canlı arama ve sayfa geçişi. Tablo ve sayfalama tek bir partial view olarak döner. |
| Admin → Genel bakış | Grafik verisi sayfa açıldıktan sonra JSON olarak çekilir (`Dashboard/Istatistik`) |
| Admin → Kullanıcılar | Hesabı aktif/pasif yapan anahtar |
| Öğrenci → Ödev detayı | İlerleme çubuklu dosya yükleme (`XMLHttpRequest` + `FormData`) |

Bütün AJAX istekleri anti-forgery token'ı `RequestVerificationToken` header'ı ile gönderir.

### Güvenlik

- Kimlik doğrulama Identity olmadan, **cookie tabanlı** kuruldu (`AddAuthentication().AddCookie()`). Login'de claim'ler (Id, ad, e-posta, rol) oluşturulur, "Beni hatırla" seçilirse kalıcı cookie verilir.
- Şifreler PBKDF2 ile hash'lenir (`PasswordHasher<T>`).
- Yetkilendirme rol politikalarıyla yapılır: `AdminPolicy`, `PanelPolicy`, `OgrenciPolicy`. Öğretmenin başka öğretmenin dersine erişimi controller'da ayrıca kontrol edilir.
- Yüklenen dosyalar `wwwroot` dışında (`App_Data/uploads`) GUID adlarla saklanır. URL ile doğrudan açılamaz, yalnızca yetki kontrolü yapan action'lar üzerinden indirilir. Dosya yolları path traversal'a karşı kontrol edilir.
- Bütün POST işlemlerinde `[ValidateAntiForgeryToken]` kullanılır.

### Sayfalama

Uzun listeler (Admin → Kullanıcılar, Ödevler, Teslimler) 10'ar kayıtlık sayfalara bölünür. Sayfalama veritabanında yapılır: generic repository'deki `GetPagedAsync` (içeride `ToPagedListAsync`) önce toplam kaydı sayar (`COUNT`), sonra yalnızca istenen sayfayı çeker (SQL Server'da `OFFSET ... FETCH NEXT`). Sonuç `PagedList<T>` olarak döner. Ortak `_Sayfalama` partial'ı sayfa linklerini mevcut filtreleri koruyarak üretir.

## Kullanılan teknolojiler

| Katman | Teknoloji |
|---|---|
| Platform | .NET 8, ASP.NET Core MVC |
| Veritabanı | Microsoft SQL Server Express, SSMS ile yönetim |
| ORM | Entity Framework Core 8, **Code-First** ve migration |
| Veri erişimi | Generic **Repository** + özel repository'ler + **Unit of Work** |
| Arayüz | **Bootstrap 5.3**, Bootstrap Icons, Onest yazı tipi, jQuery Validation |
| Geliştirme ortamı | Visual Studio 2022 (VS 2026 ile de açılır) |

## Kurulum ve çalıştırma

### Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server Express (`SQLEXPRESS` adlı instance)
- SQL Server Management Studio (SSMS), veritabanını incelemek için
- Visual Studio 2022 (isteğe bağlı)

### Visual Studio ile

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/yuusha2006/OdevPortali.git
   ```
2. `OdevPortali.sln` dosyasını açın.
3. **F5** ile çalıştırın.

Uygulama ilk açılışta bekleyen migration'ları uygular, `OdevPortaliDb` veritabanını oluşturur ve demo verileri ekler. Elle `Update-Database` çalıştırmanız gerekmez.

### Komut satırı ile

```bash
git clone https://github.com/yuusha2006/OdevPortali.git
cd OdevPortali
dotnet run --project OdevPortali
```

Tarayıcıda `http://localhost:5269` adresini açın.

### Migration komutları

`dotnet-ef` aracı projeye yerel araç olarak eklendi (`dotnet-tools.json`):

```bash
dotnet tool restore
dotnet ef migrations add YeniMigration --project OdevPortali -o Data/Migrations
dotnet ef database update --project OdevPortali
```

Visual Studio'da Package Manager Console'dan `Add-Migration` ve `Update-Database` komutları da kullanılabilir.

### Veritabanı bağlantısı ve SSMS

Bağlantı cümlesi `OdevPortali/appsettings.json` dosyasındadır:

```json
"DefaultConnection": "Server=.\\SQLEXPRESS;Database=OdevPortaliDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

Veritabanını SSMS ile görüntülemek için:

1. SSMS'i açın. **Server name** alanına `.\SQLEXPRESS` (veya `localhost\SQLEXPRESS`) yazın.
2. **Authentication** olarak *Windows Authentication* seçin. **Trust server certificate** kutusunu işaretleyip **Connect** deyin.
3. *Databases → OdevPortaliDb → Tables* altında projenin tabloları görünür. Tabloların yapısını görmek için *Database Diagrams → New Database Diagram* menüsünü kullanabilirsiniz.

SQL Server'ınızın instance adı farklıysa (ör. varsayılan instance için `.` veya `localhost`) bağlantı cümlesindeki `Server=` kısmını değiştirin.

## Demo hesaplar

Veritabanı boşsa uygulama aşağıdaki hesapları oluşturur. Bilgiler `appsettings.Development.json` dosyasındaki `Seed` bölümünden okunur.

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `admin@odevportali.test` | `Demo123!` |
| Öğretmen | `ogretmen@odevportali.test` | `Demo123!` |
| Öğrenci | `ogrenci@odevportali.test` | `Demo123!` |

Bunlara ek olarak `BSM301 - İnternet Programcılığı` dersi, bu derse kayıtlı demo öğrenci, örnek bir ödev ve bir duyuru oluşturulur.

Tanıtım için ayrıca zengin örnek veri eklenir (`Data/DemoVeriSeeder.cs`, yalnızca bir kez çalışır):

- İkinci öğretmen `ayse.kaya@odevportali.test` ve 10 öğrenci (ör. `elif.yilmaz@odevportali.test`, `kaan.aslan@odevportali.test`). Şifreleri yukarıdakiyle aynıdır.
- İki ders daha: `BSM302 - Veritabanı Yönetim Sistemleri` ve `BSM205 - Nesneye Dayalı Programlama`
- Süresi dolmuş ve açık ödevler; zamanında, geç, notlandırılmış ve iade edilmiş teslimler. Her teslimin indirilebilir örnek bir PDF dosyası vardır.

## Proje yapısı

```
OdevPortali/
├── Areas/Admin/                  Yönetim paneli (Admin + Öğretmen)
│   ├── Controllers/              AdminBase, Dashboard, Ders, Odev, Teslim, Duyuru, Kullanici
│   └── Views/                    _AdminLayout ve sayfalar
├── Controllers/                  Genel arayüz: Home, Account, Ogrenci
├── Data/
│   ├── AppDbContext.cs           DbSet'ler ve Fluent API ayarları
│   ├── DbSeeder.cs               Migration uygulama ve demo veriler
│   └── Migrations/
├── Extensions/                   ClaimsPrincipal yardımcıları
├── Models/
│   ├── PagedList.cs              Sayfalama sonucu (kayıtlar + sayfa bilgisi)
│   ├── Entities/                 AppUser, Course, Enrollment, Assignment, Submission, Announcement
│   └── ViewModels/               Form ve ekran modelleri
├── Repositories/
│   ├── Abstract/                 IRepository<T>, IUserRepository, ICourseRepository, IAssignmentRepository, ISubmissionRepository, IUnitOfWork
│   ├── Concrete/                 Repository<T>, UserRepository, CourseRepository, AssignmentRepository, SubmissionRepository, UnitOfWork
│   └── PagingExtensions.cs       IQueryable için ToPagedListAsync
├── Services/                     DosyaService (yükleme, silme, yol güvenliği)
├── Views/                        Genel arayüz sayfaları
└── wwwroot/                      CSS, JS (AJAX yardımcıları), kütüphaneler
```

Controller'lar `DbContext`'i doğrudan kullanmaz. Bütün veri erişimi `IUnitOfWork` üzerinden yapılır ve kayıt `SaveAsync()` ile tek noktadan yapılır.

## Veritabanı tasarımı

```mermaid
erDiagram
    Kullanici ||--o{ Ders : "öğretmeni"
    Kullanici ||--o{ DersKayit : "öğrencisi"
    Ders ||--o{ DersKayit : ""
    Ders ||--o{ Odev : ""
    Odev ||--o{ Teslim : ""
    Kullanici ||--o{ Teslim : "teslim eden"
    Ders |o--o{ Duyuru : ""
    Kullanici ||--o{ Duyuru : "yazar"

    Kullanici {
        int Id PK
        string AdSoyad
        string Email UK
        string SifreHash
        int Rol "Admin / Ogretmen / Ogrenci"
        string OgrenciNo UK
        bool AktifMi
    }
    Ders {
        int Id PK
        string Kod UK
        string Ad
        string Aciklama
        bool AktifMi
        int OgretmenId FK
    }
    DersKayit {
        int Id PK
        int DersId FK
        int OgrenciId FK
    }
    Odev {
        int Id PK
        int DersId FK
        string Baslik
        string Aciklama
        string EkDosyaYolu
        datetime TeslimTarihi
        int MaksPuan
        bool GecTeslimeIzin
        string IzinliUzantilar
        int MaksDosyaBoyutuMB
    }
    Teslim {
        int Id PK
        int OdevId FK
        int OgrenciId FK
        string DosyaYolu
        string OrijinalDosyaAdi
        datetime TeslimTarihi
        bool GecTeslimMi
        int Puan
        string GeriBildirim
        int Durum "Bekliyor / Notlandirildi / IadeEdildi"
    }
    Duyuru {
        int Id PK
        int DersId FK "null ise genel duyuru"
        int YazarId FK
        string Baslik
        string Icerik
    }
```

Diyagram veritabanındaki tablo ve sütun adlarını gösterir. Koddaki sınıf ve özellik adları İngilizcedir; `AppDbContext` içinde Fluent API (`ToTable`, `HasColumnName`) ile Türkçe tablo ve sütunlara eşlenir:

| Sınıf | Tablo | Örnek eşleme |
|---|---|---|
| `AppUser` | `Kullanicilar` | `FullName` → `AdSoyad`, `Role` → `Rol` |
| `Course` | `Dersler` | `Code` → `Kod`, `TeacherId` → `OgretmenId` |
| `Enrollment` | `DersKayitlari` | `CourseId` → `DersId`, `StudentId` → `OgrenciId` |
| `Assignment` | `Odevler` | `Title` → `Baslik`, `DueDate` → `TeslimTarihi` |
| `Submission` | `Teslimler` | `SubmittedAt` → `TeslimTarihi`, `Score` → `Puan`, `Status` → `Durum` |
| `Announcement` | `Duyurular` | `Title` → `Baslik`, `AuthorId` → `YazarId` |

Önemli kısıtlar:

- `Kullanici.Email` ve `Ders.Kod` benzersizdir. `OgrenciNo` boş değilse benzersizdir (filtreli index).
- `(DersId, OgrenciId)` ve `(OdevId, OgrenciId)` ikilileri benzersizdir. Bir öğrenci bir derse bir kez kaydolur, bir ödeve tek teslim kaydı olur. Yeniden yükleme mevcut kaydı günceller.
- SQL Server'daki çoklu cascade yolu hatasını önlemek için kullanıcıya bağlı ilişkilerde `Restrict`, ders ve ödev altındaki kayıtlarda `Cascade` kullanılır.

## İş paketleri

| İş paketi | Projedeki karşılığı |
|---|---|
| Veritabanının tasarımı | `Models/Entities`, `Data/AppDbContext.cs` (Fluent API), yukarıdaki ER diyagramı |
| Model ve ViewModel'lerin oluşturulması | `Models/Entities`, `Models/ViewModels` |
| Veritabanı bağlantısı ve migration | `appsettings.json`, `Data/Migrations`, `DbSeeder` |
| Repository yapısının oluşturulması | `Repositories/Abstract`, `Repositories/Concrete`, `Program.cs` içindeki DI kayıtları |
| Yönetici (Admin) panelin tasarımı | `Areas/Admin/Views/Shared/_AdminLayout.cshtml` |
| Cookie bazlı oturum açma ve yetkilendirme | `Program.cs` (cookie ve politikalar), `AccountController` (giriş, kayıt, profil ve şifre değiştirme) |
| Yönetici sayfalarının kodlanması | `Areas/Admin/Controllers` altındaki 6 controller, listelerde sayfalama |
| En az bir bölümde AJAX | Notlandırma, canlı arama, aktif/pasif yapma, dosya yükleme, genel bakış grafikleri |
| Kodların GitHub'a yüklenmesi | Bu depo |

## Ekran görüntüleri

**Öğrenci ana sayfası:** sıradaki teslim, yaklaşan ödevler ve son notlar

![Öğrenci ana sayfası](docs/ekranlar/ogrenci-ana-sayfa.jpg)

**Ödev teslimi:** canlı geri sayım ve sürükle-bırak dosya alanı

![Ödev teslimi](docs/ekranlar/ogrenci-teslim.jpg)

**Not ve geri bildirim**

![Not ve geri bildirim](docs/ekranlar/ogrenci-not.jpg)

**Yönetim paneli: genel bakış**

![Yönetim paneli](docs/ekranlar/admin-genel-bakis.jpg)

**Yönetim paneli: bir ödevin teslimleri ve AJAX notlandırma**

![Teslimler](docs/ekranlar/admin-teslimler.jpg)
