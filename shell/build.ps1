$ErrorActionPreference = "Stop"

$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $compiler)) {
    throw "64-bit .NET Framework C# compiler not found: $compiler"
}

$outputDirectory = Join-Path $PSScriptRoot "build"
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$output = Join-Path $outputDirectory "TextRenamerShell.dll"
$source = Join-Path $PSScriptRoot "TextRenamerShell.cs"

& $compiler /nologo /target:library /platform:x64 "/out:$output" `
    /reference:System.dll /reference:System.Core.dll /reference:System.Windows.Forms.dll `
    $source
if ($LASTEXITCODE -ne 0) {
    throw "Shell extension compilation failed with exit code $LASTEXITCODE"
}

Write-Output "Built: $output"
