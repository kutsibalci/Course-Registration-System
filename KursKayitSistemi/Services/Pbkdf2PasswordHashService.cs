using System.Security.Cryptography;

namespace KursKayitSistemi.Services;

/// <summary>
/// PBKDF2-HMAC-SHA256 password hashing.
///
/// Stored format: <c>pbkdf2-sha256$&lt;iterations&gt;$&lt;base64 salt&gt;$&lt;base64 subkey&gt;</c>.
/// The iteration count travels with the hash so it can be raised later without
/// invalidating existing rows.
/// </summary>
public sealed class Pbkdf2PasswordHashService : IPasswordHashService
{
    private const string Prefix = "pbkdf2-sha256";
    private const int SaltSize = 16;    // 128-bit
    private const int SubkeySize = 32;  // 256-bit
    private const int DefaultIterations = 210_000; // OWASP guidance for PBKDF2-HMAC-SHA256

    private readonly int _iterations;

    public Pbkdf2PasswordHashService(int iterations = DefaultIterations)
    {
        if (iterations < 1_000)
            throw new ArgumentOutOfRangeException(nameof(iterations), "Iteration count is too low to be useful.");

        _iterations = iterations;
    }

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var subkey = Rfc2898DeriveBytes.Pbkdf2(password, salt, _iterations, HashAlgorithmName.SHA256, SubkeySize);

        return $"{Prefix}${_iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(subkey)}";
    }

    public bool Verify(string password, string storedHash)
    {
        if (password is null || string.IsNullOrWhiteSpace(storedHash))
            return false;

        var parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != Prefix)
            return false;

        if (!int.TryParse(parts[1], out var iterations) || iterations < 1)
            return false;

        byte[] salt, expectedSubkey;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedSubkey = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (salt.Length == 0 || expectedSubkey.Length == 0)
            return false;

        var actualSubkey = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, iterations, HashAlgorithmName.SHA256, expectedSubkey.Length);

        // Fixed-time comparison — a short-circuiting comparison leaks how much of the
        // hash matched, which is enough to reconstruct it byte by byte.
        return CryptographicOperations.FixedTimeEquals(actualSubkey, expectedSubkey);
    }
}
