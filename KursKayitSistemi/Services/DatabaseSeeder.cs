using System.Security.Cryptography;
using KursKayitSistemi.Models;
using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Services;

/// <summary>
/// Creates the initial administrator account. Replaces the credentials that were
/// previously compared against literals in the login action, so the repository no
/// longer ships a working password.
/// </summary>
public static class DatabaseSeeder
{
    public const string DefaultUserName = "admin";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseSeeder));

        await db.Database.MigrateAsync(ct);

        if (await db.Yoneticiler.AnyAsync(ct))
            return;

        var kullaniciAdi = config["SeedAdmin:KullaniciAdi"] ?? DefaultUserName;
        var sifre = config["SeedAdmin:Sifre"];

        if (string.IsNullOrWhiteSpace(sifre))
        {
            if (!env.IsDevelopment())
            {
                logger.LogError(
                    "SeedAdmin:Sifre tanimli degil; yonetici hesabi olusturulmadi. " +
                    "Uretimde bu degeri ortam degiskeni veya secret store uzerinden saglayin.");
                return;
            }

            // Generating one beats shipping a default: the password is different on every
            // machine and never ends up in the repository.
            sifre = Convert.ToBase64String(RandomNumberGenerator.GetBytes(12));

            logger.LogWarning(
                "SeedAdmin:Sifre tanimli degil. Gelistirme icin rastgele bir yonetici sifresi uretildi.\n" +
                "    Kullanici adi : {KullaniciAdi}\n" +
                "    Sifre         : {Sifre}\n" +
                "  Bu deger yalnizca simdi gosterilir.",
                kullaniciAdi, sifre);
        }

        db.Yoneticiler.Add(new Yonetici
        {
            KullaniciAdi = kullaniciAdi,
            AdSoyad = config["SeedAdmin:AdSoyad"] ?? "Sistem Yöneticisi",
            SifreHash = hasher.Hash(sifre)
        });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Yonetici hesabi olusturuldu: {KullaniciAdi}", kullaniciAdi);
    }
}
