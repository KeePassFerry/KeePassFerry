<#
Fragt die Zugangsschlüssel der Stores ab, speichert sie verschlüsselt auf diesem PC und prüft den Zugriff (nur lesend).
Anleitung zum Anlegen der Schlüssel: stores\README.md
Aufruf: .\stores\keys.ps1 edge | chrome | firefox
        .\stores\keys.ps1 -Check        (hinterlegte Schlüssel prüfen)
#>
param(
    [Parameter(Position = 0)][ValidateSet("edge", "chrome", "firefox")][string]$Store,
    [switch]$Check
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "common.ps1")

function Read-Text([string]$label, [string]$pattern) {
    while ($true) {
        $value = (Read-Host $label).Trim().Trim('"')
        if ($value -match $pattern) { return $value }
        Write-Host "Das hat nicht das erwartete Format, bitte noch einmal." -ForegroundColor Yellow
    }
}
function Read-Secret([string]$label) {
    while ($true) {
        $value = (ConvertTo-Plain (Read-Host "$label (Eingabe bleibt verdeckt)" -AsSecureString)).Trim()
        if ($value) { return $value }
    }
}

if (-not $Check) {
    $guid = '^[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}$'
    switch ($Store) {
        "edge" {
            Set-StoreKeys edge @{
                clientId            = Read-Text "Client ID" $guid
                apiKey              = Read-Secret "API key"
                productId           = Read-Text "Product ID von KeePassFerry" $guid
                prereleaseProductId = Read-Text "Product ID von KeePassFerry Prerelease" $guid
            }
        }
        "chrome" {
            $publisher = Read-Text "Publisher-ID" '^[0-9a-zA-Z-]{8,}$'
            $path = Read-Text "Pfad der heruntergeladenen JSON-Datei des Dienstkontos" '\.json$'
            $account = Get-Content -LiteralPath $path -Raw -Encoding utf8 | ConvertFrom-Json
            if ($account.type -ne "service_account" -or -not $account.private_key) { throw "Das ist keine Schlüsseldatei eines Dienstkontos" }
            Set-StoreKeys chrome @{ publisherId = $publisher; clientEmail = $account.client_email; privateKey = $account.private_key }
            if ((Read-Host "Schlüssel gespeichert. Die unverschlüsselte JSON-Datei jetzt löschen? (j/n)") -eq "j") { Remove-Item -LiteralPath $path }
        }
        "firefox" {
            Set-StoreKeys firefox @{ issuer = Read-Text "JWT-Aussteller (JWT issuer)" '^user:\d+:\d+$'; secret = Read-Secret "JWT-Geheimnis (JWT secret)" }
        }
        default { throw "Store angeben: edge, chrome oder firefox" }
    }
    Write-Host "Gespeichert. Zugriff wird geprüft ..."
}
$job = Get-CheckJob $(if ($Store) { @($Store) } else { @("edge", "chrome", "firefox") })
if (-not $job.stores) { exit 1 }
exit (Invoke-Stores $job)
