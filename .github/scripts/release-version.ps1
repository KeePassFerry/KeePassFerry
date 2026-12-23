<#
Prüft die Versionen für ein Release und gibt sie als Zeilen "NAME=Wert" aus (release.yml schreibt sie nach GITHUB_ENV).
VERSION         Version der Erweiterung (extension/package.json), zugleich Version und Tag des Releases
PLUGIN_VERSION  Version von Plugin, Host und Setup (AssemblyInfo.cs)
PRERELEASE      true: Entwurf als Vorab-Release
Hat sich das Plugin nicht geändert, behält es seine Version: KeePass bietet dann kein Update an. Ein solches Release
entsteht immer als Vorab-Release; "sign-release.ps1 vX -Promote" macht es zum normalen.
#>
param([string]$Root = (Join-Path $PSScriptRoot "../.."), [string]$Tag = "")
$ErrorActionPreference = "Stop"
Push-Location $Root
try {
    $pkg = (Get-Content extension/package.json -Raw -Encoding utf8 | ConvertFrom-Json).version
    $asm = (Select-String plugin/KeePassFerry/Properties/AssemblyInfo.cs -Pattern 'AssemblyInformationalVersion\("([^"]+)"\)').Matches[0].Groups[1].Value
    $hostV = "$(([xml](Get-Content host/KeePassFerryHost/KeePassFerryHost.csproj -Raw -Encoding utf8)).Project.PropertyGroup.Version)".Trim()
    if ($asm -ne $hostV) { throw "Plugin ($asm) und Host ($hostV) haben verschiedene Versionen" }
    if ([version]$asm -gt [version]$pkg) { throw "Plugin ($asm) ist neuer als die Erweiterung ($pkg)" }
    if ($Tag -and $Tag.TrimStart("v") -ne $pkg) { throw "Tag $Tag passt nicht zur Version $pkg" }

    # Update-Prüfung von KeePass liest version.txt und version-prerelease.txt aus main. Nennt version.txt die Plugin-Version
    # nicht, entsteht ein Vorab-Release; beide Dateien werden erst nach der Freigabe in den Stores hochgesetzt
    $line = "^KeePassFerry:$([regex]::Escape($asm))$"
    $stable = Select-String version.txt -Pattern $line -Quiet

    $pluginUnchanged = $asm -ne $pkg
    if ($pluginUnchanged) {
        # Gleiche Plugin-Version nur, wenn sich seit deren Release nichts daran geändert hat
        $changed = @(git diff --name-only "v$asm" HEAD -- plugin host installer)
        if ($LASTEXITCODE) { throw "Vergleich mit v$asm nicht möglich" }
        if ($changed) { throw "Plugin seit v$asm geändert, Version aber gleich geblieben: $($changed -join ', ')" }
    }
    "VERSION=$pkg"
    "PLUGIN_VERSION=$asm"
    "PRERELEASE=$(if ($stable -and -not $pluginUnchanged) { 'false' } else { 'true' })"
}
finally { Pop-Location }
