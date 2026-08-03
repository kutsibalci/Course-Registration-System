using KursKayitSistemi.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KursKayitSistemi.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;

    public AccountController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string kullaniciAdi, string sifre)
    {
        var claims = new List<Claim>();

        
        if (kullaniciAdi == "admin" && sifre == "1234")
        {
            claims.Add(new Claim(ClaimTypes.Name, "Sistem Yöneticisi"));
            claims.Add(new Claim(ClaimTypes.Role, "Admin")); 
        }
        else
        {
            
            var ogrenci = _context.Ogrenciler.FirstOrDefault(o => o.OgrenciNo == kullaniciAdi && o.Sifre == sifre);
            if (ogrenci != null)
            {
                claims.Add(new Claim(ClaimTypes.Name, ogrenci.AdSoyad));
                claims.Add(new Claim(ClaimTypes.Email, ogrenci.Email));
                claims.Add(new Claim(ClaimTypes.Role, "Ogrenci")); 
            }
            else
            {
                ViewBag.Hata = "Kullanıcı adı (Öğrenci No) veya şifre hatalı!";
                return View();
            }
        }

        
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        if (claims.Any(c => c.Value == "Admin"))
            return RedirectToAction("BasvuruListesi", "Admin");
        else
            return RedirectToAction("Index", "Kurs");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Register(Ogrenci yeniOgrenci)
    {
        if (_context.Ogrenciler.Any(o => o.OgrenciNo == yeniOgrenci.OgrenciNo || o.Email == yeniOgrenci.Email))
        {
            ViewBag.KayitHata = "Bu Öğrenci Numarası veya Email zaten sistemde kayıtlı!";
            return View(yeniOgrenci); 
        }

        _context.Ogrenciler.Add(yeniOgrenci);
        _context.SaveChanges();

        
        TempData["KayitBasarili"] = "Kaydınız başarıyla oluşturuldu! Şimdi giriş yapabilirsiniz.";
        return RedirectToAction("Login");
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Account");
    }
}