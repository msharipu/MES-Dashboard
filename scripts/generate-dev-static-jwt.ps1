param(
    [string]$SyncApiSettingsPath = "MES.SyncApi/appsettings.Development.json",
    [string]$MauiSettingsPath = "appsettings.Development.json",
    [string]$Subject = "maui-dashboard-dev",
    [int]$LifetimeMinutes = 480,
    [switch]$WriteToMauiAppSettings,
    [switch]$CopyToClipboard
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function ConvertTo-Base64Url {
    param([byte[]]$Bytes)

    $value = [Convert]::ToBase64String($Bytes)
    $value = $value.TrimEnd("=")
    $value = $value.Replace("+", "-")
    $value = $value.Replace("/", "_")
    return $value
}

function ConvertFrom-Utf8Json {
    param([object]$Object)

    $json = $Object | ConvertTo-Json -Compress -Depth 10
    return [System.Text.Encoding]::UTF8.GetBytes($json)
}

function Resolve-PathOrThrow {
    param([string]$Path)

    $resolved = Resolve-Path -Path $Path -ErrorAction SilentlyContinue
    if (-not $resolved) {
        throw "Path not found: $Path"
    }

    return $resolved.Path
}

$syncApiSettingsFullPath = Resolve-PathOrThrow -Path $SyncApiSettingsPath
$mauiSettingsFullPath = Resolve-PathOrThrow -Path $MauiSettingsPath

$syncApiSettings = Get-Content -Raw -Path $syncApiSettingsFullPath | ConvertFrom-Json
$mauiSettings = Get-Content -Raw -Path $mauiSettingsFullPath | ConvertFrom-Json

if (-not $syncApiSettings.PSObject.Properties["JwtAuth"]) {
    throw "JwtAuth settings were not found in $syncApiSettingsFullPath"
}

$jwtAuth = $syncApiSettings.JwtAuth
$issuer = [string]$jwtAuth.Issuer
$audience = [string]$jwtAuth.Audience
$signingKey = [string]$jwtAuth.SigningKey
$scope = [string]$jwtAuth.RequiredScope

if ([string]::IsNullOrWhiteSpace($issuer)) {
    throw "JwtAuth:Issuer is required."
}

if ([string]::IsNullOrWhiteSpace($audience)) {
    throw "JwtAuth:Audience is required."
}

if ([string]::IsNullOrWhiteSpace($signingKey)) {
    throw "JwtAuth:SigningKey is required."
}

$now = [DateTimeOffset]::UtcNow
$expires = $now.AddMinutes($LifetimeMinutes)

$header = @{
    alg = "HS256"
    typ = "JWT"
}

$payload = @{
    iss = $issuer
    aud = $audience
    sub = $Subject
    client_id = $Subject
    scope = $scope
    iat = [int][Math]::Floor(($now.ToUnixTimeSeconds()))
    nbf = [int][Math]::Floor(($now.ToUnixTimeSeconds()))
    exp = [int][Math]::Floor(($expires.ToUnixTimeSeconds()))
    jti = [guid]::NewGuid().ToString("N")
}

$headerSegment = ConvertTo-Base64Url -Bytes (ConvertFrom-Utf8Json -Object $header)
$payloadSegment = ConvertTo-Base64Url -Bytes (ConvertFrom-Utf8Json -Object $payload)
$unsignedToken = "$headerSegment.$payloadSegment"

$keyBytes = [System.Text.Encoding]::UTF8.GetBytes($signingKey)
$dataBytes = [System.Text.Encoding]::UTF8.GetBytes($unsignedToken)
$hmac = [System.Security.Cryptography.HMACSHA256]::new($keyBytes)
try {
    $signatureBytes = $hmac.ComputeHash($dataBytes)
}
finally {
    $hmac.Dispose()
}

$signatureSegment = ConvertTo-Base64Url -Bytes $signatureBytes
$token = "$unsignedToken.$signatureSegment"

if ($WriteToMauiAppSettings) {
    if (-not $mauiSettings.PSObject.Properties["Sync"]) {
        throw "Sync settings were not found in $mauiSettingsFullPath"
    }

    $mauiSettings.Sync.StaticAccessToken = $token
    $updatedJson = $mauiSettings | ConvertTo-Json -Depth 20
    Set-Content -Path $mauiSettingsFullPath -Value $updatedJson -Encoding UTF8
}

if ($CopyToClipboard) {
    Set-Clipboard -Value $token
}

Write-Host "Generated development JWT."
Write-Host "Issuer  : $issuer"
Write-Host "Audience: $audience"
Write-Host "Scope   : $scope"
Write-Host "Subject : $Subject"
Write-Host "Expires : $($expires.ToString('u'))"
Write-Host ""
Write-Host "Token:"
Write-Output $token
