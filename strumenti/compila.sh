#!/bin/sh
# Fa ricompilare il progetto all'editor aperto e mostra solo gli errori.
cd "$(dirname "$0")/../gioco" || exit 1
unity command script recompile --wait < /dev/null 2>&1 | grep -E 'error|Error' | sed 's/Assets.Sumigassen.//' | sort -u | head -${ERRORI:-25}
unity command script recompile_status < /dev/null 2>&1 | grep -E '^(status|failed)'
