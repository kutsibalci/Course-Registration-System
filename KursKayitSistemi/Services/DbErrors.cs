using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Services;

internal static class DbErrors
{
    /// <summary>
    /// True when the update failed because it violated a unique index.
    /// Matched on the provider message rather than a numeric code so the same check works
    /// for SQLite ("UNIQUE constraint failed") and PostgreSQL ("duplicate key value
    /// violates unique constraint") without the services referencing a provider package.
    /// </summary>
    public static bool IsUniqueViolation(DbUpdateException ex)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
        {
            if (e.Message.Contains("unique", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
