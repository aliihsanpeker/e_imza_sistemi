namespace EImza.Api.Dtos;

public record CreateSignatureRequest(
    string DocumentHash, string SignatureValue, Guid CertificateId,
    string DocumentName, DateTimeOffset SignedAtClient);

public record SignatureResponse(
    Guid Id, string DocumentHash, Guid UserId, string DocumentName,
    DateTimeOffset SignedAtClient, DateTimeOffset RecordedAt);
