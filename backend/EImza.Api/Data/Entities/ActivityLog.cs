namespace EImza.Api.Data.Entities;

/// <summary>Genel işlem kaydı: sistemdeki her önemli eylem.</summary>
public class ActivityLog
{
    public Guid Id { get; set; }

    /// <summary>"super_admin", "admin", "signer", "anonymous" veya "system".</summary>
    public string ActorType { get; set; } = "";

    public Guid? ActorId { get; set; }

    /// <summary>Okunabilir aktör (kullanıcı adı/ad soyad) — geriye dönük inceleme için.</summary>
    public string? ActorName { get; set; }

    /// <summary>"login", "create_user", "issue_cert", "revoke_cert", "sign", "verify", "publish_app" ...</summary>
    public string Action { get; set; } = "";

    public string? Target { get; set; }

    /// <summary>Ek bilgi (JSON).</summary>
    public string? Detail { get; set; }

    public string? IpAddress { get; set; }

    /// <summary>İşlemin yapıldığı bilgisayar (istemcinin gönderdiği makine adı).</summary>
    public string? MachineName { get; set; }

    /// <summary>İstemci uygulama + sürüm (User-Agent).</summary>
    public string? UserAgent { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
