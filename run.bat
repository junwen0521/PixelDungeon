@echo off
cd /d "%~dp0"
dotnet run --project src\PixelDungeon.Game\PixelDungeon.Game.csproj -c Release
if errorlevel 1 pause
