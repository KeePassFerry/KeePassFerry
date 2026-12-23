# Gemeinsames für keys.ps1 und upload.ps1
# Schlüssel: %USERPROFILE%\.keepassferry\store-keys.json, je Store mit der Windows-Anmeldung verschlüsselt (DPAPI)
$StoreKeyFile = Join-Path $env:USERPROFILE ".keepassferry\store-keys.json"
$ChromeItem = @{ Release = "fhciciajogahdkbmeliechblahlhpmga"; Prerelease = "lmkmlkpfplbclknbeicmhdfgklkhlbnf" }

function Read-KeyFile {
    $all = @{}
    if (Test-Path $StoreKeyFile) {
        (Get-Content $StoreKeyFile -Raw -Encoding utf8 | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $all[$_.Name] = $_.Value }
    }
    return $all
}

function ConvertTo-Plain([Security.SecureString]$secure) {
    return (New-Object Net.NetworkCredential("", $secure)).Password
}

function Get-StoreKeys([string]$store) {
    $all = Read-KeyFile
    if (-not $all.ContainsKey($store)) { return $null }
    return ConvertTo-Plain (ConvertTo-SecureString $all[$store]) | ConvertFrom-Json
}

function Set-StoreKeys([string]$store, [hashtable]$keys) {
    $all = Read-KeyFile
    $all[$store] = ConvertFrom-SecureString (ConvertTo-SecureString ($keys | ConvertTo-Json -Compress) -AsPlainText -Force)
    New-Item -ItemType Directory -Force (Split-Path $StoreKeyFile) | Out-Null
    [IO.File]::WriteAllText($StoreKeyFile, ($all | ConvertTo-Json), (New-Object Text.UTF8Encoding($false)))
}

# Auftrag samt Schlüsseln über die Standardeingabe an stores.mjs; liefert den Exitcode
function Invoke-Stores([hashtable]$job) {
    $OutputEncoding = New-Object Text.UTF8Encoding($false)
    [Console]::OutputEncoding = $OutputEncoding
    ($job | ConvertTo-Json -Depth 6 -Compress) | & node (Join-Path $PSScriptRoot "stores.mjs") | Out-Host
    return $LASTEXITCODE
}

function Get-CheckJob([string[]]$stores) {
    $list = @(foreach ($store in $stores) {
        $keys = Get-StoreKeys $store
        if (-not $keys) { Write-Host "${store}: noch kein Schlüssel hinterlegt"; continue }
        switch ($store) {
            "edge" {
                @{ store = $store; keys = $keys; productId = $keys.productId; label = "Edge" }
                if ($keys.prereleaseProductId) { @{ store = $store; keys = $keys; productId = $keys.prereleaseProductId; label = "Edge Prerelease" } }
            }
            "chrome" {
                @{ store = $store; keys = $keys; itemId = $ChromeItem.Release; label = "Chrome" }
                @{ store = $store; keys = $keys; itemId = $ChromeItem.Prerelease; label = "Chrome Prerelease" }
            }
            "firefox" { @{ store = $store; keys = $keys; label = "Firefox" } }
        }
    })
    return @{ action = "check"; stores = $list }
}
