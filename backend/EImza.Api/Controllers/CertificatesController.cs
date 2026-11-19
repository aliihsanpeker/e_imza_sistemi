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
[Route("api/certificates")]
public class CertificatesController(EImzaDbContext db, IActivityLogger log) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();
    private Guid AdminId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Admin, anahtar üretimi sonrası kullanıcının açık anahtar/sertifikasını kaydeder.</summary>
    [Authorize(Roles = Roles.AdminOrSuperAdmin)]
    [HttpPost]
    public async Task<IActionResult> Register([FromBody] RegisterCertificateRequest req)
    {
        if (!await db.Users.AnyAsync(u => u.Id == req.UserId))
            return BadRequest(new { error = new { code = "user_not_found", message = "Kullanıcı bulunamadı." } });

        var cert = new Certificate
        {
            Id = Guid.NewGuid(),
            UserId = req.UserId,
            PublicKeyPem = req.PublicKeyPem,
            CertificatePem = req.CertificatePem,
            SerialNumber = req.SerialNumber,
            ValidFrom = req.ValidFrom,
            ValidTo = req.ValidTo,
            Status = "valid",
        };
        db.Certificates.Add(cert);
        await db.SaveChangesAsync();
        await log.WriteAsync("admin", AdminId, "issue_cert", target: cert.Id.ToString(), ip: Ip);
        return CreatedAtAction(nameof(GetById), new { id = cert.Id },
            new CertificateResponse(cert.Id, cert.UserId, cert.SerialNumber, cert.ValidFrom, cert.ValidTo, cert.Status, cert.CertificatePem));
    }

    // Sertifika iptali bir güvenlik/yönetim işlemidir: yalnızca süper admin.
    [Authorize(Roles = Roles.SuperAdmin)]
    [HttpPost("{id:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid id, [FromBody] RevokeCertificateRequest req)
    {
        var cert = await db.Certificates.FindAsync(id);
        if (cert is null) return NotFound();

        cert.Status = "revoked";
        cert.RevokedAt = DateTimeOffset.UtcNow;
        cert.RevokeReason = req.Reason;
        await db.SaveChangesAsync();
        await log.WriteAsync("admin", AdminId, "revoke_cert", target: id.ToString(), ip: Ip);
        return NoContent();
    }

    /// <summary>Doğrulama için sertifika (açık).</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CertificateResponse>> GetById(Guid id)
    {
        var c = await db.Certificates.FindAsync(id);
        if (c is null) return NotFound();
        return Ok(new CertificateResponse(c.Id, c.UserId, c.SerialNumber, c.ValidFrom, c.ValidTo, c.Status, c.CertificatePem));
    }
}
