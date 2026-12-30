#!/bin/sh
# Con "combo" come terzo parametro fotografa le combo, in una partita aperta con squadra-sola.sh 2 fermi: giostra.sh percorso.png "Lava+Ghiaccio Lava+Fulmine" combo
# Tante spell in una foto, tre attimi ciascuna, durante un duello avviato con duello-solo.sh: giostra.sh percorso.png "Fango:4 Fango:8 Vuoto:1"
cd "$(dirname "$0")/../gioco" || exit 1
rm -f "$1"
timeout 20 unity command script run --file ../strumenti/unity/Provino.cs --entry $([ "$3" = combo ] && echo Provino.Combo || echo Provino.Giostra) --args "[\"$1\",\"$2\"]" --result-only </dev/null 2>&1 | grep -E "error|message" | cut -c1-300
for i in $(seq 110); do [ -s "$1" ] && break; sleep 0.5; done; [ -s "$1" ] && echo fatto || echo "non arriva"
