param([int]$Port = 7186)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'api-cs'
dotnet build $project --configuration Release
if ($LASTEXITCODE) { throw 'Function build failed' }
$dir = Join-Path $project 'bin/Release/net10.0'
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $Port)
$listener.Start()
$listener.Stop()
$env:FUNCTIONS_WORKER_RUNTIME = 'dotnet-isolated'
$process = Start-Process func -WorkingDirectory $dir -ArgumentList @('start','--no-build','--port',$Port) -WindowStyle Hidden -PassThru
try {
    $spec = $null
    for ($i = 0; $i -lt 60; $i++) {
        if ($process.HasExited) { throw 'Functions host exited before OpenAPI export' }
        try {
            $spec = Invoke-RestMethod "http://127.0.0.1:$Port/api/openapi/v3.json" -TimeoutSec 5
            break
        } catch { Start-Sleep -Seconds 1 }
    }
    if (!$spec.openapi -or !$spec.paths) { throw 'No OpenAPI document returned' }
    # The consumer supplies its own API base URL.
    $spec.servers = @(@{url='/api'})
    $json = ($spec | ConvertTo-Json -Depth 100).Replace("`r`n", "`n") + "`n"
    [IO.File]::WriteAllText((Join-Path $project 'openapi.json'), $json)
} finally {
    if (!$process.HasExited) { $process.Kill($true); $process.WaitForExit() }
}
