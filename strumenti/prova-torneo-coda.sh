#!/bin/sh
# Due account cercano un torneo a squadre in coda: la portineria accende un server vero, si gioca il primo turno e arrivano premi e punti.
# Prima serve il gioco compilato (strumenti/pubblica.ps1). Uso: prova-torneo-coda.sh CARTELLA-NUOVA [TorneoDue|TorneoTre]. Dura circa tre minuti.
D=$1; M=${2:-TorneoDue}
cd "$(dirname "$0")/.." || exit 1
G="sh strumenti/gioca.sh"
ASPETTA() { for i in $(seq ${3:-60}); do $G dici "return $1;" $2 2>/dev/null | grep -q true && return 0; sleep 0.4; done; echo "NO: non arriva: $1 ($2)"; }
mkdir -p "$D"
pubblica/Server/anagrafe/Anagrafe.exe --dati "$D" --attesa 6 > "$D/anagrafe.txt" 2>&1 & A=$!
sleep 2
pubblica/Server/portineria/Portineria.exe pubblica/Sumigassen/Sumigassen.exe 4 "$D/chiave.txt" > "$D/portineria.txt" 2>&1 & P=$!
trap 'kill $A $P 2>/dev/null' EXIT
$G avvia DueGiocatori
ASPETTA 'Sumi.Rete.Anagrafe.Attuale != null' 2
$G dici "Sumi.Rete.AvvioSessione.Server=\"\"; Sumi.Rete.Anagrafe.Attuale.Registra(\"Leo\",\"prova-uno-$$\"); return 1;" >/dev/null
$G dici "Sumi.Rete.Anagrafe.Attuale.Registra(\"Mia\",\"prova-due-$$\"); return 1;" 2 >/dev/null
ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Io != null'; ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Io != null' 2
PRIME='var a=Sumi.Rete.Anagrafe.Attuale; a.CodiceCopiato(); a.Inizia(Sumi.Regole.Sottoclasse.Lava,Sumi.Regole.Sottoclasse.Ghiaccio); return 1;'
$G dici "$PRIME" >/dev/null; $G dici "$PRIME" 2 >/dev/null
ASPETTA '!Sumi.Rete.Anagrafe.Attuale.Io.DaIniziare'; ASPETTA '!Sumi.Rete.Anagrafe.Attuale.Io.DaIniziare' 2
# Un abito con un pezzo non posseduto (la corona): il server deve togliere il primo.
$G dici 'Sumi.Rete.Armadio.Metti(Sumi.Regole.Sottoclasse.Lava, Sumi.Regole.Guardaroba.DiPartenza(Sumi.Regole.Sottoclasse.Lava).Con(Sumi.Regole.Capo.Cappello,11).Con(Sumi.Regole.Capo.Corporatura,4)); return 1;' >/dev/null
for w in 1 2; do $G dici "Sumi.Rete.Anagrafe.Attuale.Cerca(Sumi.Rete.Modo.$M); return 1;" $w >/dev/null; done
ASPETTA 'Sumi.Rete.TorneoInRete.Attuale != null && Sumi.Rete.TorneoInRete.Attuale.Fase == Sumi.Rete.FaseTorneo.Scelta' "" 90
ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null && Sumi.Rete.TorneoInRete.Attuale != null' 2
$G dici 'var t=Sumi.Rete.TorneoInRete.Attuale; string r="solo client: "+(!Unity.Netcode.Netcode.IsServerRole)+", in tutto "+Sumi.Rete.PersonaggioInRete.Tutti.Count; foreach(var p in Sumi.Rete.PersonaggioInRete.Tutti) if(!p.Nome.StartsWith("Bot")) r+=", "+p.Nome+" linea "+t.LineaDi(p); return r;'
PR='var l=Sumi.Rete.PersonaggioInRete.Locale; l.Scelta=Sumi.Regole.Schede.SetIniziale(Sumi.Regole.Sottoclasse.Lava) is var s ? new Sumi.Regole.Scelta(Sumi.Regole.Sottoclasse.Lava,s) : default; l.ProntoPer=Sumi.Rete.TorneoInRete.Attuale.Stato.scelta; Sumi.Interfaccia.Menu.SceglieSpell=false; return 1;'
$G dici "$PR" >/dev/null; $G dici "$PR" 2 >/dev/null
ASPETTA 'Sumi.Rete.TorneoInRete.Attuale.Fase == Sumi.Rete.FaseTorneo.Turno' 2
sleep 2; $G dici 'foreach(var p in Sumi.Rete.PersonaggioInRete.Tutti) if(p.Nome=="Leo") return p.Sottoclasse+" cappello "+p.Abito[Sumi.Regole.Capo.Cappello]+" (0 giusto), corporatura "+p.Abito[Sumi.Regole.Capo.Corporatura]+" (4 giusto)"; return "manca Leo";' 2
# Le due persone restano ferme: prima o poi il turno finisce.
for i in $(seq 100); do $G dici 'return Sumi.Rete.TorneoInRete.Attuale.Fase == Sumi.Rete.FaseTorneo.Pausa;' | grep -q true && break; sleep 2; done
sleep 7
CHI='var a=Sumi.Rete.Anagrafe.Attuale.Io; var t=Sumi.Rete.TorneoInRete.Attuale; return a.nome+": tornei "+a.tornei+", gocce "+a.crediti+", esperienza "+a.esperienza+", squadre "+UnityEngine.JsonUtility.ToJson(a.squadre)+", singolo "+UnityEngine.JsonUtility.ToJson(a.singolo)+", uscito al "+t.Stato.tabellone.UscitoAl(t.LineaDi(Sumi.Rete.PersonaggioInRete.Locale));'
$G dici "$CHI"; $G dici "$CHI" 2; $G torneo | head -8
for w in 1 2; do $G dici 'Sumi.Rete.AvvioSessione.Attuale.Esci(); return 1;' $w >/dev/null; done; sleep 1
for w in 1 2; do $G dici 'Sumi.Rete.Anagrafe.Attuale.EsciDalConto(); return 1;' $w >/dev/null; done; sleep 1
grep -v "SUMI$" "$D/portineria.txt" | tail -4
$G ferma
