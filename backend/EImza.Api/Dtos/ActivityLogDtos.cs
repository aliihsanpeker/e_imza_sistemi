namespace EImza.Api.Dtos;

/// <summary>Denetim kaydı satırı (geriye dönük inceleme için).</summary>
public record ActivityLogResponse(
    Guid Id,
    DateTimeOffset CreatedAt,
    string ActorType,
    Guid? ActorId,
    string? ActorName,
    string Action,
    string? Target,
    string? Detail,
    string? IpAddress,
    string? MachineName,
    string? UserAgent);
