@echo off
rem PostgreSQL dev cluster'ini baslatir (sadece sen calistirinca acilir).
echo PostgreSQL baslatiliyor...
"C:\Program Files\PostgreSQL\16\bin\pg_ctl.exe" start -D "%USERPROFILE%\eimza-pgdata" -w
echo.
echo Bitti. Kapatmak icin bir tusa bas.
pause >nul
