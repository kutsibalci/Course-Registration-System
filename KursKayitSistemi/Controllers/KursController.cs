using KursKayitSistemi.Models;
using KursKayitSistemi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Controllers;

public class KursController : Controller
{
    private readonly AppDbContext _context;
    private readonly IEnrollmentService _enrollment;

    public KursController(AppDbContext context, IEnrollmentService enrollment)
    {
        _context = context;
        _enrollment = enrollment;
    }

    /// <summary>Public course catalogue. Anonymous visitors see the list without their own enrolments.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(int? egitmenId, CancellationToken ct = default)
    {
        var sorgu = _context.Kurslar
            .AsNoTracking()
            .Include(k => k.Egitmen)
            .AsQueryable();

        if (egitmenId.HasValue)
            sorgu = sorgu.Where(k => k.EgitmenId == egitmenId.Value);

        if (User.Identity?.IsAuthenticated == true && User.GetUserId() is int ogrenciId)
        {
            ViewBag.KayitliKurslar = await _context.Basvurular
                .AsNoTracking()
                .Include(b => b.Kurs)
                    .ThenInclude(k => k!.Egitmen)
                .Where(b => b.OgrenciId == ogrenciId)
                .ToListAsync(ct);
        }

        ViewBag.Egitmenler = new SelectList(
            await _context.Egitmenler.AsNoTracking().OrderBy(e => e.AdSoyad).ToListAsync(ct),
            "Id", "AdSoyad", egitmenId);

        return View(await sorgu.OrderBy(k => k.KursAdi).ToListAsync(ct));
    }

    [HttpPost]
    [Authorize(Roles = Roller.Ogrenci)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BasvuruYap(int id, CancellationToken ct = default)
    {
        if (User.GetUserId() is not int ogrenciId)
            return Forbid();

        var result = await _enrollment.ApplyAsync(id, ogrenciId, ct);

        if (result.Success)
            TempData["Basari"] = "Kursa başarıyla kayıt oldunuz!";
        else
            TempData["Hata"] = result.Error switch
            {
                EnrollmentError.KursBulunamadi => "Kurs bulunamadı.",
                EnrollmentError.ZatenKayitli => "Bu kursa zaten kayıtlısınız!",
                EnrollmentError.KontenjanDolu => "Maalesef bu kursun kontenjanı dolmuştur!",
                _ => "Kayıt işlemi tamamlanamadı."
            };

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = Roller.Ogrenci)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BasvuruIptal(int id, CancellationToken ct = default)
    {
        if (User.GetUserId() is not int ogrenciId)
            return Forbid();

        // The id identifies an application, not its owner. Without the ownership check
        // inside the service, any signed-in student could cancel anyone else's enrolment
        // by guessing an id.
        var result = await _enrollment.CancelAsync(id, ogrenciId, ct);

        if (result.Success)
        {
            TempData["Basari"] = "Kurs kaydınız başarıyla iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        if (result.Error == EnrollmentError.YetkiYok)
            return Forbid();

        TempData["Hata"] = "Kayıt bulunamadı.";
        return RedirectToAction(nameof(Index));
    }
}
