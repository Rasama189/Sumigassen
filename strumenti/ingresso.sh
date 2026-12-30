#!/bin/sh
# Fotografa l'ingresso nel foglio, dalla scelta al Via. Uso: ingresso.sh CARTELLA   (le foto si chiamano ingresso1.png, ingresso2.png...)
cd "$(dirname "$0")" || exit 1
G="sh gioca.sh"
ASPETTA() { for i in $(seq 40); do $G dici "return $1;" | grep -q true && return 0; sleep 0.25; done; echo "non arriva: $1"; }
$G avvia DaSolo
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Ospita(Sumi.Rete.Modo.Duello); return 1;' >/dev/null
ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null && Sumi.Rete.IncontroInRete.Attuale != null'
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Ordina(Sumi.Rete.Ordine.Computer); return 1;' >/dev/null
ASPETTA 'Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.Scelta'
$G dici 'var i=Sumi.Rete.IncontroInRete.Attuale; Sumi.Rete.PersonaggioInRete.Locale.ProntoPer=i.Stato.scelta; return 1;' >/dev/null
for n in 1 2 3 4 5 6 7 8; do $G foto "$1/ingresso$n.png" >/dev/null; $G dici 'var i=Sumi.Rete.IncontroInRete.Attuale; float d; bool e=i.StaEntrando(Unity.Netcode.Netcode.Tick.TickIndexForValidTick, out d); return i.Fase+" "+e+" "+d;'; done
