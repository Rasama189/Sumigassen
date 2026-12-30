#!/bin/sh
# Ospita un duello nell'editor contro un avversario fermo, per guardare gli effetti con calma. Uso: duello-solo.sh
cd "$(dirname "$0")" || exit 1
G="sh gioca.sh"
ASPETTA() { for i in $(seq 40); do $G dici "return $1;" | grep -q true && return 0; sleep 0.25; done; echo "non arriva: $1"; }
$G avvia DaSolo
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Ospita(Sumi.Rete.Modo.Duello); return 1;' >/dev/null
ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null && Sumi.Rete.IncontroInRete.Attuale != null'
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Ordina(Sumi.Rete.Ordine.Computer); return 1;' >/dev/null
ASPETTA 'Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.Scelta'
$G dici 'var i=Sumi.Rete.IncontroInRete.Attuale; Sumi.Rete.PersonaggioInRete.Locale.ProntoPer=i.Stato.scelta; return 1;' >/dev/null
ASPETTA 'Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.InCorso'
$G dici 'foreach(var p in Sumi.Rete.PersonaggioInRete.Tutti) p.Bot=null; return Sumi.Rete.IncontroInRete.Attuale.Fase.ToString();'
