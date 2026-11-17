namespace EImza.Api.Data.Entities;

/// <summary>Masaüstü uygulamasının dağıtılacak sürümleri.</summary>
public class AppVersion
{
    public Guid Id { get; set; }
    public string Version { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string? Notes { get; set; }
    public bool IsMandatory { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
}
