using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Profondità marine, Acqua. Pressione, correnti e annegamento. Usa il mana.</summary>
    static class SchedeProfonditaMarine
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Getto abissale", descrizione = "Getto continuo ad alta pressione",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 16, costo = 15, ricarica = 6, canale = 1.25f, gira = 90,
                effetto = l => l.Raggio(16, 0.9f, new Effetti { danno = 11, reazione = Reazione.Pancia })
            },
            new Spell
            {
                nome = "Risacca", descrizione = "Una corrente trascina l'avversario verso di te se è lontano, lontano da te se è vicino",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 13, costo = 25, ricarica = 11, cast = 1, raggioMinaccia = 13,
                effetto = l =>
                {
                    Combattente v = l.Bersaglio;
                    bool vicino = v == null || Combattimento.Distanza(v.posizione, l.Qui) < 6;
                    l.ColpisciBersaglio(new Effetti { danno = 32, spinta = vicino ? 8 : -9, rallenta = 0.35f, rallentaPer = 2 });
                }
            },
            new Spell
            {
                nome = "Bolla d'acqua", descrizione = "Ti avvolge e assorbe il primo colpo",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 20, ricarica = 13, preparazione = 0.2f,
                aCompagno = true,
                effetto = l => l.Scudo(110, 8)
            },
            new Spell
            {
                nome = "Pressione", descrizione = "Per 3 secondi il bersaglio è rallentato e non può scattare né saltare",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 14, costo = 25, ricarica = 12, cast = 1.2f, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 34, controllo = Controllo.Appesantisce, controlloPer = 3, rallenta = 0.4f, rallentaPer = 3 })
            },
            new Spell
            {
                nome = "Acque calme", descrizione = "Toglie un effetto negativo e rimargina qualche ferita",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 20, ricarica = 13, preparazione = 0.2f, sempre = true,
                aCompagno = true,
                effetto = l => { l.Purifica(); l.CuraNelTempo(55, 3); }
            },
            new Spell
            {
                nome = "Fossa oceanica", descrizione = "Allaga una zona: chi è dentro resta sospeso e annega per 2 secondi",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 14, costo = 40, ricarica = 45, cast = 2.1f, preparazione = 0.75f, raggioMinaccia = 3.8f, minacciaNelPunto = true,
                effetto = l =>
                {
                    l.Area(l.Punto, 3.8f, new Effetti { danno = 90, controllo = Controllo.Sospende, controlloPer = 2, reazione = Reazione.Pesante }, v => l.Ammala(v, 60, 2, Stato.Appesantito));
                    l.Zona(l.Punto, 3.8f, 2.4f, new Suolo { rallenta = 0.4f });
                }
            },
            new Spell
            {
                nome = "Lama d'acqua", descrizione = "Un getto sottilissimo che attraversa gli scudi",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Direzione, portata = 20, costo = 25, ricarica = 10, cast = 1.3f, minacciaInLinea = 0.35f,
                effetto = l => l.Linea(20, 0.7f, new Effetti { danno = 75, ignoraScudi = true, reazione = Reazione.Testa })
            },
            new Spell
            {
                nome = "Mulinello", descrizione = "Un vortice attira gli avversari al centro",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Punto, portata = 14, costo = 30, ricarica = 14, cast = 1.2f, preparazione = 0.4f,
                effetto = l => l.Zona(l.Punto, 4.4f, 3.6f, new Suolo { tira = 4.4f, dannoAlSecondo = 21, rallenta = 0.15f })
            },
            new Spell
            {
                nome = "Peso dell'oceano", descrizione = "Il bersaglio si ferisce ogni volta che salta o scatta",
                genere = Genere.Danno, turno = 3, mira = ModoMira.Bersaglio, portata = 15, costo = 25, ricarica = 11, raggioMinaccia = 15,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 58, stato = Stato.PesoOceano, statoPer = 7, rallenta = 0.2f, rallentaPer = 3 })
            },
            new Spell
            {
                nome = "Marea curativa", descrizione = "Un'onda ti cura e allontana chi è vicino",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 30, ricarica = 17, cast = 1, preparazione = 0.45f, raggioMinaccia = 5,
                quando = (io, altro, d, ora) => io.s.vita < Numeri.Vita * 0.75f,
                effetto = l => { l.Area(l.Qui, 5, new Effetti { danno = 20, spinta = 4 }); l.CuraNelTempo(100, 3.5f); l.CuraCompagni(l.Qui, 6, 55); l.Riuscita(); }
            },
            new Spell
            {
                nome = "Prigione abissale", descrizione = "Una bolla tiene sospeso il bersaglio per 2 secondi mentre annega",
                genere = Genere.Controllo, turno = 4, mira = ModoMira.Bersaglio, portata = 13, costo = 30, ricarica = 16, cast = 1.5f, preparazione = 0.55f, raggioMinaccia = 13,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, controllo = Controllo.Sospende, controlloPer = 2 }, v => l.Ammala(v, 16, 2, Stato.Appesantito))
            },
            new Spell
            {
                nome = "Fondo dell'abisso", descrizione = "Per 6 secondi l'arena è sommersa: tu nuoti libero, gli avversari affogano",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.5f, preparazione = 0.8f,
                effetto = l => { l.Io(Stato.Abisso, 6); l.Veloce(6); l.Zona(l.Centro, 24, 6, new Suolo { ovunque = true, dannoAlSecondo = 47, rallenta = 0.35f, stato = Stato.Appesantito }); }
            },
        };
    }

    /// <summary>Bestie marine, Acqua. Evoca creature del mare, una sola grande alla volta. Usa il mana.</summary>
    static class SchedeBestieMarine
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Morso di squalo", descrizione = "Una pinna corre nel terreno e lo squalo addenta il bersaglio",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 18, costo = 15, ricarica = 6,
                effetto = l => l.Proiettile(15, 0.6f, new Effetti { danno = 50, reazione = Reazione.Pancia }, volo: new Volo { insegue = 95 })
            },
            new Spell
            {
                nome = "Tentacolo", descrizione = "Spunta dal suolo e trattiene per 1,5 secondi; colpendolo ci si libera prima",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 12, costo = 25, ricarica = 12, cast = 1.1f, raggioMinaccia = 12,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, controllo = Controllo.Radica, controlloPer = 1.5f }, v =>
                    l.Evoca(v.posizione + l.Verso * 0.9f, 0.6f, new Bestia { aspetto = AspettoCreatura.Tentacolo, ferma = true, vita = 24, durata = 1.5f, velocita = 0, abbattuta = _ => v.s.radicatoFino = 0 }))
            },
            new Spell
            {
                nome = "Banco di meduse", descrizione = "Meduse fluttuanti pungono chi attraversa la zona",
                genere = Genere.Terreno, mira = ModoMira.Punto, portata = 13, costo = 20, ricarica = 11, preparazione = 0.35f,
                effetto = l => l.Zona(l.Punto, 3.4f, 8, new Suolo { dannoAlSecondo = 17, rallenta = 0.15f }, (int)AspettoCreatura.Meduse)
            },
            new Spell
            {
                nome = "Onda dei predatori", descrizione = "Un'onda respinge gli avversari e ne escono squali",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 15, costo = 25, ricarica = 11, cast = 1.3f,
                effetto = l =>
                {
                    l.Proiettile(15, 1.5f, new Effetti { danno = 45, spinta = 5, reazione = Reazione.Pesante }, volo: new Volo { perfora = true });
                    l.Dopo(0.5f, () => l.Proiettile(14, 0.5f, new Effetti { danno = 18 }, 2, 0.15f, 25, new Volo { insegue = 110, istanzaPropria = true }));
                }
            },
            new Spell
            {
                nome = "Serpente d'acqua", descrizione = "Combatte al tuo comando per 8 secondi",
                genere = Genere.Potenziamento, mira = ModoMira.SuDiSe, costo = 25, ricarica = 17, cast = 1.2f, preparazione = 0.45f,
                quando = (io, altro, d, ora) => d < 14,
                effetto = l => { l.CongedaGrandi(); l.Evoca(l.Qui + l.Verso * 2, 0.9f, new Bestia { aspetto = AspettoCreatura.Serpente, vita = 95, durata = 8, velocita = 5.2f, portata = 2.4f, ogni = 1.6f, morso = new Effetti { danno = 26 } }); }
            },
            new Spell
            {
                nome = "Kraken", descrizione = "Emerge dall'arena, afferra gli avversari e li scaglia a terra",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 15, costo = 40, ricarica = 45, cast = 2.2f, preparazione = 0.75f, raggioMinaccia = 4.2f, minacciaNelPunto = true,
                effetto = l =>
                {
                    l.CongedaGrandi();
                    l.Evoca(l.Punto, 1.6f, new Bestia { aspetto = AspettoCreatura.Kraken, vita = 0, ferma = true, velocita = 0, durata = 2.6f });
                    l.Area(l.Punto, 4.2f, new Effetti { danno = 90, controllo = Controllo.LanciaInAria, controlloPer = 1.1f, reazione = Reazione.Pesante }, v => l.Dopo(1.1f, () => l.Colpisci(v, new Effetti { danno = 135, reazione = Reazione.Pesante }, 2.5f)));
                }
            },
            new Spell
            {
                nome = "Pesce spada", descrizione = "Carica in linea retta e trafigge tutti quelli che incontra",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Direzione, portata = 15, costo = 25, ricarica = 10, cast = 1,
                effetto = l => l.Proiettile(27, 0.6f, new Effetti { danno = 75, reazione = Reazione.Pesante }, volo: new Volo { perfora = true })
            },
            new Spell
            {
                nome = "Murena", descrizione = "Sbuca da una buca, afferra e trascina",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 13, costo = 30, ricarica = 14, cast = 1.2f, raggioMinaccia = 13,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45, spinta = -10 }, v => l.Dopo(0.27f, () => l.Controlla(v, Controllo.Radica, 0.8f)))
            },
            new Spell
            {
                nome = "Guscio di testuggine", descrizione = "Assorbe i colpi; quando si rompe respinge chi è vicino",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 16, preparazione = 0.25f,
                effetto = l => l.Scudo(125, 7, rotto: _ => l.Area(l.Qui, 4, new Effetti { danno = 35, spinta = 5, reazione = Reazione.Pesante }))
            },
            new Spell
            {
                nome = "Frenesia", descrizione = "Le creature attaccano più in fretta e i loro morsi ti curano; chiama anche due piccoli squali",
                genere = Genere.Potenziamento, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 19, preparazione = 0.3f,
                effetto = l =>
                {
                    l.Io(Stato.Frenesia, 8);
                    for (int i = -1; i <= 1; i += 2) l.Evoca(l.Qui + l.Gira(70 * i) * 1.5f, 0.5f, new Bestia { aspetto = AspettoCreatura.Squalo, vita = 26, durata = 7, velocita = 6, portata = 1.6f, ogni = 1.8f, morso = new Effetti { danno = 11 } });
                }
            },
            new Spell
            {
                nome = "Squalo bianco", descrizione = "Una creatura grande che caccia per 10 secondi",
                genere = Genere.Potenziamento, turno = 4, mira = ModoMira.SuDiSe, costo = 30, ricarica = 22, cast = 1.5f, preparazione = 0.5f,
                quando = (io, altro, d, ora) => d < 16,
                effetto = l => { l.CongedaGrandi(); l.Evoca(l.Qui + l.Verso * 2, 1.1f, new Bestia { aspetto = AspettoCreatura.SqualoBianco, vita = 130, durata = 10, velocita = 6, portata = 2.6f, ogni = 1.7f, morso = new Effetti { danno = 18, reazione = Reazione.Pesante } }); }
            },
            new Spell
            {
                nome = "Leviatano", descrizione = "Gira attorno all'arena e divora chi trova sul percorso",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.5f, preparazione = 0.8f,
                effetto = l => l.Ripeti(6, 0.95f, i =>
                {
                    // Emerge dove l'avversario sta andando, non dove è: chi cambia direzione lo evita.
                    Combattente v = l.Avversario;
                    if (v == null) return;
                    l.CadeDallAlto(l.SulFoglio(v.posizione + v.passo * 28), 3.1f, 0.8f, new Effetti { danno = 48, reazione = Reazione.Pesante }, variante: (int)AspettoCreatura.Leviatano);
                })
            },
        };
    }
}
