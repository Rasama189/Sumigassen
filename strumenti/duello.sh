#!/bin/sh
# Avvia nell'editor un duello tra due computer, per provare il gioco vero. Uso: duello.sh [Sottoclasse Sottoclasse]
G="sh $(dirname "$0")/gioca.sh"
$G avvia DaSolo
$G dici 'Sumi.Rete.AvvioSessione.Nome="Leo"; Sumi.Rete.AvvioSessione.Attuale.Ospita(Sumi.Rete.Modo.Duello); return 1;' >/dev/null; sleep 1
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Ordina(Sumi.Rete.Ordine.Computer); return 1;' >/dev/null; sleep 1
$G dici 'Sumi.Rete.PersonaggioInRete.Locale.Bot=new Sumi.Regole.Bot(0.7f,5); return 1;' >/dev/null
