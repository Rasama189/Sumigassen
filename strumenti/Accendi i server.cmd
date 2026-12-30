@echo off
rem Accende su questo PC il servizio degli account e quello delle stanze. Lasciare aperte le due finestre mentre si gioca.
rem I conti restano in Server\dati: quella cartella e da tenere, e la chiave dentro non va data a nessuno.
cd /d "%~dp0"
start "Sumigassen, account" /min Server\anagrafe\Anagrafe.exe --dati "%~dp0Server\dati"
timeout /t 2 /nobreak >nul
start "Sumigassen, stanze" /min Server\portineria\Portineria.exe Sumigassen\Sumigassen.exe 8 "%~dp0Server\dati\chiave.txt"
