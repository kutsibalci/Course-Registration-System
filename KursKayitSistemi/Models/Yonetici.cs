using System.ComponentModel.DataAnnotations;

namespace KursKayitSistemi.Models;

/// <summary>
/// An administrator account. Replaces the credentials that used to be compared
/// against string literals inside <c>AccountController</c>; the initial account is
/// seeded from configuration at startup (see <c>DatabaseSeeder</c>).
/// </summary>
public class Yonetici
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string KullaniciAdi { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string SifreHash { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string AdSoyad { get; set; } = string.Empty;
}
