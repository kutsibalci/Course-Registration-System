using System.Net;
using KursKayitSistemi.Models;
using KursKayitSistemi.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Tests;

/// <summary>
/// Regression tests for the missing authorization on the management area. <c>AdminController</c>
/// carried no <c>[Authorize]</c> attribute at all, so every action on it — including the delete
/// endpoints — answered anonymous requests.
/// </summary>
public sealed class AuthorizationIntegrationTests : IClassFixture<KursKayitWebApplicationFactory>
{
    private readonly KursKayitWebApplicationFactory _factory;

    public AuthorizationIntegrationTests(KursKayitWebApplicationFactory factory) => _factory = factory;

    public static TheoryData<string> YoneticiSayfalari =>
    [
        "/Admin/BasvuruListesi",
        "/Admin/KursYonetimi",
        "/Admin/EgitmenYonetimi",
        "/Admin/KursEkle",
        "/Admin/EgitmenEkle"
    ];

    [Theory]
    [MemberData(nameof(YoneticiSayfalari))]
    public async Task Anonim_kullanici_yonetim_sayfalarina_erisemez(string url)
    {
        var client = _factory.CreateTestClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.OriginalString ?? "");
    }

    [Theory]
    [MemberData(nameof(YoneticiSayfalari))]
    public async Task Ogrenci_yonetim_sayfalarina_erisemez(string url)
    {
        await OgrenciKaydetAsync("6001", "OgrenciSifresi123");
        var client = await _factory.CreateAuthenticatedClientAsync("6001", "OgrenciSifresi123");

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("AccessDenied", response.Headers.Location?.OriginalString ?? "");
    }

    [Theory]
    [MemberData(nameof(YoneticiSayfalari))]
    public async Task Yonetici_yonetim_sayfalarina_erisebilir(string url)
    {
        var client = await _factory.CreateAuthenticatedClientAsync(
            KursKayitWebApplicationFactory.AdminKullaniciAdi,
            KursKayitWebApplicationFactory.AdminSifre);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// The most damaging case: the delete endpoints were reachable without any credentials.
    /// </summary>
    [Fact]
    public async Task Anonim_kullanici_kurs_silemez()
    {
        int kursId;
        await using (var ctx = _factory.CreateDbContext())
        {
            var egitmen = new Egitmen { AdSoyad = $"Silme Testi Eğitmeni {Guid.NewGuid():N}" };
            ctx.Egitmenler.Add(egitmen);
            await ctx.SaveChangesAsync();

            var kurs = new Kurs { KursAdi = $"Silinmemeli {Guid.NewGuid():N}", Kontenjan = 5, EgitmenId = egitmen.Id };
            ctx.Kurslar.Add(kurs);
            await ctx.SaveChangesAsync();
            kursId = kurs.Id;
        }

        var client = _factory.CreateTestClient();
        var response = await client.PostAsync("/Admin/KursSil",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = kursId.ToString() }));

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);

        await using var dogrulama = _factory.CreateDbContext();
        Assert.True(await dogrulama.Kurslar.AnyAsync(k => k.Id == kursId), "Kurs anonim bir istekle silindi.");
    }

    [Fact]
    public async Task Antiforgery_tokensiz_post_reddedilir()
    {
        var client = await _factory.CreateAuthenticatedClientAsync(
            KursKayitWebApplicationFactory.AdminKullaniciAdi,
            KursKayitWebApplicationFactory.AdminSifre);

        var response = await client.PostAsync("/Admin/EgitmenEkle",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["AdSoyad"] = "Token Yok" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await using var ctx = _factory.CreateDbContext();
        Assert.False(await ctx.Egitmenler.AnyAsync(e => e.AdSoyad == "Token Yok"));
    }

    [Fact]
    public async Task Antiforgery_tokenli_post_kabul_edilir()
    {
        var client = await _factory.CreateAuthenticatedClientAsync(
            KursKayitWebApplicationFactory.AdminKullaniciAdi,
            KursKayitWebApplicationFactory.AdminSifre);

        var ad = $"Tokenli Eğitmen {Guid.NewGuid():N}";
        var token = await KursKayitWebApplicationFactory.GetTokenAsync(client, "/Admin/EgitmenEkle");

        var response = await client.PostAsync("/Admin/EgitmenEkle",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["AdSoyad"] = ad,
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);

        await using var ctx = _factory.CreateDbContext();
        Assert.True(await ctx.Egitmenler.AnyAsync(e => e.AdSoyad == ad));
    }

    [Fact]
    public async Task Kurs_katalogu_anonim_erisime_acik()
    {
        var client = _factory.CreateTestClient();

        var response = await client.GetAsync("/Kurs/Index");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Kayit_dolu_olmayan_kursa_giris_yapmadan_basvurulamaz()
    {
        var client = _factory.CreateTestClient();

        var response = await client.PostAsync("/Kurs/BasvuruYap",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = "1" }));

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Kaynak_kodundaki_eski_yonetici_sifresi_calismaz()
    {
        var client = _factory.CreateTestClient();
        var token = await KursKayitWebApplicationFactory.GetTokenAsync(client, "/Account/Login");

        var response = await client.PostAsync("/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["KullaniciAdi"] = "admin",
                ["Sifre"] = "1234",
                ["__RequestVerificationToken"] = token
            }));

        // A failed login re-renders the form (200); a successful one would redirect (302).
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpointi_calisiyor()
    {
        var client = _factory.CreateTestClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task OgrenciKaydetAsync(string ogrenciNo, string sifre)
    {
        await using var ctx = _factory.CreateDbContext();
        if (await ctx.Ogrenciler.AnyAsync(o => o.OgrenciNo == ogrenciNo))
            return;

        var client = _factory.CreateTestClient();
        var token = await KursKayitWebApplicationFactory.GetTokenAsync(client, "/Account/Register");

        var response = await client.PostAsync("/Account/Register",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["OgrenciNo"] = ogrenciNo,
                ["AdSoyad"] = $"Öğrenci {ogrenciNo}",
                ["Email"] = $"{ogrenciNo}@ornek.test",
                ["Sifre"] = sifre,
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
    }
}
