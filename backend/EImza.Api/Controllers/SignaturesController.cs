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

[ApiController]
[Route("api/signatures")]
public class SignaturesController(EImzaDbContext db, IActivityLogger log) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>
    /// İmzacı (masaüstü) imza kaydı gönderir. Oturum gerektirmez; backend imzayı
    /// kayıttan ÖNCE açık anahtarla doğrular. Geçersizse saklanmaz.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSignatureRequest req)
    {
        var cert = await db.Certificates.FindAsync(req.CertificateId);
        if (cert is null || cert.Status != "valid")
            return BadRequest(new { error = new { code = "invalid_certificate", message = "Sertifika bulunamadı veya geçersiz." } });

        byte[] hash, signature;
        try
        {
            hash = Convert.FromHexString(req.DocumentHash);
            signature = Convert.FromBase64String(req.SignatureValue);
        }
        catch (FormatException)
        {
            return BadRequest(new { error = new { code = "invalid_format", message = "Özet veya imza biçimi hatalı." } });
        }

        using var publicKey = CertUtil.PublicKeyFromPem(cert.CertificatePem);
        if (publicKey is null || !Signer.VerifyHash(publicKey, hash, signature))
            return BadRequest(new { error = new { code = "invalid_signature", message = "İmza doğrulanamadı." } });

        var hashLower = req.DocumentHash.ToLowerInvariant();

        // Idempotency: aynı belge + sertifika daha önce kaydedildiyse (ör. yanıt kaybolup
        // istemci tekrar denediyse) yeni kayıt açma, mevcut kaydı döndür.
        var existing = await db.Signatures
            .FirstOrDefaultAsync(s => s.DocumentHash == hashLower && s.CertificateId == cert.Id);
        if (existing is not null)
            return Ok(new SignatureResponse(existing.Id, existing.DocumentHash, existing.UserId,
                existing.DocumentName, existing.SignedAtClient, existing.RecordedAt));

        var signerName = await db.Users.Where(u => u.Id == cert.UserId)
            .Select(u => u.FullName).FirstOrDefaultAsync();

        var entity = new Signature
        {
            Id = Guid.NewGuid(),
            DocumentHash = hashLower,
            SignatureValue = req.SignatureValue,
            UserId = cert.UserId,
            CertificateId = cert.Id,
            DocumentName = req.DocumentName,
            Algorithm = "ECDSA-P256-SHA256",
            SignedAtClient = req.SignedAtClient,
            RecordedAt = DateTimeOffset.UtcNow,
            IpAddress = Ip,
        };
        db.Signatures.Add(entity);
        await db.SaveChangesAsync();
        await log.WriteAsync("signer", cert.UserId, "sign", target: entity.Id.ToString(), ip: Ip, actorName: signerName);

        return CreatedAtAction(nameof(ListByUser), null,
            new SignatureResponse(entity.Id, entity.DocumentHash, entity.UserId, entity.DocumentName, entity.SignedAtClient, entity.RecordedAt));
    }

    /// <summary>Bir kullanıcının imza geçmişi — yalnızca admin/süper admin (gizlilik).</summary>
    [Authorize(Roles = Roles.AdminOrSuperAdmin)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SignatureResponse>>> ListByUser([FromQuery] Guid userId)
    {
        var list = await db.Signatures
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.RecordedAt)
            .Select(s => new SignatureResponse(s.Id, s.DocumentHash, s.UserId, s.DocumentName, s.SignedAtClient, s.RecordedAt))
            .ToListAsync();
        return Ok(list);
    }

    /// <summary>
    /// İmzacının kendi geçmişi: flash'teki sertifika kimliğiyle sorgular (giriş gerektirmez;
    /// certificateId, flash sahibinin elindeki yetenektir). Yalnızca o sertifikanın kayıtları döner.
    /// </summary>
    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<SignatureResponse>>> ListMine([FromQuery] Guid certificateId)
    {
        if (certificateId == Guid.Empty)
            return BadRequest(new { error = new { code = "no_certificate", message = "Sertifika kimliği gerekli." } });

        var list = await db.Signatures
            .Where(s => s.CertificateId == certificateId)
            .OrderByDescending(s => s.RecordedAt)
            .Select(s => new SignatureResponse(s.Id, s.DocumentHash, s.UserId, s.DocumentName, s.SignedAtClient, s.RecordedAt))
            .ToListAsync();
        return Ok(list);
    }
}
