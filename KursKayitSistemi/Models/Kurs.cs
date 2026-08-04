using System.ComponentModel.DataAnnotations;

namespace KursKayitSistemi.Models;

public class Kurs
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string KursAdi { get; set; } = string.Empty;

    [Range(1, 1000)]
    public int Kontenjan { get; set; }

    /// <summary>
    /// Number of accepted applications, maintained alongside <see cref="Basvurular"/>.
    /// Enrolment goes through a single conditional UPDATE
    /// (<c>WHERE KayitliSayisi &lt; Kontenjan</c>) so that two concurrent requests
    /// cannot both pass the capacity check — counting rows and then inserting is a
    /// time-of-check/time-of-use race.
    /// </summary>
    public int KayitliSayisi { get; set; }

    public int EgitmenId { get; set; }
    public Egitmen? Egitmen { get; set; }

    public ICollection<Basvuru> Basvurular { get; set; } = new List<Basvuru>();

    public bool KontenjanDoluMu => KayitliSayisi >= Kontenjan;
    public int KalanKontenjan => Math.Max(0, Kontenjan - KayitliSayisi);
}
