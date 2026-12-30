#!/bin/sh
# Aiuti per provare il gioco dall'editor. Uso: gioca.sh avvia|ferma|foto NOME [2]|dici 'espressione C#' [2]|errori [2]
cd "$(dirname "$0")/../gioco" || exit 1
G=$(pwd -W 2>/dev/null || pwd)
D() { if [ "$1" = 2 ]; then VP=$(ls -d Library/VP/mppm* 2>/dev/null | head -1); echo "--project-path $G/$VP"; fi; }
case $1 in
  avvia) unity command editor.playmode set_active_scenario --path Assets/Settings/PlayMode/${2:-DaSolo}.asset </dev/null >/dev/null 2>&1
         unity command editor.playmode start_scenario </dev/null 2>&1 | tail -1
         for i in $(seq 60); do unity command script eval "return Sumi.Rete.AvvioSessione.Attuale != null;" --result-only </dev/null 2>/dev/null | grep -q true && break; sleep 1; done; echo pronto;;
  ferma) unity command editor.playmode stop_scenario </dev/null 2>&1 | tail -1;;
  foto) unity command $(D $3) capture game_view --width 1600 --height 900 --overlay true --output-path "$2" </dev/null 2>&1 | grep -iE 'error|path' | head -3;;
  dici) unity command $(D $3) script eval --caller plugin --skill unity-pipeline "$2" --auto-import --result-only </dev/null 2>&1 | head -${RIGHE:-40};;
  stato) unity command $(D $2) script eval --caller plugin --skill unity-pipeline --file "$G/../strumenti/unity/Stato.cs" --result-only </dev/null 2>&1 | sed 's/\\n/\n/g;s/"//g';;
  torneo) unity command $(D $2) script eval --caller plugin --skill unity-pipeline --file "$G/../strumenti/unity/StatoTorneo.cs" --result-only </dev/null 2>&1 | sed 's/\\n/\n/g;s/"//g';;
  errori) unity command $(D $2) console get --level warn --tail 12 </dev/null 2>&1 | cut -c1-400 | head -40;;
esac
