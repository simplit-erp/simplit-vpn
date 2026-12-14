using System.Text.Json;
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
(oilmetal with { InternalNetworks = ["10.0.0.0/24", "10.1.0.0/16"], DnsSuffix = "" }).Validate();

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
    if (config.Enabled) config.Validate();
    Console.WriteLine($"{config.Id}: {(config.Enabled ? "válida" : "pendiente; no se publicará")}");
}
Console.WriteLine("Verificaciones correctas.");
