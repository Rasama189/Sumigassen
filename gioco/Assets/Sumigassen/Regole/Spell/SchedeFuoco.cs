namespace Sumi.Regole
{
    /// <summary>Plasma, Fuoco. Danno puro: una massa incandescente che cambia forma. Usa il mana.</summary>
    static class SchedePlasma
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Frusta di plasma", descrizione = "Colpo a media distanza, ampio e veloce. Cambiando forma si sdoppia",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 5.5f, costo = 15, ricarica = 6, raggioMinaccia = 5.5f, cambiaForma = true,
                effetto = l => l.Forme(
                    () => l.Mischia(5.5f, 100, new Effetti { danno = 50, reazione = Reazione.Testa }),
                    () => { l.Mischia(5.5f, 170, new Effetti { danno = 38 }); l.Dopo(0.25f, () => l.Mischia(5.5f, 170, new Effetti { danno = 38, reazione = Reazione.Testa })); })
            },
            new Spell
            {
                nome = "Globo denso", descrizione = "Una sfera attira gli avversari verso il centro e li rallenta per 2 secondi. Cambiando forma diventa un'onda che respinge",
                genere = Genere.Controllo, mira = ModoMira.Punto, portata = 13, costo = 25, ricarica = 12, cast = 1.2f, raggioMinaccia = 3.4f, minacciaNelPunto = true, cambiaForma = true,
                effetto = l => l.Forme(
                    () => { l.Area(l.Punto, 3.4f, new Effetti { danno = 30, rallenta = 0.4f, rallentaPer = 2 }); l.Zona(l.Punto, 3.4f, 2, new Suolo { tira = 4.2f, rallenta = 0.4f }, (int)AspettoCreatura.Globo); },
                    () => l.Area(l.Qui, 7, new Effetti { danno = 45, spinta = 6, reazione = Reazione.Pesante }))
            },
            new Spell
            {
                nome = "Sfera instabile", descrizione = "Una sfera lenta che esplode al contatto o nel punto a cui miri. Cambiando forma diventano tre",
                genere = Genere.Danno, mira = ModoMira.Punto, portata = 18, costo = 15, ricarica = 7, cambiaForma = true,
                effetto = l =>
                {
                    float tempo = UnityEngine.Mathf.Max(0.35f, UnityEngine.Vector3.Distance(l.Qui, l.Punto) / 11f);
                    l.Forme(
                        () => l.Proiettile(11, 0.6f, new Effetti { danno = 55, reazione = Reazione.Pesante }, volo: new Volo { scoppio = 2.6f, durata = tempo }),
                        () => l.Proiettile(11, 0.5f, new Effetti { danno = 30, reazione = Reazione.Pesante }, 3, 0.12f, 14, new Volo { scoppio = 2.4f, durata = tempo, istanzaPropria = true }));
                }
            },
            new Spell
            {
                nome = "Lancia incandescente", descrizione = "Perfora scudi e ripari. Cambiando forma si apre a ventaglio",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 26, costo = 25, ricarica = 10, cast = 1.5f, cambiaForma = true,
                effetto = l => l.Forme(
                    () => l.Proiettile(30, 0.4f, new Effetti { danno = 80, ignoraScudi = true, reazione = Reazione.Pesante }, volo: new Volo { perfora = true, attraversaMuri = true }),
                    () => l.Proiettile(28, 0.35f, new Effetti { danno = 34, ignoraScudi = true }, 5, 0f, 20, new Volo { perfora = true, attraversaMuri = true, istanzaPropria = true }))
            },
            new Spell
            {
                nome = "Cambio di forma", descrizione = "La prossima spell esce in un'altra forma, più forte",
                genere = Genere.Potenziamento, mira = ModoMira.SuDiSe, costo = 10, ricarica = 9, preparazione = 0.15f, recupero = 0.05f,
                quando = (io, altro, d, ora) => !io.a.mutata && d < 14,
                effetto = l => l.Autore.a.mutata = true
            },
            new Spell
            {
                nome = "Fusione totale", descrizione = "Un raggio continuo per 3 secondi, che si può orientare lentamente",
                genere = Genere.Ultimate, mira = ModoMira.Direzione, portata = 20, costo = 40, ricarica = 45, cast = 2, preparazione = 0.7f, canale = 3, gira = 60,
                effetto = l => l.Raggio(20, 1.6f, new Effetti { danno = 21, reazione = Reazione.Pancia })
            },
            new Spell
            {
                nome = "Onda fluida", descrizione = "Un'onda bassa che si allarga mentre avanza",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Direzione, portata = 16, costo = 25, ricarica = 10, cast = 1, cambiaForma = true,
                effetto = l => l.Forme(
                    () => l.Proiettile(16, 0.8f, new Effetti { danno = 75, reazione = Reazione.Pancia }, volo: new Volo { perfora = true, allarga = 1.4f }),
                    () => l.Proiettile(16, 0.8f, new Effetti { danno = 50 }, 3, 0f, 30, new Volo { perfora = true, allarga = 1.2f, istanzaPropria = true }))
            },
            new Spell
            {
                nome = "Anello magnetico", descrizione = "Un cerchio di plasma si stringe e blocca per 1,5 secondi",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 12, costo = 30, ricarica = 14, cast = 1.2f, raggioMinaccia = 12,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45, controllo = Controllo.Radica, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Raffica ionizzata", descrizione = "Dieci piccole sfere inseguono il bersaglio",
                genere = Genere.Danno, turno = 3, mira = ModoMira.Direzione, portata = 22, costo = 25, ricarica = 11, cast = 1.2f, cambiaForma = true,
                effetto = l => l.Forme(
                    () => l.Proiettile(17, 0.25f, new Effetti { danno = 8, reazione = Reazione.Testa }, 10, 0.07f, 40, new Volo { insegue = 150 }),
                    () => l.Proiettile(20, 0.45f, new Effetti { danno = 24, reazione = Reazione.Pancia }, 4, 0.15f, 30, new Volo { insegue = 170, istanzaPropria = true }))
            },
            new Spell
            {
                nome = "Guscio di plasma", descrizione = "Scioglie i proiettili in arrivo e brucia chi si avvicina",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 16, preparazione = 0.25f,
                effetto = l => { l.Io(Stato.Deviazione, 5); l.Zona(l.Qui, 2.4f, 5, new Suolo { segue = l.Autore, dannoAlSecondo = 16 }); }
            },
            new Spell
            {
                nome = "Doppia forma", descrizione = "Per 6 secondi ogni spell parte in due forme insieme",
                genere = Genere.Potenziamento, turno = 4, mira = ModoMira.SuDiSe, costo = 25, ricarica = 24, preparazione = 0.25f,
                effetto = l => l.Io(Stato.DoppiaForma, 6)
            },
            new Spell
            {
                nome = "Quarto stato", descrizione = "Per 5 secondi diventi plasma puro: sei veloce, quasi intoccabile e ustioni chi attraversi",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.3f, preparazione = 0.6f,
                quando = (io, altro, d, ora) => d < 7,
                effetto = l => { l.Io(Stato.QuartoStato, 5); l.Veloce(5); l.Zona(l.Qui, 2.2f, 5, new Suolo { segue = l.Autore, dannoAlSecondo = 80 }); }
            },
        };
    }

    /// <summary>Cenere, Fuoco. Fumo che nasconde e braci che consumano. Usa il mana.</summary>
    static class SchedeCenere
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Soffio di braci", descrizione = "Un cono di braci che continua a bruciare",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 7, costo = 15, ricarica = 6, raggioMinaccia = 7,
                effetto = l => l.Mischia(7, 70, new Effetti { danno = 24, bruciaAlSecondo = 9, bruciaPer = 4 })
            },
            new Spell
            {
                nome = "Coltre di fumo", descrizione = "Chi è dentro perde vita lentamente e non vede nessuno, né a schermo né sulla minimappa",
                genere = Genere.Controllo, mira = ModoMira.Punto, portata = 12, costo = 25, ricarica = 12, preparazione = 0.4f,
                effetto = l => l.Zona(l.Punto, 4, 6, new Suolo { fumo = true, dannoAlSecondo = 11, rallenta = 0.15f, stato = Stato.NelFumo, ancheChiLancia = true })
            },
            new Spell
            {
                nome = "Braci sospese", descrizione = "Lascia nell'aria braci che si incendiano quando un avversario si avvicina",
                genere = Genere.Terreno, mira = ModoMira.Punto, portata = 11, costo = 20, ricarica = 10, preparazione = 0.3f,
                effetto = l =>
                {
                    for (int i = 0; i < 3; i++)
                        l.Zona(l.SulFoglio(l.Attorno(l.Punto, 2.1f, i / 3f)), 1.5f, 14, new Suolo { ritardo = 0.7f, trappola = new Effetti { danno = 32, bruciaAlSecondo = 5, bruciaPer = 2 } });
                }
            },
            new Spell
            {
                nome = "Cappio di fumo", descrizione = "Afferra e trattiene l'avversario per 1,5 secondi",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 11, costo = 25, ricarica = 12, cast = 1.1f, raggioMinaccia = 11,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, controllo = Controllo.Radica, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Rinascita dalle braci", descrizione = "Toglie un effetto negativo e recupera un po' di vita",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 25, ricarica = 16, preparazione = 0.25f, sempre = true,
                effetto = l => { l.Purifica(); l.Cura(35); l.CuraNelTempo(45, 3); }
            },
            new Spell
            {
                nome = "Pioggia di cenere", descrizione = "Copre gran parte dell'arena per 6 secondi, con danno continuo e rallentamento",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 12, costo = 40, ricarica = 45, cast = 2, preparazione = 0.7f,
                effetto = l => l.Zona(l.Punto, 11, 6, new Suolo { dannoAlSecondo = 40, rallenta = 0.3f })
            },
            new Spell
            {
                nome = "Polmoni neri", descrizione = "Il danno cresce per ogni secondo passato nel fumo",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 14, costo = 25, ricarica = 11, cast = 1.2f, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 22 }, v =>
                {
                    int nelFumo = 0;
                    l.Ripeti(6, 1, i =>
                    {
                        if (v.s.Ha(Stato.NelFumo, l.Ora)) nelFumo++;
                        l.Ammala(v, 10 + 8 * nelFumo, 1.1f);
                    });
                })
            },
            new Spell
            {
                nome = "Mano di fumo", descrizione = "Trascina l'avversario dentro la coltre più vicina; se non ce n'è, ne apre una piccola su di lui",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 13, costo = 30, ricarica = 14, cast = 1.3f, raggioMinaccia = 13,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45 }, v =>
                {
                    Entita vicina = null;
                    foreach (Entita f in l.Fumi()) if (vicina == null || Combattimento.Distanza(f.posizione, v.posizione) < Combattimento.Distanza(vicina.posizione, v.posizione)) vicina = f;
                    if (vicina == null) { l.Zona(v.posizione, 2.6f, 3.5f, new Suolo { fumo = true, dannoAlSecondo = 10, stato = Stato.NelFumo, ancheChiLancia = true }); l.Controlla(v, Controllo.Radica, 0.7f); return; }
                    UnityEngine.Vector3 d = vicina.posizione - v.posizione;
                    d.y = 0;
                    l.Spingi(v, d.normalized, UnityEngine.Mathf.Min(16, d.magnitude * 1.7f));
                    l.Dopo(0.3f, () => l.Controlla(v, Controllo.Radica, 0.8f));
                })
            },
            new Spell
            {
                nome = "Sosia di fumo", descrizione = "Una sagoma uguale a te esplode in braci se viene colpita",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 20, ricarica = 16, preparazione = 0.25f,
                effetto = l =>
                {
                    l.Io(Stato.Invisibile, 0.8f);
                    l.Evoca(l.Qui, 0.5f, new Bestia
                    {
                        aspetto = AspettoCreatura.SosiaDiFumo, finta = true, vita = 1, durata = 9, velocita = 4.5f,
                        abbattuta = v => { l.Lampo(v.posizione, 2); l.Colpisci(v, new Effetti { danno = 55, bruciaAlSecondo = 8, bruciaPer = 3, reazione = Reazione.Pesante }); }
                    });
                }
            },
            new Spell
            {
                nome = "Brace eterna", descrizione = "Il bersaglio brucia finché non si allontana da te",
                genere = Genere.Danno, turno = 3, mira = ModoMira.Bersaglio, portata = 9, costo = 25, ricarica = 13, cast = 1.3f, raggioMinaccia = 9,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 20 }, v => l.Ammala(v, 14, 10, finche: () => Combattimento.Distanza(l.Qui, v.posizione) < 11))
            },
            new Spell
            {
                nome = "Cielo grigio", descrizione = "Tutte le tue coltri si allargano e durano di più; se non ne hai, ne apre una grande",
                genere = Genere.Terreno, turno = 4, mira = ModoMira.Punto, portata = 14, costo = 25, ricarica = 16, cast = 1, preparazione = 0.35f,
                effetto = l =>
                {
                    var fumi = l.Fumi();
                    foreach (Entita f in fumi) l.Allarga(f, 1.45f, 4);
                    if (fumi.Count == 0) l.Zona(l.Punto, 5.2f, 7, new Suolo { fumo = true, dannoAlSecondo = 12, rallenta = 0.15f, stato = Stato.NelFumo, ancheChiLancia = true });
                }
            },
            new Spell
            {
                nome = "Inverno di cenere", descrizione = "Per 8 secondi l'arena sparisce nel fumo e solo tu intravedi le sagome",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.5f, preparazione = 0.8f,
                effetto = l => l.Zona(l.Centro, 24, 8, new Suolo { ovunque = true, dannoAlSecondo = 36, rallenta = 0.15f, stato = Stato.NelBuio })
            },
        };
    }
}
