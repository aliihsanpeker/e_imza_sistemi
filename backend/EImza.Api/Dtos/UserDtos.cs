namespace EImza.Api.Dtos;

public record CreateUserRequest(string FullName, string Identifier, string Email);

public record UserResponse(
    Guid Id, string FullName, string Identifier, string Email,
    string Role, string Status, DateTimeOffset CreatedAt);

public record UpdateUserStatusRequest(string Status);

/// <summary>Kullanıcı silme talebi. Sebep denetim kaydına yazılır.</summary>
public record DeleteUserRequest(string? Reason);

/// <summary>Bir kullanıcının sertifikası (iptal işlemi için kimlik + durum).</summary>
public record UserCertificateResponse(
    Guid Id, string SerialNumber, string Status,
    DateTimeOffset ValidFrom, DateTimeOffset ValidTo, DateTimeOffset? RevokedAt);
