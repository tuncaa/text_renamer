$ErrorActionPreference = "Stop"

$classId = "{DB9A6B03-65B5-4169-9D96-899D88D02573}"
Remove-Item "HKCU:\Software\Classes\*\shellex\ContextMenuHandlers\TextRenamer" -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item "HKCU:\Software\Classes\Directory\shellex\ContextMenuHandlers\TextRenamer" -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item "HKCU:\Software\Classes\CLSID\$classId" -Recurse -Force -ErrorAction SilentlyContinue

Write-Output "Unregistered for the current user. Restart File Explorer to unload the extension."
