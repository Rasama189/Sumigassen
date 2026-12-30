#!/bin/sh
# Fotografa un lancio mentre l'editor ospita un duello: provino.sh percorso.png Lava 7 "0.3 0.9 1.5" [secondi a cui silenziarlo]
cd "$(dirname "$0")/../gioco" || exit 1
timeout 20 unity command script run --file ../strumenti/unity/Provino.cs --entry Provino.Fila --args "[\"$1\",\"$2\",\"$3\",\"$4\",\"${5:-0}\"]" --result-only </dev/null 2>&1 | grep -E "result|error|message" | cut -c1-300
