@echo off
rem PostgreSQL dev cluster'ini durdurur (PC'yi rahatlatmak icin isin bitince calistir).
echo PostgreSQL durduruluyor...
"C:\Program Files\PostgreSQL\16\bin\pg_ctl.exe" stop -D "%USERPROFILE%\eimza-pgdata" -w
echo.
echo Bitti. Kapatmak icin bir tusa bas.
pause >nul
