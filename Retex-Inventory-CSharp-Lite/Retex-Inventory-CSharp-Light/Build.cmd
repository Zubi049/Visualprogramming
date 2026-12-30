@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" Retex.csproj /t:Rebuild /p:Configuration=Release /nologo
if errorlevel 1 exit /b 1
echo Built bin\Release\Retex Inventory.exe

