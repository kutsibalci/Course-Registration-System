using System.ComponentModel.DataAnnotations;

namespace KursKayitSistemi.Models;

/// <summary>
/// A registered student. Credentials are never stored in clear text — only the
/// output of <see cref="Services.IPasswordHashService"/> is persisted.
/// </summary>
public class Ogrenci
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string OgrenciNo { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash produced by the password hash service, never the raw password.</summary>
    [Required, MaxLength(256)]
    public string SifreHash { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required, MaxLength(150), EmailAddress]
    public string Email { get; set; } = string.Empty;

    public ICollection<Basvuru> Basvurular { get; set; } = new List<Basvuru>();
}
