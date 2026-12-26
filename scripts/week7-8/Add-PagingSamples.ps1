# Optional fixture for a private Windows development database.
# Uses the local API only. Never edits or removes an existing shipment.
$ErrorActionPreference = 'Stop'
$api = 'https://localhost:7268'
$credential = Get-Credential -UserName 'COURIER-01' -Message 'Enter the local Courier password'
if (-not $credential) { throw 'Sign-in cancelled.' }
try {
    $login = Invoke-RestMethod -Uri "$api/api/v2/auth/login" -Method Post -MaximumRedirection 0 `
        -ContentType 'application/json' `
        -Body (@{ username = 'COURIER-01'; password = $credential.GetNetworkCredential().Password } | ConvertTo-Json)
} finally { Remove-Variable credential }
if (-not $login.accessToken) { throw 'Local sign-in failed.' }
$headers = @{ Authorization = "Bearer $($login.accessToken)" }
$url = "$api/api/v2/shipments"
function Get-PagingSamples {
    Invoke-RestMethod -Uri "${url}?city=LabCity&page=1&pageSize=50" -Headers $headers -MaximumRedirection 0
}
$before = Get-PagingSamples
foreach ($i in 1..12) {
    $number = 'APX-{0:D8}' -f (78000000 + $i)
    if ($before.items.trackingNumber -contains $number) { continue }
    $body = @{
        trackingNumber = $number
        recipientName = "Paging Sample $i"
        recipientPhone = '9000000000'
        address = "$i Sample Road"
        city = 'LabCity'
        weightKg = 1.25
    } | ConvertTo-Json
    try {
        $null = Invoke-RestMethod -Uri $url -Method Post -Headers $headers -MaximumRedirection 0 `
            -ContentType 'application/json' -Body $body
        Write-Host "Created $number"
    } catch {
        if ($_.Exception.Response.StatusCode -ne 409) { throw }
        Write-Warning "Conflict for $number. Existing row left untouched."
    }
}
$count = (Get-PagingSamples).totalCount
Write-Host "LabCity shipments: $count"
if ($count -le 10) { throw 'Too few results for a second page. Check conflicts.' }
