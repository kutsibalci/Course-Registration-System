using KursKayitSistemi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KursKayitSistemi.Controllers;

/// <summary>
/// Alternative entry point for enrolment. It used to carry a second, weaker copy of the
/// logic in <see cref="KursController"/> — it never checked capacity at all — so both now
/// call the same service.
/// </summary>
[Authorize(Roles = Roller.Ogrenci)]
public class BasvuruController : Controller
{
    private readonly IEnrollmentService _enrollment;

    public BasvuruController(IEnrollmentService enrollment)
    {
        _enrollment = enrollment;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Yap(int kursId, CancellationToken ct = default)
    {
        if (User.GetUserId() is not int ogrenciId)
            return Forbid();

        var result = await _enrollment.ApplyAsync(kursId, ogrenciId, ct);

        if (result.Success)
            return RedirectToAction(nameof(Basarili));

        TempData["Hata"] = result.Error switch
        {
            EnrollmentError.KursBulunamadi => "Kurs bulunamadı.",
            EnrollmentError.ZatenKayitli => "Bu kursa zaten kayıtlısınız!",
            EnrollmentError.KontenjanDolu => "Maalesef bu kursun kontenjanı dolmuştur!",
            _ => "Başvuru tamamlanamadı."
        };

        return RedirectToAction(nameof(KursController.Index), "Kurs");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int basvuruId, CancellationToken ct = default)
    {
        if (User.GetUserId() is not int ogrenciId)
            return Forbid();

        var result = await _enrollment.CancelAsync(basvuruId, ogrenciId, ct);

        if (result.Error == EnrollmentError.YetkiYok)
            return Forbid();

        return RedirectToAction(nameof(KursController.Index), "Kurs");
    }

    [HttpGet]
    public IActionResult Basarili() => View();
}
