using System.Security.Claims;
using System.Security.Cryptography;
using EImza.Api.Auth;
using EImza.Api.Data;
using EImza.Api.Data.Entities;
using EImza.Api.Dtos;
using EImza.Api.Services;
using EImza.Core.Crypto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Controllers;

/// <summary>
/// Yönetici yönetimi — yalnızca SÜPER ADMIN. Yeni admin/süper admin oluşturur,
/// listeler, rol verir/alır, parola sıfırlar. Son süper admin korunur.
/// </summary>
[ApiController]
[Route("api/admins")]
[Authorize(Roles = Roles.SuperAdmin)]
public class AdminsController(EImzaDbContext db, IActivityLogger log) : ControllerBase
{
    private Guid ActorId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    private static readonly string[] ManagerRoles = [Roles.Admin, Roles.SuperAdmin];

    /// <summary>Yeni yönetici oluşturur (varsayılan rol: admin).</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAdminRequest req)
    {
        var username = req.Username?.Trim() ?? "";
        if (username.Length < 3)
            return BadRequest(Err("invalid_username", "Kullanıcı adı en az 3 karakter olmalı."));

        if (await db.Users.AnyAsync(u => u.Username == username))
            return Conflict(Err("duplicate_username", "Bu kullanıcı adı zaten var."));

        var role = req.Role == Roles.SuperAdmin ? Roles.SuperAdmin : Roles.Admin;

        var tempPassword = string.IsNullOrWhiteSpace(req.TempPassword)
            ? GenerateTempPassword()
            : req.TempPassword.Trim();
        if (tempPassword.Length < 8)
            return BadRequest(Err("weak_password", "Geçici parola en az 8 karakter olmalı."));

        var admin = new User
        {
            Id = Guid.NewGuid(),
            FullName = string.IsNullOrWhiteSpace(req.FullName) ? username : req.FullName.Trim(),
            Identifier = string.IsNullOrWhiteSpace(req.Identifier) ? username : req.Identifier.Trim(),
            Email = req.Email?.Trim() ?? string.Empty,
            Role = role,
            Username = username,
            PasswordHash = PasswordHasher.Hash(tempPassword),
            Status = "active",
            MustChangePassword = true,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = ActorId,
        };
        db.Users.Add(admin);
        await db.SaveChangesAsync();
        await log.WriteAsync(Roles.SuperAdmin, ActorId, "create_admin", target: admin.Id.ToString(),
            detail: $"{{\"role\":\"{role}\"}}", ip: Ip);

        return CreatedAtAction(nameof(List), null,
            new CreateAdminResponse(admin.Id, username, role, tempPassword));
    }

    /// <summary>Tüm yöneticileri (admin + süper admin) listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AdminResponse>>> List()
    {
        var admins = await db.Users
            .Where(u => u.Role == Roles.Admin || u.Role == Roles.SuperAdmin)
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new AdminResponse(u.Id, u.FullName, u.Username ?? "", u.Email,
                u.Role, u.Status, u.MustChangePassword, u.CreatedAt))
            .ToListAsync();
        return Ok(admins);
    }

    /// <summary>Bir hesabın rolünü değiştirir. "signer" = yönetici yetkisini al.</summary>
    [HttpPatch("{id:guid}/role")]
    public async Task<IActionResult> SetRole(Guid id, [FromBody] SetAdminRoleRequest req)
    {
        if (req.Role is not (Roles.SuperAdmin or Roles.Admin or Roles.Signer))
            return BadRequest(Err("invalid_role", "Rol 'super_admin', 'admin' veya 'signer' olmalı."));

        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        // Yönetici yetkisi vermek için hesabın giriş bilgisi (kullanıcı adı/parola) olmalı.
        if (ManagerRoles.Contains(req.Role) && (user.Username is null || user.PasswordHash is null))
            return BadRequest(Err("no_credentials",
                "Bu hesabın giriş bilgisi yok. Yönetici için yeni hesap oluşturun (POST /api/admins)."));

        // Son aktif süper admini düşürmeyi engelle.
        if (user.Role == Roles.SuperAdmin && req.Role != Roles.SuperAdmin)
        {
            var superCount = await db.Users.CountAsync(u => u.Role == Roles.SuperAdmin && u.Status == "active");
            if (superCount <= 1)
                return BadRequest(Err("last_super_admin", "Son süper adminin yetkisi alınamaz."));
        }

        user.Role = req.Role;
        await db.SaveChangesAsync();
        await log.WriteAsync(Roles.SuperAdmin, ActorId, "set_admin_role", target: id.ToString(),
            detail: $"{{\"role\":\"{req.Role}\"}}", ip: Ip);
        return NoContent();
    }

    /// <summary>Bir yöneticinin parolasını sıfırlar (ilk girişte değiştirmesi gerekir).</summary>
    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, [FromBody] ResetAdminPasswordRequest req)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        if (!ManagerRoles.Contains(user.Role))
            return BadRequest(Err("not_admin", "Bu hesap bir yönetici değil."));

        var tempPassword = string.IsNullOrWhiteSpace(req.TempPassword)
            ? GenerateTempPassword()
            : req.TempPassword.Trim();
        if (tempPassword.Length < 8)
            return BadRequest(Err("weak_password", "Geçici parola en az 8 karakter olmalı."));

        user.PasswordHash = PasswordHasher.Hash(tempPassword);
        user.MustChangePassword = true;
        await db.SaveChangesAsync();
        await log.WriteAsync(Roles.SuperAdmin, ActorId, "reset_admin_password", target: id.ToString(), ip: Ip);
        return Ok(new ResetAdminPasswordResponse(tempPassword));
    }

    private static object Err(string code, string message) => new { error = new { code, message } };

    /// <summary>Elle verilecek, okunması kolay geçici parola üretir.</summary>
    private static string GenerateTempPassword()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        var chars = new char[12];
        for (var i = 0; i < chars.Length; i++)
            chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        return new string(chars);
    }
}
