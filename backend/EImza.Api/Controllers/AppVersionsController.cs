using System.Security.Claims;
using EImza.Api.Auth;
using EImza.Api.Data;
using EImza.Api.Data.Entities;
using EImza.Api.Dtos;
using EImza.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Controllers;

[ApiController]
[Route("api/app")]
public class AppVersionsController(EImzaDbContext db, IActivityLogger log) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>En son masaüstü uygulama sürümü (herkese açık).</summary>
    [HttpGet("latest")]
    public async Task<ActionResult<AppVersionResponse>> Latest()
    {
        var v = await db.AppVersions.OrderByDescending(a => a.PublishedAt).FirstOrDefaultAsync();
        if (v is null) return NotFound();
        var url = $"{Request.Scheme}://{Request.Host}/api/app/download/{v.Version}";
        return Ok(new AppVersionResponse(v.Version, url, v.Notes, v.IsMandatory));
    }

    /// <summary>Uygulama kurulum dosyasını indirir (herkese açık).</summary>
    [HttpGet("download/{version}")]
    public async Task<IActionResult> Download(string version)
    {
        var v = await db.AppVersions.FirstOrDefaultAsync(a => a.Version == version);
        if (v is null || !System.IO.File.Exists(v.FilePath))
            return NotFound(new { error = new { code = "not_found", message = "Kurulum dosyası bulunamadı." } });

        var fileName = Path.GetFileName(v.FilePath);
        return PhysicalFile(v.FilePath, "application/octet-stream", fileName);
    }

    /// <summary>Admin yeni sürüm yayınlar.</summary>
    [Authorize(Roles = Roles.AdminOrSuperAdmin)]
    [HttpPost("versions")]
    public async Task<IActionResult> Publish([FromBody] CreateAppVersionRequest req)
    {
        if (await db.AppVersions.AnyAsync(a => a.Version == req.Version))
            return Conflict(new { error = new { code = "duplicate_version", message = "Bu sürüm zaten var." } });

        var v = new AppVersion
        {
            Id = Guid.NewGuid(),
            Version = req.Version,
            FilePath = req.FilePath,
            Notes = req.Notes,
            IsMandatory = req.IsMandatory,
            PublishedAt = DateTimeOffset.UtcNow,
        };
        db.AppVersions.Add(v);
        await db.SaveChangesAsync();

        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await log.WriteAsync("admin", adminId, "publish_app", target: v.Version, ip: Ip);
        return CreatedAtAction(nameof(Latest), null, new { id = v.Id, version = v.Version });
    }
}
