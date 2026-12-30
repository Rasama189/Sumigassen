# Lavoro dalle fasi 3 alla 6

Ramo `fasi-3-6`. Il piano generale sta su Claude Docs; qui ci sono i passi tecnici, lo stato e le decisioni prese lungo la strada.

## Vincoli

- Unity 6000.7.1f1, `com.unity.netcode` 7.2 con GhostObject, un solo mondo, server autorevole, 60 istanti al secondo.
- Le regole (`Regole/`) non conoscono Unity oltre a vettori e matematica: devono compilare anche in `strumenti/simulatore`.
- Ogni colpo diretto si annuncia almeno 0,4 secondi prima. Zone a terra e danno nel tempo non si parano.
- Blocchi totali: massimo 2 secondi (tranne la presa dell'Ombra, 2,5). Il secondo controllo dura la metà, il terzo nulla.
- Niente servizi a pagamento, niente Unity Cloud, niente pacchetti scaricati senza un sì di Leo.
- Codice e testi in italiano.

## Passi

- [ ] 3a Stanze: menu iniziale, stanza con codice, portineria per il server
- [ ] 3b Arena di fuoco costruita dai dati, bordi visibili, caduta
- [ ] 3c Fine del match: motivo, percentuali, parità; rientro entro 20 secondi
- [ ] 3d Schermata di vittoria e opzioni
- [ ] 3e Gioco compilato in zip e server di prova
- [ ] M Motore: stati, creature, raggi, copie, stelle, maledizioni, barra di potere
- [ ] 4 Fulmine, Plasma, Ossidiana, Lama del vento, Fango, Profondità marine, Cenere, Vuoto, Modellatore, Bestie marine
- [ ] 5 Paladino del sole, Ombra, Sacerdote, Prisma, Warlock, Maledizioni
- [ ] A Aspetto e interfaccia per 18 sottoclassi
- [ ] E Equilibrio: ogni sottoclasse tra 40% e 60%
- [ ] 6a Regole del torneo: tabellone, sblocchi, ultimate anticipata, talenti
- [ ] 6b Torneo in rete: sedici partecipanti, bot dichiarati, incontri insieme
- [ ] 6c Schermata tra i turni con il minuto esatto, osservatore
- [ ] V Verifica nel gioco vero e revisione finale

## Decisioni prese lungo la strada

Formato: cosa, perché, cosa costa cambiarla.
