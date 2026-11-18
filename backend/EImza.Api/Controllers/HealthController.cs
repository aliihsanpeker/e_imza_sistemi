using EImza.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController(EImzaDbContext db) : ControllerBase
{
    /// <summary>
    /// Sistemin ayakta olup olmadığını kontrol eder. Veritabanı bağlantısını da test eder;
    /// imzalama öncesi istemci bu uca bakarak bağlantıyı doğrular (DB çökükse imza atılmamalı).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        bool dbOk;
        try { dbOk = await db.Database.CanConnectAsync(); }
        catch { dbOk = false; }

        var payload = new { status = dbOk ? "ok" : "degraded", db = dbOk ? "ok" : "down", service = "EImza.Api" };
        return dbOk ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
