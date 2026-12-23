<#
Signiert version.txt und version-prerelease.txt für die Update-Prüfung von KeePass (RSA/SHA-512 mit dem Release-Schlüssel).
Format laut KeePass: erste Zeile = Trennzeichen ":" + Base64-Signatur; signiert werden alle getrimmten,
nicht leeren Zeilen zwischen Kopf- und Fußzeile, jeweils mit "\n" abgeschlossen, UTF-8.
Das Plugin registriert den öffentlichen Schlüssel (FerryReleaseKey.cs) per UpdateCheckEx.SetFileSigKey.
version-prerelease.txt (KeePass-Optionen "Auch Vorabversionen anbieten") nennt die neueste Vorab- oder normale Version:
fehlt sie oder ist sie älter als version.txt, setzt das Skript sie auf die Version aus version.txt.
Nur Plugins bis 1.0.52 lesen die Dateien. Beide nie löschen und nie unter 1.0.53 setzen, sobald sie dort stehen.
Aufruf (vor dem Commit der neuen Version): .\signing\sign-version.ps1
  Beide erst hochsetzen, wenn die Erweiterung in den Stores verfügbar ist, und nur, wenn das Plugin eine neue Version hat:
  Release:      version.txt auf die neue Version setzen
  Vorabversion: nur version-prerelease.txt auf die neue Version setzen
#>
param(
    [string]$KeyPath = (Join-Path $env:USERPROFILE ".keepassferry\release-signing-key.xml"),
    [string]$VersionFile = (Join-Path $PSScriptRoot "..\version.txt"),
    [string]$PrereleaseFile = (Join-Path $PSScriptRoot "..\version-prerelease.txt")
)
$ErrorActionPreference = "Stop"
if (-not (Test-Path $KeyPath)) { throw "Privater Schlüssel fehlt: $KeyPath" }

function Read-Entries([string]$path) {
    $lines = [IO.File]::ReadAllText($path).Replace("`r`n", "`n").Split("`n")
    $body = @($lines | Select-Object -Skip 1 | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($body.Count -lt 2 -or $body[-1] -ne ":") { throw "$path hat nicht das erwartete Format (Kopfzeile, Einträge, Fußzeile ':')" }
    return , @($body[0..($body.Count - 2)])
}

function Write-Signed([string]$path, [string[]]$entries) {
    $data = [Text.Encoding]::UTF8.GetBytes((($entries -join "`n") + "`n"))
    $rsa = New-Object System.Security.Cryptography.RSACng
    $rsa.FromXmlString([IO.File]::ReadAllText($KeyPath))
    $sig = $rsa.SignData($data, [Security.Cryptography.HashAlgorithmName]::SHA512, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $rsa.Dispose()

    # Gegenprobe mit dem öffentlichen Schlüssel im Plugin
    $cs = Get-Content (Join-Path $PSScriptRoot "..\plugin\KeePassFerry\FerryReleaseKey.cs") -Raw
    $public = [regex]::Match($cs, '<RSAKeyValue>.*?</RSAKeyValue>').Value
    $check = New-Object System.Security.Cryptography.RSACng
    $check.FromXmlString($public)
    $ok = $check.VerifyData($data, $sig, [Security.Cryptography.HashAlgorithmName]::SHA512, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $check.Dispose()
    if (-not $ok) { throw "Privater Schlüssel passt nicht zu FerryReleaseKey.cs" }

    $text = ":" + [Convert]::ToBase64String($sig) + "`n" + ($entries -join "`n") + "`n:`n"
    [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($false)))
    (Split-Path $path -Leaf) + " signiert: " + ($entries -join ", ")
}

function Get-Version([string[]]$entries) {
    $line = $entries | Where-Object { $_ -like "KeePassFerry:*" } | Select-Object -First 1
    if (-not $line) { throw "Keine Zeile 'KeePassFerry:<Version>'" }
    return [version]$line.Substring("KeePassFerry:".Length).Trim()
}

$VersionFile = (Resolve-Path $VersionFile).Path
$stableEntries = Read-Entries $VersionFile
$stable = Get-Version $stableEntries
Write-Signed $VersionFile $stableEntries

$preEntries = if (Test-Path $PrereleaseFile) { Read-Entries $PrereleaseFile } else { @() }
if (-not $preEntries -or (Get-Version $preEntries) -lt $stable) { $preEntries = @("KeePassFerry:$stable") }
Write-Signed ([IO.Path]::GetFullPath($PrereleaseFile)) $preEntries
