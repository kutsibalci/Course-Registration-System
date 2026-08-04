using System.ComponentModel.DataAnnotations;

namespace KursKayitSistemi.ViewModels;

/// <summary>
/// Registration input. Binding to this instead of the <c>Ogrenci</c> entity keeps a crafted
/// request from setting <c>Id</c> or <c>SifreHash</c> directly through model binding.
/// </summary>
public class KayitViewModel
{
    [Required(ErrorMessage = "Öğrenci numarası zorunludur.")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "Öğrenci numarası 3-20 karakter olmalıdır.")]
    [Display(Name = "Öğrenci Numarası")]
    public string OgrenciNo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 3)]
    [Display(Name = "Adınız Soyadınız")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir email adresi giriniz.")]
    [StringLength(150)]
    [Display(Name = "Email Adresi")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Sisteme Giriş Şifreniz")]
    public string Sifre { get; set; } = string.Empty;
}
