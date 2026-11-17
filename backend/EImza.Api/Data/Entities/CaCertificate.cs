namespace EImza.Api.Data.Entities;

/// <summary>Kök CA sertifikası (açık). Özel anahtar DB'de tutulmaz.</summary>
public class CaCertificate
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string CertificatePem { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>"active" veya "retired".</summary>
    public string Status { get; set; } = "active";
}
