using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using KursKayitSistemi.Models;
using System;
using System.Linq;

namespace KursKayitSistemi.Controllers;

public class KursController : Controller
{
    private readonly AppDbContext _context;

    public KursController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Index(int? egitmenId)
    {
        var sorgu = _context.Kurslar
            .Include(k => k.Egitmen)
            .Include(k => k.Basvurular)
            .AsQueryable();

        if (egitmenId.HasValue)
        {
            sorgu = sorgu.Where(k => k.EgitmenId == egitmenId.Value);
        }

        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            string userName = User.Identity.Name ?? "";
            var ogrenci = _context.Ogrenciler.FirstOrDefault(o =>
                o.AdSoyad == userName || o.Email == userName || o.OgrenciNo == userName);

            if (ogrenci != null)
            {
                var kayitliKurslar = _context.Basvurular
                    .Include(b => b.Kurs)
                        .ThenInclude(k => k!.Egitmen)
                    .Where(b => b.OgrenciId == ogrenci.Id)
                    .ToList();

                ViewBag.KayitliKurslar = kayitliKurslar;
            }
        }

        ViewBag.Egitmenler = new SelectList(_context.Egitmenler.ToList(), "Id", "AdSoyad", egitmenId);
        return View(sorgu.ToList());
    }

    [HttpPost]
    public IActionResult BasvuruYap(int id)
    {
        if (User.Identity == null || !User.Identity.IsAuthenticated)
        {
            return RedirectToAction("Login", "Account");
        }

        string userName = User.Identity.Name ?? "";
        var ogrenci = _context.Ogrenciler.FirstOrDefault(o =>
            o.AdSoyad == userName || o.Email == userName || o.OgrenciNo == userName);

        if (ogrenci == null)
        {
            TempData["Hata"] = "Öğrenci profili bulunamadı. Lütfen giriş bilgilerinizi kontrol edin.";
            return RedirectToAction("Index");
        }

        var zatenKayitliMi = _context.Basvurular.Any(b => b.KursId == id && b.OgrenciId == ogrenci.Id);
        if (zatenKayitliMi)
        {
            TempData["Hata"] = "Bu kursa zaten kayıtlısınız!";
            return RedirectToAction("Index");
        }

        var kurs = _context.Kurslar.Include(k => k.Basvurular).FirstOrDefault(k => k.Id == id);
        if (kurs != null && kurs.Basvurular!.Count < kurs.Kontenjan)
        {
            var yeniBasvuru = new Basvuru
            {
                KursId = id,
                OgrenciId = ogrenci.Id,
                BasvuruTarihi = DateTime.Now
            };
            _context.Basvurular.Add(yeniBasvuru);
            _context.SaveChanges();

            TempData["Basari"] = "Kursa başarıyla kayıt oldunuz!";
        }
        else
        {
            TempData["Hata"] = "Maalesef bu kursun kontenjanı dolmuştur!";
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult BasvuruIptal(int id)
    {
        var basvuru = _context.Basvurular.Find(id);
        if (basvuru != null)
        {
            _context.Basvurular.Remove(basvuru);
            _context.SaveChanges();
            TempData["Basari"] = "Kurs kaydınız başarıyla iptal edildi.";
        }
        return RedirectToAction("Index");
    }
}