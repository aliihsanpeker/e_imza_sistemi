namespace EImza.Api.Data.Entities;

/// <summary>Bir kullanıcının kök CA tarafından imzalı X.509 sertifikası.</summary>
public class Certificate
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public string PublicKeyPem { get; set; } = "";
    public string CertificatePem { get; set; } = "";
    public string SerialNumber { get; set; } = "";

    public DateTimeOffset ValidFrom { get; set; }
    public DateTimeOffset ValidTo { get; set; }

    /// <summary>"valid" veya "revoked".</summary>
    public string Status { get; set; } = "valid";

    public DateTimeOffset? RevokedAt { get; set; }
    public string? RevokeReason { get; set; }

    public ICollection<Signature> Signatures { get; set; } = new List<Signature>();
}
