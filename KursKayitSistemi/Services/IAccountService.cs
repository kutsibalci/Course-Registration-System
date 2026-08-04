namespace KursKayitSistemi.Services;

/// <summary>Identity of a successfully authenticated caller, used to build the claims principal.</summary>
public sealed record AuthenticatedUser(int Id, string AdSoyad, string Role, string? Email);

public enum RegistrationError
{
    None = 0,
    DuplicateOgrenciNo,
    DuplicateEmail
}

public sealed record RegistrationResult(bool Success, RegistrationError Error, int OgrenciId = 0)
{
    public static RegistrationResult Ok(int id) => new(true, RegistrationError.None, id);
    public static RegistrationResult Fail(RegistrationError error) => new(false, error);
}

public interface IAccountService
{
    /// <summary>
    /// Resolves a login. Administrators and students share one entry point but live in
    /// separate tables; the returned role decides which claims are issued.
    /// Returns <c>null</c> when the credentials do not match.
    /// </summary>
    Task<AuthenticatedUser?> AuthenticateAsync(string kullaniciAdi, string sifre, CancellationToken ct = default);

    Task<RegistrationResult> RegisterAsync(string ogrenciNo, string adSoyad, string email, string sifre, CancellationToken ct = default);
}
