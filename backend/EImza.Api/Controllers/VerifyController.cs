using System.Security.Cryptography.X509Certificates;
using EImza.Api.Data;
using EImza.Api.Dtos;
using EImza.Api.Services;
using EImza.Core.Crypto;
using EImza.Core.Pki;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Controllers;

[ApiController]
[Route("api/verify")]
public class VerifyController(EImzaDbContext db, IActivityLogger log) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    private const long MaxFileBytes = 20 * 1024 * 1024; // 20 MiB

    /// <summary>PDF yükleyerek doğrulama (herkese açık). Dosya boyutu 20 MiB ile sınırlı.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileBytes)]
    public async Task<ActionResult<VerifyResponse>> VerifyFile(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = new { code = "no_file", message = "Dosya gönderilmedi." } });

        if (file.Length > MaxFileBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge,
                new { error = new { code = "file_too_large", message = "Dosya çok büyük (en fazla 20 MB)." } });

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var hashHex = Hasher.ComputeSha256Hex(ms.ToArray());
        return Ok(await VerifyCoreAsync(hashHex, file.FileName));
    }

    /// <summary>Önceden hesaplanmış özetle doğrulama (herkese açık).</summary>
    [HttpPost("hash")]
    public async Task<ActionResult<VerifyResponse>> VerifyByHash([FromBody] VerifyByHashRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.DocumentHash))
            return BadRequest(new { error = new { code = "no_hash", message = "Özet gönderilmedi." } });
        return Ok(await VerifyCoreAsync(req.DocumentHash.ToLowerInvariant(), null));
    }

    private async Task<VerifyResponse> VerifyCoreAsync(string hashHex, string? documentName)
    {
        var sig = await db.Signatures
            .Include(s => s.User)
            .Include(s => s.Certificate)
            .FirstOrDefaultAsync(s => s.DocumentHash == hashHex);

        if (sig is null)
        {
            await LogAsync(hashHex, documentName, "not_found", null);
            return new VerifyResponse("not_found",
                "Bu belge sistemde imzalı olarak bulunamadı veya imzadan sonra değiştirilmiş.",
                DocumentName: documentName);
        }

        var cert = sig.Certificate!;
        var signerName = sig.User?.FullName;

        // 1) İmza açık anahtarla doğrulanır
        bool signatureOk;
        using (var publicKey = CertUtil.PublicKeyFromPem(cert.CertificatePem))
        {
            signatureOk = publicKey is not null
                && Signer.VerifyHash(publicKey, Convert.FromHexString(hashHex), Convert.FromBase64String(sig.SignatureValue));
        }

        // 2) Sertifika iptal mi?
        bool revoked = cert.Status == "revoked";

        // 3) Zincir kontrolü (aktif kök CA kayıtlıysa)
        bool chainOk = true;
        var ca = await db.CaCertificates.FirstOrDefaultAsync(c => c.Status == "active");
        if (ca is not null)
        {
            try
            {
                using var userCert = X509Certificate2.CreateFromPem(cert.CertificatePem);
                using var rootCert = X509Certificate2.CreateFromPem(ca.CertificatePem);
                chainOk = CertificateValidator.ValidateChain(userCert, rootCert, DateTimeOffset.UtcNow);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                chainOk = false;
            }
        }

        string result, message;
        if (signatureOk && !revoked && chainOk)
        {
            result = "valid";
            message = $"Belge orijinal. {signerName} tarafından imzalandı, imzadan sonra değiştirilmemiş.";
        }
        else if (revoked)
        {
            result = "invalid";
            message = "İmzalayanın sertifikası iptal edilmiş.";
        }
        else
        {
            result = "invalid";
            message = "İmza doğrulanamadı.";
        }

        await LogAsync(hashHex, documentName, result, sig.Id);
        return new VerifyResponse(result, message, signerName, sig.SignedAtClient, cert.Status, documentName ?? sig.DocumentName);
    }

    private async Task LogAsync(string hashHex, string? documentName, string result, Guid? matchedSignatureId)
    {
        db.VerificationLogs.Add(new Data.Entities.VerificationLog
        {
            Id = Guid.NewGuid(),
            DocumentHash = hashHex,
            DocumentName = documentName,
            Result = result,
            MatchedSignatureId = matchedSignatureId,
            VerifiedAt = DateTimeOffset.UtcNow,
            IpAddress = Ip,
        });
        await db.SaveChangesAsync();
        await log.WriteAsync("anonymous", null, "verify", target: matchedSignatureId?.ToString(), detail: $"{{\"result\":\"{result}\"}}", ip: Ip);
    }
}
