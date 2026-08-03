using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using KursKayitSistemi.Models;
using System;
using System.Linq;

namespace KursKayitSistemi.Controllers;

public class AdminController : Controller
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult BasvuruListesi(int? egitmenId, int? kursId, string arananOgrenci, int page = 1)
    {
        int pageSize = 15;

        var sorgu = _context.Basvurular
            .Include(b => b.Kurs)
                .ThenInclude(k => k!.Egitmen)
            .Include(b => b.Ogrenci)
            .AsQueryable();

        if (egitmenId.HasValue)
        {
            sorgu = sorgu.Where(b => b.Kurs!.EgitmenId == egitmenId.Value);
        }

        if (kursId.HasValue)
        {
            sorgu = sorgu.Where(b => b.KursId == kursId.Value);
        }

        if (!string.IsNullOrEmpty(arananOgrenci))
        {
            sorgu = sorgu.Where(b => b.Ogrenci!.OgrenciNo != null && b.Ogrenci.OgrenciNo.Contains(arananOgrenci));
        }

        int totalItems = sorgu.Count();
        int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

        var basvurular = sorgu
            .OrderByDescending(b => b.BasvuruTarihi)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        ViewBag.Egitmenler = new SelectList(_context.Egitmenler.ToList(), "Id", "AdSoyad", egitmenId);
        ViewBag.Kurslar = new SelectList(_context.Kurslar.ToList(), "Id", "KursAdi", kursId);
        ViewBag.ArananOgrenci = arananOgrenci;
        ViewBag.EgitmenId = egitmenId;
        ViewBag.KursId = kursId;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        return View(basvurular);
    }

    [HttpPost]
    public IActionResult BasvuruSil(int id)
    {
        var basvuru = _context.Basvurular.Find(id);
        if (basvuru != null)
        {
            _context.Basvurular.Remove(basvuru);
            _context.SaveChanges();
        }
        return RedirectToAction("BasvuruListesi");
    }

    [HttpGet]
    public IActionResult EgitmenYonetimi()
    {
        var egitmenler = _context.Egitmenler.ToList();
        return View(egitmenler);
    }

    [HttpGet]
    public IActionResult EgitmenEkle()
    {
        return View();
    }

    [HttpPost]
    public IActionResult EgitmenEkle(Egitmen egitmen)
    {
        if (ModelState.IsValid)
        {
            bool egitmenVarMi = _context.Egitmenler.ToList()
                .Any(e => e.AdSoyad.Trim().Equals(egitmen.AdSoyad.Trim(), StringComparison.CurrentCultureIgnoreCase));

            if (egitmenVarMi)
            {
                ModelState.AddModelError("AdSoyad", "Bu isimde bir eğitmen sistemde zaten kayıtlı!");
                return View(egitmen);
            }

            _context.Egitmenler.Add(egitmen);
            _context.SaveChanges();
            return RedirectToAction("EgitmenYonetimi");
        }
        return View(egitmen);
    }

    [HttpGet]
    public IActionResult EgitmenDuzenle(int id)
    {
        var egitmen = _context.Egitmenler.Find(id);
        if (egitmen == null) return NotFound();
        return View(egitmen);
    }

    [HttpPost]
    public IActionResult EgitmenDuzenle(Egitmen egitmen)
    {
        if (ModelState.IsValid)
        {
            bool egitmenVarMi = _context.Egitmenler.ToList()
                .Any(e => e.AdSoyad.Trim().Equals(egitmen.AdSoyad.Trim(), StringComparison.CurrentCultureIgnoreCase) && e.Id != egitmen.Id);

            if (egitmenVarMi)
            {
                ModelState.AddModelError("AdSoyad", "Bu isimde başka bir eğitmen zaten kayıtlı!");
                return View(egitmen);
            }

            _context.Egitmenler.Update(egitmen);
            _context.SaveChanges();
            return RedirectToAction("EgitmenYonetimi");
        }
        return View(egitmen);
    }

    [HttpPost]
    public IActionResult EgitmenSil(int id)
    {
        var egitmen = _context.Egitmenler.Find(id);
        if (egitmen != null)
        {
            _context.Egitmenler.Remove(egitmen);
            _context.SaveChanges();
        }
        return RedirectToAction("EgitmenYonetimi");
    }

    [HttpGet]
    public IActionResult KursYonetimi()
    {
        var kurslar = _context.Kurslar
            .Include(k => k.Egitmen)
            .Include(k => k.Basvurular)
            .ToList();
        return View(kurslar);
    }

    [HttpGet]
    public IActionResult KursEkle()
    {
        ViewBag.Egitmenler = new SelectList(_context.Egitmenler.ToList(), "Id", "AdSoyad");
        return View();
    }

    [HttpPost]
    public IActionResult KursEkle(Kurs kurs)
    {
        if (ModelState.IsValid)
        {
            bool kursVarMi = _context.Kurslar.ToList()
                .Any(k => k.KursAdi.Trim().Equals(kurs.KursAdi.Trim(), StringComparison.CurrentCultureIgnoreCase));

            if (kursVarMi)
            {
                ModelState.AddModelError("KursAdi", "Bu isimde bir kurs zaten mevcut!");
                ViewBag.Egitmenler = new SelectList(_context.Egitmenler.ToList(), "Id", "AdSoyad", kurs.EgitmenId);
                return View(kurs);
            }

            _context.Kurslar.Add(kurs);
            _context.SaveChanges();
            return RedirectToAction("KursYonetimi");
        }
        ViewBag.Egitmenler = new SelectList(_context.Egitmenler.ToList(), "Id", "AdSoyad", kurs.EgitmenId);
        return View(kurs);
    }

    [HttpGet]
    public IActionResult KursDuzenle(int id)
    {
        var kurs = _context.Kurslar.Find(id);
        if (kurs == null) return NotFound();

        ViewBag.Egitmenler = new SelectList(_context.Egitmenler.ToList(), "Id", "AdSoyad", kurs.EgitmenId);
        return View(kurs);
    }

    [HttpPost]
    public IActionResult KursDuzenle(Kurs kurs)
    {
        if (ModelState.IsValid)
        {
            bool kursVarMi = _context.Kurslar.ToList()
                .Any(k => k.KursAdi.Trim().Equals(kurs.KursAdi.Trim(), StringComparison.CurrentCultureIgnoreCase) && k.Id != kurs.Id);

            if (kursVarMi)
            {
                ModelState.AddModelError("KursAdi", "Bu isimde başka bir kurs zaten mevcut!");
                ViewBag.Egitmenler = new SelectList(_context.Egitmenler.ToList(), "Id", "AdSoyad", kurs.EgitmenId);
                return View(kurs);
            }

            _context.Kurslar.Update(kurs);
            _context.SaveChanges();
            return RedirectToAction("KursYonetimi");
        }
        ViewBag.Egitmenler = new SelectList(_context.Egitmenler.ToList(), "Id", "AdSoyad", kurs.EgitmenId);
        return View(kurs);
    }

    [HttpPost]
    public IActionResult KursSil(int id)
    {
        var kurs = _context.Kurslar.Find(id);
        if (kurs != null)
        {
            _context.Kurslar.Remove(kurs);
            _context.SaveChanges();
        }
        return RedirectToAction("KursYonetimi");
    }
}