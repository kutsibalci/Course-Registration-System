namespace KursKayitSistemi.Services;

/// <summary>Role names used in authorization policies and claims. Kept in one place so a typo becomes a compile error rather than a silent authorization bypass.</summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Ogrenci = "Ogrenci";
}
