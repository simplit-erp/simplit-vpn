using System.Text;
using System.Text.Json;

namespace SimplitVPN;

internal static class VpnProfileScript
{
    public static string Build(ClientConfiguration configuration, byte[]? rootCertificate = null)
    {
        configuration.Validate();
        if (configuration.RootCertificateSha256.Length > 0 && rootCertificate is null)
            throw new InvalidOperationException("Falta el certificado raíz verificado de esta empresa.");
        if (rootCertificate is not null)
            TrustedRootCertificate.ValidateDer(configuration, rootCertificate);

        var encodedConfiguration = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(configuration)));
        var certificateScript = rootCertificate is null ? "" : BuildCertificateScript(rootCertificate);
        var ipsecScript = configuration.IpsecPolicy.Length == 0 ? "" : """
            $stage = 'configuración IPsec'
            Set-VpnConnectionIPsecConfiguration -ConnectionName $profileName `
                -AuthenticationTransformConstants SHA256128 -CipherTransformConstants AES256 `
                -EncryptionMethod AES256 -IntegrityCheckMethod SHA256 -DHGroup Group14 -PfsGroup None `
                -Force | Out-Null
            """;

        return $$"""
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'
        [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
        $config = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('{{encodedConfiguration}}')) | ConvertFrom-Json
        $server = $config.ServerAddress
        $profileName = $config.ProfileName
        $dnsSuffix = $config.DnsSuffix
        $stage = 'inicialización'
        try {
            $stage = 'carga del módulo VPN'
            Import-Module VpnClient -ErrorAction Stop
            {{certificateScript}}
            $stage = 'búsqueda del perfil'
            $match = @(Get-VpnConnection | Where-Object {
                $_.Name -eq $profileName
            } | Select-Object -First 1)
            $stage = 'configuración EAP'
            $eap = New-EapConfiguration
            if ($match.Count -gt 0) {
                $profileName = $match[0].Name
                $stage = 'actualización del perfil VPN'
                Set-VpnConnection -Name $profileName -ServerAddress $server -TunnelType Ikev2 `
                    -AuthenticationMethod Eap -EapConfigXmlStream $eap.EapConfigXmlStream `
                    -SplitTunneling:$true -DnsSuffix $dnsSuffix `
                    -RememberCredential:$false | Out-Null
            } else {
                $stage = 'creación del perfil VPN'
                Add-VpnConnection -Name $profileName -ServerAddress $server -TunnelType Ikev2 `
                    -AuthenticationMethod Eap -EapConfigXmlStream $eap.EapConfigXmlStream `
                    -SplitTunneling -DnsSuffix $dnsSuffix | Out-Null
            }
            {{ipsecScript}}
            $stage = 'búsqueda de la ruta VPN'
            $connection = Get-VpnConnection -Name $profileName -ErrorAction Stop
            foreach ($network in ($config.InternalNetworks | Select-Object -Unique)) {
                $route = @($connection.Routes | Where-Object { $_.DestinationPrefix -eq $network })
                if ($route.Count -eq 0) {
                    $stage = 'creación de la ruta VPN ' + $network
                    Add-VpnConnectionRoute -ConnectionName $profileName -DestinationPrefix $network | Out-Null
                }
            }
            Write-Output 'VPN configurada.'
        } catch {
            [Console]::Error.WriteLine(('Error en ' + $stage + ': ' + $_.Exception.Message))
            exit 1
        }
        """;
    }

    private static string BuildCertificateScript(byte[] der)
    {
        var encodedCertificate = Convert.ToBase64String(der);
        return $$"""
        $stage = 'instalación del certificado raíz'
        $root = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new([Convert]::FromBase64String('{{encodedCertificate}}'))
        try {
            $hashAlgorithm = [System.Security.Cryptography.SHA256]::Create()
            try {
                $actualRootHash = [BitConverter]::ToString($hashAlgorithm.ComputeHash($root.RawData)).Replace('-', '')
            } finally {
                $hashAlgorithm.Dispose()
            }
            if ($actualRootHash -ne $config.RootCertificateSha256) {
                throw 'El certificado raíz no coincide con la huella de la empresa.'
            }
            $rootStore = [System.Security.Cryptography.X509Certificates.X509Store]::new('Root', 'LocalMachine')
            try {
                $rootStore.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
                $existingRoots = $rootStore.Certificates.Find([System.Security.Cryptography.X509Certificates.X509FindType]::FindByThumbprint, $root.Thumbprint, $false)
                if ($existingRoots.Count -eq 0) {
                    $rootStore.Add($root)
                }
            } finally {
                $rootStore.Close()
            }
        } finally {
            $root.Dispose()
        }
        """;
    }
}
