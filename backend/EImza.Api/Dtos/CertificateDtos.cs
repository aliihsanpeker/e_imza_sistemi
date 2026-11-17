namespace EImza.Api.Dtos;

public record RegisterCertificateRequest(
    Guid UserId, string PublicKeyPem, string CertificatePem,
    string SerialNumber, DateTimeOffset ValidFrom, DateTimeOffset ValidTo);

public record CertificateResponse(
    Guid Id, Guid UserId, string SerialNumber,
    DateTimeOffset ValidFrom, DateTimeOffset ValidTo, string Status, string CertificatePem);

public record RevokeCertificateRequest(string Reason);

public record RegisterCaRequest(string Name, string CertificatePem);

public record CaResponse(Guid Id, string Name, string CertificatePem, string Status);
