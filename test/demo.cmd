@echo off
rem Opens the window on a pretend GTA folder (bin\demo) with pretend packages. Your real GTA folder is not touched.
setlocal & cd /d "%~dp0.."
call .\test\run.cmd demo || exit /b 1
call .\build.cmd || exit /b 1
start "" bin\PortManager.exe --gta "%CD%\bin\demo\GTA V" --downloads "%CD%\bin\demo\Downloads" --data "%CD%\bin\demo\kept" --updates "%CD%\bin\demo\online.json"
