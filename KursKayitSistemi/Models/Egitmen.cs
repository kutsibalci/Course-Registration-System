using System.ComponentModel.DataAnnotations;

namespace KursKayitSistemi.Models;

public class Egitmen
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    public ICollection<Kurs> Kurslar { get; set; } = new List<Kurs>();
}
