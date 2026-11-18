using EImza.Api.Auth;
using EImza.Api.Data;
using EImza.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Controllers;

/// <summary>
/// Denetim kayıtlarını (activity_log) geriye dönük inceleme için listeler.
/// Admin ve süper admin erişir. Salt okunur.
/// </summary>
[ApiController]
[Route("api/activity-logs")]
[Authorize(Roles = Roles.AdminOrSuperAdmin)]
public class ActivityLogsController(EImzaDbContext db) : ControllerBase
{
    /// <summary>
    /// En yeni kayıtlar. İsteğe bağlı süzme: action, actorType, from/to (tarih aralığı).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ActivityLogResponse>>> List(
        [FromQuery] string? action,
        [FromQuery] string? actorType,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int limit = 200)
    {
        limit = Math.Clamp(limit, 1, 1000);

        var query = db.ActivityLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(l => l.Action == action);
        if (!string.IsNullOrWhiteSpace(actorType)) query = query.Where(l => l.ActorType == actorType);
        if (from is not null) query = query.Where(l => l.CreatedAt >= from);
        if (to is not null) query = query.Where(l => l.CreatedAt <= to);

        var logs = await query
            .OrderByDescending(l => l.CreatedAt)
            .Take(limit)
            .Select(l => new ActivityLogResponse(
                l.Id, l.CreatedAt, l.ActorType, l.ActorId, l.ActorName,
                l.Action, l.Target, l.Detail, l.IpAddress, l.MachineName, l.UserAgent))
            .ToListAsync();

        return Ok(logs);
    }
}
