using KursKayitSistemi.Services;

namespace KursKayitSistemi.Tests;

public class PasswordHashServiceTests
{
    // Deliberately low so the suite stays fast; production uses the OWASP default.
    private readonly Pbkdf2PasswordHashService _hasher = new(iterations: 1_000);

    [Fact]
    public void Hash_dogru_sifreyi_dogrular()
    {
        var hash = _hasher.Hash("KorkuncGizliSifre1!");

        Assert.True(_hasher.Verify("KorkuncGizliSifre1!", hash));
    }

    [Fact]
    public void Hash_yanlis_sifreyi_reddeder()
    {
        var hash = _hasher.Hash("KorkuncGizliSifre1!");

        Assert.False(_hasher.Verify("korkuncgizlisifre1!", hash));
        Assert.False(_hasher.Verify("", hash));
        Assert.False(_hasher.Verify("baska", hash));
    }

    [Fact]
    public void Hash_ham_sifreyi_icermez()
    {
        const string sifre = "AcikMetinOlmamali";

        var hash = _hasher.Hash(sifre);

        Assert.DoesNotContain(sifre, hash, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Ayni_sifre_her_seferinde_farkli_hash_uretir()
    {
        // Different salts, otherwise identical passwords are visible as identical rows.
        var ilk = _hasher.Hash("ayniSifre");
        var ikinci = _hasher.Hash("ayniSifre");

        Assert.NotEqual(ilk, ikinci);
        Assert.True(_hasher.Verify("ayniSifre", ilk));
        Assert.True(_hasher.Verify("ayniSifre", ikinci));
    }

    [Fact]
    public void Iterasyon_sayisi_hash_icine_gomulur()
    {
        var hash = new Pbkdf2PasswordHashService(iterations: 4_321).Hash("x");

        Assert.Contains("$4321$", hash);
        // A hash written with one iteration count must still verify after the default changes.
        Assert.True(new Pbkdf2PasswordHashService(iterations: 99_999).Verify("x", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bozuk-format")]
    [InlineData("pbkdf2-sha256$abc$def$ghi")]
    [InlineData("pbkdf2-sha256$1000$!!!gecersiz-base64!!!$xxx")]
    [InlineData("bcrypt$1000$c2FsdA==$aGFzaA==")]
    public void Bozuk_hash_istisna_firlatmadan_false_doner(string storedHash)
    {
        // A corrupt row must not take the login page down with a 500.
        Assert.False(_hasher.Verify("herhangi", storedHash));
    }

    [Fact]
    public void Cok_dusuk_iterasyon_reddedilir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Pbkdf2PasswordHashService(iterations: 10));
    }
}
