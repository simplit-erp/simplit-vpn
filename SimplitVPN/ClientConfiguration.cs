using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SimplitVPN;

internal sealed record ClientConfiguration
{
    public string Id { get; init; } = "";
    public bool Enabled { get; init; }
    public string DisplayName { get; init; } = "";
    public string ProfileName { get; init; } = "";
    public string ServerAddress { get; init; } = "";
    public string[] InternalNetworks { get; init; } = [];
    public string DnsSuffix { get; init; } = "";
    public string IpsecPolicy { get; init; } = "";
    public string RootCertificateSha256 { get; init; } = "";

    internal const string Aes256Sha256Dh14 = "aes256-sha256-dh14";

    public static ClientConfiguration Load()
    {
        using var stream = typeof(ClientConfiguration).Assembly.GetManifestResourceStream("SimplitVPN.Client.json")
            ?? throw new InvalidOperationException("Falta la configuración de la empresa.");
        var config = JsonSerializer.Deserialize<ClientConfiguration>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidOperationException("La configuración está vacía.");
        config.Validate();
        return config;
    }

    internal void Validate()
    {
        if (!Enabled)
            throw new InvalidOperationException("La configuración de esta empresa todavía no está habilitada.");
        if (string.IsNullOrWhiteSpace(Id) || !Regex.IsMatch(Id, "^[a-z0-9]+(-[a-z0-9]+)*$"))
            throw new InvalidOperationException("El identificador de empresa no es válido.");
        if (string.IsNullOrWhiteSpace(DisplayName) || string.IsNullOrWhiteSpace(ProfileName))
            throw new InvalidOperationException("Falta el nombre de la empresa o del perfil VPN.");
        if (string.IsNullOrWhiteSpace(ServerAddress) || Uri.CheckHostName(ServerAddress) == UriHostNameType.Unknown)
            throw new InvalidOperationException("El servidor VPN debe ser un nombre de host o una dirección IP.");
        if (DnsSuffix is null || (DnsSuffix.Length > 0 && Uri.CheckHostName(DnsSuffix) != UriHostNameType.Dns))
            throw new InvalidOperationException("El sufijo DNS no es válido.");
        if (InternalNetworks is null || InternalNetworks.Length == 0 || InternalNetworks.Any(network => !IsNetwork(network)))
            throw new InvalidOperationException("Indica al menos una red interna válida en formato CIDR.");
        if (IpsecPolicy is null || (IpsecPolicy.Length > 0 && IpsecPolicy != Aes256Sha256Dh14))
            throw new InvalidOperationException("La política IPsec de esta empresa no es compatible.");
        if (RootCertificateSha256 is null || (RootCertificateSha256.Length > 0
            && !Regex.IsMatch(RootCertificateSha256, "\\A[0-9a-fA-F]{64}\\z")))
            throw new InvalidOperationException("La huella SHA-256 del certificado raíz no es válida.");
    }

    private static bool IsNetwork(string? network)
    {
        var parts = network?.Split('/');
        return parts is { Length: 2 }
            && IPAddress.TryParse(parts[0], out var address)
            && int.TryParse(parts[1], out var prefix)
            && prefix >= 0 && prefix <= address.GetAddressBytes().Length * 8;
    }
}
