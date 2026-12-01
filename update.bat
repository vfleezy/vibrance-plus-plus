@echo off
setlocal EnableExtensions
cd /d "%~dp0"

set "VPP_ROOT=%~dp0"

if not exist "src\VibrancePlusPlus\VibrancePlusPlus.csproj" (
    echo Could not find the project file.
    if /i not "%~1"=="--no-pause" pause
    exit /b 1
)

if not exist "src\VibrancePlusPlus\app.manifest" (
    echo Could not find the app manifest.
    if /i not "%~1"=="--no-pause" pause
    exit /b 1
)

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ^
 "$ErrorActionPreference='Stop';" ^
 "$root=$env:VPP_ROOT;" ^
 "$project=Join-Path $root 'src\VibrancePlusPlus\VibrancePlusPlus.csproj';" ^
 "$manifest=Join-Path $root 'src\VibrancePlusPlus\app.manifest';" ^
 "$projectText=Get-Content -LiteralPath $project -Raw;" ^
 "if ($projectText -notmatch '<Version>(\d+)\.(\d+)</Version>') { throw 'No two-part <Version> found.' };" ^
 "$major=[int]$Matches[1];" ^
 "$minor=[int]$Matches[2];" ^
 "$current=([string]$major)+'.'+([string]$minor);" ^
 "$minor++;" ^
 "if ($minor -ge 10) { $minor=0; $major++ };" ^
 "$next=([string]$major)+'.'+([string]$minor);" ^
 "$projectText=[regex]::Replace($projectText,'<Version>[^<]+</Version>',('<Version>'+$next+'</Version>'));" ^
 "$projectText=[regex]::Replace($projectText,'<AssemblyVersion>[^<]+</AssemblyVersion>',('<AssemblyVersion>'+$next+'</AssemblyVersion>'));" ^
 "$projectText=[regex]::Replace($projectText,'<FileVersion>[^<]+</FileVersion>',('<FileVersion>'+$next+'</FileVersion>'));" ^
 "$projectText=[regex]::Replace($projectText,'<InformationalVersion>[^<]+</InformationalVersion>',('<InformationalVersion>'+$next+'</InformationalVersion>'));" ^
 "$manifestText=Get-Content -LiteralPath $manifest -Raw;" ^
 "$q=[char]34;" ^
 "$manifestText=[regex]::Replace($manifestText,('(<assemblyIdentity\b[^>]*\sversion='+$q+')[^'+$q+']+('+$q+')'),('${1}'+$next+'.0.0${2}'));" ^
 "$checks=@(('<Version>'+$next+'</Version>'),('<AssemblyVersion>'+$next+'</AssemblyVersion>'),('<FileVersion>'+$next+'</FileVersion>'),('<InformationalVersion>'+$next+'</InformationalVersion>'));" ^
 "foreach ($check in $checks) { if (-not $projectText.Contains($check)) { throw ('Could not update project version field: '+$check) } };" ^
 "if ($manifestText -notmatch ('<assemblyIdentity\b[^>]*\sversion='+$q+[regex]::Escape($next)+'\.0\.0'+$q)) { throw 'Could not update the manifest version.' };" ^
 "$utf8=New-Object System.Text.UTF8Encoding($false);" ^
 "[System.IO.File]::WriteAllText($project,$projectText,$utf8);" ^
 "[System.IO.File]::WriteAllText($manifest,$manifestText,$utf8);" ^
 "$written=Get-Content -LiteralPath $project -Raw;" ^
 "foreach ($check in $checks) { if (-not $written.Contains($check)) { throw ('Project version verification failed: '+$check) } };" ^
 "$writtenManifest=Get-Content -LiteralPath $manifest -Raw;" ^
 "if ($writtenManifest -notmatch ('<assemblyIdentity\b[^>]*\sversion='+$q+[regex]::Escape($next)+'\.0\.0'+$q)) { throw 'Manifest version verification failed.' };" ^
 "Write-Host ('Version: '+$current+' -> '+$next)"

if errorlevel 1 (
    echo.
    echo Version update failed.
    if /i not "%~1"=="--no-pause" pause
    exit /b 1
)

echo Rebuild: dotnet build VibrancePlusPlus.sln -c Release
echo.

if /i not "%~1"=="--no-pause" pause
endlocal
