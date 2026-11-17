using EImza.Api.Data;
using EImza.Api.Data.Entities;

namespace EImza.Api.Services;

/// <summary>Sistemdeki önemli işlemleri activity_log tablosuna yazar.</summary>
public interface IActivityLogger
{
    Task WriteAsync(string actorType, Guid? actorId, string action,
        string? target = null, string? detail = null, string? ip = null);
}

public class ActivityLogger(EImzaDbContext db) : IActivityLogger
{
    public async Task WriteAsync(string actorType, Guid? actorId, string action,
        string? target = null, string? detail = null, string? ip = null)
    {
        db.ActivityLogs.Add(new ActivityLog
        {
            Id = Guid.NewGuid(),
            ActorType = actorType,
            ActorId = actorId,
            Action = action,
            Target = target,
            Detail = detail,
            IpAddress = ip,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }
}
