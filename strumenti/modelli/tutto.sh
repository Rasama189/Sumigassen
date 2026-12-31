#!/bin/bash
# Rifà corpo e pezzi del guardaroba da zero e li porta nel gioco. Circa un minuto e mezzo: più processi di Blender insieme, ognuno con una parte.
cd "$(dirname "$0")"; L=${TEMP:-/tmp}/guardaroba; mkdir -p "$L"
[ "$1" = solo-pezzi ] || ./blender.sh base.py || exit 1
rm -f ../../modelli/pezzi/{espressioni,segni,capelli,cappello,armatura,spalle,guanti,gambali,stivali,mantello,armi,espressioni_legno,segni_legno,manichino}_*.npz
i=0; for q in "armatura 1-3" "armatura 4-8" "armatura 9-13" "armatura 14-18" "armatura 19-99" "gambali 1-10" "gambali 11-99" "stivali 1-11" "stivali 12-99" "guanti 1-11" "guanti 12-99" "spalle 1-11" "spalle 12-99" "mantello 1-11" "mantello 12-99" "capelli 1-11" "capelli 12-99" "cappello 1-12" "cappello 13-99" "espressioni 1-99" "segni 1-99" "espressioni_legno 1-99" "segni_legno 1-99" "manichino 1-1" "armi 1-18" "armi 19-99"; do
  ./blender.sh fai.py $q salva > "$L/${q// /_}.txt" 2>&1 &
  i=$((i+1)); [ $((i % 8)) = 0 ] && wait
done; wait
grep -hE "Error|line [0-9]+, in" "$L"/*.txt; cat "$L"/*.txt | grep -c salvati; ./blender.sh impacca.py
