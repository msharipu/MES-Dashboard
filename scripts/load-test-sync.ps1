param(
    [string]$BaseUrl = "https://localhost:7211",
    [string]$AccessToken = "",
    [int]$BatchCount = 25,
    [int]$BatchSize = 20
)

$headers = @{}
if ($AccessToken) {
    $headers["Authorization"] = "Bearer $AccessToken"
}

for ($b = 0; $b -lt $BatchCount; $b++) {
    $changes = @()
    for ($i = 0; $i -lt $BatchSize; $i++) {
        $taskId = [guid]::NewGuid().ToString()
        $changes += @{
            operationId = [guid]::NewGuid().ToString()
            operationType = "Create"
            taskId = $taskId
            actor = "load-test"
            clientTimestampUtc = [DateTime]::UtcNow.ToString("o")
            task = @{
                title = "Load task $b-$i"
                status = "backlog"
                priority = "P2"
                owner = "load-test"
                toolId = "TOOL-$b"
                lotId = "LOT-$i"
                createdAt = [DateTime]::UtcNow.ToString("o")
                dueDate = $null
                shortRemark = "load"
                type = "Investigation"
                category = "MES"
                team = "MES"
                shift = "Day"
            }
        }
    }

    $payload = @{
        batchId = [guid]::NewGuid().ToString()
        clientId = "powershell-load-test"
        changes = $changes
    } | ConvertTo-Json -Depth 6

    Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/v1/sync/push" -Headers $headers -ContentType "application/json" -Body $payload | Out-Null
}

Invoke-RestMethod -Method Get -Uri "$BaseUrl/api/v1/ops/summary" -Headers $headers
