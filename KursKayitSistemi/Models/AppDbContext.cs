using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace KursKayitSistemi.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Egitmen> Egitmenler { get; set; }
    public DbSet<Kurs> Kurslar { get; set; }
    public DbSet<Ogrenci> Ogrenciler { get; set; }
    public DbSet<Basvuru> Basvurular { get; set; }

    
}