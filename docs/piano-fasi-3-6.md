# Lavoro dalle fasi 3 alla 6

Ramo `fasi-3-6`, finito il 30 dicembre 2026 e non ancora unito a `main`. Il piano generale sta su Claude Docs; qui ci sono i passi tecnici, lo stato e le decisioni prese lungo la strada.

## Vincoli

- Unity 6000.7.1f1, `com.unity.netcode` 7.2 con GhostObject, un solo mondo, server autorevole, 60 istanti al secondo.
- Le regole (`Regole/`) non conoscono Unity oltre a vettori e matematica: devono compilare anche in `strumenti/simulatore`.
- Ogni colpo diretto si annuncia almeno 0,4 secondi prima. Zone a terra e danno nel tempo non si parano.
- Blocchi totali: massimo 2 secondi (tranne la presa dell'Ombra, 2,5). Il secondo controllo dura la metà, il terzo nulla.
- Niente servizi a pagamento, niente Unity Cloud, niente pacchetti scaricati senza un sì di Leo.
- Codice e testi in italiano.

## Passi

- [x] 3a Stanze: menu iniziale, stanza con codice, portineria per il server
- [x] 3b Arena di fuoco costruita dai dati, bordi visibili, caduta
- [x] 3c Fine del match: motivo, percentuali, parità; rientro entro 20 secondi
- [x] 3d Schermata di vittoria e opzioni
- [x] 3e Gioco compilato in zip e server di prova
- [x] M Motore: stati, creature, raggi, copie, stelle, maledizioni, barra di potere
- [x] 4 Fulmine, Plasma, Ossidiana, Lama del vento, Fango, Profondità marine, Cenere, Vuoto, Modellatore, Bestie marine
- [x] 5 Paladino del sole, Ombra, Sacerdote, Prisma, Warlock, Maledizioni
- [x] A Aspetto e interfaccia per 18 sottoclassi
- [x] E Equilibrio: ogni sottoclasse tra 40% e 60%
- [x] 6a Regole del torneo: tabellone, sblocchi, ultimate anticipata, talenti
- [x] 6b Torneo in rete: sedici partecipanti, bot dichiarati, incontri insieme
- [x] 6c Schermata tra i turni con il minuto esatto, osservatore
- [x] V Verifica nel gioco vero e revisione finale

## Decisioni prese lungo la strada

Le decisioni che spettano a Leo, con cosa ho messo nel frattempo e l'alternativa, stanno in [scelte-di-stasera.md](scelte-di-stasera.md). I dettagli tecnici sono in [combattimento.md](combattimento.md), [rete.md](rete.md), [torneo.md](torneo.md) e [server.md](server.md).

## Non ancora provato

- Con persone vere: tutte le misure di equilibrio vengono da duelli tra computer.
- Su internet e su Linux: il server è stato provato solo su questo PC.
- A occhio, una per una, le 216 spell: funzionano nelle prove automatiche, ma l'aspetto di molte non è stato guardato.
