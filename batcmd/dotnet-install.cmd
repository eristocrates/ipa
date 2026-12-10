@echo off
setlocal

if "%~1"=="" (
    echo Usage: %~nx0 ^<sdk-version^>
    exit /b 1
)

set "DOTNET_SDK_VERSION=%~1"

powershell -NoLogo -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; $installerPath = Join-Path $env:TEMP ('dotnet-install-' + [Guid]::NewGuid().ToString() + '.ps1'); try { Invoke-WebRequest -UseBasicParsing -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installerPath; & $installerPath -Version $env:DOTNET_SDK_VERSION -InstallDir 'D:\Program_Files\dotnet' -Architecture x64 -NoPath; if (-not $?) { throw 'The .NET SDK installer failed.' } } finally { Remove-Item -LiteralPath $installerPath -Force -ErrorAction SilentlyContinue }"

exit /b %ERRORLEVEL%