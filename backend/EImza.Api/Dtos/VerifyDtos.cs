namespace EImza.Api.Dtos;

public record VerifyByHashRequest(string DocumentHash);

/// <summary>Result: "valid" | "invalid" | "not_found".</summary>
public record VerifyResponse(
    string Result, string Message,
    string? SignerName = null, DateTimeOffset? SignedAt = null,
    string? CertificateStatus = null, string? DocumentName = null);
