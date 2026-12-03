# Removes EPUB Dude for the current user. Your reading positions, bookmarks and highlights in
# %LOCALAPPDATA%\EpubDude are kept; delete that folder too if you want them gone.
$ErrorActionPreference = 'SilentlyContinue'
$dest = Join-Path $env:LOCALAPPDATA 'Programs\EPUB Dude'
$cls = 'HKCU:\Software\Classes'
Get-Process EpubDude | Where-Object { $_.Path -like "$dest*" } | Stop-Process -Force
Remove-Item "$cls\EpubDude.epub" -Recurse -Force
Remove-Item "$cls\Applications\EpubDude.exe" -Recurse -Force
Remove-ItemProperty "$cls\.epub\OpenWithProgids" -Name 'EpubDude.epub'
if ((Get-ItemProperty "$cls\.epub").'(default)' -eq 'EpubDude.epub') { Set-ItemProperty "$cls\.epub" -Name '(default)' -Value '' }
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\EpubDude' -Recurse -Force
Remove-ItemProperty 'HKCU:\Software\RegisteredApplications' -Name 'EPUB Dude'
Remove-Item 'HKCU:\Software\EpubDude' -Recurse -Force
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'EPUB Dude.lnk') -Force
Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) 'EPUB Dude.lnk') -Force
Set-Location $env:TEMP
Remove-Item $dest -Recurse -Force
Write-Host 'EPUB Dude has been uninstalled.'
