using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KursKayitSistemi.Models;
using System.Linq;

namespace KursKayitSistemi.Controllers;

[Authorize] 
public class BasvuruController : Controller
{
    private readonly AppDbContext _context;

    public BasvuruController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public IActionResult Yap(int kursId)
    {
        var kullaniciAdi = User.Identity!.Name;

        var ogrenci = _context.Ogrenciler.FirstOrDefault(o => o.AdSoyad == kullaniciAdi || o.OgrenciNo == kullaniciAdi);

        if (ogrenci != null)
        {
            var mevcutBasvuru = _context.Basvurular.FirstOrDefault(b => b.KursId == kursId && b.OgrenciId == ogrenci.Id);

            if (mevcutBasvuru == null)
            {
                var basvuru = new Basvuru
                {
                    KursId = kursId,
                    OgrenciId = ogrenci.Id
                };

                _context.Basvurular.Add(basvuru);
                _context.SaveChanges();
            }
        }

        return RedirectToAction("Index", "Kurs");
    }

   
    [HttpPost]
    public IActionResult IptalEt(int kursId)
    {
        var kullaniciAdi = User.Identity!.Name;

        var ogrenci = _context.Ogrenciler.FirstOrDefault(o => o.AdSoyad == kullaniciAdi || o.OgrenciNo == kullaniciAdi);

        if (ogrenci != null)
        {
            var basvuru = _context.Basvurular.FirstOrDefault(b => b.KursId == kursId && b.OgrenciId == ogrenci.Id);

            if (basvuru != null)
            {
                _context.Basvurular.Remove(basvuru);
                _context.SaveChanges();
            }
        }

        return RedirectToAction("Index", "Kurs");
    }
}