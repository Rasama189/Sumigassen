#!/bin/sh
# Ospita nell'editor una partita a squadre con tutti gli altri posti al computer: squadra-sola.sh [2|3] [fermi]
cd "$(dirname "$0")" || exit 1
G="sh gioca.sh"
ASPETTA() { for i in $(seq 40); do $G dici "return $1;" | grep -q true && return 0; sleep 0.25; done; echo "non arriva: $1"; }
M=DueControDue; [ "$1" = 3 ] && M=TreControTre
$G avvia DaSolo
$G dici "Sumi.Rete.AvvioSessione.Attuale.Ospita(Sumi.Rete.Modo.$M); return 1;" >/dev/null
ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null && Sumi.Rete.IncontroInRete.Attuale != null'
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Ordina(Sumi.Rete.Ordine.CominciaSquadre); return 1;' >/dev/null
ASPETTA 'Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.Scelta'
$G dici 'var i=Sumi.Rete.IncontroInRete.Attuale; Sumi.Rete.PersonaggioInRete.Locale.ProntoPer=i.Stato.scelta; return 1;' >/dev/null
ASPETTA 'Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.InCorso'
[ "$2" = fermi ] && $G dici 'foreach(var p in Sumi.Rete.PersonaggioInRete.Tutti) p.Bot=null; return 1;' >/dev/null
$G dici 'string r=""; foreach(var p in Sumi.Rete.PersonaggioInRete.Tutti) r+=p.Nome+" "+p.Sottoclasse+" squadra "+p.Squadra+" "+p.transform.position+"; "; return r;'
