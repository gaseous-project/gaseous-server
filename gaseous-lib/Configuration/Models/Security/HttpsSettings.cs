using System.Security.Cryptography.X509Certificates;

namespace gaseous_server.Classes.Configuration.Models.Security;

public sealed class HttpsSettings
{
    public int Port { get; set; } = 5199;
    public string CertificatePath { get; set; } = "";
    public string? PrivateKeyPath { get; set; }
    public string? CertificatePassword { get; set; }
    public string? ChainPath { get; set; }
    public bool RedirectHttp { get; set; }

    private bool IsPkcs12 =>
        Path.GetExtension(CertificatePath).Equals(".pfx", StringComparison.OrdinalIgnoreCase) ||
        Path.GetExtension(CertificatePath).Equals(".p12", StringComparison.OrdinalIgnoreCase);

    // HTTPS is enabled only when a certificate is actually configured. A PKCS#12
    // (.pfx/.p12) certificate carries its own private key, so no separate key path
    // is needed; a PEM certificate requires PrivateKeyPath. When the certificate
    // is omitted entirely (e.g. not present in docker compose), Enabled is false
    // and the server starts over HTTP only.
    public bool Enabled =>
        !string.IsNullOrWhiteSpace(CertificatePath) &&
        (IsPkcs12 || !string.IsNullOrWhiteSpace(PrivateKeyPath));

    public (X509Certificate2 Certificate, X509Certificate2Collection Chain) LoadCertificate()
    {
        if (string.IsNullOrWhiteSpace(CertificatePath))
        {
            throw new InvalidOperationException("HTTPS is enabled but no certificate path was provided.");
        }

        X509Certificate2 certificate;
        var chain = new X509Certificate2Collection();
        if (IsPkcs12)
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