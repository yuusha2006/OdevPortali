using Microsoft.EntityFrameworkCore;
using OdevPortali.Models.Entities;

namespace OdevPortali.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Ders> Dersler => Set<Ders>();
    public DbSet<DersKayit> DersKayitlari => Set<DersKayit>();
    public DbSet<Odev> Odevler => Set<Odev>();
    public DbSet<Teslim> Teslimler => Set<Teslim>();
    public DbSet<Duyuru> Duyurular => Set<Duyuru>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---------- Kullanici ----------
        modelBuilder.Entity<Kullanici>(e =>
        {
            e.ToTable("Kullanicilar");
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.OgrenciNo).IsUnique().HasFilter("[OgrenciNo] IS NOT NULL");
            e.Property(x => x.Rol).HasConversion<int>();
        });

        // ---------- Ders ----------
        modelBuilder.Entity<Ders>(e =>
        {
            e.ToTable("Dersler");
            e.HasIndex(x => x.Kod).IsUnique();
            e.HasOne(x => x.Ogretmen)
             .WithMany(k => k.VerdigiDersler)
             .HasForeignKey(x => x.OgretmenId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- DersKayit (çoka-çok) ----------
        modelBuilder.Entity<DersKayit>(e =>
        {
            e.ToTable("DersKayitlari");
            e.HasIndex(x => new { x.DersId, x.OgrenciId }).IsUnique();
            e.HasOne(x => x.Ders)
             .WithMany(d => d.Kayitlar)
             .HasForeignKey(x => x.DersId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Ogrenci)
             .WithMany(k => k.DersKayitlari)
             .HasForeignKey(x => x.OgrenciId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Odev ----------
        modelBuilder.Entity<Odev>(e =>
        {
            e.ToTable("Odevler");
            e.Ignore(x => x.SuresiDolduMu);
            e.HasOne(x => x.Ders)
             .WithMany(d => d.Odevler)
             .HasForeignKey(x => x.DersId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- Teslim ----------
        modelBuilder.Entity<Teslim>(e =>
        {
            e.ToTable("Teslimler");
            // Bir öğrenci bir ödeve yalnızca bir teslim kaydına sahip olur (yeniden yükleme = güncelleme)
            e.HasIndex(x => new { x.OdevId, x.OgrenciId }).IsUnique();
            e.Property(x => x.Durum).HasConversion<int>();
            e.HasOne(x => x.Odev)
             .WithMany(o => o.Teslimler)
             .HasForeignKey(x => x.OdevId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Ogrenci)
             .WithMany(k => k.Teslimler)
             .HasForeignKey(x => x.OgrenciId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Duyuru ----------
        modelBuilder.Entity<Duyuru>(e =>
        {
            e.ToTable("Duyurular");
            e.HasOne(x => x.Ders)
             .WithMany(d => d.Duyurular)
             .HasForeignKey(x => x.DersId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Yazar)
             .WithMany(k => k.Duyurular)
             .HasForeignKey(x => x.YazarId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
