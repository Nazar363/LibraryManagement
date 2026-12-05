@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
set SERVER=.\SQLEXPRESS

where sqlcmd >nul 2>nul
if errorlevel 1 (
    echo sqlcmd not found
    pause
    exit /b 1
)

for %%F in (CreateDatabase StoredProcedures InsertTestData CreateReportsDb ExportImport) do (
    echo Executing %%F.sql ...
    sqlcmd -S %SERVER% -E -C -b -I -f 65001 -i "SQL\%%F.sql"
    if errorlevel 1 (
        echo Error in %%F.sql. 
        pause
        exit /b 1
    )
)

echo.
echo Success
pause