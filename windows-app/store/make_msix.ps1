# Builds the Microsoft Store package (MSIX) for EPUB Dude.
#   1. run ..\src\build.ps1 first (it builds ..\EPUB Dude\)
#   2. put your Partner Center identity values in identity.json
#   3. run this script -> EpubDude_<version>_x64.msix (upload that file to Partner Center)
# Needs makeappx.exe and makepri.exe from the Windows SDK, or from the NuGet package
# Microsoft.Windows.SDK.BuildTools; pass -Tools <folder containing them> if they are not on PATH.
param([string]$Tools = $env:WINSDK_TOOLS)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$app = Join-Path (Split-Path $here -Parent) 'EPUB Dude'
$layout = Join-Path $here 'layout'
$id = Get-Content (Join-Path $here 'identity.json') -Raw -Encoding UTF8 | ConvertFrom-Json

function Find-Tool($name) {
  if ($Tools -and (Test-Path (Join-Path $Tools $name))) { return (Join-Path $Tools $name) }
  $c = Get-Command $name -ErrorAction SilentlyContinue; if ($c) { return $c.Source }
  $k = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\$name" -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
  if ($k) { return $k.FullName }
  throw "$name not found. Install the Windows SDK or pass -Tools <folder>."
}
$makeappx = Find-Tool 'makeappx.exe'; $makepri = Find-Tool 'makepri.exe'
if (-not (Test-Path "$app\EpubDude.exe")) { throw "Build the app first: ..\src\build.ps1" }

# 1. package layout: the app files (no install scripts — the Store installs it) + logos + manifest
if (Test-Path $layout) { Remove-Item $layout -Recurse -Force }
New-Item -ItemType Directory -Force $layout, "$layout\Assets", "$layout\app" | Out-Null
Copy-Item "$app\EpubDude.exe", "$app\Microsoft.Web.WebView2.Core.dll", "$app\Microsoft.Web.WebView2.WinForms.dll", "$app\WebView2Loader.dll", "$app\app.ico" $layout
Copy-Item "$app\app\*" "$layout\app" -Recurse
Copy-Item "$here\package-assets\*" "$layout\Assets"
$manifest = (Get-Content "$here\AppxManifest.template.xml" -Raw -Encoding UTF8).
  Replace('{{Name}}', $id.Name).Replace('{{Publisher}}', $id.Publisher).
  Replace('{{PublisherDisplayName}}', $id.PublisherDisplayName).Replace('{{Version}}', $id.Version)
[IO.File]::WriteAllText("$layout\AppxManifest.xml", $manifest, (New-Object Text.UTF8Encoding $false))

# 2. resource index (lets Windows pick the right logo size for each scale / taskbar size)
Push-Location $here
& $makepri createconfig /cf priconfig.xml /dq en-US /pv 10.0.0 /o | Out-Null
# one .pri for a single package (no per-scale resource packs, which are only for bundles)
$cfg = [xml](Get-Content priconfig.xml -Raw)
$cfg.SelectNodes('//packaging') | ForEach-Object { [void]$_.ParentNode.RemoveChild($_) }
$cfg.Save((Join-Path $here 'priconfig.xml'))
& $makepri new /pr $layout /cf priconfig.xml /mn "$layout\AppxManifest.xml" /of "$layout\resources.pri" /o
if ($LASTEXITCODE -ne 0) { Pop-Location; throw "makepri failed" }
Remove-Item priconfig.xml -ErrorAction SilentlyContinue
Pop-Location

# 3. pack
$out = Join-Path $here ("EpubDude_{0}_x64.msix" -f $id.Version)
& $makeappx pack /d $layout /p $out /o
if ($LASTEXITCODE -ne 0) { throw "makeappx failed" }
Write-Host "`nStore package: $out"
if ($id.Publisher -like 'CN=00000000*') { Write-Warning "identity.json still has placeholder values. Fill in your Partner Center identity before uploading." }
