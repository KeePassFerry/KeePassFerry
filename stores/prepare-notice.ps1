<#
Bereitet den Update-Hinweis in KeePass für eine hochgeladene Version vor: signiert die künftigen Versionsdateien mit dem
Release-Schlüssel und legt sie in stores\pending.json ab. Nach Commit und Push gibt die GitHub-Action "Store-Freigabe" sie
frei, einen Tag nachdem die Version in allen Stores online ist. upload.ps1 ruft das Skript am Ende auf.
Hat sich das Plugin nicht geändert, gibt es nichts zu melden.
Aufruf: .\stores\prepare-notice.ps1 1.0.53 [-Prerelease]
#>
param(
    [Parameter(Mandatory = $true, Position = 0)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [switch]$Prerelease
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
$utf8 = New-Object Text.UTF8Encoding($false)
$source = (git -C $root show "v${Version}:plugin/KeePassFerry/Properties/AssemblyInfo.cs") -join "`n"
if ($LASTEXITCODE) { throw "Tag v$Version nicht gefunden" }
$plugin = [regex]::Match($source, 'AssemblyInformationalVersion\("([^"]+)"\)').Groups[1].Value

function Get-Offered([string]$file) { [version][regex]::Match([IO.File]::ReadAllText((Join-Path $root $file)), '(?m)^KeePassFerry:([\d.]+)').Groups[1].Value }
$main = if ($Prerelease) { "version-prerelease.txt" } else { "version.txt" }
if ([version]$plugin -le (Get-Offered $main)) { "Plugin unverändert ($plugin): KeePass meldet kein Update."; return }

# Vorabversion: nur version-prerelease.txt; Release: beide
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("kpf-notice-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory $tmp | Out-Null
try {
    foreach ($file in "version.txt", "version-prerelease.txt") { Copy-Item (Join-Path $root $file) $tmp }
    [IO.File]::WriteAllText((Join-Path $tmp $main), ":`nKeePassFerry:$plugin`n:`n", $utf8)
    & (Join-Path $root "signing\sign-version.ps1") -VersionFile (Join-Path $tmp "version.txt") -PrereleaseFile (Join-Path $tmp "version-prerelease.txt") | Out-Null
    $files = [ordered]@{}
    if (-not $Prerelease) { $files["version.txt"] = [IO.File]::ReadAllText((Join-Path $tmp "version.txt")) }
    $files["version-prerelease.txt"] = [IO.File]::ReadAllText((Join-Path $tmp "version-prerelease.txt"))
}
finally { Remove-Item $tmp -Recurse -Force }
$json = [ordered]@{ version = $Version; prerelease = [bool]$Prerelease; liveSince = $null; files = $files } | ConvertTo-Json -Depth 4
[IO.File]::WriteAllText((Join-Path $PSScriptRoot "pending.json"), $json.Replace("`r`n", "`n") + "`n", $utf8)
"Update-Hinweis für Plugin $plugin vorbereitet: stores\pending.json committen und pushen."
