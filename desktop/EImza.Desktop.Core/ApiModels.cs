namespace EImza.Desktop.Core;

public record LoginResult(string Token, bool MustChangePassword, string Role);
public record IdResult(Guid Id);
public record UserResult(Guid Id, string FullName, string Identifier, string Email, string Role, string Status, DateTimeOffset CreatedAt);
public record UserCertificateResult(Guid Id, string SerialNumber, string Status, DateTimeOffset ValidFrom, DateTimeOffset ValidTo, DateTimeOffset? RevokedAt);
public record CaResult(Guid Id, string Name, string CertificatePem, string Status);
public record SignatureResult(Guid Id, string DocumentHash, Guid UserId, string DocumentName, DateTimeOffset SignedAtClient, DateTimeOffset RecordedAt);

// Yönetici yönetimi (yalnızca süper admin)
public record AdminResult(Guid Id, string FullName, string Username, string Email, string Role, string Status, bool MustChangePassword, DateTimeOffset CreatedAt);
public record CreateAdminResult(Guid Id, string Username, string Role, string TempPassword);
public record ResetPasswordResult(string TempPassword);

// Denetim kaydı + sağlık
public record ActivityLogResult(Guid Id, DateTimeOffset CreatedAt, string ActorType, Guid? ActorId, string? ActorName, string Action, string? Target, string? Detail, string? IpAddress, string? MachineName, string? UserAgent);
public record HealthResult(string Status, string Db);

/// <summary>Backend bir hata döndürdüğünde fırlatılır.</summary>
public class ApiException(int status, string body) : Exception($"API hatası ({status}): {body}")
{
    public int Status { get; } = status;
}

/// <summary>İmza öncesi bağlantı kontrolü başarısız olduğunda (backend/DB erişilemez) fırlatılır.</summary>
public class BackendUnavailableException()
    : Exception("Sunucu veya veritabanı bağlantısı yok. Belge İMZALANMADI; lütfen bağlantıyı kontrol edip tekrar deneyin.");
