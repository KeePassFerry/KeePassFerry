<#
Signiert ein von der GitHub-Action angelegtes Release (Entwurf) und veröffentlicht es.
1. Lädt alle Dateien des Releases und prüft sie gegen SHA256SUMS.txt (jede Datei gelistet, Prüfsummen stimmen).
   Die Versionszeile „KeePassFerry-Setup-<Version>.exe“ hat keine eigene Datei: Version des Plugins (höchstens der Tag), Prüfsumme =
   KeePassFerry-Setup.exe.
2. Signiert SHA256SUMS.txt mit dem privaten Release-Schlüssel und prüft die Signatur gegen FerryReleaseKey.cs.
3. Lädt SHA256SUMS.txt.sig hoch und veröffentlicht den Entwurf als neuestes Release.
   Vorabversion (version-prerelease.txt, Entwurf als Vorab-Release angelegt): bleibt Vorab-Release, nie "latest".
Aufruf: .\signing\sign-release.ps1 v1.0.4
        .\signing\sign-release.ps1 v1.0.4 -DryRun   (nur prüfen)
        .\signing\sign-release.ps1 v1.0.4 -Promote  (Vorabversion zum Release machen; schon signiert, nichts neu gebaut)
#>
param(
    [Parameter(Mandatory = $true)][string]$Tag,
    [string]$KeyPath = (Join-Path $env:USERPROFILE ".keepassferry\release-signing-key.xml"),
    [string]$Repo = "KeePassFerry/KeePassFerry",
    # Nur prüfen und signieren, nichts hochladen oder veröffentlichen
    [switch]$DryRun,
    # Veröffentlichte Vorabversion zum neuesten Release machen
    [switch]$Promote
)
$ErrorActionPreference = "Stop"
if ($Promote) {
    $info = gh release view $Tag --repo $Repo --json isPrerelease,isDraft | ConvertFrom-Json
    if ($LASTEXITCODE) { throw "Release $Tag nicht gefunden" }
    if ($info.isDraft -or -not $info.isPrerelease) { throw "$Tag ist keine veröffentlichte Vorabversion" }
    $assets = gh release view $Tag --repo $Repo --json assets --jq '.assets[].name'
    if ($assets -notcontains "SHA256SUMS.txt.sig") { throw "$Tag ist nicht signiert" }
    # Titelzusatz "(Prerelease)" und Hinweis am Anfang der Beschreibung (Zeilen mit ">") entfernen
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
    $body = (gh release view $Tag --repo $Repo --json body --jq .body) -join "`n"
    if ($LASTEXITCODE -or -not $body) { throw "Beschreibung von $Tag nicht lesbar" }
    $notesPath = Join-Path $env:TEMP "keepassferry-notes-$Tag.md"
    [IO.File]::WriteAllText($notesPath, ($body -replace '\A(>[^\n]*\n)+\s*', ''))
    gh release edit $Tag --repo $Repo --prerelease=false --latest --title "KeePassFerry $($Tag.TrimStart('v'))" --notes-file $notesPath
    Remove-Item $notesPath -ErrorAction SilentlyContinue
    if ($LASTEXITCODE) { throw "Freigeben fehlgeschlagen" }
    "Vorabversion $Tag ist jetzt das neueste Release. Danach: version.txt auf die Plugin-Version (AssemblyInfo.cs), falls neuer, sign-version.ps1, Store-Paket in die normalen Einträge."
    return
}
if (-not (Test-Path $KeyPath)) { throw "Privater Schlüssel fehlt: $KeyPath" }
$version = $Tag.TrimStart("v")

