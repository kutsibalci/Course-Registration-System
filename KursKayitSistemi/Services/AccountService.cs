using KursKayitSistemi.Models;
using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Services;

public sealed class AccountService : IAccountService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHashService _hasher;

    public AccountService(AppDbContext db, IPasswordHashService hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<AuthenticatedUser?> AuthenticateAsync(string kullaniciAdi, string sifre, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrEmpty(sifre))
            return null;

        kullaniciAdi = kullaniciAdi.Trim();

        var yonetici = await _db.Yoneticiler
            .AsNoTracking()
            .FirstOrDefaultAsync(y => y.KullaniciAdi == kullaniciAdi, ct);

        if (yonetici is not null)
        {
            return _hasher.Verify(sifre, yonetici.SifreHash)
                ? new AuthenticatedUser(yonetici.Id, yonetici.AdSoyad, Roller.Admin, null)
                : null;
        }

        var ogrenci = await _db.Ogrenciler
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OgrenciNo == kullaniciAdi, ct);

        if (ogrenci is null)
        {
            // Run a verification against a throwaway hash anyway. Returning immediately
            // makes "no such user" measurably faster than "wrong password", which turns
            // the login form into a user enumeration oracle.
            _hasher.Verify(sifre, DummyHash);
            return null;
        }

        return _hasher.Verify(sifre, ogrenci.SifreHash)
            ? new AuthenticatedUser(ogrenci.Id, ogrenci.AdSoyad, Roller.Ogrenci, ogrenci.Email)
            : null;
    }

    public async Task<RegistrationResult> RegisterAsync(
        string ogrenciNo, string adSoyad, string email, string sifre, CancellationToken ct = default)
    {
        ogrenciNo = ogrenciNo.Trim();
        adSoyad = adSoyad.Trim();
        email = email.Trim();

        if (await _db.Ogrenciler.AnyAsync(o => o.OgrenciNo == ogrenciNo, ct))
            return RegistrationResult.Fail(RegistrationError.DuplicateOgrenciNo);

        if (await _db.Ogrenciler.AnyAsync(o => o.Email == email, ct))
            return RegistrationResult.Fail(RegistrationError.DuplicateEmail);

        var ogrenci = new Ogrenci
        {
            OgrenciNo = ogrenciNo,
            AdSoyad = adSoyad,
            Email = email,
            SifreHash = _hasher.Hash(sifre)
        };

        _db.Ogrenciler.Add(ogrenci);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            // Two registrations for the same number can both pass the checks above; the
            // unique index is what actually decides, so translate its error rather than 500.
            _db.Entry(ogrenci).State = EntityState.Detached;
            return RegistrationResult.Fail(RegistrationError.DuplicateOgrenciNo);
        }

        return RegistrationResult.Ok(ogrenci.Id);
    }

    /// <summary>A syntactically valid hash of a value nobody knows, used to equalise login timing.</summary>
    private const string DummyHash =
        "pbkdf2-sha256$210000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";
}
