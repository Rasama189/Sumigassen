namespace Sumi.Regole
{
    /// <summary>Ghiaccio, Acqua. Congela e rallenta da lontano. Usa il mana.</summary>
    static class SchedeGhiaccio
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Schegge di gelo", descrizione = "Tre proiettili; ogni colpo a segno rallenta un po'",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 22, costo = 15, ricarica = 6,
                effetto = l => l.Proiettile(22, 0.35f, new Effetti { danno = 50f / 3f, rallenta = 0.12f, rallentaPer = 2.5f, rallentaDiPiu = true, reazione = Reazione.Testa }, quanti: 3, intervallo: 0.1f, apertura: 4)
            },
            new Spell
            {
                nome = "Prigione di ghiaccio", descrizione = "Congela per 1,5 secondi; un colpo pesante la rompe prima",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 12, costo = 25, ricarica = 12, raggioMinaccia = 12,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, controllo = Controllo.Congela, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Lancia di brina", descrizione = "Fa più male a chi è rallentato o congelato",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 26, costo = 25, ricarica = 10, conCarica = true,
                effetto = l => l.Proiettile(30, 0.4f, new Effetti { danno = 80, bonusSuRallentati = 0.25f, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Lastra ghiacciata", descrizione = "Chi la crea ci scivola veloce, gli avversari perdono l'equilibrio",
                genere = Genere.Terreno, mira = ModoMira.Direzione, portata = 12, costo = 20, ricarica = 12, preparazione = 0.3f,
                effetto = l => l.Striscia(12, 3, 7, velocita: 40, ghiaccio: true, rallenta: 0.25f, scivola: true, veloceChiLancia: true)
            },
            new Spell
            {
                nome = "Bozzolo di ghiaccio", descrizione = "Per 2 secondi non si subisce danno e si recupera vita, ma non si può agire",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 25, ricarica = 20, preparazione = 0.2f,
                effetto = l => l.Bozzolo(2, cura: 70)
            },
            new Spell
            {
                nome = "Era glaciale", descrizione = "Un'onda di gelo congela chi colpisce, poi il ghiaccio esplode",
                genere = Genere.Ultimate, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, preparazione = 0.8f, raggioMinaccia = 9,
                effetto = l => l.Area(l.Autore.posizione, 9, new Effetti { danno = 60, controllo = Controllo.Congela, controlloPer = 1.4f }, ghiaccio: true,
                    poi: v => l.Dopo(1.4f, () => l.Colpisci(v, new Effetti { danno = 140, reazione = Reazione.Pesante }, lampo: 3)))
            },
            new Spell
            {
                nome = "Stalattiti", descrizione = "Cadono dall'alto una dopo l'altra",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Punto, portata = 18, costo = 25, ricarica = 10,
                effetto = l =>
                {
                    for (int i = 0; i < 5; i++)
                        l.CadeDallAlto(i == 0 ? l.Punto : l.Attorno(l.Punto, 1.5f, i / 4f), 1.9f, 0.5f + i * 0.3f, new Effetti { danno = 18, rallenta = 0.15f, rallentaPer = 1.5f, reazione = Reazione.Testa });
                }
            },
            new Spell
            {
                nome = "Gelo contagioso", descrizione = "Congela per 1 secondo e passa a chi è vicino; nel duello lascia il terreno gelato",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 14, costo = 30, ricarica = 14, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45, controllo = Controllo.Congela, controlloPer = 1 },
                    poi: v => { l.Contagia(v, 5, new Effetti { controllo = Controllo.Congela, controlloPer = 1 }); l.Zona(v.posizione, 3, 4, ghiaccio: true, rallenta: 0.3f); })
            },
            new Spell
            {
                nome = "Cuore gelido", descrizione = "Per 6 secondi ogni colpo gela un po' di più, fino a bloccare",
                genere = Genere.Potenziamento, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 20, preparazione = 0.25f,
                effetto = l => l.CuoreGelido(6)
            },
            new Spell
            {
                nome = "Armatura di brina", descrizione = "Assorbe danni e rallenta chi ti colpisce in mischia",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 16, preparazione = 0.25f,
                effetto = l => l.Scudo(100, 6, rallentaInMischia: 0.3f)
            },
            new Spell
            {
                nome = "Frammentazione", descrizione = "Fa esplodere tutto il ghiaccio presente nell'arena",
                genere = Genere.Danno, turno = 4, mira = ModoMira.SuDiSe, costo = 30, ricarica = 14, preparazione = 0.6f, raggioMinaccia = 3.5f, minacciaSulGhiaccio = true,
                effetto = l => l.EsplodiGhiaccio(3.5f, new Effetti { danno = 90, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Inverno eterno", descrizione = "Per 8 secondi l'arena gela e gli avversari scivolano e rallentano",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, preparazione = 0.8f,
                effetto = l => l.Zona(UnityEngine.Vector3.zero, 24, 8, ghiaccio: true, dannoAlSecondo: 20, rallenta: 0.3f, scivola: true, ovunque: true)
            },
        };
    }
}
