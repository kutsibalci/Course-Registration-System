using KursKayitSistemi.Models;
using KursKayitSistemi.Services;
using KursKayitSistemi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace KursKayitSistemi.Tests;

public sealed class EnrollmentServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private EnrollmentService NewService(AppDbContext ctx)
        => new(ctx, NullLogger<EnrollmentService>.Instance);

    // ------------------------------------------------------------------ happy path

    [Fact]
    public async Task Basvuru_kaydi_olusturur_ve_sayaci_arttirir()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Algoritmalar", kontenjan: 10);
        var ogrenciId = await TestData.OgrenciOlusturAsync(_db, "1001");

        await using (var ctx = _db.CreateContext())
        {
            var result = await NewService(ctx).ApplyAsync(kursId, ogrenciId);
            Assert.True(result.Success);
        }

        await using (var ctx = _db.CreateContext())
        {
            Assert.Equal(1, await ctx.Basvurular.CountAsync(b => b.KursId == kursId));
            Assert.Equal(1, (await ctx.Kurslar.SingleAsync(k => k.Id == kursId)).KayitliSayisi);
        }
    }

    [Fact]
    public async Task Olmayan_kurs_icin_basvuru_reddedilir()
    {
        var ogrenciId = await TestData.OgrenciOlusturAsync(_db, "1001");

        await using var ctx = _db.CreateContext();
        var result = await NewService(ctx).ApplyAsync(kursId: 9999, ogrenciId);

        Assert.False(result.Success);
        Assert.Equal(EnrollmentError.KursBulunamadi, result.Error);
    }

    [Fact]
    public async Task Ayni_kursa_ikinci_basvuru_reddedilir()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Veri Yapıları", kontenjan: 10);
        var ogrenciId = await TestData.OgrenciOlusturAsync(_db, "1001");

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).ApplyAsync(kursId, ogrenciId)).Success);

        await using (var ctx = _db.CreateContext())
        {
            var result = await NewService(ctx).ApplyAsync(kursId, ogrenciId);
            Assert.False(result.Success);
            Assert.Equal(EnrollmentError.ZatenKayitli, result.Error);
        }

        // The rejected second attempt must not have consumed a seat.
        await using (var ctx = _db.CreateContext())
            Assert.Equal(1, (await ctx.Kurslar.SingleAsync(k => k.Id == kursId)).KayitliSayisi);
    }

    // -------------------------------------------------------------------- capacity

    [Fact]
    public async Task Kontenjan_dolunca_basvuru_reddedilir()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Küçük Kurs", kontenjan: 2);

        for (var i = 0; i < 2; i++)
        {
            var id = await TestData.OgrenciOlusturAsync(_db, $"200{i}");
            await using var ctx = _db.CreateContext();
            Assert.True((await NewService(ctx).ApplyAsync(kursId, id)).Success);
        }

        var fazladan = await TestData.OgrenciOlusturAsync(_db, "2999");
        await using (var ctx = _db.CreateContext())
        {
            var result = await NewService(ctx).ApplyAsync(kursId, fazladan);
            Assert.False(result.Success);
            Assert.Equal(EnrollmentError.KontenjanDolu, result.Error);
        }

        await using (var ctx = _db.CreateContext())
            Assert.Equal(2, await ctx.Basvurular.CountAsync(b => b.KursId == kursId));
    }

    /// <summary>
    /// Regression test for the original time-of-check/time-of-use bug: the controller counted
    /// the applications, compared the count against Kontenjan, and only then inserted. Under
    /// concurrency every request could read the same pre-insert count and be admitted.
    /// </summary>
    [Fact]
    public async Task Es_zamanli_basvurular_kontenjani_asamaz()
    {
        const int kontenjan = 5;
        const int esZamanliIstek = 15;

        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Popüler Kurs", kontenjan);

        var ogrenciIdler = new List<int>();
        for (var i = 0; i < esZamanliIstek; i++)
            ogrenciIdler.Add(await TestData.OgrenciOlusturAsync(_db, $"30{i:D2}"));

        using var kapi = new SemaphoreSlim(0, esZamanliIstek);

        var gorevler = ogrenciIdler.Select(async ogrenciId =>
        {
            await kapi.WaitAsync();
            await using var ctx = _db.CreateContext();
            return await NewService(ctx).ApplyAsync(kursId, ogrenciId);
        }).ToList();

        kapi.Release(esZamanliIstek); // release them all at once
        var sonuclar = await Task.WhenAll(gorevler);

        Assert.Equal(kontenjan, sonuclar.Count(r => r.Success));
        Assert.Equal(esZamanliIstek - kontenjan, sonuclar.Count(r => r.Error == EnrollmentError.KontenjanDolu));

        await using var son = _db.CreateContext();
        Assert.Equal(kontenjan, await son.Basvurular.CountAsync(b => b.KursId == kursId));
        Assert.Equal(kontenjan, (await son.Kurslar.SingleAsync(k => k.Id == kursId)).KayitliSayisi);
    }

    // ------------------------------------------------------------------- ownership

    /// <summary>
    /// Regression test for the original IDOR: cancellation took an application id and deleted
    /// it without checking who owned it, so any signed-in student could cancel anyone's place
    /// by guessing an id.
    /// </summary>
    [Fact]
    public async Task Baskasinin_basvurusu_iptal_edilemez()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Paylaşılan Kurs", kontenjan: 10);
        var sahibi = await TestData.OgrenciOlusturAsync(_db, "4001");
        var saldirgan = await TestData.OgrenciOlusturAsync(_db, "4002");

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).ApplyAsync(kursId, sahibi)).Success);

        int basvuruId;
        await using (var ctx = _db.CreateContext())
            basvuruId = (await ctx.Basvurular.SingleAsync(b => b.OgrenciId == sahibi)).Id;

        await using (var ctx = _db.CreateContext())
        {
            var result = await NewService(ctx).CancelAsync(basvuruId, saldirgan);
            Assert.False(result.Success);
            Assert.Equal(EnrollmentError.YetkiYok, result.Error);
        }

        await using (var ctx = _db.CreateContext())
        {
            Assert.True(await ctx.Basvurular.AnyAsync(b => b.Id == basvuruId));
            Assert.Equal(1, (await ctx.Kurslar.SingleAsync(k => k.Id == kursId)).KayitliSayisi);
        }
    }

    [Fact]
    public async Task Sahibi_kendi_basvurusunu_iptal_edebilir_ve_sayac_azalir()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "İptal Edilebilir", kontenjan: 3);
        var ogrenciId = await TestData.OgrenciOlusturAsync(_db, "5001");

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).ApplyAsync(kursId, ogrenciId)).Success);

        int basvuruId;
        await using (var ctx = _db.CreateContext())
            basvuruId = (await ctx.Basvurular.SingleAsync()).Id;

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).CancelAsync(basvuruId, ogrenciId)).Success);

        await using (var ctx = _db.CreateContext())
        {
            Assert.Empty(await ctx.Basvurular.ToListAsync());
            Assert.Equal(0, (await ctx.Kurslar.SingleAsync(k => k.Id == kursId)).KayitliSayisi);
        }
    }

    [Fact]
    public async Task Iptal_edilen_yer_yeniden_kullanilabilir()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Tek Kişilik", kontenjan: 1);
        var ilk = await TestData.OgrenciOlusturAsync(_db, "6001");
        var ikinci = await TestData.OgrenciOlusturAsync(_db, "6002");

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).ApplyAsync(kursId, ilk)).Success);

        await using (var ctx = _db.CreateContext())
            Assert.Equal(EnrollmentError.KontenjanDolu, (await NewService(ctx).ApplyAsync(kursId, ikinci)).Error);

        int basvuruId;
        await using (var ctx = _db.CreateContext())
            basvuruId = (await ctx.Basvurular.SingleAsync()).Id;

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).CancelAsync(basvuruId, ilk)).Success);

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).ApplyAsync(kursId, ikinci)).Success);
    }

    [Fact]
    public async Task Yonetici_herhangi_bir_basvuruyu_iptal_edebilir()
    {
        var (_, kursId) = await TestData.KursOlusturAsync(_db, "Yönetici Kursu", kontenjan: 5);
        var ogrenciId = await TestData.OgrenciOlusturAsync(_db, "7001");

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).ApplyAsync(kursId, ogrenciId)).Success);

        int basvuruId;
        await using (var ctx = _db.CreateContext())
            basvuruId = (await ctx.Basvurular.SingleAsync()).Id;

        await using (var ctx = _db.CreateContext())
            Assert.True((await NewService(ctx).CancelAsAdminAsync(basvuruId)).Success);

        await using (var ctx = _db.CreateContext())
            Assert.Equal(0, (await ctx.Kurslar.SingleAsync(k => k.Id == kursId)).KayitliSayisi);
    }

    [Fact]
    public async Task Olmayan_basvurunun_iptali_reddedilir()
    {
        var ogrenciId = await TestData.OgrenciOlusturAsync(_db, "8001");

        await using var ctx = _db.CreateContext();
        var result = await NewService(ctx).CancelAsync(basvuruId: 4242, ogrenciId);

        Assert.False(result.Success);
        Assert.Equal(EnrollmentError.BasvuruBulunamadi, result.Error);
    }
}
