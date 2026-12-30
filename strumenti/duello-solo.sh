#!/bin/sh
# Ospita un duello nell'editor contro un avversario fermo, per guardare gli effetti con calma. Uso: duello-solo.sh
cd "$(dirname "$0")" || exit 1
G="sh gioca.sh"
$G avvia DaSolo
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Ospita(Sumi.Rete.Modo.Duello); return 1;' >/dev/null; sleep 1.2
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Ordina(Sumi.Rete.Ordine.Computer); return 1;' >/dev/null; sleep 0.8
$G dici 'var i=Sumi.Rete.IncontroInRete.Attuale; Sumi.Rete.PersonaggioInRete.Locale.ProntoPer=i.Stato.scelta; return 1;' >/dev/null; sleep 3.5
$G dici 'foreach(var p in Sumi.Rete.PersonaggioInRete.Tutti) p.Bot=null; return Sumi.Rete.IncontroInRete.Attuale.Fase.ToString();'
