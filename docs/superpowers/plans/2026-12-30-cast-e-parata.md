# Cast, parata, silenzio e tasti: piano di lavoro

> Secondo passaggio della fase 6 bis. Esecuzione diretta in questa sessione, poi ci si ferma per il giudizio di Leo.

**Obiettivo:** nel duello vero le spell sono istantanee o castate; la parata ferma i cast per tutta la loro durata ma si ricarica in 10 secondi; ogni tasto si può cambiare.

**Progetto:** `docs/superpowers/specs/2026-12-30-cast-e-materia-design.md`, sezioni 1, 2, 3, 7, 8 e la barra di lancio della 4.

## Come

- `Spell.cast` in secondi: zero vuol dire istantanea. Per Lava e Ghiaccio è scritto nelle schede, per le altre lo ricava `Schede` dalla potenza.
- Il cast usa i campi che c'erano già (`azione`, `inizio`, `impatto`). La mira si può correggere fino al rilascio.
- Il server annuncia a ogni combattente il cast avversario che vede (`castIstanza`, `castImpatto`, `castSpell`). Premere parata registra `Difesa.Interrompe` per quel cast; il server aspetta il ritardo di rete prima di far partire la spell.
- `Combattimento.Interrompi` è l'unica strada con cui un cast si ferma: parata, silenzio, blocchi.

## Compiti

1. Regole: istantanee entro 0,15 s, castate, annullo (risorsa indietro, pronta dopo 1 s).
2. Regole: parata (10 s, sprecata se a vuoto, 0,15 s contro colpi e istantanee), interruzione (risorsa persa, mezza ricarica; ultimate mezza risorsa e 15 s), silenzio anche dalle zone.
3. Tempi di Lava e Ghiaccio dal progetto; conversione delle altre 16.
4. Tasti: Q ed E in diagonale, 5 e 6 per le spell, X annulla; foglio nelle opzioni con avviso e scambio.
5. HUD: barra propria, barra avversaria (in alto e sopra la testa), parata con ricarica, "Interrotto".
6. Computer: sceglie quale cast fermare, ci casca con le finte, ogni tanto finge.
7. Equilibrio Lava e Ghiaccio; le altre 16 restano provvisorie.
8. Prova in rete con due finestre, programma nuovo, documenti.

## Da non dimenticare

- Parata premuta nell'ultimo istante con 100 ms di ritardo: vale.
- Annullo premuto mentre la barra è già piena: non vale più, la spell parte.
- Chi casta muore, cade o viene bloccato: il cast finisce e la risorsa non torna.
- Due cast insieme, uno per parte: ognuno può fermare l'altro.
- Un tasto assegnato due volte: si scambia, nessuna azione resta senza tasto.
