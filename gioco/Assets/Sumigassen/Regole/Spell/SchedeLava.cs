namespace Sumi.Regole
{
    /// <summary>Lava, Fuoco. Tank da mischia: pozze, muri e armature di roccia fusa. Usa l'energia.</summary>
    static class SchedeLava
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Pugno di magma", descrizione = "Colpo in mischia che lascia l'avversario a bruciare per 3 secondi",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 2.8f, costo = 15, ricarica = 6, raggioMinaccia = 2.8f,
                effetto = l => l.Mischia(2.8f, 130, new Effetti { danno = 35, bruciaAlSecondo = 5, bruciaPer = 3, reazione = Reazione.Testa })
            },
            new Spell
            {
                nome = "Presa fusa", descrizione = "La lava si indurisce attorno ai piedi e blocca sul posto per 1,5 secondi",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 9, costo = 25, ricarica = 12, raggioMinaccia = 9,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, controllo = Controllo.Radica, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Pozza ardente", descrizione = "Crea una pozza di lava che brucia chi ci passa sopra",
                genere = Genere.Terreno, mira = ModoMira.Punto, portata = 12, costo = 20, ricarica = 10,
                effetto = l => l.Zona(l.Punto, 2.6f, 6, lava: true, dannoAlSecondo: 16)
            },
            new Spell
            {
                nome = "Muro di lava", descrizione = "Alza un muro che ferma i proiettili e brucia chi lo attraversa",
                genere = Genere.Difesa, mira = ModoMira.Punto, portata = 8, costo = 20, ricarica = 14, preparazione = 0.3f,
                effetto = l => l.Muro(l.Punto, 6, 6, dannoAlSecondo: 40)
            },
            new Spell
            {
                nome = "Corazza di basalto", descrizione = "Assorbe danni; quando si spacca ne restituisce una parte come vita",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 25, ricarica = 16, preparazione = 0.25f,
                effetto = l => l.Scudo(150, 7, quotaRestituita: 0.5f)
            },
            new Spell
            {
                nome = "Eruzione", descrizione = "Una colonna di lava lancia in aria l'avversario e lascia pozze ardenti",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 14, costo = 40, ricarica = 45, preparazione = 0.7f, raggioMinaccia = 3.2f, minacciaNelPunto = true,
                effetto = l =>
                {
                    l.Area(l.Punto, 3.2f, new Effetti { danno = 200, controllo = Controllo.LanciaInAria, controlloPer = 1, reazione = Reazione.Pesante });
                    for (int i = 0; i < 3; i++) l.Zona(l.Attorno(l.Punto, 3f, i / 3f), 1.6f, 5, lava: true, dannoAlSecondo: 12);
                }
            },
            new Spell
            {
                nome = "Martello di magma", descrizione = "Colpo pesante che spezza gli scudi e fa arretrare",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 3.2f, costo = 30, ricarica = 14, conCarica = true, raggioMinaccia = 3.2f, recupero = 0.35f,
                effetto = l => l.Mischia(3.2f, 120, new Effetti { danno = 90, spinta = 5, rompeScudi = true, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Catena fusa", descrizione = "Aggancia l'avversario e lo trascina da te",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Direzione, portata = 14, costo = 30, ricarica = 14,
                effetto = l => l.Proiettile(24, 0.45f, new Effetti { danno = 45, spinta = -10, controllo = Controllo.Radica, controlloPer = 0.4f })
            },
            new Spell
            {
                nome = "Fiume di lava", descrizione = "Una colata avanza in linea retta e divide in due l'arena",
                genere = Genere.Terreno, turno = 3, mira = ModoMira.Direzione, portata = 22, costo = 25, ricarica = 16,
                effetto = l => l.Striscia(22, 1.8f, 6, velocita: 14, lava: true, dannoAlSecondo: 18)
            },
            new Spell
            {
                nome = "Cuore di magma", descrizione = "Finché resti sulla tua lava recuperi vita e subisci meno danni",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 20, preparazione = 0.25f,
                effetto = l => { l.CuoreDiMagma(6); l.Zona(l.Autore.posizione, 2.2f, 6, lava: true, dannoAlSecondo: 10); }
            },
            new Spell
            {
                nome = "Forma di basalto", descrizione = "Per 6 secondi sei più lento, ma i colpi non ti interrompono",
                genere = Genere.Potenziamento, turno = 4, mira = ModoMira.SuDiSe, costo = 30, ricarica = 25, preparazione = 0.3f,
                effetto = l => l.FormaDiBasalto(7)
            },
            new Spell
            {
                nome = "Cataclisma", descrizione = "Il pavimento si spacca e la lava invade gran parte dell'arena",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, preparazione = 1f, raggioMinaccia = 11,
                effetto = l =>
                {
                    l.Area(l.Autore.posizione, 11, new Effetti { danno = 120, reazione = Reazione.Pesante });
                    l.Zona(l.Autore.posizione, 11, 5, lava: true, dannoAlSecondo: 32);
                }
            },
        };
    }
}
