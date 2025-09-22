@echo off
echo.
echo ========================================
echo PostgreSQL Connection Test
echo ========================================
echo.

echo Testing PostgreSQL connection...
echo Host: localhost
echo Port: 5433
echo Database: casestudy
echo Username: postgres
echo.

:: Test basic connection
psql -h localhost -p 5433 -U postgres -d casestudy -c "\l" 2>nul
if %errorlevel% == 0 (
    echo ? PostgreSQL connection successful!
) else (
    echo ? PostgreSQL connection failed!
    echo.
    echo Troubleshooting:
    echo 1. Check if PostgreSQL service is running
    echo 2. Verify port 5433 is correct
    echo 3. Check if database 'casestudy' exists
    echo 4. Verify username/password: postgres/P057gres
    echo.
)

echo.
echo Testing .NET connection...
dotnet --version
if %errorlevel% == 0 (
    echo ? .NET runtime available
) else (
    echo ? .NET runtime issue
)

echo.
echo Press any key to continue...
pause >nul