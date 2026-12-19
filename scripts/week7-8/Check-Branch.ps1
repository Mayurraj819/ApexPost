$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '../..')
try {
    dotnet --version
    if ($LASTEXITCODE -ne 0) { throw 'Install .NET 10 SDK.' }
    dotnet build ApexPost.Api/ApexPost.Api.csproj -c Debug
    if ($LASTEXITCODE -ne 0) { throw 'API build failed.' }
    foreach ($target in @('net10.0-windows10.0.19041.0','net10.0-android')) {
        dotnet build ApexPost.Branch/ApexPost.Branch.csproj -c Debug -f $target
        if ($LASTEXITCODE -ne 0) { throw "Build failed for $target." }
    }
    Write-Host 'Builds passed. Continue with docs/week7-8/README.md for live verification.'
} finally { Pop-Location }
