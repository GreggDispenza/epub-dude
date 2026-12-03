# Builds "EPUB Dude" into ..\EPUB Dude\  (uses the C# compiler that ships with Windows' .NET Framework)
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$root = Split-Path $src -Parent
$out = Join-Path $root 'EPUB Dude'
$lib = Join-Path $src 'lib'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

New-Item -ItemType Directory -Force $out, (Join-Path $out 'app') | Out-Null
if (-not (Test-Path (Join-Path $src 'app.ico'))) { python -I (Join-Path $src 'make_icon.py') (Join-Path $src 'app.ico') }

& $csc /nologo /target:winexe /platform:x64 /optimize+ `
  "/out:$out\EpubDude.exe" "/win32icon:$src\app.ico" "/win32manifest:$src\app.manifest" `
  "/r:$lib\Microsoft.Web.WebView2.Core.dll" "/r:$lib\Microsoft.Web.WebView2.WinForms.dll" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Web.Extensions.dll "$src\Program.cs"
if ($LASTEXITCODE -ne 0) { throw "Compile failed" }

Copy-Item "$lib\Microsoft.Web.WebView2.Core.dll", "$lib\Microsoft.Web.WebView2.WinForms.dll", "$lib\WebView2Loader.dll" $out -Force
Copy-Item (Join-Path $root '..\epub-reader.html') (Join-Path $out 'app\epub-reader.html') -Force
Copy-Item "$src\install.ps1", "$src\uninstall.ps1", "$src\Install.cmd", "$src\app.ico" $out -Force
Write-Host "Built: $out"
