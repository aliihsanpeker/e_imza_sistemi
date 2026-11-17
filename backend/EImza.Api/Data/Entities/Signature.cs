namespace EImza.Api.Data.Entities;

/// <summary>İmza kaydı (çekirdek tablo): belge özeti + imza + imzalayan.</summary>
public class Signature
{
    public Guid Id { get; set; }

    /// <summary>Nihai PDF'in SHA-256 özeti (hex).</summary>
    public string DocumentHash { get; set; } = "";

    /// <summary>ECDSA imza (base64).</summary>
    public string SignatureValue { get; set; } = "";

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid CertificateId { get; set; }
    public Certificate? Certificate { get; set; }

    public string DocumentName { get; set; } = "";
    public string Algorithm { get; set; } = "ECDSA-P256-SHA256";

    /// <summary>İstemcinin beyan ettiği imza zamanı.</summary>
    public DateTimeOffset SignedAtClient { get; set; }

    /// <summary>Sunucuya kayıt zamanı.</summary>
    public DateTimeOffset RecordedAt { get; set; }

    public string? IpAddress { get; set; }
}
