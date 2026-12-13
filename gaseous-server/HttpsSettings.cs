using System.Security.Cryptography.X509Certificates;

namespace gaseous_server;

public sealed class HttpsSettings
{
    public bool Enabled { get; set; }
    public int Port { get; set; } = 5199;
    public string CertificatePath { get; set; } = "";
    public string? PrivateKeyPath { get; set; }
    public string? CertificatePassword { get; set; }
    public string? ChainPath { get; set; }
    public bool RedirectHttp { get; set; }

    public (X509Certificate2 Certificate, X509Certificate2Collection Chain) LoadCertificate()
    {
        if (string.IsNullOrWhiteSpace(CertificatePath))
        {
            throw new InvalidOperationException("HTTPS is enabled but no certificate path was provided.");
        }

        X509Certificate2 certificate;
        var chain = new X509Certificate2Collection();
        if (Path.GetExtension(CertificatePath).Equals(".pfx", StringComparison.OrdinalIgnoreCase) ||
            Path.GetExtension(CertificatePath).Equals(".p12", StringComparison.OrdinalIgnoreCase))
        {
            chain = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                CertificatePath, CertificatePassword, X509KeyStorageFlags.EphemeralKeySet);
            certificate = chain.Cast<X509Certificate2>().FirstOrDefault(item => item.HasPrivateKey)
                ?? throw new InvalidOperationException("The HTTPS certificate must include a private key.");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(PrivateKeyPath))
            {
                throw new InvalidOperationException("A private key path is required for a PEM certificate.");
            }
            certificate = string.IsNullOrEmpty(CertificatePassword)
                ? X509Certificate2.CreateFromPemFile(CertificatePath, PrivateKeyPath)
                : X509Certificate2.CreateFromEncryptedPemFile(CertificatePath, CertificatePassword, PrivateKeyPath);
            chain.ImportFromPemFile(CertificatePath);
        }

        if (!string.IsNullOrWhiteSpace(ChainPath))
        {
            chain.ImportFromPemFile(ChainPath);
        }

        return (certificate, chain);
    }
}
