# Lava vera nel duello: piano

Quarto passaggio della fase 6 bis. Segue la sezione 6 del [progetto](../specs/2026-12-30-cast-e-materia-design.md).

**Obiettivo:** la lava del prototipo dentro il duello: si lancia, brucia poco, salda, diventa roccia su cui si cammina, si impila, crolla e reagisce agli altri elementi.

## Come è fatta

- Un'entità sola, `GenereEntita.Colata`. La rete manda i suoi dati una volta alla nascita e di nuovo solo quando una reazione cambia il raffreddamento.
- `Regole/Sagoma.cs`: la forma solida di un pezzo (pozza, blocco, muro, passerella, altopiano) come funzione: dato un punto, a che altezza sono la cima e la base. La usano le regole, il simulatore, le collisioni di Unity e il disegno, così non possono divergere.
- `Regole/Calore.cs`: l'età termica del pezzo. Acqua, aria e fuoco cambiano solo il ritmo con cui scorre.
- `Regole/Combattimento.Colate.cs`: nascita, contatto, saldatura, roccia, danni, crollo, reazioni. Gira solo sul server.
- `Rete/EntitaInRete.cs`: accende la forma solida nell'istante scritto nei dati, uguale su server e client. Chi si trova dentro viene portato in cima dalla stessa regola su entrambi.
- `Aspetto/Colata.cs` e `Fluido.cs`: il disegno. La superficie della roccia viene adagiata sulla sagoma.

## Com'è andata

Fatto e controllato il 30 dicembre 2026: 30 prove automatiche nuove, foto delle cinque spell, due finestre di rete (la roccia compare nello stesso istante e chi è dentro si ritrova in cima su entrambe). Con 40 colate il gioco compilato fa 270 fotogrammi al secondo a 1920x1080.

## Passi

1. Prove e regole di `Calore` e `Sagoma`.
2. Prove e regole di contatto, saldatura, roccia, appoggio, crollo, reazioni.
3. Schede di Pozza ardente, Muro di lava, Eruzione, Fiume di lava, Cataclisma, Cuore di magma.
4. Collisioni in rete e movimento sulla roccia.
5. Disegno nel duello.
6. Velocità: fluido in Burst, roccia semplificata. Traguardo: oltre 60 fotogrammi al secondo con 30 pezzi.
7. Verifica: foto, due finestre di rete, duello contro il computer.
