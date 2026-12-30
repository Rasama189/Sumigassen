#!/bin/sh
# Fa ricompilare il progetto all'editor aperto e mostra gli errori, più gli avvisi che nascondono un metodo della base:
# coprire per sbaglio OnDestroy di GhostBehaviour ferma tutti i movimenti in rete.
cd "$(dirname "$0")/../gioco" || exit 1
unity command script recompile --wait < /dev/null 2>&1 | grep -E 'error|CS0114|CS0108' | sed 's/Assets.Sumigassen.//' | sort -u | head -${ERRORI:-25}
unity command script recompile_status < /dev/null 2>&1 | grep -E '^(status|failed)'
