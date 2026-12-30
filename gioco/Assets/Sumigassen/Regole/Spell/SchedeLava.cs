namespace Sumi.Regole
{
    /// <summary>Lava, Fuoco. Tank da mischia: pozze, muri e armature di roccia fusa. Usa l'energia.</summary>
    static class SchedeLava
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Pugno di magma", descrizione = "Colpo in mischia che lascia a bruciare per 3 secondi e riscioglie la roccia che tocca", riscioglie = true,
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 2.8f, costo = 15, ricarica = 5, raggioMinaccia = 2.8f,
                effetto = l => l.Mischia(2.8f, 130, new Effetti { danno = 35, bruciaAlSecondo = 5, bruciaPer = 3, reazione = Reazione.Testa })
            },
            new Spell
            {
                nome = "Presa fusa", descrizione = "La lava si indurisce attorno ai piedi e blocca sul posto per 1,5 secondi",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 9, costo = 25, ricarica = 12, cast = 1.2f, raggioMinaccia = 9,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 40, controllo = Controllo.Radica, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Pozza ardente", descrizione = "Una massa di lava: scotta, salda chi ci resta, poi diventa un gradino di roccia",
                genere = Genere.Terreno, mira = ModoMira.Punto, portata = 12, costo = 20, ricarica = 8,
                effetto = l => l.Cola(FormaMateria.Pozza, l.Punto, 0.4f, raggio: 2.9f, scotta: 25)
            },
            new Spell
            {
                nome = "Muro di lava", descrizione = "Alza un muro che ferma i proiettili e scotta chi lo attraversa; da freddo è roccia piena",
                genere = Genere.Difesa, mira = ModoMira.Punto, portata = 8, costo = 20, ricarica = 12,
                effetto = l => l.Cola(FormaMateria.Muro, l.Punto, 2.5f, larghezza: 6, scotta: 30)
            },
            new Spell
            {
                nome = "Corazza di basalto", descrizione = "Assorbe danni; quando si spacca ne restituisce una parte come vita",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 25, ricarica = 14,
                effetto = l => l.Scudo(150, 7, quotaRestituita: 0.5f)
            },
            new Spell
            {
                nome = "Eruzione", descrizione = "Una colonna di lava lancia in aria l'avversario e lascia un blocco di roccia con tre gradini",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 14, costo = 40, ricarica = 45, cast = 2f, raggioMinaccia = 3.2f, minacciaNelPunto = true,
                effetto = l =>
                {
                    l.Area(l.Punto, 3.2f, new Effetti { danno = 200, controllo = Controllo.LanciaInAria, controlloPer = 1, reazione = Reazione.Pesante });
                    l.Cola(FormaMateria.Blocco, l.Punto, 2f, raggio: 1.5f, dallaMano: false);
                    for (int i = 0; i < 3; i++) l.Cola(FormaMateria.Blocco, l.Attorno(l.Punto, 2.2f, i * 0.13f), 1.5f - i * 0.5f, raggio: 1.05f, dallaMano: false, ritardo: 0.12f + i * 0.1f);
                }
            },
            new Spell
            {
                nome = "Martello di magma", descrizione = "Colpo pesante che spezza gli scudi e fa arretrare",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 3.2f, costo = 30, ricarica = 14, cast = 1.5f, raggioMinaccia = 3.2f, recupero = 0.35f,
                effetto = l => l.Mischia(3.2f, 120, new Effetti { danno = 115, spinta = 5, rompeScudi = true, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Catena fusa", descrizione = "Aggancia l'avversario e lo trascina da te",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Direzione, portata = 14, costo = 30, ricarica = 12, cast = 1f,
                effetto = l => l.Proiettile(24, 0.45f, new Effetti { danno = 55, spinta = -10, controllo = Controllo.Radica, controlloPer = 0.4f })
            },
            new Spell
            {
                nome = "Fiume di lava", descrizione = "Una colata avanza in linea retta, divide in due l'arena e diventa una passerella",
                genere = Genere.Terreno, turno = 3, mira = ModoMira.Direzione, portata = 22, costo = 25, ricarica = 14, cast = 1.2f,
                effetto = l => l.Cola(FormaMateria.Passerella, l.Qui + l.Verso * 1.1f, 0.6f, larghezza: 2.6f, lunghezza: 22, velocita: 14, scotta: 55, verso: l.Verso)
            },
            new Spell
            {
                nome = "Cuore di magma", descrizione = "Finché resti sulla tua lava ancora calda recuperi vita e subisci meno danni",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 16,
                effetto = l => { l.CuoreDiMagma(6); l.Cola(FormaMateria.Pozza, l.Qui, 0.3f, raggio: 2.6f, scotta: 10, dallaMano: false); }
            },
            new Spell
            {
                nome = "Forma di basalto", descrizione = "Per 6 secondi sei più lento, ma i colpi non ti interrompono",
                genere = Genere.Potenziamento, turno = 4, mira = ModoMira.SuDiSe, costo = 30, ricarica = 20, cast = 1f,
                effetto = l => l.FormaDiBasalto(7)
            },
            new Spell
            {
                nome = "Cataclisma", descrizione = "Il pavimento si spacca, la lava invade l'arena e diventa un altopiano",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.5f, raggioMinaccia = 11,
                effetto = l =>
                {
                    l.Area(l.Autore.posizione, 11, new Effetti { danno = 200, reazione = Reazione.Pesante });
                    l.Cola(FormaMateria.Altopiano, l.Qui, 1f, raggio: 8.5f, scotta: 40, dallaMano: false);
                }
            },
        };
    }
}
