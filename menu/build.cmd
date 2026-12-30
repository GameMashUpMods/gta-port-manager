@echo off
rem Builds bin\menu\PortMenu.asi with the free VS 2022 Build Tools and the Script Hook V SDK (dev-c.com, folder in SHV_SDK).   build.cmd test: also builds and runs its test, without the game
setlocal & cd /d "%~dp0"
if "%SHV_SDK%"=="" set SHV_SDK=%~dp0..\..\..\Claude Game Ports\darth vader - gta 5 mash\third_party\shv_sdk
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
set O=..\bin\menu& if not exist ..\bin\menu\t mkdir ..\bin\menu\t
set CF=/nologo /std:c++17 /O2 /MT /EHsc /W3 /utf-8 /D_CRT_SECURE_NO_WARNINGS /DNOMINMAX "/I%SHV_SDK%\inc"
if "%1"=="live" (cl %CF% /Fo:%O%\t\ /Fe:%O%\t\PortTest.asi test\live.cpp /link /DLL /NOLOGO "%SHV_SDK%\lib\ScriptHookV.lib" user32.lib & exit /b)
cl %CF% /Fo:%O%\t\ /Fe:%O%\PortMenu.asi main.cpp /link /DLL /NOLOGO "%SHV_SDK%\lib\ScriptHookV.lib" user32.lib || exit /b 1
if not "%1"=="test" exit /b 0
cl %CF% /Fo:%O%\t\ /Fe:%O%\t\ScriptHookV.dll test\hook.cpp /link /DLL /NOLOGO || exit /b 1
for %%p in ("a;Alpha;208,174,56" "b;Beta;170,20,20" "c;Gamma;60,120,220") do for /f "tokens=1-3 delims=;" %%a in (%%p) do (
  > %O%\t\port_%%a.cpp echo #define PORT_ID "%%a"
  >>%O%\t\port_%%a.cpp echo #define PORT_NAME "%%b"
  >>%O%\t\port_%%a.cpp echo #define PORT_COLOUR {%%c}
  >>%O%\t\port_%%a.cpp echo #include "../../../menu/test/port.cpp"
  cl %CF% /Fo:%O%\t\ /Fe:%O%\t\port_%%a.asi %O%\t\port_%%a.cpp /link /DLL /NOLOGO "%SHV_SDK%\lib\ScriptHookV.lib" || exit /b 1
)
cl %CF% /Fo:%O%\t\ /Fe:%O%\t\test.exe test\test.cpp /link /NOLOGO || exit /b 1
copy /y %O%\PortMenu.asi %O%\t >nul & cd %O%\t & if exist stuck.txt del stuck.txt
start "" /b cmd /c "set STUCK=1& .\test.exe > stuck.txt 2>&1 & echo done>> stuck.txt"
(set ALONE=1& .\test.exe) || exit /b 1
set ALONE=
.\test.exe || exit /b 1
:wait
findstr done stuck.txt >nul 2>&1 || (ping -n 2 127.0.0.1 >nul & goto wait)
type stuck.txt & findstr /c:"stuck: ok" stuck.txt >nul
