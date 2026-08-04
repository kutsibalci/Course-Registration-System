using System.Text.RegularExpressions;
using KursKayitSistemi.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace KursKayitSistemi.Tests.Infrastructure;

/// <summary>
/// Hosts the real application over a throwaway SQLite file. The pipeline is the production
/// one — routing, model binding, cookie authentication, authorization and the antiforgery
/// filter all run — so an authorization test here fails if the attribute is missing, which a
/// direct call to a controller method would not catch.
/// </summary>
public sealed class KursKayitWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string AdminKullaniciAdi = "test-admin";
    public const string AdminSifre = "TestYoneticiSifresi123!";

    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"kurskayit-web-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);

        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_dbPath};Default Timeout=30");
        builder.UseSetting("SeedAdmin:KullaniciAdi", AdminKullaniciAdi);
        builder.UseSetting("SeedAdmin:Sifre", AdminSifre);
        builder.UseSetting("SeedAdmin:AdSoyad", "Test Yöneticisi");
    }

    public AppDbContext CreateDbContext()
        => Services.GetRequiredService<IServiceScopeFactory>()
                   .CreateScope().ServiceProvider
                   .GetRequiredService<AppDbContext>();

    /// <summary>A client that keeps cookies and does not follow redirects, so tests can assert on the redirect itself.</summary>
    public HttpClient CreateTestClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    /// <summary>Signs in through the real login form, including the antiforgery token.</summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(string kullaniciAdi, string sifre)
    {
        var client = CreateTestClient();

        var loginPage = await client.GetAsync("/Account/Login");
        loginPage.EnsureSuccessStatusCode();

        var token = ExtractAntiforgeryToken(await loginPage.Content.ReadAsStringAsync());

        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["KullaniciAdi"] = kullaniciAdi,
            ["Sifre"] = sifre,
            ["__RequestVerificationToken"] = token
        }));

        if (response.StatusCode != System.Net.HttpStatusCode.Found)
            throw new InvalidOperationException($"Giris basarisiz: {response.StatusCode}");

        return client;
    }

    public static string ExtractAntiforgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            """<input name="__RequestVerificationToken" type="hidden" value="([^"]+)" />""");

        if (!match.Success)
            throw new InvalidOperationException("Sayfada antiforgery token bulunamadi.");

        return match.Groups[1].Value;
    }

    /// <summary>Reads a page and returns the antiforgery token embedded in its form.</summary>
    public static async Task<string> GetTokenAsync(HttpClient client, string url)
    {
        var page = await client.GetAsync(url);
        page.EnsureSuccessStatusCode();
        return ExtractAntiforgeryToken(await page.Content.ReadAsStringAsync());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing) return;

        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _dbPath, _dbPath + "-wal", _dbPath + "-shm" })
        {
            try { File.Delete(file); }
            catch (IOException) { /* released when the temp folder is cleaned */ }
        }
    }
}
