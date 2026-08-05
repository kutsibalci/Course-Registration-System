using KursKayitSistemi.Models;

namespace KursKayitSistemi.Tests.Infrastructure;

internal static class TestData
{
    public static async Task<(int EgitmenId, int KursId)> KursOlusturAsync(
        SqliteTestDatabase db, string kursAdi, int kontenjan, string egitmenAdi = "Test Eğitmen")
    {
        await using var ctx = db.CreateContext();

        var egitmen = new Egitmen { AdSoyad = egitmenAdi };
        ctx.Egitmenler.Add(egitmen);
        await ctx.SaveChangesAsync();

        var kurs = new Kurs { KursAdi = kursAdi, Kontenjan = kontenjan, EgitmenId = egitmen.Id };
        ctx.Kurslar.Add(kurs);
        await ctx.SaveChangesAsync();

        return (egitmen.Id, kurs.Id);
    }

    public static async Task<int> OgrenciOlusturAsync(SqliteTestDatabase db, string ogrenciNo)
    {
        await using var ctx = db.CreateContext();

        var ogrenci = new Ogrenci
        {
            OgrenciNo = ogrenciNo,
            AdSoyad = $"Öğrenci {ogrenciNo}",
            Email = $"{ogrenciNo}@ornek.test",
            SifreHash = "pbkdf2-sha256$1000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA="
        };

        ctx.Ogrenciler.Add(ogrenci);
        await ctx.SaveChangesAsync();

        return ogrenci.Id;
    }
}
