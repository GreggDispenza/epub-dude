# Installs EPUB Dude (developed by Ambrose Tong) for the current user — no admin needed:
#  - copies the app to %LOCALAPPDATA%\Programs\EPUB Dude
#  - adds Start menu and Desktop shortcuts
#  - registers .epub files so they can be opened with EPUB Dude, and lists it in Settings > Default apps
#  - adds an entry to Settings > Apps so it can be uninstalled
#  - removes the earlier "EPUB Reader" build of this app if it is installed
# (The Microsoft Store version does not use this script; it is installed from the MSIX package.)
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$dest = Join-Path $env:LOCALAPPDATA 'Programs\EPUB Dude'
$exe = Join-Path $dest 'EpubDude.exe'
$cls = 'HKCU:\Software\Classes'
$version = '1.5.7'

# --- remove the earlier "EPUB Reader" install (same app, old name) ---
$oldDir = Join-Path $env:LOCALAPPDATA 'Programs\EPUB Reader'
Get-Process EpubReader -ErrorAction SilentlyContinue | Stop-Process -Force
foreach ($k in "$cls\EpubReader.epub", "$cls\Applications\EpubReader.exe", 'HKCU:\Software\EpubReader',
               'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\EpubReader') { Remove-Item $k -Recurse -Force -ErrorAction SilentlyContinue }
Remove-ItemProperty "$cls\.epub\OpenWithProgids" -Name 'EpubReader.epub' -ErrorAction SilentlyContinue
Remove-ItemProperty 'HKCU:\Software\RegisteredApplications' -Name 'EPUB Reader' -ErrorAction SilentlyContinue
if ((Get-ItemProperty "$cls\.epub" -ErrorAction SilentlyContinue).'(default)' -eq 'EpubReader.epub') { Set-ItemProperty "$cls\.epub" -Name '(default)' -Value 'EpubDude.epub' }
foreach ($dir in @([Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('Desktop'))) { Remove-Item (Join-Path $dir 'EPUB Reader.lnk') -Force -ErrorAction SilentlyContinue }
if (Test-Path $oldDir) { Start-Sleep -Milliseconds 500; Remove-Item $oldDir -Recurse -Force -ErrorAction SilentlyContinue }

# --- copy files ---
Get-Process EpubDude -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | Stop-Process -Force
New-Item -ItemType Directory -Force $dest | Out-Null
if ((Resolve-Path $src).Path -ne (Resolve-Path $dest).Path) { Copy-Item (Join-Path $src '*') $dest -Recurse -Force }

# --- file association ---
function Set-Default($path, $value) { New-Item $path -Force | Out-Null; Set-ItemProperty $path -Name '(default)' -Value $value }
Set-Default "$cls\EpubDude.epub" 'EPUB eBook'
Set-ItemProperty "$cls\EpubDude.epub" -Name 'FriendlyTypeName' -Value 'EPUB eBook'
Set-Default "$cls\EpubDude.epub\DefaultIcon" "`"$exe`",0"
Set-Default "$cls\EpubDude.epub\shell\open\command" "`"$exe`" `"%1`""
New-Item "$cls\.epub\OpenWithProgids" -Force | Out-Null
New-ItemProperty "$cls\.epub\OpenWithProgids" -Name 'EpubDude.epub' -Value ([byte[]]@()) -PropertyType Binary -Force | Out-Null
if (-not (Get-ItemProperty "$cls\.epub" -Name '(default)' -ErrorAction SilentlyContinue).'(default)') { Set-ItemProperty "$cls\.epub" -Name '(default)' -Value 'EpubDude.epub' }
Set-ItemProperty "$cls\.epub" -Name 'Content Type' -Value 'application/epub+zip'
Set-Default "$cls\Applications\EpubDude.exe\shell\open\command" "`"$exe`" `"%1`""
Set-ItemProperty "$cls\Applications\EpubDude.exe" -Name 'FriendlyAppName' -Value 'EPUB Dude'
New-Item "$cls\Applications\EpubDude.exe\SupportedTypes" -Force | Out-Null
New-ItemProperty "$cls\Applications\EpubDude.exe\SupportedTypes" -Name '.epub' -Value '' -Force | Out-Null

# --- Windows "Default apps" registration ---
$cap = 'HKCU:\Software\EpubDude\Capabilities'
New-Item "$cap\FileAssociations" -Force | Out-Null
Set-ItemProperty $cap -Name 'ApplicationName' -Value 'EPUB Dude'
Set-ItemProperty $cap -Name 'ApplicationDescription' -Value 'Read .epub books with an Acrobat-style reader. Developed by Ambrose Tong.'
Set-ItemProperty $cap -Name 'ApplicationIcon' -Value "`"$exe`",0"
Set-ItemProperty "$cap\FileAssociations" -Name '.epub' -Value 'EpubDude.epub'
New-Item 'HKCU:\Software\RegisteredApplications' -Force -ErrorAction SilentlyContinue | Out-Null
Set-ItemProperty 'HKCU:\Software\RegisteredApplications' -Name 'EPUB Dude' -Value 'Software\EpubDude\Capabilities'

# --- shortcuts ---
$ws = New-Object -ComObject WScript.Shell
foreach ($dir in @([Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('Desktop'))) {
  $lnk = $ws.CreateShortcut((Join-Path $dir 'EPUB Dude.lnk'))
  $lnk.TargetPath = $exe; $lnk.WorkingDirectory = $dest; $lnk.IconLocation = "$exe,0"; $lnk.Description = 'EPUB Dude — developed by Ambrose Tong'
  $lnk.Save()
}

# --- Settings > Apps entry ---
$un = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\EpubDude'
New-Item $un -Force | Out-Null
$vals = @{ DisplayName = 'EPUB Dude'; DisplayVersion = $version; Publisher = 'Ambrose Tong'; DisplayIcon = "$exe,0"; InstallLocation = $dest
  UninstallString = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$dest\uninstall.ps1`"" }
foreach ($k in $vals.Keys) { Set-ItemProperty $un -Name $k -Value $vals[$k] }
Set-ItemProperty $un -Name NoModify -Value 1 -Type DWord; Set-ItemProperty $un -Name NoRepair -Value 1 -Type DWord

Add-Type -Namespace Shell -Name Notify -MemberDefinition '[DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, int f, IntPtr a, IntPtr b);'
[Shell.Notify]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)

Write-Host "EPUB Dude $version installed to $dest"
Write-Host "Tip: right-click any .epub > Open with > Choose another app > EPUB Dude > 'Always' to make it the default."
Start-Process $exe
