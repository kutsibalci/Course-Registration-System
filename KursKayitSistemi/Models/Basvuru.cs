namespace KursKayitSistemi.Models;

public class Basvuru
{
    public int Id { get; set; }
    public DateTime BasvuruTarihi { get; set; } = DateTime.Now;

    public int KursId { get; set; }
    public Kurs? Kurs { get; set; }

    public int OgrenciId { get; set; }
    public Ogrenci? Ogrenci { get; set; }
}