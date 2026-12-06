@echo off
setlocal
for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSINSTALL=%%i"
if not defined VSINSTALL exit /b 1
call "%VSINSTALL%\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
cd /d "%~dp0.."
if not exist "artifacts\tests" mkdir "artifacts\tests"
cl /nologo /EHsc /std:c++17 /Zp1 /I"tests\firmware" /I"SRC_Pedaliera" "tests\firmware\logic_tests.cpp" "SRC_Pedaliera\PedalLogic.cpp" /Fo"artifacts\tests\\" /Fe"artifacts\tests\firmware-tests.exe"
if errorlevel 1 exit /b 1
"artifacts\tests\firmware-tests.exe"
if errorlevel 1 exit /b 1
cl /nologo /EHsc /std:c++17 /Zp1 /I"tests\runtime" /I"SRC_Pedaliera" "tests\runtime\runtime_tests.cpp" "SRC_Pedaliera\PedalLogic.cpp" /Fo"artifacts\tests\\" /Fe"artifacts\tests\runtime-tests.exe"
if errorlevel 1 exit /b 1
"artifacts\tests\runtime-tests.exe"
if errorlevel 1 exit /b 1
cl /nologo /EHsc /std:c++17 /Zp1 /DX1F_FAMILY=3 /I"tests\runtime" /I"SRC_Pedaliera" "tests\runtime\runtime_tests.cpp" "SRC_Pedaliera\PedalLogic.cpp" /Fo"artifacts\tests\\" /Fe"artifacts\tests\runtime-v3-tests.exe"
if errorlevel 1 exit /b 1
"artifacts\tests\runtime-v3-tests.exe"
if errorlevel 1 exit /b 1
cl /nologo /EHsc /std:c++17 /DEXPECTED_MOTOR_BIT=1 /I"tests\runtime" "tests\runtime\nano_tests.cpp" /Fo"artifacts\tests\\" /Fe"artifacts\tests\nano-tests.exe"
if errorlevel 1 exit /b 1
"artifacts\tests\nano-tests.exe"
if errorlevel 1 exit /b 1
cl /nologo /EHsc /std:c++17 /D__AVR_ATmega32U4__ /DEXPECTED_MOTOR_BIT=5 /I"tests\runtime" "tests\runtime\nano_tests.cpp" /Fo"artifacts\tests\\" /Fe"artifacts\tests\motor-leonardo-tests.exe"
if errorlevel 1 exit /b 1
"artifacts\tests\motor-leonardo-tests.exe"
if errorlevel 1 exit /b 1
cl /nologo /EHsc /std:c++17 /Zp1 /I"tests\runtime" /I"SRC_Pedaliera" "tests\runtime\gray_tests.cpp" "SRC_Pedaliera\PedalLogic.cpp" /Fo"artifacts\tests\\" /Fe"artifacts\tests\gray-tests.exe"
if errorlevel 1 exit /b 1
"artifacts\tests\gray-tests.exe"
exit /b %errorlevel%

