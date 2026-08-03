namespace KursKayitSistemi.Models;

public class Egitmen
{
    public int Id { get; set; }
    public string AdSoyad { get; set; }

    public ICollection<Kurs>? Kurslar { get; set; }
}