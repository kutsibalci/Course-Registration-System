namespace KursKayitSistemi.Models;

/// <summary>
/// A student's application to a course. The (KursId, OgrenciId) pair is unique at the
/// database level so a duplicate application fails even if two requests race past the
/// application-level check.
/// </summary>
public class Basvuru
{
    public int Id { get; set; }

    public DateTime BasvuruTarihi { get; set; } = DateTime.UtcNow;

    public int KursId { get; set; }
    public Kurs? Kurs { get; set; }

    public int OgrenciId { get; set; }
    public Ogrenci? Ogrenci { get; set; }
}
