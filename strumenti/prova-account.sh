#!/bin/sh
# Il giro completo di due giocatori con due account: accesso, amicizia, coda, partita su un server acceso apposta, premi, negozio, riavvio.
# Prima serve il gioco compilato (strumenti/pubblica.ps1). Uso: prova-account.sh CARTELLA-DEI-DATI [CARTELLA-DELLE-FOTO]
# La cartella dei dati va data nuova: qui dentro nascono due conti di prova.
D=$1; F=$2
cd "$(dirname "$0")/.." || exit 1
G="sh strumenti/gioca.sh"
ASPETTA() { for i in $(seq ${3:-60}); do $G dici "return $1;" $2 2>/dev/null | grep -q true && return 0; sleep 0.4; done; echo "NO: non arriva: $1 ($2)"; }
CHI='var a=Sumi.Rete.Anagrafe.Attuale; if(a.Io==null) return "nessuno: "+a.Avviso; string m=""; foreach(var x in a.Io.medaglie) m+=" "+Sumi.Regole.Medaglie.Trova(x.id).nome; return a.Io.nome+", gocce "+a.Io.crediti+", partite "+a.Io.partite+", vinte "+a.Io.vittorie+", medaglie:"+m;'
FOTO() { [ -n "$F" ] && $G foto "$F/$1.png" $2 >/dev/null; }
mkdir -p "$D"
pubblica/Server/anagrafe/Anagrafe.exe --dati "$D" --attesa 10 > "$D/anagrafe.txt" 2>&1 & A=$!
sleep 2
pubblica/Server/portineria/Portineria.exe pubblica/Sumigassen/Sumigassen.exe 4 "$D/chiave.txt" > "$D/portineria.txt" 2>&1 & P=$!
trap 'kill $A $P 2>/dev/null' EXIT
P1=prova-uno-$$; P2=prova-due-$$
$G avvia DueGiocatori
ASPETTA 'Sumi.Rete.Anagrafe.Attuale != null' 2
$G dici "Sumi.Rete.AvvioSessione.Server=\"\"; Sumi.Rete.Anagrafe.Attuale.Registra(\"Leo\",\"$P1\"); return 1;" >/dev/null
$G dici "Sumi.Rete.Anagrafe.Attuale.Registra(\"Mia\",\"$P2\"); return 1;" 2 >/dev/null
ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Io != null'; ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Io != null' 2
# Un conto nuovo sceglie le prime due sottoclassi: senza, non entra in coda.
PRIME='var a=Sumi.Rete.Anagrafe.Attuale; a.CodiceCopiato(); a.Inizia(Sumi.Regole.Sottoclasse.Lava,Sumi.Regole.Sottoclasse.Ghiaccio); return 1;'
$G dici "$PRIME" >/dev/null; $G dici "$PRIME" 2 >/dev/null
ASPETTA '!Sumi.Rete.Anagrafe.Attuale.Io.DaIniziare'; ASPETTA '!Sumi.Rete.Anagrafe.Attuale.Io.DaIniziare' 2
$G dici "$CHI"; $G dici "$CHI" 2
echo "-- amicizia"
$G dici 'Sumi.Rete.Anagrafe.Attuale.ChiediAmicizia("Mia"); return 1;' >/dev/null
ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Ultime.richieste.Length > 0' 2
$G dici 'var a=Sumi.Rete.Anagrafe.Attuale; a.Accetta(a.Ultime.richieste[0].id); return 1;' 2 >/dev/null
ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Ultime.amici.Length > 0 && Sumi.Rete.Anagrafe.Attuale.Ultime.amici[0].inLinea'
$G dici 'var x=Sumi.Rete.Anagrafe.Attuale.Ultime.amici[0]; return x.nome+" "+x.dove+" "+x.lega;'
echo "-- coda"
$G dici 'Sumi.Rete.Anagrafe.Attuale.Cerca(Sumi.Rete.Modo.Duello); return 1;' >/dev/null; sleep 2; FOTO coda
$G dici 'Sumi.Rete.Anagrafe.Attuale.Cerca(Sumi.Rete.Modo.Duello); return 1;' 2 >/dev/null
ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null && Sumi.Rete.IncontroInRete.Attuale != null && Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.Scelta'
ASPETTA 'Sumi.Rete.PersonaggioInRete.Locale != null && Sumi.Rete.IncontroInRete.Attuale != null' 2
$G dici 'string r="sono solo un client: "+(!Unity.Netcode.Netcode.IsServerRole)+", in campo:"; foreach(var p in Sumi.Rete.PersonaggioInRete.Tutti) r+=" "+p.Nome+(p.Bot!=null?"(bot)":""); return r;'
R='var i=Sumi.Rete.IncontroInRete.Attuale; Sumi.Rete.PersonaggioInRete.Locale.ProntoPer=i.Stato.scelta; return 1;'
$G dici "$R" >/dev/null; $G dici "$R" 2 >/dev/null
ASPETTA 'Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.ContoAllaRovescia' 2; $G tasto n
ASPETTA 'Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.InCorso'; $G tasto n
echo "-- in gioco: Mia cammina fuori dal foglio"
for i in $(seq 25); do
  $G dici 'var k=UnityEngine.InputSystem.Keyboard.current; UnityEngine.InputSystem.InputSystem.QueueStateEvent(k,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.S)); return 1;' 2 >/dev/null
  $G dici 'return Sumi.Rete.IncontroInRete.Attuale.Fase == Sumi.Rete.Fase.Finito;' 2 | grep -q true && break; sleep 0.3
done
$G dici 'UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState()); return 1;' 2 >/dev/null
$G tasto n
ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Io.partite == 1'; ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Io.partite == 1' 2
sleep 1; FOTO premi1; FOTO premi2 2
$G dici "$CHI"; $G dici "$CHI" 2
echo "-- riapro: stesso PC, poi l'altra finestra con il conto di Leo"
$G dici 'Sumi.Rete.AvvioSessione.Attuale.Esci(); return 1;' >/dev/null; $G dici 'Sumi.Rete.AvvioSessione.Attuale.Esci(); Sumi.Rete.Anagrafe.Attuale.EsciDalConto(); return 1;' 2 >/dev/null
kill $A; sleep 1; pubblica/Server/anagrafe/Anagrafe.exe --dati "$D" --attesa 10 >> "$D/anagrafe.txt" 2>&1 & A=$!
sleep 2; $G dici "Sumi.Rete.Anagrafe.Attuale.Accedi(\"leo\",\"$P1\"); return 1;" 2 >/dev/null
ASPETTA 'Sumi.Rete.Anagrafe.Attuale.Io != null' 2; $G dici "$CHI" 2
$G errori | grep -v "Tick Batch" | grep level | cut -c1-300; grep -v "SUMI$" "$D/portineria.txt" | tail -8
# I conti di prova non restano salvati su questo PC.
$G dici 'Sumi.Rete.Anagrafe.Attuale.EsciDalConto(); return 1;' >/dev/null; $G dici 'Sumi.Rete.Anagrafe.Attuale.EsciDalConto(); return 1;' 2 >/dev/null; sleep 1
$G ferma
