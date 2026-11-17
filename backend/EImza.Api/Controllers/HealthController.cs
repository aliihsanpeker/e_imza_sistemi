using Microsoft.AspNetCore.Mvc;

namespace EImza.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    /// <summary>Sistemin ayakta olup olmadığını kontrol eder.</summary>
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", service = "EImza.Api" });
}
