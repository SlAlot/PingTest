$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName 'System.IO.Compression.FileSystem'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$publishDir = Join-Path $root 'publish'
$zipPath = Join-Path $root 'PingTest_v1.08.zip'

if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

[System.IO.Compression.ZipFile]::CreateFromDirectory($publishDir, $zipPath)

Get-Item $zipPath | Select-Object FullName, Length, LastWriteTime
