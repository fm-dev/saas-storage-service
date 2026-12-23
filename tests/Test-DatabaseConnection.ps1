param(
    [uri]$BaseUrl = 'http://localhost:5071/',
    [ValidateSet('Healthy', 'Unhealthy')]
    [string]$ExpectedStatus = 'Healthy'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = New-Object System.Net.Http.HttpClient
$client.Timeout = [TimeSpan]::FromSeconds(40)

try {
    $endpoint = New-Object System.Uri($BaseUrl, '/health/db')
    $response = $client.GetAsync($endpoint).GetAwaiter().GetResult()
    try {
        $body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult().Trim()
        $expectedCode = if ($ExpectedStatus -eq 'Healthy') { 200 } else { 503 }
        if ([int]$response.StatusCode -ne $expectedCode -or $body -ne $ExpectedStatus) {
            throw "Expected HTTP $expectedCode $ExpectedStatus; received HTTP $([int]$response.StatusCode) $body."
        }
        Write-Output "Database health check passed: HTTP $expectedCode $ExpectedStatus."
    }
    finally {
        $response.Dispose()
    }
}
finally {
    $client.Dispose()
}
