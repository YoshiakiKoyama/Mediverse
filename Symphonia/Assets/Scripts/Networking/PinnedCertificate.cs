using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using UnityEngine.Networking;

/// <summary>Accepts only the selected server's exact certificate during its validity period.</summary>
internal sealed class PinnedCertificate : CertificateHandler
{
    private readonly string fingerprint;

    internal PinnedCertificate(string fingerprint) => this.fingerprint = fingerprint;

    protected override bool ValidateCertificate(byte[] certificateData)
    {
        if (certificateData == null || certificateData.Length == 0) return false;
        using var sha = SHA256.Create();
        var hash = BitConverter.ToString(sha.ComputeHash(certificateData)).Replace("-", "");
        if (hash != fingerprint) return false;

        using var cert = new X509Certificate2(certificateData);
        var now = DateTime.UtcNow;
        return cert.NotBefore.ToUniversalTime() <= now && now <= cert.NotAfter.ToUniversalTime();
    }
}
