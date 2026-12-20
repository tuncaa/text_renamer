$ErrorActionPreference = "Stop"

$classId = "{DB9A6B03-65B5-4169-9D96-899D88D02573}"
$assemblyPath = Join-Path $PSScriptRoot "build\TextRenamerShell.dll"
$scriptPath = Join-Path (Split-Path $PSScriptRoot -Parent) "text_renamer.py"

if (-not (Test-Path $assemblyPath)) {
    throw "Build the extension first by running .\shell\build.ps1"
}
if (-not (Test-Path $scriptPath)) {
    throw "text_renamer.py must be in the parent folder of shell."
}

$identity = [Reflection.AssemblyName]::GetAssemblyName($assemblyPath).FullName
$version = [Reflection.AssemblyName]::GetAssemblyName($assemblyPath).Version.ToString()
$codeBase = ([Uri]$assemblyPath).AbsoluteUri
$classKey = "HKCU:\Software\Classes\CLSID\$classId"
$inprocKey = Join-Path $classKey "InprocServer32"
$versionKey = Join-Path $inprocKey $version
$categoryKey = Join-Path $classKey "Implemented Categories\{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}"

New-Item -Path $inprocKey -Force | Out-Null
Set-Item -Path $inprocKey -Value "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\mscoree.dll"
New-ItemProperty -Path $inprocKey -Name ThreadingModel -Value Both -PropertyType String -Force | Out-Null
New-ItemProperty -Path $inprocKey -Name Class -Value "TextRenamerShell.ContextMenuExtension" -PropertyType String -Force | Out-Null
New-ItemProperty -Path $inprocKey -Name Assembly -Value $identity -PropertyType String -Force | Out-Null
New-ItemProperty -Path $inprocKey -Name RuntimeVersion -Value "v4.0.30319" -PropertyType String -Force | Out-Null
New-ItemProperty -Path $inprocKey -Name CodeBase -Value $codeBase -PropertyType String -Force | Out-Null
New-Item -Path $versionKey -Force | Out-Null
New-ItemProperty -Path $versionKey -Name Class -Value "TextRenamerShell.ContextMenuExtension" -PropertyType String -Force | Out-Null
New-ItemProperty -Path $versionKey -Name Assembly -Value $identity -PropertyType String -Force | Out-Null
New-ItemProperty -Path $versionKey -Name RuntimeVersion -Value "v4.0.30319" -PropertyType String -Force | Out-Null
New-ItemProperty -Path $versionKey -Name CodeBase -Value $codeBase -PropertyType String -Force | Out-Null
New-Item -Path $categoryKey -Force | Out-Null
New-Item -Path (Join-Path $classKey "ProgId") -Force | Out-Null
Set-Item -Path (Join-Path $classKey "ProgId") -Value "TextRenamerShell.ContextMenuExtension"

foreach ($keyPath in @(
    "HKCU:\Software\Classes\*\shellex\ContextMenuHandlers\TextRenamer",
    "HKCU:\Software\Classes\Directory\shellex\ContextMenuHandlers\TextRenamer"
)) {
    New-Item -Path $keyPath -Force | Out-Null
    Set-Item -Path $keyPath -Value $classId
}

Write-Output "Registered for the current user. Restart File Explorer to load the extension."
