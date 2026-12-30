#!/bin/sh
# Fotografa una spell vista di fianco, durante un duello avviato con duello-solo.sh: campo.sh percorso.png Lava 3 "0.2 0.4 0.6 1 2 6" [lato|alto|volto]
# Il numero va da 1 a 12, nell'ordine delle schede.
cd "$(dirname "$0")/../gioco" || exit 1
timeout 20 unity command script run --file ../strumenti/unity/Provino.cs --entry Provino.Campo --args "[\"$1\",\"$2\",\"$3\",\"$4\",\"${5:-lato}\"]" --result-only </dev/null 2>&1 | grep -E "result|error|message" | cut -c1-300
