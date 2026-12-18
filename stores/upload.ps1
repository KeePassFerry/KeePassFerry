<#
Lädt eine veröffentlichte Version in die Stores und reicht sie zur Prüfung ein.
1. Holt die Pakete aus dem Release-Lauf des Tags (nur wenn sie noch nicht im Ordner liegen) und prüft Name, Version, kein "key".
2. Lädt hoch: normal Edge, Chrome und Firefox (mit Quellcode); mit -Prerelease Edge und Chrome, Eintrag "KeePassFerry Prerelease".
3. Bereitet den Update-Hinweis in KeePass vor (prepare-notice.ps1).
Bilder und Beschreibung ändern die Schnittstellen von Edge und Chrome nicht, das geht nur auf deren Seiten.
Aufruf: .\stores\upload.ps1 1.0.53 -DryRun                (prüft Pakete und Schlüssel, lädt nichts hoch)
        .\stores\upload.ps1 1.0.53 -Prerelease
        .\stores\upload.ps1 1.0.53 -Prerelease -Replace     (zieht bei Chrome die Version in Prüfung zurück)
        .\stores\upload.ps1 1.0.53 -Only chrome,firefox
Firefox braucht die Versionshinweise in testdaten\release\<Version>\firefox-notes.txt (Englisch).
#>
param(
    [Parameter(Mandatory = $true, Position = 0)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [switch]$Prerelease,
    [ValidateSet("edge", "chrome", "firefox")][string[]]$Only,
    # Zieht bei Chrome eine Version zurück, die noch auf die Prüfung wartet (Edge: im Partner Center "Cancel submission")
    [switch]$Replace,
    [switch]$DryRun,
    [string]$Repo = "KeePassFerry/KeePassFerry"
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "common.ps1")
$root = Split-Path $PSScriptRoot
$channel = if ($Prerelease) { "Prerelease" } else { "Release" }
$stores = if ($Prerelease) { @("edge", "chrome") } else { @("edge", "chrome", "firefox") }
if ($Only) {
    if ($Prerelease -and $Only -contains "firefox") { throw "Für Firefox gibt es keine eigene Prerelease" }
    $stores = @($stores | Where-Object { $Only -contains $_ })
}

$info = gh release view "v$Version" --repo $Repo --json isDraft,isPrerelease | ConvertFrom-Json
if ($LASTEXITCODE) { throw "Release v$Version nicht gefunden" }
if ($info.isDraft) { throw "v$Version ist noch ein Entwurf: zuerst signing\sign-release.ps1" }
if (-not $Prerelease -and $info.isPrerelease) { throw "v$Version ist noch eine Vorabversion: mit -Prerelease hochladen oder zuerst sign-release.ps1 -Promote" }

$dir = Join-Path $root ("testdaten\{0}\{1}" -f $channel.ToLower(), $Version)
New-Item -ItemType Directory -Force $dir | Out-Null
$package = if ($Prerelease) { "KeePassFerry-Prerelease-Store-$Version.zip" } else { "KeePassFerry-Store-$Version.zip" }
$needed = @($package)
if ($stores -contains "firefox") { $needed += "KeePassFerry-Firefox-$Version.zip" }
if ($needed | Where-Object { -not (Test-Path (Join-Path $dir $_)) }) {
    $run = gh run list --repo $Repo --workflow release.yml --branch "v$Version" --status success -L 1 --json databaseId --jq '.[0].databaseId'
    if (-not $run) { throw "Kein erfolgreicher Release-Lauf für v$Version" }
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ("kpf-stores-" + [Guid]::NewGuid().ToString("N"))
    gh run download $run --repo $Repo -n "KeePassFerry-$Version" -D $tmp
    if ($LASTEXITCODE) { throw "Pakete nicht abrufbar" }
    foreach ($name in $needed) { Copy-Item (Join-Path $tmp "store\$name") $dir -Force }
    Remove-Item $tmp -Recurse -Force
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
function Test-Package([string]$path, [bool]$firefox) {
    $zip = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        $reader = New-Object IO.StreamReader($zip.GetEntry("manifest.json").Open())
        $manifest = $reader.ReadToEnd() | ConvertFrom-Json
        $reader.Dispose()
        $leaf = Split-Path $path -Leaf
        if ($manifest.version -ne $Version) { throw "$leaf enthält Version $($manifest.version)" }
        if ($manifest.PSObject.Properties["key"]) { throw "$leaf enthält 'key', die Stores lehnen das ab" }
        if (($manifest.name -eq "__MSG_extNamePrerelease__") -ne [bool]$Prerelease) { throw "$leaf gehört zum anderen Store-Eintrag ($($manifest.name))" }
        if ([bool]$manifest.browser_specific_settings.gecko.id -ne $firefox) { throw "$leaf ist nicht für diesen Browser gebaut" }
        if ($zip.Entries | Where-Object { $_.Name -like "*.map" }) { throw "$leaf enthält .map-Dateien" }
        Write-Host "Geprüft: $leaf"
    }
    finally { $zip.Dispose() }
}
$file = Join-Path $dir $package
Test-Package $file $false

$list = @(foreach ($store in $stores) {
    $keys = Get-StoreKeys $store
    if (-not $keys) { throw "Kein Schlüssel für ${store}: .\stores\keys.ps1 $store" }
    switch ($store) {
        "edge" {
            $notes = if ($Prerelease) { "notes-edge-prerelease.txt" } else { "notes-edge.txt" }
            @{ store = $store; keys = $keys; file = $file; notes = [IO.File]::ReadAllText((Join-Path $PSScriptRoot $notes))
               productId = $(if ($Prerelease) { $keys.prereleaseProductId } else { $keys.productId }) }
        }
        "chrome" { @{ store = $store; keys = $keys; file = $file; itemId = $ChromeItem[$channel]; replace = [bool]$Replace } }
        "firefox" {
            $firefoxFile = Join-Path $dir "KeePassFerry-Firefox-$Version.zip"
            Test-Package $firefoxFile $true
            $releaseNotes = Join-Path $dir "firefox-notes.txt"
            if (-not (Test-Path $releaseNotes)) { throw "Versionshinweise fehlen: $releaseNotes" }
            $source = Join-Path $dir "KeePassFerry-source-$Version.zip"
            git -C $root archive --format=zip -o $source "v$Version"
            if ($LASTEXITCODE) { throw "Quellcode-Paket nicht erstellt" }
            @{ store = $store; keys = $keys; version = $Version; file = $firefoxFile; source = $source
               notes = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "notes-firefox.txt")); releaseNotes = [IO.File]::ReadAllText($releaseNotes) }
        }
    }
})
if ($DryRun) {
    $code = Invoke-Stores (Get-CheckJob $stores)
    Write-Host "Probelauf: nichts hochgeladen."
    exit $code
}
$code = Invoke-Stores @{ action = "upload"; stores = $list }
if (-not $code) { & (Join-Path $PSScriptRoot "prepare-notice.ps1") $Version -Prerelease:$Prerelease }
exit $code
