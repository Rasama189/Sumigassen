#!/bin/sh
# Prova un torneo intero con due giocatori veri e quattordici computer: scelte, caduta e rientro, turni accelerati fino al campione.
cd "$(dirname "$0")/../gioco" || exit 1
G="sh ../strumenti/gioca.sh"
CHIUDI() { unity command script eval --caller plugin --skill unity-pipeline --file "$PWD/../strumenti/unity/ChiudiTurno.cs" --result-only </dev/null >/dev/null; }
ASPETTA() { for i in $(seq 40); do $G torneo | head -1 | grep -q "$1" && return 0; sleep 2; done; echo "NO: non arriva a $1"; exit 1; }
UMANI='string r=""; foreach(var p in Sumi.Rete.PersonaggioInRete.Tutti) if(p.Bot==null){ r+="\n  "+p.Nome+" incontro "+p.Incontro+" set"; for(int i=1;i<=7;i++) r+=" "+p.Set[i]; r+=" strada "+p.CamminoConfermato.strada+" passo "+p.CamminoConfermato.passo+" anticipo "+p.CamminoConfermato.anticipo+" finale "+p.CamminoConfermato.Finale;} return r;'
MOSTRA() { $G dici "$UMANI" | sed 's/\\n/\n/g;s/"//g'; }
case $1 in
  apri) $G avvia DueGiocatori
    $G dici 'Sumi.Rete.AvvioSessione.Nome="Leo"; Sumi.Rete.AvvioSessione.Attuale.Ospita(Sumi.Rete.Modo.Torneo); return 1;' >/dev/null
    C=$($G dici 'return Sumi.Rete.AvvioSessione.Attuale.Codice;' | tr -d '"')
    for i in $(seq 20); do $G dici 'return Sumi.Rete.AvvioSessione.Attuale.Stato;' 2 2>/dev/null | grep -q 0 && break; sleep 1; done
    $G dici "Sumi.Rete.AvvioSessione.Nome=\"Mia\"; Sumi.Rete.AvvioSessione.Attuale.EntraConCodice(\"$C\"); return 1;" 2 >/dev/null; sleep 2
    $G dici 'Sumi.Rete.AvvioSessione.Attuale.Ordina(Sumi.Rete.Ordine.CominciaTorneo); return 1;' >/dev/null; sleep 2
    P='Sumi.Rete.PersonaggioInRete.Locale.ProntoPer=Sumi.Rete.TorneoInRete.Attuale.Stato.scelta; Sumi.Interfaccia.Menu.SceglieSpell=false; return 1;'
    $G dici "$P" >/dev/null; $G dici "$P" 2 >/dev/null; ASPETTA "Turno turno 1"; sleep 4; MOSTRA;;
  chiudi) for i in $(seq 40); do CHIUDI; $G torneo | head -1 | grep -q "Pausa\|Finito" && break; sleep 1; done; $G torneo | head -1;;
  # In finale restano le due finestre: vince la prima.
  finale) for i in $(seq 40); do unity command script eval --caller plugin --skill unity-pipeline --file "$PWD/../strumenti/unity/Abbatti.cs" --result-only </dev/null >/dev/null; $G torneo | head -1 | grep -q Finito && break; sleep 1; done; $G torneo | head -1;;
  aspetta) ASPETTA "$2"; sleep 4; MOSTRA;;
esac
