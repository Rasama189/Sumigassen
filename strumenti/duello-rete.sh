#!/bin/sh
# Apre un duello vero tra due finestre di rete dell'editor e lo porta fino al Via. Uso: duello-rete.sh [DueControDue|TreControTre]
# Con ABITI=1 ognuna delle due finestre si veste a caso.
# A squadre i due giocatori stanno dalla stessa parte e i posti vuoti vanno al computer.
MODO=${1:-Duello}
cd "$(dirname "$0")" || exit 1
G="sh gioca.sh"
ASPETTA() { for i in $(seq 60); do $G dici "return $1;" $2 2>/dev/null | grep -q true && return 0; sleep 0.3; done; echo "non arriva: $1 $2"; }
$G avvia DueGiocatori
$G dici 'Sumi.Rete.AvvioSessione.Server=""; Sumi.Rete.AvvioSessione.Nome="Leo"; Sumi.Rete.AvvioSessione.Attuale.Ospita(Sumi.Rete.Modo.'$MODO'); return 1;' >/dev/null
ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null'
C=$($G dici 'return Sumi.Rete.AvvioSessione.Attuale.Codice;' | tr -d '"')
ASPETTA 'Sumi.Rete.AvvioSessione.Attuale != null' 2
$G dici "Sumi.Rete.AvvioSessione.Nome=\"Mia\"; Sumi.Rete.AvvioSessione.Attuale.EntraConCodice(\"$C\"); return 1;" 2 >/dev/null
if [ "$MODO" != Duello ]; then
  ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null && Sumi.Rete.PersonaggioInRete.Locale.Squadra == 2' 2
  $G dici 'Sumi.Rete.AvvioSessione.Attuale.Ordina(Sumi.Rete.Ordine.CambiaSquadra); return 1;' 2 >/dev/null
  ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale.Squadra == 1' 2
  $G dici 'Sumi.Rete.AvvioSessione.Attuale.Ordina(Sumi.Rete.Ordine.CominciaSquadre); return 1;' >/dev/null
fi
ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null && Sumi.Rete.IncontroInRete.Attuale != null && Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.Scelta' 2
A() { [ -n "$ABITI" ] && $G dici "var s=Sumi.Rete.PersonaggioInRete.Locale.Scelta.sottoclasse; Sumi.Rete.Armadio.Metti(s, Sumi.Regole.Guardaroba.ACaso(new System.Random($1))); return 1;" $2 >/dev/null; }
A 21; A 34 2; [ -n "$ABITI" ] && sleep 1
R='var i=Sumi.Rete.IncontroInRete.Attuale; Sumi.Rete.PersonaggioInRete.Locale.ProntoPer=i.Stato.scelta; return 1;'
$G dici "$R" >/dev/null; $G dici "$R" 2 >/dev/null
ASPETTA 'Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.InCorso' 2
echo "codice $C, in corso"
