using System.Security.Claims;
using EImza.Api.Data;
using EImza.Api.Data.Entities;
using Microsoft.AspNetCore.Http;

namespace EImza.Api.Services;

/// <summary>Sistemdeki önemli işlemleri activity_log tablosuna yazar.</summary>
public interface IActivityLogger
{
    Task WriteAsync(string actorType, Guid? actorId, string action,
        string? target = null, string? detail = null, string? ip = null, string? actorName = null);
}

/// <summary>
/// activity_log'a yazar ve HTTP bağlamından otomatik zenginleştirir: IP, makine adı
/// (X-Machine-Name başlığı), uygulama/sürüm (User-Agent) ve kimliği doğrulanmış aktör adı.
/// Arka plan işleri (ör. yedekleme) için HTTP bağlamı yoksa bunlar boş kalır.
/// </summary>
public class ActivityLogger(EImzaDbContext db, IHttpContextAccessor httpContext) : IActivityLogger
{
    public async Task WriteAsync(string actorType, Guid? actorId, string action,
        string? target = null, string? detail = null, string? ip = null, string? actorName = null)
    {
        var ctx = httpContext.HttpContext;

        ip ??= ctx?.Connection.RemoteIpAddress?.ToString();
        actorName ??= ctx?.User.Identity?.IsAuthenticated == true
            ? ctx.User.FindFirstValue(ClaimTypes.Name)
            : null;

        var machineName = Trim(ctx?.Request.Headers["X-Machine-Name"].ToString());
        var userAgent = Trim(ctx?.Request.Headers.UserAgent.ToString());

        db.ActivityLogs.Add(new ActivityLog
        {
            Id = Guid.NewGuid(),
            ActorType = actorType,
            ActorId = actorId,
            ActorName = Trim(actorName),
            Action = action,
            Target = target,
            Detail = detail,
            IpAddress = ip,
            MachineName = machineName,
            UserAgent = userAgent,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    private static string? Trim(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
