# Builds Notepad11.exe with the built-in .NET Framework C# compiler (no SDK required).
# Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File Native\build.ps1
$ErrorActionPreference = 'Stop'
$native = $PSScriptRoot
$root = Split-Path -Parent $native
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw "csc.exe (.NET Framework 4.x) was not found." }

$icon = Join-Path $native 'app.ico'
if (-not (Test-Path $icon)) { & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $native 'make-icon.ps1') | Out-Null }

$out = Join-Path $root 'Notepad11.exe'
$manifest = Join-Path $native 'app.manifest'
$sources = Get-ChildItem -Path $native -Filter '*.cs' | ForEach-Object { $_.FullName }
$cscArgs = @('/nologo', '/target:winexe', "/out:$out", '/optimize+', "/win32icon:$icon", "/win32manifest:$manifest",
          '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll') + $sources
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "Compilation failed ($LASTEXITCODE)" }

# Scintilla + Lexilla runtime DLLs live next to the exe.
$dllDir = Join-Path $native 'dlls'
if (Test-Path (Join-Path $dllDir 'Scintilla.dll')) {
    Copy-Item (Join-Path $dllDir 'Scintilla.dll') $root -Force
    Copy-Item (Join-Path $dllDir 'Lexilla.dll') $root -Force
}
Write-Output "Built $out"
