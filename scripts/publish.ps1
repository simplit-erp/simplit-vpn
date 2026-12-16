param(
    [string]$Client,
    [string]$OutputDirectory = "dist"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    # Validate the complete catalog before producing any downloads.
    $scriptCheckDirectory = Join-Path $OutputDirectory 'checks'
    dotnet run --project tests/SimplitVPN.Checks.csproj --configuration Release -- $root $scriptCheckDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Falló la validación de configuraciones.' }
    foreach ($scriptFile in Get-ChildItem -LiteralPath $scriptCheckDirectory -Filter '*.ps1') {
        $scriptTokens = $null
        $scriptErrors = $null
        [System.Management.Automation.Language.Parser]::ParseFile($scriptFile.FullName, [ref]$scriptTokens, [ref]$scriptErrors) | Out-Null
        if ($scriptErrors.Count -gt 0) { throw "PowerShell inválido en $($scriptFile.Name): $($scriptErrors.Message -join '; ')" }
    }

    $configs = @(Get-ChildItem clients/*.json | ForEach-Object {
        Get-Content -Raw -LiteralPath $_.FullName | ConvertFrom-Json
    })
    if ($Client) {
        $configs = @($configs | Where-Object { $_.id -eq $Client })
        if ($configs.Count -ne 1) { throw "Empresa desconocida: $Client" }
        if (-not $configs[0].enabled) { throw "La empresa $Client está pendiente de configuración." }
    } else {
        $configs = @($configs | Where-Object { $_.enabled })
    }
    if ($configs.Count -eq 0) { throw 'No hay empresas habilitadas.' }

    $version = ([xml](Get-Content -Raw SimplitVPN/SimplitVPN.csproj)).Project.PropertyGroup.Version
    New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
    foreach ($config in $configs) {
        $id = $config.id
        # Keep intermediate files and binaries separate for each client.
        $publishDir = Join-Path $OutputDirectory "build/$id"
        dotnet publish SimplitVPN/SimplitVPN.csproj -c Release -r win-x64 --self-contained true `
            "-p:VpnClient=$id" "-p:BaseIntermediateOutputPath=obj/$id/" "-p:BaseOutputPath=bin/$id/" `
            -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $publishDir
        if ($LASTEXITCODE -ne 0) { throw "Falló la compilación de $id." }
        $exe = Join-Path $OutputDirectory "SimplitVPN-$id-v$version.exe"
        Copy-Item -LiteralPath (Join-Path $publishDir 'SimplitVPN.exe') -Destination $exe -Force
        Compress-Archive -LiteralPath $exe -DestinationPath (Join-Path $OutputDirectory "SimplitVPN-$id-v$version.zip") -Force
        $checksumPath = Join-Path $OutputDirectory "SimplitVPN-$id-v$version.sha256"
        $checksum = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
        "$checksum  $(Split-Path -Leaf $exe)" | Set-Content -LiteralPath $checksumPath -Encoding ascii
        Write-Host "Generado: $exe"
    }
} finally {
    Pop-Location
}
