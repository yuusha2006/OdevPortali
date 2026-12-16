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

Projede üç sistem rolü var. Admin ve Öğretmen **yönetim panelini**, Öğrenci **genel arayüzü** kullanır. Admin, **Roller ve yetkiler** sayfasından yeni roller (ör. "Asistan") oluşturup her role hangi panel sayfalarını kullanabileceğini yetki kutucuklarıyla verebilir.

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Kullanıcıları yönetir: öğretmen hesabı açar, rol atar, hesabı aktif/pasif yapar. Rolleri ve rollerin yetkilerini yönetir. Bütün dersleri, ödevleri ve duyuruları yönetir. Siteye genel duyuru yayınlar. |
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

### Canlı bildirimler (SignalR)

Giriş yapan her kullanıcının tarayıcısı `/hubs/bildirim` adresindeki `BildirimHub`'a WebSocket ile bağlanır (`wwwroot/js/canli.js`). Controller'lar `IBildirimService` üzerinden bildirim gönderir. Her bildirim önce `Bildirimler` tablosuna kaydedilir, sonra o an bağlı alıcılara anında iletilir.

| Olay | Kim görür | Ne olur |
|---|---|---|
| Öğrenci ödev yükledi | Dersin öğretmeni ve bütün dersleri değerlendirenler | Panelde anlık bildirim; açık olan teslim sayfasında "yenile" uyarısı |
| Not verildi / iade edildi | Öğrenci | Anlık bildirim; açık olan ödev sayfasında "yenile" uyarısı |
| Duyuru yayınlandı | Derse kayıtlı öğrenciler (genel duyuruda bütün öğrenciler) | Anlık bildirim |
| Sayılar değişti | Panel kullanıcıları | Genel bakıştaki sayaçlar, son teslimler ve grafikler sayfa yenilenmeden güncellenir |
| Biri bağlandı / ayrıldı | Panel kullanıcıları | Üst bardaki "N çevrimiçi" göstergesi güncellenir |

Kullanıcı çevrimdışıyken gelen bildirimler **Bildirimlerim** sayfasında listelenir. Menüdeki zil simgesi okunmamış bildirim sayısını gösterir (`BildirimRozeti` ViewComponent'i).

### Güvenlik

- Üyelik sistemi **ASP.NET Core Identity** ile kuruldu (`AddIdentity<AppUser, AppRole>()`). Kullanıcı ve şifre işlemleri `UserManager`, giriş ve çıkış `SignInManager` ile yapılır. Oturum **cookie tabanlıdır** (`ConfigureApplicationCookie`); "Beni hatırla" seçilirse kalıcı cookie verilir.
- Şifreler PBKDF2 + tuz ile hash'lenir. 5 hatalı denemede hesap 5 dakika kilitlenir. Identity hata mesajları Türkçedir (`TurkceIdentityHatalari`).
- Yönetim paneli **yetki tabanlı** korunur. Her yetki (ör. `Ders.Yonet`, `Teslim.Notlandir`) için aynı adda bir politika vardır. Rollerin yetkileri `AspNetRoleClaims` tablosunda tutulur ve girişte cookie'ye claim olarak yazılır. Admin bütün yetkilere sahiptir. Öğrenci sayfaları `OgrenciPolicy` ile role göre korunur.
- Öğretmen yalnızca kendi derslerini görür. "Tüm derslere erişim" yetkisi olmayan kullanıcı başka öğretmenin dersine erişemez; bu controller'da ayrıca kontrol edilir.
- Açık oturumlar 1 dakikada bir SecurityStamp ile doğrulanır. Rol yetkileri değişince claim'ler kendiliğinden yenilenir, pasif yapılan kullanıcının oturumu kapanır.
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
| Üyelik | **ASP.NET Core Identity** (kullanıcı, rol, rol yetkileri), cookie tabanlı oturum |
| Gerçek zamanlı | **SignalR** (sunucu `Microsoft.AspNetCore.SignalR`, istemci `@microsoft/signalr`) |
| Arayüz | **Bootstrap 5.3**, Bootstrap Icons, Onest yazı tipi, jQuery Validation, Chart.js |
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

Projedeki migration'lar (sırasıyla uygulanır, SSMS'te `__EFMigrationsHistory` tablosunda görünür):

