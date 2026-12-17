<#
Erzeugt die Bilder des Setups aus dem Logo (branding/png/256.png), Aufbau wie beim Setup von KeeLiveSync:
- installer/wizard-<B>x<H>.png       großes Bild links (Start-/Endseite): Logo und Name auf heller Fläche in Logofarbe
- installer/wizard-small-<N>.png     kleines Bild oben rechts auf den übrigen Seiten: Logo, transparent
Größen nach der Inno-Setup-Hilfe (ab 6.6.0) für 100 %, 150 % und 200 % Anzeigegröße; Inno wählt die passende.
Aufruf: .\tools\make-setup-images.ps1
#>
param(
    [string]$Logo = (Join-Path $PSScriptRoot "..\branding\png\256.png"),
    [string]$OutDir = (Join-Path $PSScriptRoot "..\installer")
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$src = [Drawing.Image]::FromFile((Resolve-Path $Logo))
# Farben aus dem Logo (Verlauf #1e5fa8 → #0b3463)
$accent = [Drawing.ColorTranslator]::FromHtml("#15497f")
$accentSoft = [Drawing.ColorTranslator]::FromHtml("#e9f0f8")
$OutDir = [IO.Path]::GetFullPath($OutDir)

function Draw-Logo($g, [int]$x, [int]$y, [int]$size) {
    $g.DrawImage($src, $x, $y, $size, $size)
}

# Großes Bild: Logo im oberen Drittel, darunter der Name, auf heller Fläche
foreach ($size in @(@(202, 386), @(336, 643), @(430, 824))) {
    $bw = $size[0]; $bh = $size[1]
    $bmp = New-Object Drawing.Bitmap $bw, $bh
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = "AntiAlias"; $g.InterpolationMode = "HighQualityBicubic"; $g.TextRenderingHint = "AntiAliasGridFit"
    $g.Clear($accentSoft)
    $ls = [int]($bw * 0.46)
    $top = [int]($bh * 0.30)
    Draw-Logo $g ([int](($bw - $ls) / 2)) $top $ls
    $font = New-Object Drawing.Font "Segoe UI Semibold", ([single]($bw * 0.085)), ([Drawing.FontStyle]::Regular), ([Drawing.GraphicsUnit]::Pixel)
    $brush = New-Object Drawing.SolidBrush $accent
    $fmt = New-Object Drawing.StringFormat; $fmt.Alignment = "Center"
    $g.DrawString("KeePassFerry", $font, $brush, (New-Object Drawing.RectangleF 0, ($top + $ls + $bw * 0.06), $bw, ($bw * 0.2)), $fmt)
    $font.Dispose(); $brush.Dispose(); $g.Dispose()
    $bmp.Save((Join-Path $OutDir "wizard-${bw}x${bh}.png"), [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

# Kleines Bild: nur das Logo, transparent, mit etwas Rand
foreach ($n in 58, 97, 124) {
    $bmp = New-Object Drawing.Bitmap $n, $n
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = "AntiAlias"; $g.InterpolationMode = "HighQualityBicubic"
    $g.Clear([Drawing.Color]::Transparent)
    $ls = [int]($n * 0.86)
    Draw-Logo $g ([int](($n - $ls) / 2)) ([int](($n - $ls) / 2)) $ls
    $g.Dispose()
    $bmp.Save((Join-Path $OutDir "wizard-small-$n.png"), [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
$src.Dispose()
"Bilder geschrieben nach $OutDir"
