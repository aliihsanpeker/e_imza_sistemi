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
[Route("api/users")]
[Authorize(Roles = Roles.AdminOrSuperAdmin)]
public class UsersController(EImzaDbContext db, IActivityLogger log) : ControllerBase
{
    private Guid AdminId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest req)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = req.FullName,
            Identifier = req.Identifier,
            Email = req.Email,
            Role = "signer",
            Status = "active",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = AdminId,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        await log.WriteAsync("admin", AdminId, "create_user", target: user.Id.ToString(), ip: Ip);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, new { id = user.Id });
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserResponse>>> List()
    {
        var users = await db.Users
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new UserResponse(u.Id, u.FullName, u.Identifier, u.Email, u.Role, u.Status, u.CreatedAt))
            .ToListAsync();
        return Ok(users);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserResponse>> GetById(Guid id)
    {
        var u = await db.Users.FindAsync(id);
        if (u is null) return NotFound();
        return Ok(new UserResponse(u.Id, u.FullName, u.Identifier, u.Email, u.Role, u.Status, u.CreatedAt));
    }

    // Kullanıcı aktif/pasif durumunu değiştirmek bir yönetim işlemidir: yalnızca süper admin.
    [Authorize(Roles = Roles.SuperAdmin)]
    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateUserStatusRequest req)
    {
        if (req.Status is not ("active" or "passive"))
            return BadRequest(new { error = new { code = "invalid_status", message = "Durum 'active' veya 'passive' olmalı." } });

        var u = await db.Users.FindAsync(id);
        if (u is null) return NotFound();

        u.Status = req.Status;
        await db.SaveChangesAsync();
        await log.WriteAsync("admin", AdminId, "update_user_status", target: id.ToString(), detail: $"{{\"status\":\"{req.Status}\"}}", ip: Ip);
        return NoContent();
    }

    /// <summary>Bir kullanıcının sertifikaları (iptal işlemi için kimlik/durum lazım).</summary>
    [HttpGet("{id:guid}/certificates")]
    public async Task<ActionResult<IEnumerable<UserCertificateResponse>>> ListCertificates(Guid id)
    {
        if (!await db.Users.AnyAsync(u => u.Id == id)) return NotFound();

        var certs = await db.Certificates
            .Where(c => c.UserId == id)
            .OrderByDescending(c => c.ValidFrom)
            .Select(c => new UserCertificateResponse(c.Id, c.SerialNumber, c.Status, c.ValidFrom, c.ValidTo, c.RevokedAt))
            .ToListAsync();
        return Ok(certs);
    }

    // Kullanıcıyı kalıcı silmek bir güvenlik/yönetim işlemidir: yalnızca süper admin.
    // Kullanıcı + sertifikaları + imza kayıtları silinir; denetim (activity_logs)
    // ve doğrulama (verification_logs) kayıtları KORUNUR (silme işlemi de loglanır).
    [Authorize(Roles = Roles.SuperAdmin)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromBody] DeleteUserRequest? req)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        // Güvenlik: kişi kendi hesabını silemez (kilitlenme/yanlışlık önlenir).
        if (id == AdminId)
            return BadRequest(new { error = new { code = "cannot_delete_self", message = "Kendi hesabınızı silemezsiniz." } });

        // Güvenlik: sistemdeki son süper admin silinemez (erişim kaybı önlenir).
        if (user.Role == "super_admin" && await db.Users.CountAsync(u => u.Role == "super_admin") <= 1)
            return BadRequest(new { error = new { code = "last_super_admin", message = "Sistemdeki son süper admin silinemez." } });

        var certs = await db.Certificates.Where(c => c.UserId == id).ToListAsync();
        var sigs = await db.Signatures.Where(s => s.UserId == id).ToListAsync();

        // FK'ler Restrict olduğundan sırayla temizlenir: önce imzalar, sonra sertifikalar, en son kullanıcı.
        db.Signatures.RemoveRange(sigs);
        db.Certificates.RemoveRange(certs);
        db.Users.Remove(user);
        await db.SaveChangesAsync();

        var detail = System.Text.Json.JsonSerializer.Serialize(new
        {
            full_name = user.FullName,
            identifier = user.Identifier,
            role = user.Role,
            removed_certificates = certs.Count,
            removed_signatures = sigs.Count,
            reason = string.IsNullOrWhiteSpace(req?.Reason) ? null : req!.Reason.Trim(),
        });
        await log.WriteAsync("admin", AdminId, "delete_user", target: id.ToString(), detail: detail, ip: Ip);
        return NoContent();
    }
}
