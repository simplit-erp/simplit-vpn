using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace SimplitVPN;

internal static class TrustedRootCertificate
{
    private const string ResourceName = "SimplitVPN.RootCA.pem";

    public static byte[]? Load(ClientConfiguration configuration)
    {
        using var stream = typeof(TrustedRootCertificate).Assembly.GetManifestResourceStream(ResourceName);
        if (configuration.RootCertificateSha256.Length == 0)
        {
            if (stream is not null)
                throw new InvalidOperationException("El paquete contiene un certificado raíz sin huella configurada.");
            return null;
        }
        if (stream is null)
            throw new InvalidOperationException("Falta el certificado raíz de esta empresa dentro del instalador.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return ValidatePem(configuration, reader.ReadToEnd());
    }

    internal static byte[] ValidatePem(ClientConfiguration configuration, string pem)
    {
        const string begin = "-----BEGIN CERTIFICATE-----";
        const string end = "-----END CERTIFICATE-----";
        var text = pem.Trim();
        if (!text.StartsWith(begin, StringComparison.Ordinal) || !text.EndsWith(end, StringComparison.Ordinal))
            throw new InvalidOperationException("Se requiere un único certificado público PEM, sin claves privadas.");
        try
        {
            // Additional PEM blocks, including private keys, are invalid base64 here.
            var der = Convert.FromBase64String(text[begin.Length..^end.Length]);
            ValidateDer(configuration, der);
            return der;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException("El certificado raíz público no es válido.", ex);
        }
    }

    internal static void ValidateDer(ClientConfiguration configuration, byte[] der)
    {
        var hash = Convert.ToHexString(SHA256.HashData(der));
        if (!hash.Equals(configuration.RootCertificateSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("El certificado raíz no coincide con la huella aprobada para esta empresa.");
        using var certificate = X509CertificateLoader.LoadCertificate(der);
        var constraints = certificate.Extensions.OfType<X509BasicConstraintsExtension>().SingleOrDefault();
        var keyUsage = certificate.Extensions.OfType<X509KeyUsageExtension>().SingleOrDefault();
        if (certificate.HasPrivateKey || constraints?.CertificateAuthority != true
            || keyUsage is null || !keyUsage.KeyUsages.HasFlag(X509KeyUsageFlags.KeyCertSign)
            || !certificate.SubjectName.RawData.AsSpan().SequenceEqual(certificate.IssuerName.RawData))
            throw new InvalidOperationException("El certificado incluido debe ser una CA raíz pública.");
        var now = DateTime.UtcNow;
        if (now < certificate.NotBefore.ToUniversalTime() || now > certificate.NotAfter.ToUniversalTime())
            throw new InvalidOperationException("El certificado raíz está fuera de su período de validez.");
    }
}
