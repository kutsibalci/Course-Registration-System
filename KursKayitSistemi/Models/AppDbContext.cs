using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Egitmen> Egitmenler => Set<Egitmen>();
    public DbSet<Kurs> Kurslar => Set<Kurs>();
    public DbSet<Ogrenci> Ogrenciler => Set<Ogrenci>();
    public DbSet<Basvuru> Basvurular => Set<Basvuru>();
    public DbSet<Yonetici> Yoneticiler => Set<Yonetici>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Ogrenci>(e =>
        {
            // The application also checks for duplicates before inserting, but two
            // concurrent registrations can both pass that check; only the database can
            // settle it. Same reasoning for the instructor and course name indexes below.
            e.HasIndex(o => o.OgrenciNo).IsUnique();
            e.HasIndex(o => o.Email).IsUnique();
        });

        modelBuilder.Entity<Yonetici>(e =>
        {
            e.HasIndex(y => y.KullaniciAdi).IsUnique();
        });

        modelBuilder.Entity<Egitmen>(e =>
        {
            e.HasIndex(x => x.AdSoyad).IsUnique();
        });

        modelBuilder.Entity<Kurs>(e =>
        {
            e.HasIndex(k => k.KursAdi).IsUnique();

            e.Ignore(k => k.KontenjanDoluMu);
            e.Ignore(k => k.KalanKontenjan);

            // Deleting an instructor must not silently orphan or delete their courses.
            e.HasOne(k => k.Egitmen)
             .WithMany(x => x.Kurslar)
             .HasForeignKey(k => k.EgitmenId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Basvuru>(e =>
        {
            e.HasIndex(b => new { b.KursId, b.OgrenciId }).IsUnique();

            e.HasOne(b => b.Kurs)
             .WithMany(k => k.Basvurular)
             .HasForeignKey(b => b.KursId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(b => b.Ogrenci)
             .WithMany(o => o.Basvurular)
             .HasForeignKey(b => b.OgrenciId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
