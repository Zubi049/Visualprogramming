@echo off
cd /d "%~dp0"
start "" /wait "bin\Release\Retex Inventory.exe" --test
if errorlevel 1 (
 echo Tests failed.
 exit /b 1
)
echo Tests passed.

