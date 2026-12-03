@echo off
rem Double-click to install EPUB Dude (Start menu + Desktop shortcut, .epub file association). No admin needed.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
if errorlevel 1 pause
