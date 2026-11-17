namespace EImza.Api.Data.Entities;

/// <summary>Doğrulama denemelerinin kaydı (sahte belge tespiti / denetim izi).</summary>
public class VerificationLog
{
    public Guid Id { get; set; }
    public string DocumentHash { get; set; } = "";
    public string? DocumentName { get; set; }

    /// <summary>"valid", "invalid" veya "not_found".</summary>
    public string Result { get; set; } = "";

    public Guid? MatchedSignatureId { get; set; }
    public DateTimeOffset VerifiedAt { get; set; }
    public string? IpAddress { get; set; }
}
