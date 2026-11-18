namespace EImza.Api.Data.Entities;

/// <summary>Sistemdeki kullanıcı: süper admin, admin veya imzacı.</summary>
public class User
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = "";
    public string Identifier { get; set; } = "";
    public string Email { get; set; } = "";

    /// <summary>"super_admin", "admin" veya "signer".</summary>
    public string Role { get; set; } = "signer";

    /// <summary>Yalnızca admin/süper admin için giriş adı.</summary>
    public string? Username { get; set; }

    /// <summary>Yalnızca admin/süper admin için Argon2 parola özeti.</summary>
    public string? PasswordHash { get; set; }

    /// <summary>"active" veya "passive".</summary>
    public string Status { get; set; } = "active";

    /// <summary>İlk girişte parola değişimi zorunlu mu (seed admin için true).</summary>
    public bool MustChangePassword { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public ICollection<Certificate> Certificates { get; set; } = new List<Certificate>();
    public ICollection<Signature> Signatures { get; set; } = new List<Signature>();
}
