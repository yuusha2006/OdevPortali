using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;
using OdevPortali.Repositories.Concrete;
using OdevPortali.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC ----------
builder.Services.AddControllersWithViews();

// ---------- Veritabanı (SQL Server, Code-First) ----------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- Repository + Unit of Work ----------
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
builder.Services.AddScoped<ISubmissionRepository, SubmissionRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Dosya yükleme servisi
builder.Services.AddSingleton<IDosyaService, DosyaService>();

// ---------- SignalR (canlı bildirimler) ----------
builder.Services.AddSignalR();
builder.Services.AddScoped<IBildirimService, BildirimService>();

// AJAX isteklerinde anti-forgery token header ile gönderilir
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");

// ---------- ASP.NET Core Identity ----------
// UserManager (kullanıcı/şifre), RoleManager (roller) ve SignInManager (giriş/çıkış) servislerini ekler.
// Kullanıcılar AspNetUsers, roller AspNetRoles tablosunda; şifreler PBKDF2 + tuz ile hash'lenir.
builder.Services
    .AddIdentity<AppUser, AppRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        // 5 hatalı denemede hesap 5 dakika kilitlenir (kaba kuvvet saldırısına karşı)
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

// Rol değişikliği veya pasifleştirme açık oturumlara en geç 1 dakikada yansısın (SecurityStamp kontrolü)
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

// ---------- Oturum cookie'si (Identity'nin cookie'si, ayarları bizde) ----------
builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "OdevPortali.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;
    });

// ---------- Yetkilendirme politikaları ----------
builder.Services.AddAuthorization(options =>
{
    // Öğrenci arayüzü role göre korunur
    options.AddPolicy("OgrenciPolicy", p => p.RequireRole(nameof(Role.Student)));

    // Yönetim paneli yetkiye göre korunur: her yetki için aynı adda bir politika.
    // Admin her zaman geçer; diğer roller için rolüne verilen "Yetki" claim'i aranır (AspNetRoleClaims).
    foreach (var yetki in Yetkiler.Tumu)
        options.AddPolicy(yetki.Kod, p => p.RequireAssertion(c =>
            c.User.IsInRole(nameof(Role.Admin)) || c.User.HasClaim(Yetkiler.ClaimTuru, yetki.Kod)));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Tarih/sayı biçimleri Türkçe (ör. "04 Aralık Cuma")
var trKultur = new System.Globalization.CultureInfo("tr-TR");
app.UseRequestLocalization(new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(trKultur),
    SupportedCultures = new[] { trKultur },
    SupportedUICultures = new[] { trKultur }
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Admin area rotası (default rotadan önce olmalı)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// SignalR hub adresi: tarayıcıdaki canli.js buraya bağlanır
app.MapHub<OdevPortali.Hubs.BildirimHub>("/hubs/bildirim");

// Migration + demo veriler
await DbSeeder.SeedAsync(app.Services);

app.Run();
