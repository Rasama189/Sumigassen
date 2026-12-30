#!/bin/sh
# Prova il giro completo con il server: portineria, stanza accesa a richiesta, due giocatori che entrano con il codice e combattono.
# Prima serve il gioco compilato: strumenti/pubblica.ps1
cd "$(dirname "$0")/../gioco" || exit 1
G="sh ../strumenti/gioca.sh"
../server/portineria/bin/Release/net10.0/Portineria.exe ../pubblica/Sumigassen/Sumigassen.exe 2 > /tmp/portineria.txt 2>&1 &
echo $! > /tmp/portineria.pid
$G avvia DueGiocatori
$G dici 'Sumi.Rete.AvvioSessione.Server="127.0.0.1"; Sumi.Rete.AvvioSessione.Nome="Leo"; Sumi.Rete.AvvioSessione.Attuale.Crea(Sumi.Rete.Modo.Duello); return 1;' >/dev/null
for i in $(seq 20); do $G dici 'return Sumi.Rete.AvvioSessione.Attuale.Stato;' | grep -q 2 && break; sleep 2; done
C=$($G dici 'return Sumi.Rete.AvvioSessione.Attuale.Codice;' | tr -d '"'); echo "codice $C"
for i in $(seq 20); do $G dici 'return Sumi.Rete.AvvioSessione.Attuale.Stato;' 2 2>/dev/null | grep -q 0 && break; sleep 1; done
$G dici "Sumi.Rete.AvvioSessione.Server=\"127.0.0.1\"; Sumi.Rete.AvvioSessione.Nome=\"Mia\"; Sumi.Rete.AvvioSessione.Attuale.EntraConCodice(\"$C\"); return 1;" 2 >/dev/null
sleep 4; $G stato; $G stato 2
R='var i=Sumi.Rete.IncontroInRete.Attuale; if(i!=null) Sumi.Rete.PersonaggioInRete.Locale.ProntoPer=i.Stato.scelta; return 1;'
$G dici "$R" >/dev/null; $G dici "$R" 2 >/dev/null; sleep 13; echo "-- in gioco"; $G stato; $G stato 2
$G dici 'return "fa da server: "+Unity.Netcode.Netcode.IsServerRole+", ritardo "+Unity.Netcode.Netcode.LocalConnection.RTT;'
$G dici 'Sumi.Rete.AvvioSessione.Server=""; return 1;' >/dev/null
