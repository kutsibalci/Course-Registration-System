using KursKayitSistemi.Models;
using KursKayitSistemi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Controllers;

/// <summary>
/// Management area. The class-level role requirement is the whole point of this
/// controller's security: without it every action below — including the delete
/// endpoints — was reachable by an anonymous request.
/// </summary>
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private const int PageSize = 15;

    private readonly AppDbContext _context;
    private readonly IEnrollmentService _enrollment;

    public AdminController(AppDbContext context, IEnrollmentService enrollment)
    {
        _context = context;
        _enrollment = enrollment;
    }

    [HttpGet]
    public async Task<IActionResult> BasvuruListesi(
        int? egitmenId, int? kursId, string? arananOgrenci, int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(1, page);

        var sorgu = _context.Basvurular
            .AsNoTracking()
            .Include(b => b.Kurs)
                .ThenInclude(k => k!.Egitmen)
            .Include(b => b.Ogrenci)
            .AsQueryable();

        if (egitmenId.HasValue)
            sorgu = sorgu.Where(b => b.Kurs!.EgitmenId == egitmenId.Value);

        if (kursId.HasValue)
            sorgu = sorgu.Where(b => b.KursId == kursId.Value);

        if (!string.IsNullOrWhiteSpace(arananOgrenci))
            sorgu = sorgu.Where(b => b.Ogrenci!.OgrenciNo.Contains(arananOgrenci));

        var totalItems = await sorgu.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalItems / (double)PageSize);

        var basvurular = await sorgu
            .OrderByDescending(b => b.BasvuruTarihi)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(ct);

        ViewBag.Egitmenler = new SelectList(
            await _context.Egitmenler.AsNoTracking().OrderBy(e => e.AdSoyad).ToListAsync(ct), "Id", "AdSoyad", egitmenId);
        ViewBag.Kurslar = new SelectList(
            await _context.Kurslar.AsNoTracking().OrderBy(k => k.KursAdi).ToListAsync(ct), "Id", "KursAdi", kursId);

        ViewBag.ArananOgrenci = arananOgrenci;
        ViewBag.EgitmenId = egitmenId;
        ViewBag.KursId = kursId;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        return View(basvurular);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BasvuruSil(int id, CancellationToken ct = default)
    {
        // Goes through the service so the course's seat counter is released too;
        // deleting the row directly would leave the course permanently short a seat.
        await _enrollment.CancelAsAdminAsync(id, ct);
        return RedirectToAction(nameof(BasvuruListesi));
    }

    // ---------------------------------------------------------------- instructors

    [HttpGet]
    public async Task<IActionResult> EgitmenYonetimi(CancellationToken ct = default)
        => View(await _context.Egitmenler.AsNoTracking().OrderBy(e => e.AdSoyad).ToListAsync(ct));

    [HttpGet]
    public IActionResult EgitmenEkle() => View(new Egitmen());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EgitmenEkle(Egitmen egitmen, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
            return View(egitmen);

        egitmen.AdSoyad = egitmen.AdSoyad.Trim();

        if (await EgitmenAdiKullanimdaAsync(egitmen.AdSoyad, haricId: null, ct))
        {
            ModelState.AddModelError(nameof(Egitmen.AdSoyad), "Bu isimde bir eğitmen sistemde zaten kayıtlı!");
            return View(egitmen);
        }

        _context.Egitmenler.Add(egitmen);
        await _context.SaveChangesAsync(ct);
        return RedirectToAction(nameof(EgitmenYonetimi));
    }

    [HttpGet]
    public async Task<IActionResult> EgitmenDuzenle(int id, CancellationToken ct = default)
    {
        var egitmen = await _context.Egitmenler.FindAsync([id], ct);
        return egitmen is null ? NotFound() : View(egitmen);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EgitmenDuzenle(Egitmen egitmen, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
            return View(egitmen);

        egitmen.AdSoyad = egitmen.AdSoyad.Trim();

        if (await EgitmenAdiKullanimdaAsync(egitmen.AdSoyad, haricId: egitmen.Id, ct))
        {
            ModelState.AddModelError(nameof(Egitmen.AdSoyad), "Bu isimde başka bir eğitmen zaten kayıtlı!");
            return View(egitmen);
        }

        if (!await _context.Egitmenler.AnyAsync(e => e.Id == egitmen.Id, ct))
            return NotFound();

        _context.Egitmenler.Update(egitmen);
        await _context.SaveChangesAsync(ct);
        return RedirectToAction(nameof(EgitmenYonetimi));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EgitmenSil(int id, CancellationToken ct = default)
    {
        // The foreign key is Restrict, so check first and explain rather than letting
        // the database throw an unhandled exception into the user's face.
        if (await _context.Kurslar.AnyAsync(k => k.EgitmenId == id, ct))
        {
            TempData["Hata"] = "Bu eğitmene bağlı kurslar olduğu için silinemez. Önce kursları silin veya başka bir eğitmene atayın.";
            return RedirectToAction(nameof(EgitmenYonetimi));
        }

        await _context.Egitmenler.Where(e => e.Id == id).ExecuteDeleteAsync(ct);
        return RedirectToAction(nameof(EgitmenYonetimi));
    }

    // -------------------------------------------------------------------- courses

    [HttpGet]
    public async Task<IActionResult> KursYonetimi(CancellationToken ct = default)
        => View(await _context.Kurslar
            .AsNoTracking()
            .Include(k => k.Egitmen)
            .Include(k => k.Basvurular)
            .OrderBy(k => k.KursAdi)
            .ToListAsync(ct));

    [HttpGet]
    public async Task<IActionResult> KursEkle(CancellationToken ct = default)
    {
        await EgitmenListesiDoldurAsync(null, ct);
        return View(new Kurs());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KursEkle(Kurs kurs, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
        {
            await EgitmenListesiDoldurAsync(kurs.EgitmenId, ct);
            return View(kurs);
        }

        kurs.KursAdi = kurs.KursAdi.Trim();

        if (await KursAdiKullanimdaAsync(kurs.KursAdi, haricId: null, ct))
        {
            ModelState.AddModelError(nameof(Kurs.KursAdi), "Bu isimde bir kurs zaten mevcut!");
            await EgitmenListesiDoldurAsync(kurs.EgitmenId, ct);
            return View(kurs);
        }

        if (!await _context.Egitmenler.AnyAsync(e => e.Id == kurs.EgitmenId, ct))
        {
            ModelState.AddModelError(nameof(Kurs.EgitmenId), "Seçilen eğitmen bulunamadı.");
            await EgitmenListesiDoldurAsync(kurs.EgitmenId, ct);
            return View(kurs);
        }

        kurs.KayitliSayisi = 0;
        _context.Kurslar.Add(kurs);
        await _context.SaveChangesAsync(ct);
        return RedirectToAction(nameof(KursYonetimi));
    }

    [HttpGet]
    public async Task<IActionResult> KursDuzenle(int id, CancellationToken ct = default)
    {
        var kurs = await _context.Kurslar.FindAsync([id], ct);
        if (kurs is null) return NotFound();

        await EgitmenListesiDoldurAsync(kurs.EgitmenId, ct);
        return View(kurs);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KursDuzenle(Kurs kurs, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
        {
            await EgitmenListesiDoldurAsync(kurs.EgitmenId, ct);
            return View(kurs);
        }

        kurs.KursAdi = kurs.KursAdi.Trim();

        var mevcut = await _context.Kurslar.FirstOrDefaultAsync(k => k.Id == kurs.Id, ct);
        if (mevcut is null) return NotFound();

        if (await KursAdiKullanimdaAsync(kurs.KursAdi, haricId: kurs.Id, ct))
        {
            ModelState.AddModelError(nameof(Kurs.KursAdi), "Bu isimde başka bir kurs zaten mevcut!");
            await EgitmenListesiDoldurAsync(kurs.EgitmenId, ct);
            return View(kurs);
        }

        // Capacity may not be lowered below the students already enrolled — otherwise the
        // course is silently over capacity and no further cancellation can fix it.
        if (kurs.Kontenjan < mevcut.KayitliSayisi)
        {
            ModelState.AddModelError(nameof(Kurs.Kontenjan),
                $"Kontenjan mevcut kayıtlı öğrenci sayısından ({mevcut.KayitliSayisi}) küçük olamaz.");
            await EgitmenListesiDoldurAsync(kurs.EgitmenId, ct);
            return View(kurs);
        }

        mevcut.KursAdi = kurs.KursAdi;
        mevcut.Kontenjan = kurs.Kontenjan;
        mevcut.EgitmenId = kurs.EgitmenId;

        await _context.SaveChangesAsync(ct);
        return RedirectToAction(nameof(KursYonetimi));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KursSil(int id, CancellationToken ct = default)
    {
        await _context.Kurslar.Where(k => k.Id == id).ExecuteDeleteAsync(ct);
        return RedirectToAction(nameof(KursYonetimi));
    }

    // --------------------------------------------------------------------- helpers

    // Comparison happens in SQL. The old version called .ToList() first, pulling every
    // instructor (or course) into memory on each add and edit just to compare names.
    private Task<bool> EgitmenAdiKullanimdaAsync(string adSoyad, int? haricId, CancellationToken ct)
    {
        var normalized = adSoyad.ToLower();
        return _context.Egitmenler
            .AnyAsync(e => e.AdSoyad.ToLower() == normalized && (haricId == null || e.Id != haricId), ct);
    }

    private Task<bool> KursAdiKullanimdaAsync(string kursAdi, int? haricId, CancellationToken ct)
    {
        var normalized = kursAdi.ToLower();
        return _context.Kurslar
            .AnyAsync(k => k.KursAdi.ToLower() == normalized && (haricId == null || k.Id != haricId), ct);
    }

    private async Task EgitmenListesiDoldurAsync(int? seciliId, CancellationToken ct)
        => ViewBag.Egitmenler = new SelectList(
            await _context.Egitmenler.AsNoTracking().OrderBy(e => e.AdSoyad).ToListAsync(ct),
            "Id", "AdSoyad", seciliId);
}
