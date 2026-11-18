namespace EImza.Desktop.Core;

public record LoginResult(string Token, bool MustChangePassword, string Role);
public record IdResult(Guid Id);
public record UserResult(Guid Id, string FullName, string Identifier, string Email, string Role, string Status, DateTimeOffset CreatedAt);
public record CaResult(Guid Id, string Name, string CertificatePem, string Status);

// Yönetici yönetimi (yalnızca süper admin)
public record AdminResult(Guid Id, string FullName, string Username, string Email, string Role, string Status, bool MustChangePassword, DateTimeOffset CreatedAt);
public record CreateAdminResult(Guid Id, string Username, string Role, string TempPassword);
public record ResetPasswordResult(string TempPassword);

/// <summary>Backend bir hata döndürdüğünde fırlatılır.</summary>
public class ApiException(int status, string body) : Exception($"API hatası ({status}): {body}")
{
    public int Status { get; } = status;
}
