using KursKayitSistemi.Models;
using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Services;

/// <summary>
/// Owns the two rules that the controllers used to enforce with a read followed by a write:
/// a course cannot exceed its capacity, and a student cannot appear on it twice.
/// </summary>
public sealed class EnrollmentService : IEnrollmentService
{
    private readonly AppDbContext _db;
    private readonly ILogger<EnrollmentService> _logger;

    public EnrollmentService(AppDbContext db, ILogger<EnrollmentService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<EnrollmentResult> ApplyAsync(int kursId, int ogrenciId, CancellationToken ct = default)
    {
        if (!await _db.Kurslar.AnyAsync(k => k.Id == kursId, ct))
            return EnrollmentResult.Fail(EnrollmentError.KursBulunamadi);

        if (await _db.Basvurular.AnyAsync(b => b.KursId == kursId && b.OgrenciId == ogrenciId, ct))
            return EnrollmentResult.Fail(EnrollmentError.ZatenKayitli);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // Claim a seat and check capacity in the same statement. The previous version
        // counted the applications, compared against Kontenjan, then inserted — two
        // requests could both read the same count and both be let through.
        var seatClaimed = await _db.Kurslar
            .Where(k => k.Id == kursId && k.KayitliSayisi < k.Kontenjan)
            .ExecuteUpdateAsync(s => s.SetProperty(k => k.KayitliSayisi, k => k.KayitliSayisi + 1), ct);

        if (seatClaimed == 0)
        {
            await tx.RollbackAsync(ct);
            return EnrollmentResult.Fail(EnrollmentError.KontenjanDolu);
        }

        _db.Basvurular.Add(new Basvuru
        {
            KursId = kursId,
            OgrenciId = ogrenciId,
            BasvuruTarihi = DateTime.UtcNow
        });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            // Lost a race against another request for the same (course, student).
            // Roll back so the seat we just claimed is released.
            await tx.RollbackAsync(ct);
            _db.ChangeTracker.Clear();
            return EnrollmentResult.Fail(EnrollmentError.ZatenKayitli);
        }

        await tx.CommitAsync(ct);
        _db.ChangeTracker.Clear();

        _logger.LogInformation("Ogrenci {OgrenciId} kurs {KursId} kaydini tamamladi.", ogrenciId, kursId);
        return EnrollmentResult.Ok;
    }

    public Task<EnrollmentResult> CancelAsync(int basvuruId, int ogrenciId, CancellationToken ct = default)
        => CancelCoreAsync(basvuruId, ogrenciId, ct);

    public Task<EnrollmentResult> CancelAsAdminAsync(int basvuruId, CancellationToken ct = default)
        => CancelCoreAsync(basvuruId, sahipOgrenciId: null, ct);

    private async Task<EnrollmentResult> CancelCoreAsync(int basvuruId, int? sahipOgrenciId, CancellationToken ct)
    {
        var basvuru = await _db.Basvurular
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == basvuruId, ct);

        if (basvuru is null)
            return EnrollmentResult.Fail(EnrollmentError.BasvuruBulunamadi);

        if (sahipOgrenciId is int sahip && basvuru.OgrenciId != sahip)
        {
            _logger.LogWarning(
                "Ogrenci {OgrenciId} kendisine ait olmayan {BasvuruId} numarali basvuruyu silmeye calisti.",
                sahip, basvuruId);
            return EnrollmentResult.Fail(EnrollmentError.YetkiYok);
        }

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var silinen = await _db.Basvurular
            .Where(b => b.Id == basvuruId)
            .ExecuteDeleteAsync(ct);

        if (silinen == 0)
        {
            await tx.RollbackAsync(ct);
            return EnrollmentResult.Fail(EnrollmentError.BasvuruBulunamadi);
        }

        // Guarded so a double cancellation cannot drive the counter negative.
        await _db.Kurslar
            .Where(k => k.Id == basvuru.KursId && k.KayitliSayisi > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(k => k.KayitliSayisi, k => k.KayitliSayisi - 1), ct);

        await tx.CommitAsync(ct);
        _db.ChangeTracker.Clear();

        return EnrollmentResult.Ok;
    }
}
