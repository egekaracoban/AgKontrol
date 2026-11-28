@echo off
setlocal
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 8 SDK bulunamadi.
  echo https://dotnet.microsoft.com/download/dotnet/8.0 adresinden .NET 8 SDK kurun.
  pause
  exit /b 1
)
dotnet publish AgKontrol\AgKontrol.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist
if errorlevel 1 (
  echo Derleme basarisiz oldu.
  pause
  exit /b 1
)
echo.
echo EXE hazir: dist\AgKontrol.exe
pause
