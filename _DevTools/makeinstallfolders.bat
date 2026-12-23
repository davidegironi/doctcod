@echo off

rem Make doctcod installation folders
rem Copyright (c) Davide Gironi, 2020

rem set destination path
setlocal
set "DESTPATH=Working\%~1"

rem Find the single framework output containing the application.
set "OUTPUTPATH="
set /a OUTPUTCOUNT=0
for /d %%F in ("%DESTPATH%\DoctcoD\*") do (
    if exist "%%~fF\DoctcoD.exe" (
        set "OUTPUTPATH=%%~fF"
        set /a OUTPUTCOUNT+=1
    )
)
if not "%OUTPUTCOUNT%"=="1" (
    echo Expected exactly one DoctcoD framework output; found %OUTPUTCOUNT%. 1>&2
    exit /b 1
)
if not exist "%OUTPUTPATH%\www\" (
    echo Missing website in "%OUTPUTPATH%\www". 1>&2
    exit /b 1
)

move "%OUTPUTPATH%" "%DESTPATH%\Bin" >nul || exit /b 1
if exist "%DESTPATH%\DoctcoD\README.md" move /y "%DESTPATH%\DoctcoD\README.md" "%DESTPATH%\Bin\README.md" >nul || exit /b 1
rmdir /s /q "%DESTPATH%\DoctcoD" || exit /b 1
move "%DESTPATH%\Bin\www" "%DESTPATH%\www" >nul || exit /b 1
mkdir "%DESTPATH%\DoctcoD" || exit /b 1
move "%DESTPATH%\Bin" "%DESTPATH%\DoctcoD\Bin" >nul || exit /b 1
move "%DESTPATH%\License" "%DESTPATH%\DoctcoD\Bin\" >nul || exit /b 1
move "%DESTPATH%\www" "%DESTPATH%\DoctcoD-www" >nul || exit /b 1
move "%DESTPATH%\_DBDump" "%DESTPATH%\Install\" >nul || exit /b 1
if not exist "%DESTPATH%\DoctcoD\Data" mkdir "%DESTPATH%\DoctcoD\Data" || exit /b 1
if not exist "%DESTPATH%\DoctcoD\Data\Attachments" mkdir "%DESTPATH%\DoctcoD\Data\Attachments" || exit /b 1
if not exist "%DESTPATH%\DoctcoD\Data\Datas" mkdir "%DESTPATH%\DoctcoD\Data\Datas" || exit /b 1
if not exist "%DESTPATH%\DoctcoD\Data\Invoices" mkdir "%DESTPATH%\DoctcoD\Data\Invoices" || exit /b 1
if not exist "%DESTPATH%\DoctcoD\Temp" mkdir "%DESTPATH%\DoctcoD\Temp" || exit /b 1

exit /b 0
