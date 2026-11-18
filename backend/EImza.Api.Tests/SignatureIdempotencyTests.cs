using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using EImza.Api.Data;
using EImza.Api.Data.Entities;
using EImza.Core.Crypto;
using EImza.Core.Pki;
using Microsoft.Extensions.DependencyInjection;

namespace EImza.Api.Tests;

/// <summary>
/// İmza kaydı idempotency: yanıt kaybolup istemci aynı imzayı tekrar gönderirse
/// ikinci kayıt açılmaz, mevcut kayıt döner. (İmza sonrası "kayıt düşmedi mi?" belirsizliğine karşı.)
/// </summary>
public class SignatureIdempotencyTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public SignatureIdempotencyTests(CustomWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Ayni_imza_iki_kez_gonderilince_tek_kayit()
    {
        var now = DateTimeOffset.UtcNow;
        var certId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Gerçek anahtar + kök CA ile imzalı sertifika üret.
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var root = CertificateAuthority.CreateRootCa("Test CA", now.AddDays(-1), now.AddYears(1));
        var serial = RandomNumberGenerator.GetBytes(8);
        using var cert = CertificateAuthority.IssueCertificate(root, key, "Test User", now.AddDays(-1), now.AddYears(1), serial);
        var certPem = cert.ExportCertificatePem();

        // Kullanıcı + sertifikayı doğrudan DB'ye ekle.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EImzaDbContext>();
            db.Users.Add(new User { Id = userId, FullName = "Test User", Identifier = "T-1", Email = "", Role = "signer", Status = "active", CreatedAt = now });
            db.Certificates.Add(new Certificate
            {
                Id = certId,
                UserId = userId,
                PublicKeyPem = "",
                CertificatePem = certPem,
                SerialNumber = Convert.ToHexString(serial),
                ValidFrom = now.AddDays(-1),
                ValidTo = now.AddYears(1),
                Status = "valid",
            });
            await db.SaveChangesAsync();
        }

        // Belgeyi özetle + imzala.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("ornek belge"));
        var sig = Signer.SignHash(key, hash);
        var payload = new
        {
            documentHash = Convert.ToHexString(hash).ToLowerInvariant(),
            signatureValue = Convert.ToBase64String(sig),
            certificateId = certId,
            documentName = "ornek.pdf",
            signedAtClient = now,
        };

        var client = _factory.CreateClient();

        var first = await client.PostAsJsonAsync("/api/signatures", payload);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/signatures", payload);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode); // idempotent: yeni kayıt değil

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EImzaDbContext>();
            var count = db.Signatures.Count(s => s.CertificateId == certId);
            Assert.Equal(1, count);
        }
    }
}
