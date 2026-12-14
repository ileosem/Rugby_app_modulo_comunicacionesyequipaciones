param(
    [string]$BaseUrl = "https://rugby-g2-api.yellowgrass-ec2b7210.norwayeast.azurecontainerapps.io",
    [string]$Token = "",
    [string]$TestUserId = "usr_test"
)

$ErrorActionPreference = "Stop"

Write-Output "=== 1. Salud y revision ($BaseUrl) ==="
$health = Invoke-WebRequest -Uri "$BaseUrl/api/health" -Method Get -UseBasicParsing -TimeoutSec 15
Write-Output "GET /api/health -> $($health.StatusCode) $($health.Content)"

Write-Output "`n=== 2. Verificacion 401 sin credencial ==="
$desde = (Get-Date).ToString("yyyy-MM-dd")
$hasta = (Get-Date).AddDays(7).ToString("yyyy-MM-dd")
$unauthEndpoints = @(
    "/api/v1/deportiva/users/$TestUserId/scope",
    "/api/v1/deportiva/actividades?fechaDesde=$desde&fechaHasta=$hasta",
    "/api/v1/deportiva/integration/events?limit=10"
)
foreach ($ep in $unauthEndpoints) {
    try {
        $r = Invoke-WebRequest -Uri "$BaseUrl$ep" -Method Get -UseBasicParsing -TimeoutSec 15
        Write-Output "GET $ep -> $($r.StatusCode) (INESPERADO sin token)"
    } catch {
        $code = $_.Exception.Response.StatusCode.value__
        Write-Output "GET $ep -> $code"
    }
}

if ([string]::IsNullOrWhiteSpace($Token)) {
    Write-Output "`n[PENDIENTE G1] No se ha pasado -Token de g4-service. Cuando G1 publique Authority y ClientSecret, ejecutar con -Token para completar los pasos 2-5."
    exit 0
}

$headers = @{ Authorization = "Bearer $Token" }

Write-Output "`n=== 3. Ambito e instantanea con token g4-service ==="
foreach ($ep in @(
    "/api/v1/deportiva/users/$TestUserId/scope",
    "/api/v1/deportiva/actividades?fechaDesde=$desde&fechaHasta=$hasta"
)) {
    $r = Invoke-WebRequest -Uri "$BaseUrl$ep" -Headers $headers -Method Get -UseBasicParsing -TimeoutSec 15
    Write-Output "GET $ep -> $($r.StatusCode) ($($r.Content.Length) bytes)"
}

Write-Output "`n=== 4. Feed de eventos e idempotencia ==="
$feed1 = Invoke-WebRequest -Uri "$BaseUrl/api/v1/deportiva/integration/events?limit=10" -Headers $headers -Method Get -UseBasicParsing -TimeoutSec 15
Write-Output "GET /api/v1/deportiva/integration/events?limit=10 -> $($feed1.StatusCode) ($($feed1.Content.Length) bytes)"

Write-Output "`n=== 5. Prueba de cursor expirado (410 EVENT_CURSOR_EXPIRED) ==="
try {
    $expired = Invoke-WebRequest -Uri "$BaseUrl/api/v1/deportiva/integration/events?cursor=cursor-expirado-prueba&limit=10" -Headers $headers -Method Get -UseBasicParsing -TimeoutSec 15
    Write-Output "GET cursor expirado -> $($expired.StatusCode)"
} catch {
    $code = $_.Exception.Response.StatusCode.value__
    Write-Output "GET cursor expirado -> $code"
}
