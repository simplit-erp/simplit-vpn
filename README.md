# SimplitVPN para Windows

Asistente gráfico para configurar VPN IKEv2 con el cliente integrado de Windows 10/11. Un solo código mantiene varias empresas; cada empresa recibe su propio ejecutable, con su configuración incluida. No hace falta distribuir archivos JSON junto al EXE.

## Empresas

| Empresa | Configuración | Estado |
| --- | --- | --- |
| Oilmetal | `clients/oilmetal.json` | Habilitada, con los valores originales |
| Experiencia Fútbol | `clients/experiencia-futbol.json` | Pendiente de servidor, redes y DNS; confirmar IKEv2/EAP |

Cada archivo define:

- `id`: identificador único, igual al nombre del archivo sin `.json`; minúsculas, números y guiones.
- `enabled`: solo las empresas con `true` se incluyen en los paquetes publicados.
- `displayName`: nombre que aparece en la ventana.
- `profileName`: nombre único y estable del perfil VPN de Windows. Mantenerlo al actualizar una empresa.
- `serverAddress`: dominio o IP del servidor, sin `https://` ni rutas.
- `internalNetworks`: una o varias redes en formato CIDR.
- `dnsSuffix`: sufijo DNS interno; usar `""` si no corresponde.

Para habilitar Experiencia Fútbol, completar sus datos y cambiar `enabled` a `true`. Para agregar otra empresa, copiar una configuración, cambiar todos los datos y asignar un `id` y `profileName` propios. La validación rechaza perfiles compartidos e identificadores que no coincidan con el nombre del archivo.

Estas configuraciones contemplan IKEv2 con EAP, túnel dividido y credenciales solicitadas por Windows. Si otra empresa requiere certificados, otro protocolo o parámetros IPsec específicos, hay que ampliar el asistente antes de habilitarla. No incluir contraseñas ni claves privadas en los JSON: se versionan y se incrustan en los ejecutables.

## Uso

1. Descargar `SimplitVPN-<empresa>-vX.Y.Z.exe` o su ZIP desde Releases.
2. Ejecutarlo y aceptar la solicitud de permisos de administrador de Windows. Si se rechaza, el asistente no se inicia y no configura la VPN.
3. Pulsar **Configurar VPN**.
4. Pulsar **Conectar** y completar las credenciales en Windows.

Todos los ejecutables de las empresas requieren permisos de administrador mediante el manifiesto de Windows. Si el proceso ya tiene esos permisos, el asistente se abre directamente; de lo contrario, Windows solicita elevación o credenciales de administrador antes de iniciarlo.

La configuración afecta al usuario que ejecuta el asistente. Si se ingresan credenciales de otra cuenta administradora para elevar los permisos, el perfil se crea para esa otra cuenta. No instala certificados ni modifica el servidor.

Cada ejecutable crea o actualiza únicamente el perfil con su `profileName`. Oilmetal conserva `Oilmetal VPN`, su servidor, DNS y red originales. Un perfil anterior con otro nombre, aunque apunte al mismo servidor, no se adopta automáticamente: revisar ese caso manualmente.

Las redes faltantes se agregan al perfil; las rutas ya existentes no se eliminan. Si se retira una red del JSON, quitar también su ruta del perfil en los equipos afectados. Mantener perfiles de varias empresas no implica que puedan conectarse simultáneamente: redes internas superpuestas requieren resolver el enrutamiento.

## Generar ejecutables

En Windows con el SDK .NET 10 y PowerShell, desde la raíz del repositorio:

```powershell
# Validar el catálogo y generar todas las empresas habilitadas.
./scripts/publish.ps1

# Generar una sola empresa.
./scripts/publish.ps1 -Client oilmetal
./scripts/publish.ps1 -Client experiencia-futbol
```

El último comando falla mientras Experiencia Fútbol esté deshabilitada. Los EXE y ZIP quedan en `dist/`, separados por empresa y versión. Cada compilación usa su propio directorio intermedio para evitar reutilizar la configuración de otro cliente.

Para compilar directamente (por defecto se usa Oilmetal):

```powershell
dotnet publish SimplitVPN/SimplitVPN.csproj -c Release -r win-x64 --self-contained true -p:VpnClient=oilmetal -p:BaseIntermediateOutputPath=obj/oilmetal/ -p:BaseOutputPath=bin/oilmetal/ -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/build/oilmetal
```

Verificaciones del catálogo y de la validación de configuraciones, también ejecutables en Linux con .NET 10:

```powershell
dotnet run --project tests/SimplitVPN.Checks.csproj -- .
```

## Publicar una versión

El workflow de GitHub Actions valida y genera las empresas habilitadas en cada pull request, push a `main`/`master` o ejecución manual. Los paquetes quedan como artifacts para revisar. Al subir un tag `vX.Y.Z` que coincida con `Version` en `SimplitVPN.csproj`, también crea el Release con un EXE y un ZIP por empresa.

La versión del código es común a todas las empresas. Los archivos de nuevas versiones incluyen la empresa en el nombre; los Releases anteriores mantienen sus descargas originales. Al no estar firmado digitalmente, Windows puede advertir que el editor es desconocido.
