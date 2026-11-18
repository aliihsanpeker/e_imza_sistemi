using System.Security.Claims;
using EImza.Api.Auth;
using EImza.Api.Data;
using EImza.Api.Dtos;
using EImza.Api.Services;
using EImza.Core.Crypto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(EImzaDbContext db, TokenService tokens, IActivityLogger log, LoginThrottle throttle) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var username = req.Username ?? "";

        // Kaba kuvvet koruması: çok sayıda hatalı denemeden sonra geçici kilit.
        if (throttle.IsLocked(username, out var retryAfter))
        {
            Response.Headers.RetryAfter = retryAfter.ToString();
            await log.WriteAsync("anonymous", null, "login_locked", target: username, ip: Ip);
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = new
            {
                code = "too_many_attempts",
                message = $"Çok fazla hatalı deneme. {retryAfter} saniye sonra tekrar deneyin."
            } });
        }

        var user = await db.Users.FirstOrDefaultAsync(u =>
            u.Username == username &&
            (u.Role == Roles.Admin || u.Role == Roles.SuperAdmin) &&
            u.Status == "active");

        if (user?.PasswordHash is null || !PasswordHasher.Verify(req.Password, user.PasswordHash))
        {
            throttle.RegisterFailure(username);
            await log.WriteAsync("anonymous", null, "login_failed", target: username, ip: Ip);
            return Unauthorized(new { error = new { code = "invalid_credentials", message = "Kullanıcı adı veya parola hatalı." } });
        }

        throttle.Reset(username);
        var token = tokens.CreateAdminToken(user);
        await log.WriteAsync(user.Role, user.Id, "login", ip: Ip, actorName: user.Username);
        return Ok(new LoginResponse(token, user.MustChangePassword, user.Role));
    }

    [Authorize(Roles = Roles.AdminOrSuperAdmin)]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        var id = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await db.Users.FindAsync(id);
        if (user?.PasswordHash is null) return Unauthorized();

        if (!PasswordHasher.Verify(req.CurrentPassword, user.PasswordHash))
            return BadRequest(new { error = new { code = "invalid_credentials", message = "Mevcut parola hatalı." } });

        if (string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 8)
            return BadRequest(new { error = new { code = "weak_password", message = "Yeni parola en az 8 karakter olmalı." } });

        user.PasswordHash = PasswordHasher.Hash(req.NewPassword);
        user.MustChangePassword = false;
        await db.SaveChangesAsync();
        await log.WriteAsync("admin", user.Id, "change_password", ip: Ip);
        return NoContent();
    }
}
