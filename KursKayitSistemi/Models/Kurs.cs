namespace KursKayitSistemi.Models;

public class Kurs
{
    public int Id { get; set; }
    public string KursAdi { get; set; }
    public int Kontenjan { get; set; }

    public int EgitmenId { get; set; }
    public Egitmen? Egitmen { get; set; }

    public ICollection<Basvuru>? Basvurular { get; set; }
}