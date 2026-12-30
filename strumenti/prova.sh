#!/bin/sh
# Compila le regole e lancia i controlli. Uso: strumenti/prova.sh [filtro]
cd "$(dirname "$0")/simulatore" || exit 1
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
if ! dotnet build -c Release -v q > /tmp/sumi-compila.txt 2>&1; then
  grep -E 'error' /tmp/sumi-compila.txt | sed 's/\[C:.*//;s/.*Sumigassen.//' | sort -u | head -${ERRORI:-15}; exit 1
fi
dotnet run -c Release --no-build -- ${COMANDO:-controlli} "$@"
