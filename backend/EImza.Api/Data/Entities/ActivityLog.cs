namespace EImza.Api.Data.Entities;

/// <summary>Genel işlem kaydı: sistemdeki her önemli eylem.</summary>
public class ActivityLog
{
    public Guid Id { get; set; }

    /// <summary>"admin", "signer", "anonymous" veya "system".</summary>
    public string ActorType { get; set; } = "";

    public Guid? ActorId { get; set; }

    /// <summary>"login", "create_user", "issue_cert", "revoke_cert", "sign", "verify", "publish_app" ...</summary>
    public string Action { get; set; } = "";

    public string? Target { get; set; }

    /// <summary>Ek bilgi (JSON).</summary>
    public string? Detail { get; set; }

    public string? IpAddress { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
