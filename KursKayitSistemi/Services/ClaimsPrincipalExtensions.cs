using System.Security.Claims;

namespace KursKayitSistemi.Services;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Reads the signed-in user's primary key from the NameIdentifier claim.
    /// The previous code looked users up by display name, which is not unique — two
    /// students with the same name resolved to whichever row came back first.
    /// </summary>
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) ? id : null;
    }
}
