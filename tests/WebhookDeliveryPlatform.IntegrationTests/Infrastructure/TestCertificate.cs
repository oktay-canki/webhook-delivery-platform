using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WebhookDeliveryPlatform.IntegrationTests.Infrastructure;

public sealed class TestCertificate : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("dp-tests-");

    public string PfxPath => Path.Combine(_dir.FullName, "test.pfx");
    public string PasswordPath => Path.Combine(_dir.FullName, "password.txt");

    public TestCertificate()
    {
        var password = Guid.NewGuid().ToString("N");
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=dp-tests", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(1));

        File.WriteAllBytes(PfxPath, cert.Export(X509ContentType.Pfx, password));
        File.WriteAllText(PasswordPath, password);
    }

    public void Dispose() => _dir.Delete(recursive: true);
}
