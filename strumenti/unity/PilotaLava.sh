#!/bin/sh
# Comanda dall'esterno la scena di prova della lava, con l'editor aperto. Uso: PilotaLava.sh avvia | dici 'espressione su P' | foto percorso | ferma
cd "$(dirname "$0")/../../gioco" || exit 1
E() { timeout 15 unity command script eval --caller plugin --skill unity-pipeline "$1" --auto-import --result-only </dev/null 2>&1 | head -4; }
P='UnityEngine.Object.FindAnyObjectByType<Sumi.Prototipo.ProvaLava>()'
case $1 in
  avvia) E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Sumigassen/Scene/ProvaLava.unity"); UnityEditor.EditorApplication.EnterPlaymode(); return 1;' >/dev/null
         for i in $(seq 12); do E "return $P!=null && UnityEditor.EditorApplication.isPlaying;" | grep -q true && break; sleep 1; done; echo avviata;;
  dici) E "var P=$P; $2";;
  foto) unity command capture game_view --width 1600 --height 900 --overlay true --output-path "$2" </dev/null 2>&1 | grep -iE error;;
  ferma) E 'UnityEditor.EditorApplication.ExitPlaymode(); return 1;' >/dev/null; sleep 3; E 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Sumigassen/Scene/ArenaDiProva.unity"); return "scena del gioco riaperta";';;
esac
