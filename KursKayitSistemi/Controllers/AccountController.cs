using System.Security.Claims;
using KursKayitSistemi.Services;
using KursKayitSistemi.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KursKayitSistemi.Controllers;

public class AccountController : Controller
{
    private readonly IAccountService _accounts;
    private readonly ILogger<AccountController> _logger;

    public AccountController(IAccountService accounts, ILogger<AccountController> logger)
    {
        _accounts = accounts;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new GirisViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(GirisViewModel model, string? returnUrl = null, CancellationToken ct = default)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        var user = await _accounts.AuthenticateAsync(model.KullaniciAdi, model.Sifre, ct);

        if (user is null)
        {
            // Deliberately does not distinguish "no such user" from "wrong password".
            ModelState.AddModelError(string.Empty, "Kullanıcı adı veya şifre hatalı!");
            _logger.LogWarning("Basarisiz giris denemesi: {KullaniciAdi}", model.KullaniciAdi);
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.AdSoyad),
            new(ClaimTypes.Role, user.Role)
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
            claims.Add(new Claim(ClaimTypes.Email, user.Email));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        // Only follow a relative return URL — an absolute one turns the login form into
        // an open redirect that can be used to make a phishing link look legitimate.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return user.Role == Roller.Admin
            ? RedirectToAction(nameof(AdminController.BasvuruListesi), "Admin")
            : RedirectToAction(nameof(KursController.Index), "Kurs");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register() => View(new KayitViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(KayitViewModel model, CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _accounts.RegisterAsync(model.OgrenciNo, model.AdSoyad, model.Email, model.Sifre, ct);

        if (!result.Success)
        {
            var alan = result.Error == RegistrationError.DuplicateEmail
                ? nameof(KayitViewModel.Email)
                : nameof(KayitViewModel.OgrenciNo);

            var mesaj = result.Error == RegistrationError.DuplicateEmail
                ? "Bu email adresi zaten kayıtlı."
                : "Bu öğrenci numarası zaten kayıtlı.";

            ModelState.AddModelError(alan, mesaj);
            return View(model);
        }

        TempData["KayitBasarili"] = "Kaydınız başarıyla oluşturuldu! Şimdi giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