$tmp = Join-Path $env:TEMP ("keepassferry-sign-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory $tmp | Out-Null
try {
    gh release download $Tag --repo $Repo --dir $tmp
    if ($LASTEXITCODE) { throw "Download des Releases $Tag fehlgeschlagen" }

    $sumsPath = Join-Path $tmp "SHA256SUMS.txt"
    if (-not (Test-Path $sumsPath)) { throw "SHA256SUMS.txt fehlt im Release" }
    $listed = @{}
    foreach ($line in Get-Content $sumsPath) {
        if (-not $line.Trim()) { continue }
        $hash, $name = $line.Trim() -split "\s+", 2
        $listed[$name] = $hash.ToLower()
        if ($name -like "KeePassFerry-Setup-*.exe") { continue }
        $file = Join-Path $tmp $name
        if (-not (Test-Path $file)) { throw "Gelistete Datei fehlt im Release: $name" }
        if ((Get-FileHash $file -Algorithm SHA256).Hash.ToLower() -ne $hash.ToLower()) { throw "Prüfsumme falsch: $name" }
    }
    Get-ChildItem $tmp -File | Where-Object { $_.Name -notin "SHA256SUMS.txt", "SHA256SUMS.txt.sig" } | ForEach-Object {
        if (-not $listed.ContainsKey($_.Name)) { throw "Datei nicht in SHA256SUMS.txt: $($_.Name)" }
    }
    # Version des Plugins: wie der Tag oder älter, wenn sich nur die Erweiterung geändert hat
    $versionLines = @($listed.Keys | Where-Object { $_ -like "KeePassFerry-Setup-*.exe" })
    if ($versionLines.Count -ne 1) { throw "Genau eine Versionszeile KeePassFerry-Setup-<Version>.exe erwartet, gefunden: $($versionLines.Count)" }
    $versioned = $versionLines[0]
    $pluginVersion = $versioned -replace '^KeePassFerry-Setup-|\.exe$', ''
    if ([version]$pluginVersion -gt [version]$version) { throw "Plugin $pluginVersion ist neuer als der Tag $Tag" }
    foreach ($name in "KeePassFerry-Plugin-$pluginVersion.zip", "KeePassFerry-Extension-$version.zip") {
        if (-not $listed.ContainsKey($name)) { throw "$name fehlt (Tag passt nicht zur Version?)" }
    }
    if (Test-Path (Join-Path $tmp $versioned)) { throw "$versioned liegt als eigene Datei im Release (nur ein Setup gewünscht)" }
    if ($listed["KeePassFerry-Setup.exe"] -ne $listed[$versioned]) { throw "KeePassFerry-Setup.exe ist nicht $versioned" }
    $starter = ((Get-Content (Join-Path $PSScriptRoot "..\installer\starter\KeePassFerry-Installer.sha256") -Raw).Trim() -split "\s+")[0]
    if ($listed.ContainsKey("KeePassFerry-Installer.exe") -and $listed["KeePassFerry-Installer.exe"] -ne $starter) { throw "KeePassFerry-Installer.exe weicht vom festen Starter ab" }
    if ($pluginVersion -ne $version) { "Plugin unverändert: bleibt auf $pluginVersion, KeePass bietet kein Update an." }

    $data = [IO.File]::ReadAllBytes($sumsPath)
    $rsa = New-Object System.Security.Cryptography.RSACng
    $rsa.FromXmlString([IO.File]::ReadAllText($KeyPath))
    $sig = $rsa.SignData($data, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $rsa.Dispose()

    # Gegenprobe mit dem öffentlichen Schlüssel, der ins Plugin eingebaut ist
    $cs = Get-Content (Join-Path $PSScriptRoot "..\plugin\KeePassFerry\FerryReleaseKey.cs") -Raw
    $public = [regex]::Match($cs, '<RSAKeyValue>.*?</RSAKeyValue>').Value
    if (-not $public) { throw "Kein öffentlicher Schlüssel in FerryReleaseKey.cs" }
    $check = New-Object System.Security.Cryptography.RSACng
    $check.FromXmlString($public)
    $ok = $check.VerifyData($data, $sig, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $check.Dispose()
    if (-not $ok) { throw "Privater Schlüssel passt nicht zu FerryReleaseKey.cs" }

    if ($DryRun) { "Probelauf: $($listed.Count) Dateien geprüft, Signatur passt zu FerryReleaseKey.cs. Nichts hochgeladen."; return }
    $sigPath = Join-Path $tmp "SHA256SUMS.txt.sig"
    [IO.File]::WriteAllBytes($sigPath, $sig)
    gh release upload $Tag $sigPath --repo $Repo --clobber
    if ($LASTEXITCODE) { throw "Hochladen der Signatur fehlgeschlagen" }
    $isPrerelease = (gh release view $Tag --repo $Repo --json isPrerelease | ConvertFrom-Json).isPrerelease
    if ($isPrerelease) { gh release edit $Tag --repo $Repo --draft=false --prerelease --latest=false }
    else { gh release edit $Tag --repo $Repo --draft=false --latest }
    if ($LASTEXITCODE) { throw "Veröffentlichen fehlgeschlagen" }
    "$(if ($isPrerelease) { 'Vorabversion' } else { 'Release' }) $Tag signiert und veröffentlicht ($($listed.Count) Dateien geprüft)."
}
finally {
    Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
