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
[Route("api/ca-certificates")]
public class CaCertificatesController(EImzaDbContext db, IActivityLogger log) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Kök CA'nın AÇIK sertifikasını kaydeder (yeni CA kurulumu): yalnızca süper admin.</summary>
    [Authorize(Roles = Roles.SuperAdmin)]
    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterCaRequest req)
    {
        // Yeni kök aktif olur; eskiler emekliye ayrılır.
        var actives = await db.CaCertificates.Where(c => c.Status == "active").ToListAsync();
        foreach (var c in actives) c.Status = "retired";

        var ca = new CaCertificate
        {
            Id = Guid.NewGuid(),
            Name = req.Name,
            CertificatePem = req.CertificatePem,
            CreatedAt = DateTimeOffset.UtcNow,
            Status = "active",
        };
        db.CaCertificates.Add(ca);
        await db.SaveChangesAsync();

        var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await log.WriteAsync("admin", adminId, "register_ca", target: ca.Id.ToString(), ip: Ip);
        return CreatedAtAction(nameof(GetActive), null, new CaResponse(ca.Id, ca.Name, ca.CertificatePem, ca.Status));
    }

    /// <summary>Doğrulama için aktif kök CA (açık).</summary>
    [HttpGet("active")]
    public async Task<ActionResult<CaResponse>> GetActive()
    {
        var ca = await db.CaCertificates.FirstOrDefaultAsync(c => c.Status == "active");
        if (ca is null) return NotFound();
        return Ok(new CaResponse(ca.Id, ca.Name, ca.CertificatePem, ca.Status));
    }
}
