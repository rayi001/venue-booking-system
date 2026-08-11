@echo off
title AIS Venue Booking System Launcher
echo =========================================================
echo    Starting AIS Venue Booking System & MySQL Database
echo =========================================================
echo.

:: 1. Ensure MySQL is running
echo [1/2] Checking XAMPP MySQL Database status...
tasklist /FI "IMAGENAME eq mysqld.exe" 2>NUL | find /I /N "mysqld.exe">NUL
if "%ERRORLEVEL%"=="0" (
    echo [OK] MySQL is already running.
) else (
    echo [INFO] Launching XAMPP MySQL Database...
    start /B "" "C:\xampp\mysql\bin\mysqld.exe" --defaults-file="C:\xampp\mysql\bin\my.ini"
    timeout /t 3 >nul
)

:: 2. Launch API & Web App
echo.
echo [2/2] Launching Venue Booking System (.NET Web & API)...
echo.
echo =========================================================
echo  System is running live at:
echo  - http://localhost:5000
echo  - http://localhost:5298
echo =========================================================
echo.

:: Open browser automatically
start http://localhost:5000

dotnet run --project VenueBookingSystem.Api --launch-profile http
pause
