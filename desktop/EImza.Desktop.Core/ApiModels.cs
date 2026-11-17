namespace EImza.Desktop.Core;

public record LoginResult(string Token, bool MustChangePassword);
public record IdResult(Guid Id);
public record UserResult(Guid Id, string FullName, string Identifier, string Email, string Role, string Status, DateTimeOffset CreatedAt);
public record CaResult(Guid Id, string Name, string CertificatePem, string Status);

/// <summary>Backend bir hata döndürdüğünde fırlatılır.</summary>
public class ApiException(int status, string body) : Exception($"API hatası ({status}): {body}")
{
    public int Status { get; } = status;
}
