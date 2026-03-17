$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName 'System.IO.Compression.FileSystem'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectFile = Join-Path $root 'PingTest\PingTest.csproj'
$publishDir = Join-Path $root 'publish'
$publicDir = Join-Path $root 'Public'

[xml]$projectXml = Get-Content $projectFile
$version = $projectXml.Project.PropertyGroup.Version

if ([string]::IsNullOrWhiteSpace($version)) {
    throw 'Unable to resolve project version from PingTest.csproj.'
}

if (-not (Test-Path $publishDir)) {
    throw "Publish directory not found: $publishDir"
}

if (-not (Test-Path $publicDir)) {
    New-Item -ItemType Directory -Path $publicDir | Out-Null
}

$zipPath = Join-Path $publicDir ("PingTest_v{0}.zip" -f $version)

if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

[System.IO.Compression.ZipFile]::CreateFromDirectory($publishDir, $zipPath)

Get-Item $zipPath | Select-Object FullName, Length, LastWriteTime
