@echo off
cd /d "%~dp0"
echo Restoring packages...
dotnet restore > build.log 2>&1
if errorlevel 1 (
    echo.
    echo Build failed! Check build.log for details
    type build.log
    echo.
    echo Press any key to exit...
    pause >nul
    exit /b
)
echo Build successful!
echo.
echo Starting web server...
echo Open http://localhost:5000 in your browser
echo Press Ctrl+C to stop the server
echo.
dotnet run --environment Development > run.log 2>&1
