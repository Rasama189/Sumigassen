# Modelli

`sumigassen.blend` si apre con Blender. Contiene il personaggio e il manichino, sullo stesso scheletro, e il completo di prova «Ronin dell'inchiostro»: un oggetto per ogni posto del guardaroba.

Il file nasce da `strumenti/modelli`, quindi rifarlo cancella le modifiche fatte a mano in Blender. Chi vuole modificarlo a mano lo salvi con un altro nome.

| Comando | Cosa fa |
| --- | --- |
| `strumenti/modelli/blender.sh costruisci.py` | Rifà tutto da zero e salva il .blend e `colori.json` (circa 25 secondi) |
| `strumenti/modelli/blender.sh fotografa.py CARTELLA pose,completo` | Fotografie: pose, corpo, volto, completo, manichino, indossato |
| `strumenti/modelli/blender.sh esporta.py` | Scrive gli FBX in `gioco/Assets/Sumigassen/Modelli` |
| `strumenti/unity/ProvaModelli.cs` | `Importa` controlla lo scheletro in Unity, `Foto CARTELLA` li fotografa nell'arena accanto al personaggio di oggi |

Il gioco non usa ancora questi modelli: aspettano il giudizio di Leo.

## Da sistemare al passo 4, se approvati

- Vestito, il personaggio ha circa 76.000 triangoli: vanno tolte le parti del corpo coperte e servono versioni leggere per chi è lontano.
- Le venature del legno esistono solo in Blender: in Unity serve uno shader.
- Sotto le ascelle la pelle buca un poco la canottiera, e a braccia alte la manica fa qualche piega sporca.
- Un cappello nasconde l'oggetto «capelli cima», altrimenti le punte lo bucano.
