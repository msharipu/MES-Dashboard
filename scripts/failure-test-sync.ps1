param(
    [string]$BaseUrl = "https://localhost:7211",
    [string]$ApiKey = "change-this-key"
)

$headers = @{ "X-Api-Key" = $ApiKey }

Write-Host "Testing bad API key"
try {
    Invoke-RestMethod -Method Get -Uri "$BaseUrl/health" -Headers @{ "X-Api-Key" = "bad-key" } -ErrorAction Stop
}
catch {
    Write-Host $_.Exception.Message
}

Write-Host "Testing oversized batch"
$changes = 1..120 | ForEach-Object {
    @{
        operationId = [guid]::NewGuid().ToString()
        operationType = "Create"
        taskId = [guid]::NewGuid().ToString()
        actor = "failure-test"
        clientTimestampUtc = [DateTime]::UtcNow.ToString("o")
        task = @{
            title = "Failure task $_"
            status = "backlog"
            priority = "P2"
            owner = "failure-test"
            toolId = "TOOL"
            lotId = "LOT"
            createdAt = [DateTime]::UtcNow.ToString("o")
            dueDate = $null
            shortRemark = "failure"
            type = "Investigation"
            category = "MES"
            team = "MES"
            shift = "Day"
        }
    }
}
$payload = @{ batchId = [guid]::NewGuid().ToString(); clientId = "failure-test"; changes = $changes } | ConvertTo-Json -Depth 6
try {
    Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/v1/sync/push" -Headers $headers -ContentType "application/json" -Body $payload -ErrorAction Stop
}
catch {
    Write-Host $_.Exception.Message
}

Write-Host "Current ops summary"
Invoke-RestMethod -Method Get -Uri "$BaseUrl/api/v1/ops/summary" -Headers $headers