| Migration | Ne yapar |
|---|---|
| `Initial` | Kullanıcı, ders, ders kaydı, ödev, teslim ve duyuru tabloları |
| `IdentityGecisi` | Kullanıcıları Identity tablolarına (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` ...) taşır. Mevcut kullanıcılar, şifre hash'leri ve roller veri kaybı olmadan aktarılır. |
| `RolYetkileri` | Öğretmen rolünün varsayılan yetkilerini `AspNetRoleClaims` tablosuna ekler |
| `Bildirimler` | Bildirim geçmişi için `Bildirimler` tablosu |

Bir migration'ı geri almak için önceki migration'ın adı verilir (ör. `dotnet ef database update RolYetkileri`); `Down` metodu çalışır.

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
├── Areas/Admin/                  Yönetim paneli (yetkiye göre)
│   ├── Controllers/              AdminBase, Dashboard, Ders, Odev, Teslim, Duyuru, Kullanici, Rol
│   └── Views/                    _AdminLayout ve sayfalar
├── Controllers/                  Genel arayüz: Home, Account, Ogrenci, Bildirim
├── Data/
│   ├── AppDbContext.cs           IdentityDbContext, DbSet'ler ve Fluent API ayarları
│   ├── DbSeeder.cs               Migration uygulama ve demo veriler (UserManager ile)
│   └── Migrations/               Initial, IdentityGecisi, RolYetkileri, Bildirimler
├── Extensions/                   ClaimsPrincipal yardımcıları (GetUserId, YetkisiVar)
├── Hubs/                         BildirimHub (SignalR)
├── Models/
│   ├── PagedList.cs              Sayfalama sonucu (kayıtlar + sayfa bilgisi)
│   ├── Yetkiler.cs               Panel yetkilerinin listesi
│   ├── Entities/                 AppUser, AppRole, AppUserRole, Course, Enrollment, Assignment, Submission, Announcement, Notification
│   └── ViewModels/               Form ve ekran modelleri
├── Repositories/
│   ├── Abstract/                 IRepository<T>, IUserRepository, ICourseRepository, IAssignmentRepository, ISubmissionRepository, IUnitOfWork
│   ├── Concrete/                 Repository<T>, UserRepository, CourseRepository, AssignmentRepository, SubmissionRepository, UnitOfWork
│   └── PagingExtensions.cs       IQueryable için ToPagedListAsync
├── Services/                     DosyaService, BildirimService, AppClaimsPrincipalFactory, TurkceIdentityHatalari
├── ViewComponents/               BildirimRozeti (okunmamış bildirim sayısı)
├── Views/                        Genel arayüz sayfaları
└── wwwroot/                      CSS, JS (AJAX yardımcıları, canli.js), kütüphaneler
```

Controller'lar `DbContext`'i doğrudan kullanmaz. Veri erişimi `IUnitOfWork` üzerinden yapılır ve kayıt `SaveAsync()` ile tek noktadan yapılır. Kullanıcı oluşturma, şifre ve rol değiştirme gibi işlemler ise Identity'nin `UserManager` / `RoleManager` sınıflarıyla yapılır (hash, normalize alanlar ve SecurityStamp onların işidir).

## Veritabanı tasarımı

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : ""
    AspNetRoles ||--o{ AspNetUserRoles : ""
    AspNetRoles ||--o{ AspNetRoleClaims : "yetkileri"
    AspNetUsers ||--o{ Ders : "öğretmeni"
    AspNetUsers ||--o{ DersKayit : "öğrencisi"
    Ders ||--o{ DersKayit : ""
    Ders ||--o{ Odev : ""
    Odev ||--o{ Teslim : ""
    AspNetUsers ||--o{ Teslim : "teslim eden"
    Ders |o--o{ Duyuru : ""
    AspNetUsers ||--o{ Duyuru : "yazar"
    AspNetUsers ||--o{ Bildirim : "alıcı"

    AspNetUsers {
        int Id PK
        string UserName UK "e-posta"
        string Email
        string PasswordHash
        string SecurityStamp
        int AccessFailedCount "kilitlenme için"
        string AdSoyad
        string OgrenciNo UK
        bool AktifMi
    }
    AspNetRoles {
        int Id PK "1 Admin, 2 Teacher, 3 Student"
        string Name UK
        string Aciklama
    }
    AspNetUserRoles {
        int UserId PK, FK
        int RoleId PK, FK
    }
    AspNetRoleClaims {
        int Id PK
        int RoleId FK
        string ClaimType "Yetki"
        string ClaimValue "ör. Ders.Yonet"
    }
    Bildirim {
        int Id PK
        int KullaniciId FK
        string Tur
        string Mesaj
        string Baglanti
        bool OkunduMu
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
| `AppUser` | `AspNetUsers` | `FullName` → `AdSoyad`, `StudentNumber` → `OgrenciNo` (Identity sütunları İngilizce kalır) |
| `AppRole` | `AspNetRoles` | `Description` → `Aciklama` |
| `Notification` | `Bildirimler` | `UserId` → `KullaniciId`, `Message` → `Mesaj`, `IsRead` → `OkunduMu` |
| `Course` | `Dersler` | `Code` → `Kod`, `TeacherId` → `OgretmenId` |
| `Enrollment` | `DersKayitlari` | `CourseId` → `DersId`, `StudentId` → `OgrenciId` |
| `Assignment` | `Odevler` | `Title` → `Baslik`, `DueDate` → `TeslimTarihi` |
| `Submission` | `Teslimler` | `SubmittedAt` → `TeslimTarihi`, `Score` → `Puan`, `Status` → `Durum` |
| `Announcement` | `Duyurular` | `Title` → `Baslik`, `AuthorId` → `YazarId` |

Önemli kısıtlar:

- Kullanıcı adı (e-posta) ve `Ders.Kod` benzersizdir; e-posta tekrarını ayrıca Identity engeller (`RequireUniqueEmail`). `OgrenciNo` boş değilse benzersizdir (filtreli index).
- `(DersId, OgrenciId)` ve `(OdevId, OgrenciId)` ikilileri benzersizdir. Bir öğrenci bir derse bir kez kaydolur, bir ödeve tek teslim kaydı olur. Yeniden yükleme mevcut kaydı günceller.
- SQL Server'daki çoklu cascade yolu hatasını önlemek için kullanıcıya bağlı ilişkilerde `Restrict`, ders ve ödev altındaki kayıtlarda `Cascade` kullanılır.

## İş paketleri

| İş paketi | Dönem | Projedeki karşılığı |
|---|---|---|
| Veritabanının tasarımı | Vize | `Models/Entities`, `Data/AppDbContext.cs` (Fluent API), yukarıdaki ER diyagramı |
| Model ve ViewModel'lerin oluşturulması | Vize | `Models/Entities`, `Models/ViewModels` |
| Veritabanı bağlantısı ve migration | Vize | `appsettings.json`, `Data/Migrations` (4 migration), `DbSeeder` |
| Repository yapısının oluşturulması | Vize | `Repositories/Abstract`, `Repositories/Concrete`, `Program.cs` içindeki DI kayıtları |
| Yönetici (Admin) panelin tasarımı | Vize | `Areas/Admin/Views/Shared/_AdminLayout.cshtml` |
| Cookie bazlı oturum açma ve yetkilendirme | Vize | `Program.cs` (`ConfigureApplicationCookie` ve politikalar), `AccountController` |
| Yönetici sayfalarının kodlanması | Vize | `Areas/Admin/Controllers` altındaki controller'lar, listelerde sayfalama |
| En az bir bölümde AJAX | Vize | Notlandırma, canlı arama, aktif/pasif yapma, dosya yükleme, genel bakış grafikleri |
| Kullanıcı arayüzünün tasarımı | Final | `Views/Shared/_Layout.cshtml`, `wwwroot/css/site.css`; mobil uyumlu |
| Kullanıcı sayfalarının kodlanması | Final | `HomeController`, `OgrenciController` (Ödevlerim, Derslerim, Notlarım, ödev teslimi), `BildirimController`, Profil |
| Yönetici panelinde SignalR kullanımı | Final | `Hubs/BildirimHub.cs`, `Services/BildirimService.cs`, `wwwroot/js/canli.js`; canlı sayaçlar, yeni teslim bildirimi, çevrimiçi kullanıcılar |
| ASP.NET Identity üyelik sistemi | Final | `AppUser : IdentityUser<int>`, `AppDbContext : IdentityDbContext`, `UserManager` / `SignInManager`, `IdentityGecisi` migration'ı |
| Rol (yetki) yönetimi | Final | `Areas/Admin/Controllers/RolController.cs`, `Models/Yetkiler.cs`, `AspNetRoleClaims`, yetki politikaları |
| Kodların GitHub'a yüklenmesi ve güncellenmesi | Vize + Final | Bu depo |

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
