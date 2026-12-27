@echo off
setlocal
pushd "%~dp0"
if not exist "dist\current-exe.txt" (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
  if errorlevel 1 goto failed
)
set /p H2LAB_EXE=<"dist\current-exe.txt"
"%~dp0dist\%H2LAB_EXE%" %*
if errorlevel 1 goto failed
popd
exit /b 0
:failed
popd
pause
exit /b 1
