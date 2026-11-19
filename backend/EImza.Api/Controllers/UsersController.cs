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
}
