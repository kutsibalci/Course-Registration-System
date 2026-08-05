using KursKayitSistemi.Models;
using KursKayitSistemi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Tests;

public sealed class SchemaTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    /// <summary>
    /// Fails when the entity model has drifted from the migration history — the usual cause
    /// being a model change committed without the matching migration, which only shows up as
    /// a runtime error against a real database.
    /// </summary>
    [Fact]
    public void Model_ile_migrationlar_uyumlu()
    {
        using var ctx = _db.CreateContext();

        Assert.False(
            ctx.Database.HasPendingModelChanges(),
            "Model migration gecmisiyle uyumsuz. 'dotnet ef migrations add <ad>' calistirin.");
    }

    [Fact]
    public void Tum_migrationlar_uygulanmis()
    {
        using var ctx = _db.CreateContext();

        Assert.Empty(ctx.Database.GetPendingMigrations());
    }

    [Fact]
    public async Task Ayni_ogrenci_numarasi_veritabani_seviyesinde_engellenir()
    {
        await using var ctx = _db.CreateContext();

        ctx.Ogrenciler.Add(new Ogrenci { OgrenciNo = "1001", AdSoyad = "İlk", Email = "ilk@ornek.test", SifreHash = "x" });
        await ctx.SaveChangesAsync();

        ctx.Ogrenciler.Add(new Ogrenci { OgrenciNo = "1001", AdSoyad = "İkinci", Email = "ikinci@ornek.test", SifreHash = "x" });

        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public async Task Ayni_ogrencinin_ayni_kursa_iki_basvurusu_engellenir()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Tekil Kurs", kontenjan: 10);
        var ogrenciId = await TestData.OgrenciOlusturAsync(_db, "2001");

        await using var ctx = _db.CreateContext();

        ctx.Basvurular.Add(new Basvuru { KursId = kursId, OgrenciId = ogrenciId });
        await ctx.SaveChangesAsync();

        ctx.Basvurular.Add(new Basvuru { KursId = kursId, OgrenciId = ogrenciId });

        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public async Task Kursu_olan_egitmen_silinemez()
    {
        var (egitmenId, _) = await TestData.KursOlusturAsync(_db, "Bagli Kurs", kontenjan: 5);

        await using var ctx = _db.CreateContext();
        var egitmen = await ctx.Egitmenler.SingleAsync(e => e.Id == egitmenId);
        ctx.Egitmenler.Remove(egitmen);

        // Restrict rather than Cascade: deleting an instructor must not quietly take their
        // courses — and every application to them — with it.
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public async Task Kurs_silinince_basvurulari_da_silinir()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Silinecek Kurs", kontenjan: 5);
        var ogrenciId = await TestData.OgrenciOlusturAsync(_db, "3001");

        await using (var ctx = _db.CreateContext())
        {
            ctx.Basvurular.Add(new Basvuru { KursId = kursId, OgrenciId = ogrenciId });
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = _db.CreateContext())
        {
            var kurs = await ctx.Kurslar.SingleAsync(k => k.Id == kursId);
            ctx.Kurslar.Remove(kurs);
            await ctx.SaveChangesAsync();
        }

        await using (var ctx = _db.CreateContext())
            Assert.Empty(await ctx.Basvurular.Where(b => b.KursId == kursId).ToListAsync());
    }
}
