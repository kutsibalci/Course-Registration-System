using System.ComponentModel.DataAnnotations;

namespace KursKayitSistemi.ViewModels;

public class KursBasvuruViewModel
{
    public int KursId { get; set; }
    public string? KursAdi { get; set; }
    public int Kontenjan { get; set; }
    public string? EgitmenAdi { get; set; }

    [Required(ErrorMessage = "Lütfen adınızı ve soyadınızı giriniz.")]
    public string OgrenciAdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lütfen email adresinizi giriniz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir email formatı giriniz.")]
    public string OgrenciEmail { get; set; } = string.Empty;
}
