namespace KursKayitSistemi.Services;

public enum EnrollmentError
{
    None = 0,
    KursBulunamadi,
    ZatenKayitli,
    KontenjanDolu,
    BasvuruBulunamadi,
    /// <summary>The application exists but belongs to a different student.</summary>
    YetkiYok
}

public sealed record EnrollmentResult(bool Success, EnrollmentError Error)
{
    public static readonly EnrollmentResult Ok = new(true, EnrollmentError.None);
    public static EnrollmentResult Fail(EnrollmentError error) => new(false, error);
}

public interface IEnrollmentService
{
    /// <summary>
    /// Enrols a student on a course if there is room. Capacity is claimed atomically, so
    /// concurrent callers cannot push the course past its <c>Kontenjan</c>.
    /// </summary>
    Task<EnrollmentResult> ApplyAsync(int kursId, int ogrenciId, CancellationToken ct = default);

    /// <summary>
    /// Cancels an application on behalf of a student. Fails with <see cref="EnrollmentError.YetkiYok"/>
    /// when the application belongs to someone else — the id alone is not authorization.
    /// </summary>
    Task<EnrollmentResult> CancelAsync(int basvuruId, int ogrenciId, CancellationToken ct = default);

    /// <summary>Cancels any application. Callers must already have enforced the admin role.</summary>
    Task<EnrollmentResult> CancelAsAdminAsync(int basvuruId, CancellationToken ct = default);
}
