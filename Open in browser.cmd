@echo off
rem Opens the EPUB Dude reader page in a browser app window (no installation needed; for development).
set "PAGE=%~dp0epub-reader.html"
set "URL=file:///%PAGE:\=/%"
set "BROWSER="
for %%B in (
  "%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe"
  "%ProgramFiles%\Microsoft\Edge\Application\msedge.exe"
  "%ProgramFiles%\Google\Chrome\Application\chrome.exe"
  "%LocalAppData%\Google\Chrome\Application\chrome.exe"
) do if not defined BROWSER if exist %%B set "BROWSER=%%~B"
if defined BROWSER (
  start "" "%BROWSER%" --app="%URL%" --window-size=1400,950
) else (
  start "" "%PAGE%"
)
