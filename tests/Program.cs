using System.Text.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using SimplitVPN;

var oilmetal = ClientConfiguration.Load();
if (oilmetal.ProfileName != "Oilmetal VPN" || oilmetal.ServerAddress != "vpn.oilmetal.com.ar"
    || !oilmetal.InternalNetworks.SequenceEqual(["172.16.0.0/24"]) || oilmetal.DnsSuffix != "oilmetal.com.ar")
    throw new Exception("Cambió la configuración existente de Oilmetal.");

void Reject(ClientConfiguration config)
{
    try { config.Validate(); }
    catch (InvalidOperationException) { return; }
    throw new Exception("Se aceptó una configuración inválida.");
}

Reject(oilmetal with { Enabled = false });
Reject(oilmetal with { Id = "../otra-empresa" });
Reject(oilmetal with { ProfileName = "" });
Reject(oilmetal with { ServerAddress = "https://vpn.example.com" });
Reject(oilmetal with { InternalNetworks = [] });
Reject(oilmetal with { InternalNetworks = ["172.16.0.0/33"] });
Reject(oilmetal with { InternalNetworks = ["red-invalida"] });
Reject(oilmetal with { DnsSuffix = "dominio con espacios" });
Reject(oilmetal with { IpsecPolicy = "unknown" });
Reject(oilmetal with { RootCertificateSha256 = new string('A', 63) });
Reject(oilmetal with { RootCertificateSha256 = new string('A', 64) + "\n" });
(oilmetal with { InternalNetworks = ["10.0.0.0/24", "10.1.0.0/16"], DnsSuffix = "" }).Validate();

void ExpectFailure(Action action)
{
    try { action(); }
    catch (InvalidOperationException) { return; }
    throw new Exception("Se aceptó un certificado o paquete inválido.");
}

var oilmetalScript = VpnProfileScript.Build(oilmetal);
if (TrustedRootCertificate.Load(oilmetal) is not null
    || oilmetalScript.Contains("X509Store") || oilmetalScript.Contains("Set-VpnConnectionIPsecConfiguration"))
    throw new Exception("Oilmetal recibió cambios de certificados o IPsec de otra empresa.");

using var key = RSA.Create(2048);
byte[] MakeCertificate(bool isCa, bool expired = false)
{
    var request = new CertificateRequest("CN=SimplitVPN Validation", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    request.CertificateExtensions.Add(new X509BasicConstraintsExtension(isCa, false, 0, true));
    request.CertificateExtensions.Add(new X509KeyUsageExtension(isCa ? X509KeyUsageFlags.KeyCertSign : X509KeyUsageFlags.DigitalSignature, true));
    using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(expired ? -1 : 30));
    return certificate.Export(X509ContentType.Cert);
}

var ca = MakeCertificate(true);
var pinned = oilmetal with { RootCertificateSha256 = Convert.ToHexString(SHA256.HashData(ca)), IpsecPolicy = ClientConfiguration.Aes256Sha256Dh14 };
var pem = PemEncoding.WriteString("CERTIFICATE", ca);
if (!TrustedRootCertificate.ValidatePem(pinned, pem).SequenceEqual(ca)) throw new Exception("Cambió el certificado PEM al importarlo.");
ExpectFailure(() => TrustedRootCertificate.ValidateDer(pinned with { RootCertificateSha256 = new string('0', 64) }, ca));
ExpectFailure(() => TrustedRootCertificate.ValidatePem(pinned, pem + pem));
ExpectFailure(() => TrustedRootCertificate.ValidatePem(pinned, pem + "\n-----BEGIN PRIVATE KEY-----\nAA==\n-----END PRIVATE KEY-----"));
foreach (var invalid in new[] { MakeCertificate(false), MakeCertificate(true, true) })
    ExpectFailure(() => TrustedRootCertificate.ValidateDer(pinned with { RootCertificateSha256 = Convert.ToHexString(SHA256.HashData(invalid)) }, invalid));
ExpectFailure(() => VpnProfileScript.Build(pinned));
ExpectFailure(() => VpnProfileScript.Build(oilmetal, ca));

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var profiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (var path in Directory.GetFiles(Path.Combine(root, "clients"), "*.json"))
{
    var config = JsonSerializer.Deserialize<ClientConfiguration>(File.ReadAllText(path), new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    }) ?? throw new Exception($"Configuración vacía: {path}");
    if (config.Id != Path.GetFileNameWithoutExtension(path) || !ids.Add(config.Id))
        throw new Exception($"ID duplicado o distinto del nombre de archivo: {path}");
    if (string.IsNullOrWhiteSpace(config.ProfileName) || !profiles.Add(config.ProfileName))
        throw new Exception($"Nombre de perfil vacío o compartido entre empresas: {path}");
    if (config.Enabled)
    {
        config.Validate();
        var certificatePath = Path.Combine(root, "clients", "certificates", config.Id + "-ca.pem");
        byte[]? certificate = null;
        if (config.RootCertificateSha256.Length > 0)
            certificate = TrustedRootCertificate.ValidatePem(config, File.ReadAllText(certificatePath));
        else if (File.Exists(certificatePath))
            throw new Exception($"Certificado sin huella aprobada: {certificatePath}");
        var script = VpnProfileScript.Build(config, certificate);
        if (config.Id == "experiencia-futbol")
        {
            if (config.ServerAddress != "66.97.32.127" || config.DnsSuffix != "ad.experienciafutbol.com"
                || !config.InternalNetworks.SequenceEqual(["192.168.200.0/24"]) || certificate is null
                || !script.Contains("X509Store") || !script.Contains("-DHGroup Group14 -PfsGroup None"))
                throw new Exception("El paquete de Experiencia Fútbol no corresponde al servidor preparado.");
        }
        if (args.Length > 1)
        {
            Directory.CreateDirectory(args[1]);
            File.WriteAllText(Path.Combine(args[1], config.Id + ".ps1"), script);
        }
    }
    Console.WriteLine($"{config.Id}: {(config.Enabled ? "válida" : "pendiente; no se publicará")}");
}
Console.WriteLine("Verificaciones correctas.");
