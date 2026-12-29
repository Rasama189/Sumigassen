# Combattimento: come è fatto e dove si cambia

Il server decide tutto. Le regole stanno in `gioco/Assets/Sumigassen/Regole` e non conoscono grafica né rete: si provano in pochi secondi con i controlli automatici.

## Dove si cambia cosa

| Cosa | File |
| --- | --- |
| Vita, attacco base, difesa, stagger, spinte | `Regole/Numeri.cs`: quelli con `(p)` sono proposte, gli altri vengono dal documento di design |
| Le spell di una sottoclasse | `Regole/Spell/SchedeLava.cs`, `Regole/Spell/SchedeGhiaccio.cs` |
| I mattoni con cui sono fatte le spell | `Regole/Lancio.cs` |
| Corsa, scatto, salto, arrampicata | prefab `Personaggi/Giocatore`, voce `parametri` |
| Colori | `Aspetto/Tavolozza.cs` |
| Aspetto e pose del personaggio | `Aspetto/Figura.cs`, `Aspetto/Posa.cs` |
| Effetti delle spell | `Aspetto/AspettoEntita.cs` |
| HUD | `Interfaccia/Hud.cs` e `Interfaccia/Hud.uss` |

Dopo aver cambiato dei numeri si lancia il controllo `ScriviTabella` (Window > General > Test Runner): simula 1.800 duelli e scrive `gioco/Temp/equilibrio.txt`.

## Come viaggia un colpo

1. Il giocatore preme. Il suo PC mostra subito la mossa e la manda al server.
2. Il server sa quando colpirà e annuncia la minaccia alla vittima, con l'istante di apertura e quello d'impatto.
3. Se la vittima è lontana, il server sposta in avanti tutta la finestra del suo ritardo, fino a 150 millisecondi. Così dura 0,4 secondi anche per lei.
4. All'impatto il server controlla chi è a portata, aspetta la risposta della vittima e applica danno ed effetti.

Misurato con 111 millisecondi di ritardo e riflessi di 200-280 millisecondi: 32 parate riuscite su 33.

## Regole scelte dove il documento non diceva nulla

- Solo il primo e il quinto colpo base hanno una finestra di difesa. Se il primo viene parato o schivato, la catena si spezza.
- Premere difesa quando non c'è nessun colpo in arrivo non fa nulla. Premere dopo l'avviso ma prima della finestra la fa perdere.
- Una parata pagata con la vita costa un punto di vita per ogni punto di risorsa mancante, e non può eliminare.
- I controlli ripetuti si contano finché non passano 8 secondi senza subirne.
- Le spinte arrivano a metà contro chi ha tutta la vita e per intero contro chi è quasi a zero.
- Pozze, strisce, cadute dall'alto e danno nel tempo non si parano: bisogna spostarsi.
- Gelo contagioso nell'1v1 lascia il terreno gelato attorno al bersaglio.

## Provvisorio, da sostituire nella fase 3

- F1-F4 scelgono personaggio e set. I due set di ogni sottoclasse coprono insieme tutte e dodici le spell.
- B accende l'avversario comandato dal computer.
- Dopo ogni ripresa se ne ricomincia subito un'altra.
