namespace KursKayitSistemi.Services;

/// <summary>
/// Hashes and verifies passwords. Behind an interface so the enrolment and account
/// services can be unit tested without depending on a specific KDF, and so the
/// algorithm can be replaced without touching call sites.
/// </summary>
public interface IPasswordHashService
{
    /// <summary>Produces a self-describing hash string that embeds the salt and iteration count.</summary>
    string Hash(string password);

    /// <summary>
    /// Verifies a candidate password against a stored hash. Returns <c>false</c> rather than
    /// throwing for malformed or empty stored hashes, so a corrupt row cannot 500 the login page.
    /// </summary>
    bool Verify(string password, string storedHash);
}
