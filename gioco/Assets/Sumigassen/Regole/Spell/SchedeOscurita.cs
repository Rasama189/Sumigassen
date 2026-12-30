using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// Warlock, Oscurità. Evoca non morti e demoni: i loro colpi riempiono la barra di potere.
    /// Le spell non costano nulla e fanno un po' meno danno.
    /// </summary>
    static class SchedeWarlock
    {
        static Bestia Morti() => new() { aspetto = AspettoCreatura.NonMorti, vita = 70, durata = 9, velocita = 4.2f, portata = 1.9f, dannoAttorno = 15 };

        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Artiglio d'osso", descrizione = "Una mano scheletrica colpisce a distanza",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 15, ricarica = 6, raggioMinaccia = 15,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 42, reazione = Reazione.Testa }, _ => l.Potere(8))
            },
            new Spell
            {
                nome = "Mani dalla tomba", descrizione = "Trattengono l'avversario a terra per 1,5 secondi",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 14, ricarica = 12, cast = 1.2f, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 26, controllo = Controllo.Radica, controlloPer = 1.5f }, _ => l.Potere(8))
            },
            new Spell
            {
                nome = "Teschio errante", descrizione = "Insegue lentamente il bersaglio ed esplode al contatto",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 24, ricarica = 9,
                effetto = l => l.Proiettile(6.8f, 0.5f, new Effetti { danno = 46, reazione = Reazione.Pesante }, volo: new Volo { insegue = 120, scoppio = 1.8f, durata = 4.5f, colpito = _ => l.Potere(10) })
            },
            new Spell
            {
                nome = "Squarcio dei morti", descrizione = "Dal terreno escono centinaia di piccoli non morti, deboli ma numerosi",
                genere = Genere.Potenziamento, mira = ModoMira.Punto, portata = 11, ricarica = 13, cast = 1.3f, preparazione = 0.45f,
                quando = (io, altro, d, ora) => d < 13,
                effetto = l => l.Evoca(l.Punto, 1.5f, Morti())
            },
            new Spell
            {
                nome = "Succube", descrizione = "Attira il bersaglio per 1,5 secondi e gli ruba vita, che passa a te",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 11, ricarica = 15, cast = 1.4f, preparazione = 0.5f, raggioMinaccia = 11,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, spinta = -5, rubaVita = 1 }, v =>
                {
                    l.Dopo(0.27f, () => l.Controlla(v, Controllo.Radica, 1.4f));
                    l.Evoca(v.posizione - l.Verso * 1.4f, 0.5f, new Bestia { aspetto = AspettoCreatura.Succube, vita = 50, durata = 6, velocita = 4.5f, portata = 1.8f, ogni = 1.7f, morso = new Effetti { danno = 10, rubaVita = 1 } });
                })
            },
            new Spell
            {
                nome = "Principe demone", descrizione = "Compare un demone che devasta l'arena con pochi colpi pesanti",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 12, costo = 100, ricarica = 20, cast = 2.2f, preparazione = 0.7f, raggioMinaccia = 3, minacciaNelPunto = true,
                effetto = l =>
                {
                    l.Area(l.Punto, 3, new Effetti { danno = 70, reazione = Reazione.Pesante });
                    l.Riuscita();
                    l.Evoca(l.Punto, 1.3f, new Bestia { aspetto = AspettoCreatura.Demone, vita = 220, durata = 6.5f, velocita = 4.6f, portata = 3.2f, ogni = 1.5f, morso = new Effetti { danno = 52, spinta = 2, reazione = Reazione.Pesante } });
                }
            },
            new Spell
            {
                nome = "Lancia d'ossa", descrizione = "Trapassa tutti i bersagli in linea",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Direzione, portata = 20, ricarica = 10, cast = 1.2f, minacciaInLinea = 0.4f,
                effetto = l => l.Linea(20, 0.8f, new Effetti { danno = 64, reazione = Reazione.Pesante }, _ => l.Potere(9))
            },
            new Spell
            {
                nome = "Catene dell'oltretomba", descrizione = "Per 3 secondi il bersaglio non può allontanarsi da un punto",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 14, ricarica = 14, cast = 1.1f, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 38, controllo = Controllo.Incatena, controlloPer = 3 }, _ => l.Potere(8))
            },
            new Spell
            {
                nome = "Patto di sangue", descrizione = "Sacrifichi i tuoi non morti per recuperare vita",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, ricarica = 15, preparazione = 0.3f,
                effetto = l =>
                {
                    var mie = l.Mie();
                    foreach (Entita e in mie) l.Sparisci(e);
                    l.Cura(25 + 35 * Mathf.Min(3, mie.Count));
                }
            },
            new Spell
            {
                nome = "Segugio infernale", descrizione = "Insegue il bersaglio e scova chi è nascosto",
                genere = Genere.Potenziamento, turno = 3, mira = ModoMira.SuDiSe, ricarica = 16, preparazione = 0.45f,
                effetto = l => l.Evoca(l.Qui + l.Verso * 1.5f, 0.7f, new Bestia { aspetto = AspettoCreatura.Segugio, vita = 65, durata = 10, velocita = 7, portata = 1.9f, ogni = 1.6f, morso = new Effetti { danno = 15 }, mentreMorde = v => v.s.stati[Stato.Invisibile] = 0 })
            },
            new Spell
            {
                nome = "Esplosione di cadaveri", descrizione = "Tutti i tuoi non morti esplodono insieme; se non ne hai, esplode un teschio sul bersaglio",
                genere = Genere.Danno, turno = 4, mira = ModoMira.Bersaglio, portata = 14, ricarica = 13, cast = 1.5f, preparazione = 0.55f, raggioMinaccia = 14,
                effetto = l =>
                {
                    var mie = l.Mie();
                    foreach (Entita e in mie) { l.Area(e.posizione, 3.4f, new Effetti { danno = 58, reazione = Reazione.Pesante }, _ => l.Potere(8)); l.Sparisci(e); }
                    if (mie.Count == 0) l.ColpisciBersaglio(new Effetti { danno = 50 }, _ => l.Potere(8));
                }
            },
            new Spell
            {
                nome = "Porta dell'inferno", descrizione = "Per 8 secondi un portale fa uscire ondate di morti e demoni",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.Punto, portata = 12, costo = 100, ricarica = 20, cast = 2.5f, preparazione = 0.8f,
                effetto = l =>
                {
                    l.Evoca(l.Punto, 1.4f, new Bestia { aspetto = AspettoCreatura.Portale, vita = 0, ferma = true, velocita = 0, durata = 8 });
                    l.Ripeti(4, 2, i =>
                    {
                        l.Evoca(l.Attorno(l.Punto, 1.5f, i * 0.3f), 1.5f, Morti());
                        l.Evoca(l.Attorno(l.Punto, 1.5f, i * 0.3f + 0.5f), 0.7f, new Bestia { aspetto = AspettoCreatura.Segugio, vita = 50, durata = 7, velocita = 6.5f, portata = 1.9f, ogni = 1.7f, morso = new Effetti { danno = 17 } });
                    });
                }
            },
        };
    }

    /// <summary>
    /// Maledizioni, Oscurità. Attacca la mente. Ogni maledizione attiva riempie la barra, un secondo per ogni secondo;
    /// chi viene maledetto la accorcia colpendo.
    /// </summary>
    static class SchedeMaledizioni
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Sussurro", descrizione = "Maledizione: una voce logora il bersaglio poco alla volta",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 18, ricarica = 7, raggioMinaccia = 18,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 12 }, v => l.Maledici(v, 8))
            },
            new Spell
            {
                nome = "Terrore", descrizione = "L'avversario fugge per 1,5 secondi; se colpito si riprende",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 13, ricarica = 12, cast = 1.2f, preparazione = 0.5f, raggioMinaccia = 13,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 26, controllo = Controllo.Terrorizza, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Marchio della debolezza", descrizione = "Maledizione: per 4 secondi il bersaglio infligge meno danni",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 16, ricarica = 12, raggioMinaccia = 16,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 22, stato = Stato.Debole, statoPer = 4 }, v => l.Maledici(v, 3))
            },
            new Spell
            {
                nome = "Comandi invertiti", descrizione = "Maledizione: per 3 secondi i suoi movimenti sono al contrario",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 15, ricarica = 13, cast = 1.1f, raggioMinaccia = 15,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 20, controllo = Controllo.Inverte, controlloPer = 3 }, v => l.Maledici(v, 3))
            },
            new Spell
            {
                nome = "Visione distorta", descrizione = "Maledizione: per 4 secondi lo schermo si deforma e compaiono falsi avversari",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 16, ricarica = 13, cast = 1.3f, raggioMinaccia = 16,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 20, controllo = Controllo.Distorce, controlloPer = 4 }, v =>
                {
                    l.Maledici(v, 3);
                    for (int i = 0; i < 2; i++) l.Evoca(l.SulFoglio(l.Attorno(v.posizione, 4, 0.3f + i * 0.4f)), 0.5f, new Bestia { aspetto = AspettoCreatura.CopiaDiLuce, finta = true, vita = 1, durata = 4, velocita = 4.5f });
                })
            },
            new Spell
            {
                nome = "Incubo", descrizione = "Il bersaglio si ritrova solo nel buio e vede il suo nemico ovunque",
                genere = Genere.Ultimate, mira = ModoMira.Bersaglio, portata = 18, costo = 100, ricarica = 20, cast = 2, preparazione = 0.7f, raggioMinaccia = 18,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 90, reazione = Reazione.Pesante }, v =>
                {
                    l.Su(v, Stato.NelBuio, 5);
                    l.Su(v, Stato.Distorto, 5);
                    l.Ammala(v, 22, 5);
                    for (int i = 0; i < 3; i++) l.Evoca(l.SulFoglio(l.Attorno(v.posizione, 3.5f, i / 3f)), 0.5f, new Bestia { aspetto = AspettoCreatura.CopiaDiLuce, finta = true, vita = 1, durata = 5, velocita = 4.5f });
                })
            },
            new Spell
            {
                nome = "Eco della colpa", descrizione = "Il bersaglio subisce di nuovo l'ultimo danno che ha inflitto",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 16, ricarica = 10, raggioMinaccia = 16,
                effetto = l =>
                {
                    Combattente v = l.Bersaglio;
                    l.ColpisciBersaglio(new Effetti { danno = Mathf.Clamp((v?.ultimoDannoInflitto ?? 0) * 0.9f, 45, 105), reazione = Reazione.Pesante });
                }
            },
            new Spell
            {
                nome = "Paralisi notturna", descrizione = "Resta immobile per 1,5 secondi mentre una figura gli si avvicina",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 12, ricarica = 15, cast = 1.4f, preparazione = 0.6f, raggioMinaccia = 12,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 20, controllo = Controllo.Stordisce, controlloPer = 1.5f }, v => l.Dopo(1.4f, () => l.Colpisci(v, new Effetti { danno = 22 }, 1)))
            },
            new Spell
            {
                nome = "Contagio", descrizione = "Le maledizioni attive passano a chi è vicino; nel duello si rinnovano sul bersaglio",
                genere = Genere.Danno, turno = 3, mira = ModoMira.Bersaglio, portata = 18, ricarica = 11, cast = 1, raggioMinaccia = 18,
                quando = (io, altro, d, ora) => d < 16 && altro.s.Ha(Stato.Maledetto, ora),
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 26, bonus = (io, v, ora) => 1 + 0.45f * l.Maledizioni(v) }, v => { l.RinnovaMaledizioni(v); l.Potere(4 * l.Maledizioni(v)); })
            },
            new Spell
            {
                nome = "Furto dei sogni", descrizione = "Recuperi vita per ogni maledizione attiva",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, ricarica = 15, preparazione = 0.3f,
                quando = (io, altro, d, ora) => io.s.vita < Numeri.Vita * 0.75f && altro.s.Ha(Stato.Maledetto, ora),
                effetto = l =>
                {
                    int n = 0;
                    foreach (Combattente v in l.Avversari()) n += l.Maledizioni(v);
                    l.Cura(25 + 28 * n);
                }
            },
            new Spell
            {
                nome = "Condanna", descrizione = "Maledizione: dopo 5 secondi esplode, più forte per ogni maledizione attiva",
                genere = Genere.Danno, turno = 4, mira = ModoMira.Bersaglio, portata = 16, ricarica = 14, cast = 1.5f, raggioMinaccia = 16,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 10, stato = Stato.Condannato, statoPer = 5 }, v =>
                    l.Maledici(v, 0, 5, () => l.Colpisci(v, new Effetti { danno = 42 + 24 * l.Maledizioni(v), reazione = Reazione.Pesante }, 2.2f)))
            },
            new Spell
            {
                nome = "Regno degli incubi", descrizione = "Per 6 secondi comandi e visuale degli avversari cambiano di continuo",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 100, ricarica = 20, cast = 2.5f, preparazione = 0.8f,
                effetto = l =>
                {
                    l.Zona(l.Centro, 24, 6, new Suolo { ovunque = true, dannoAlSecondo = 40 });
                    Stato[] giro = { Stato.Invertito, Stato.NelBuio, Stato.Distorto, Stato.Invertito };
                    l.Ripeti(4, 1.5f, i => { foreach (Combattente v in l.Avversari()) l.Su(v, giro[i], 1.5f); });
                }
            },
        };
    }

    /// <summary>Ombra, Oscurità. Assassino che si muove nelle ombre. Usa l'energia.</summary>
    static class SchedeOmbra
    {
        // Alle spalle: chi è colpito guarda dalla parte opposta.
        static float DaDietro(Combattente io, Combattente v, uint ora)
        {
            Vector3 d = v.posizione - io.posizione;
            d.y = 0;
            return Vector3.Angle(v.fronte, d) < 70 || v.s.Ha(Stato.Accecato, ora) || v.s.Ha(Stato.NelBuio, ora) ? 1.5f : 1;
        }

        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Pugnale d'ombra", descrizione = "Fa più male se colpisce alle spalle",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 2.8f, costo = 15, ricarica = 6, preparazione = 0.4f, raggioMinaccia = 2.8f,
                effetto = l => l.Mischia(2.8f, 120, new Effetti { danno = 52, bonus = DaDietro, reazione = Reazione.Pancia })
            },
            new Spell
            {
                nome = "Inchiodaombra", descrizione = "Blocca l'avversario tramite la sua ombra finché mantieni la spell, al massimo 2,5 secondi; anche tu resti fermo",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 11, costo = 25, ricarica = 14, cast = 1, preparazione = 0.45f, canale = 2.5f, raggioMinaccia = 11,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 14 }, v =>
                {
                    uint lancio = l.Autore.a.inizio;
                    l.Autore.s.radicatoFino = l.Autore.a.fine;
                    l.Controlla(v, Controllo.Radica, 0.3f);
                    if (l.Ora >= v.s.radicatoFino) return;
                    for (int i = 0; i < 9; i++) l.Dopo(i * 0.25f, () => { if (l.Autore.a.inizio == lancio && l.Autore.a.azione == l.Spell.id) { v.s.storditoFino = l.Ora + 17; l.Ammala(v, 11, 0.3f); } else l.Autore.s.radicatoFino = 0; });
                })
            },
            new Spell
            {
                nome = "Coltelli neri", descrizione = "Lame lanciate a distanza che fanno sanguinare il bersaglio",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 18, costo = 15, ricarica = 7,
                effetto = l => l.Proiettile(25, 0.32f, new Effetti { danno = 11, bruciaAlSecondo = 6, bruciaPer = 4, malanno = Stato.Sanguina, reazione = Reazione.Testa }, 3, 0.07f, 4)
            },
            new Spell
            {
                nome = "Dissolvenza", descrizione = "Sparisci nelle ombre per 3 secondi",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 20, ricarica = 15, preparazione = 0.15f,
                quando = (io, altro, d, ora) => d > 3 || io.s.vita < Numeri.Vita * 0.6f,
                effetto = l => { l.Io(Stato.Invisibile, 3); l.Veloce(3); l.Autore.a.azione = 0; }
            },
            new Spell
            {
                nome = "Ombra gemella", descrizione = "Lasci un'ombra che ti imita. Lanciala di nuovo per scambiarti di posto con lei",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 10, ricarica = 13, preparazione = 0.12f, recupero = 0.05f,
                quando = (io, altro, d, ora) => d < 6,
                effetto = l =>
                {
                    var mie = l.Mie(b => b.aspetto == AspettoCreatura.OmbraGemella);
                    if (mie.Count == 0)
                    {
                        l.Evoca(l.Qui, 0.5f, new Bestia { aspetto = AspettoCreatura.OmbraGemella, finta = true, vita = 30, durata = 8, velocita = 4.5f });
                        l.Pronta(0.8f);
                        return;
                    }
                    Vector3 mio = l.Qui;
                    l.Compare(mie[0].posizione);
                    mie[0].posizione = mio;
                    l.Io(Stato.Potenziato, 2.5f);
                }
            },
            new Spell
            {
                nome = "Eclissi", descrizione = "L'arena si oscura e colpisci da ogni ombra",
                genere = Genere.Ultimate, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 1.8f, preparazione = 0.7f,
                effetto = l =>
                {
                    foreach (Combattente v in l.Avversari())
                    {
                        l.Su(v, Stato.NelBuio, 5);
                        for (int i = 0; i < 6; i++) l.Annuncia(v, 0.5f + i * 0.72f, new Effetti { danno = 50, reazione = i % 2 == 0 ? Reazione.Testa : Reazione.Pancia }, () => true, x => l.Lampo(x.posizione, 1.2f));
                    }
                    l.Riuscita();
                }
            },
            new Spell
            {
                nome = "Taglio d'ombra", descrizione = "Colpisci a distanza ferendo l'ombra del bersaglio, anche dietro un riparo",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 14, costo = 25, ricarica = 10, cast = 1.1f, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 75 }, null, ancheDietroIMuri: true)
            },
            new Spell
            {
                nome = "Colpo alla gola", descrizione = "Silenzia per 1,5 secondi",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 3, costo = 30, ricarica = 13, raggioMinaccia = 3,
                effetto = l => l.Mischia(3, 120, new Effetti { danno = 50, controllo = Controllo.Silenzia, controlloPer = 1.5f, reazione = Reazione.Testa })
            },
            new Spell
            {
                nome = "Fuga nell'ombra", descrizione = "Toglie un effetto negativo e ti rende invisibile per 1 secondo",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 15, ricarica = 13, preparazione = 0.1f, recupero = 0.05f, sempre = true,
                effetto = l => { l.Purifica(); l.Io(Stato.Invisibile, 1); l.Cura(45); l.Veloce(1.5f); }
            },
            new Spell
            {
                nome = "Burattinaio", descrizione = "Per 2 secondi il bersaglio ripete i tuoi movimenti",
                genere = Genere.Controllo, turno = 3, mira = ModoMira.Bersaglio, portata = 11, costo = 30, ricarica = 15, cast = 1.2f, raggioMinaccia = 11,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45, controllo = Controllo.Burattino, controlloPer = 2 })
            },
            new Spell
            {
                nome = "Esecuzione", descrizione = "Devastante contro chi ha meno del 30% di vita",
                genere = Genere.Danno, turno = 4, mira = ModoMira.Bersaglio, portata = 3.2f, costo = 30, ricarica = 13, cast = 1.4f, raggioMinaccia = 3.2f,
                effetto = l => l.Mischia(3.2f, 120, new Effetti { danno = 66, bonus = (io, v, ora) => v.s.vita < v.VitaMassima * 0.3f ? 2 : 1, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Notte senza fine", descrizione = "Per 8 secondi gli avversari vedono solo vicino a sé e tu sei invisibile finché non colpisci",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.2f, preparazione = 0.6f,
                effetto = l =>
                {
                    l.Zona(l.Centro, 24, 8, new Suolo { ovunque = true, stato = Stato.NelBuio, dannoAlSecondo = 9 });
                    l.Io(Stato.Invisibile, 8);
                    l.Io(Stato.Potenziato, 4);
                    l.Veloce(6);
                }
            },
        };
    }
}
