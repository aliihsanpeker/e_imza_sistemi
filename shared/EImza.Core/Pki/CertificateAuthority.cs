using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EImza.Core.Pki;

/// <summary>
/// Kendi kök CA'mız: kök sertifika üretir ve kullanıcı sertifikalarını imzalar.
/// </summary>
public static class CertificateAuthority
{
    public static X509Certificate2 CreateRootCa(
        string subjectName, DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest($"CN={subjectName}", key, HashAlgorithmName.SHA256);

        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(
            certificateAuthority: true, hasPathLengthConstraint: false, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, critical: true));

        return request.CreateSelfSigned(notBefore, notAfter);
    }

    public static X509Certificate2 IssueCertificate(
        X509Certificate2 rootCa, ECDsa subjectPublicKey, string subjectName,
        DateTimeOffset notBefore, DateTimeOffset notAfter, byte[] serialNumber)
    {
        var request = new CertificateRequest($"CN={subjectName}", subjectPublicKey, HashAlgorithmName.SHA256);

        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(
            certificateAuthority: false, hasPathLengthConstraint: false, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, critical: true));

        return request.Create(rootCa, notBefore, notAfter, serialNumber);
    }
}
