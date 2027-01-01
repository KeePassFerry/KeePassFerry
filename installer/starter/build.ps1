<#
Baut KeePassFerry-Installer.exe und schreibt KeePassFerry-Installer.sha256. Nur bei Änderungen am Starter nötig: jede neue Datei beginnt bei SmartScreen ohne Ruf..
#>
$ErrorActionPreference = "Stop"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $PSScriptRoot "KeePassFerry-Installer.exe"
# Jede Datei in Languages ist eine Sprache (Name = Windows-Sprachcode)
$languages = Get-ChildItem (Join-Path $PSScriptRoot "Languages") -Filter *.txt | ForEach-Object { "/resource:$($_.FullName),Languages.$($_.Name)" }
& $csc /nologo /target:winexe /optimize+ /platform:anycpu /out:$out `
    /win32icon:"$PSScriptRoot\..\..\branding\keepassferry.ico" /win32manifest:"$PSScriptRoot\app.manifest" `
    "/resource:$PSScriptRoot\..\..\branding\png\128.png,Logo.png" $languages /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "$PSScriptRoot\Starter.cs" "$PSScriptRoot\AssemblyInfo.cs"
if ($LASTEXITCODE) { throw "csc fehlgeschlagen" }
$hash = (Get-FileHash $out -Algorithm SHA256).Hash.ToLower()
"$hash  KeePassFerry-Installer.exe" | Out-File (Join-Path $PSScriptRoot "KeePassFerry-Installer.sha256") -Encoding ascii
Write-Host "$hash  KeePassFerry-Installer.exe"
