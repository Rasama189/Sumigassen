using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// Sacerdote, Luce. Cura e protegge: la barra si riempie con la vita restituita e con i colpi a segno.
    /// Le spell non costano nulla e fanno un po' meno danno.
    /// </summary>
    static class SchedeSacerdote
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Raggio sacro", descrizione = "Ferisce un avversario; una parte della luce ti cura",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 17, ricarica = 6, raggioMinaccia = 17,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 46, rubaVita = 0.12f, reazione = Reazione.Testa })
            },
            new Spell
            {
                nome = "Catene di luce", descrizione = "Bloccano sul posto per 1,5 secondi",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 14, ricarica = 12, cast = 1.2f, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 26, controllo = Controllo.Radica, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Preghiera", descrizione = "Ti restituisce vita poco alla volta",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, ricarica = 14, preparazione = 0.3f,
                aCompagno = true,
                effetto = l => { l.Su(l.Beneficiario, Stato.Rigenera, 6); l.CuraNelTempo(42, 6, 12); }
            },
            new Spell
            {
                nome = "Purificazione", descrizione = "Toglie un effetto negativo",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, ricarica = 10, preparazione = 0.15f, sempre = true,
                quando = (io, altro, d, ora) => io.s.radicatoFino > ora || io.s.bruciaFino > ora || io.s.Ha(Stato.Silenziato, ora) || io.s.Ha(Stato.Maledetto, ora),
                aCompagno = true,
                effetto = l => { l.Purifica(); l.Cura(15); }
            },
            new Spell
            {
                nome = "Scudo di grazia", descrizione = "Ti protegge; ciò che resta dello scudo diventa vita", aCompagno = true,
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, ricarica = 15, preparazione = 0.2f,
                effetto = l =>
                {
                    l.Scudo(65, 5.1f);
                    l.Dopo(5, () => { float resto = l.Beneficiario.s.scudo; l.Beneficiario.s.scudo = 0; l.Cura(resto * 0.5f); });
                }
            },
            new Spell
            {
                nome = "Miracolo", descrizione = "Una colonna di luce ferisce gli avversari e ti cura molto",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 14, costo = 100, ricarica = 20, cast = 2, preparazione = 0.75f, raggioMinaccia = 4, minacciaNelPunto = true,
                effetto = l => { l.Area(l.Punto, 4, new Effetti { danno = 150, reazione = Reazione.Pesante }, _ => l.Cura(60)); l.CuraCompagni(l.Punto, 5, 60); }
            },
            new Spell
            {
                nome = "Lancia di luce", descrizione = "Trafigge il bersaglio e gli impedisce di curarsi per 3 secondi",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Direzione, portata = 24, ricarica = 10, cast = 1.3f,
                effetto = l => l.Proiettile(28, 0.4f, new Effetti { danno = 64, stato = Stato.NienteCure, statoPer = 3, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Sigillo sacro", descrizione = "Per 2 secondi l'avversario non può uscire dal cerchio",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 14, ricarica = 14, cast = 1.2f, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 34, controllo = Controllo.Incatena, controlloPer = 2 }, v => l.Zona(v.posizione, Numeri.CatenaLunga, 2, new Suolo { dannoAlSecondo = 10 }))
            },
            new Spell
            {
                nome = "Legame di vita", descrizione = "Per 6 secondi prendi metà dei danni di un compagno; nel duello l'avversario divide con te i danni che ti fa",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.Bersaglio, portata = 16, ricarica = 18, cast = 1, preparazione = 0.35f,
                quando = (io, altro, d, ora) => d < 14,
                effetto = l =>
                {
                    if (l.Compagno is { } amico) { l.Proteggi(amico, 6); l.Tratto(l.Qui, amico.posizione, 0.3f); return; }
                    Combattente v = l.Bersaglio;
                    if (v == null) return;
                    l.Lega(v, 6);
                    l.Tratto(l.Qui, v.posizione, 0.3f);
                }
            },
            new Spell
            {
                nome = "Benedizione", descrizione = "Per 6 secondi fai più danno", aCompagno = true,
                genere = Genere.Potenziamento, turno = 3, mira = ModoMira.SuDiSe, ricarica = 17, preparazione = 0.2f,
                effetto = l => { l.Su(l.Beneficiario, Stato.Potenziato, 6); l.Potere(10); }
            },
            new Spell
            {
                nome = "Luce salvifica", descrizione = "Restituisce molta vita",
                genere = Genere.Difesa, turno = 4, mira = ModoMira.SuDiSe, ricarica = 20, cast = 1.6f, preparazione = 0.3f,
                quando = (io, altro, d, ora) => io.s.vita < Numeri.Vita * 0.6f && d > 4,
                aCompagno = true,
                effetto = l => l.Cura(80)
            },
            new Spell
            {
                nome = "Discesa dell'angelo", descrizione = "Per 6 secondi un angelo ti protegge e colpisce gli avversari",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 100, ricarica = 20, cast = 2.4f, preparazione = 0.8f,
                effetto = l =>
                {
                    l.Io(Stato.Angelo, 6);
                    l.Io(Stato.Indurito, 6);
                    l.CuraNelTempo(45, 6, 12);
                    l.Evoca(l.Qui, 0.6f, new Bestia { aspetto = AspettoCreatura.Angelo, vita = 0, durata = 6, velocita = 6, portata = 9, ogni = 1.15f, morso = new Effetti { danno = 42, reazione = Reazione.Testa } });
                }
            },
        };
    }

    /// <summary>
    /// Prisma, Luce. Raggi che rimbalzano, riflessi e copie. La barra si riempie con i raggi a segno,
    /// di più dopo un rimbalzo, e con i colpi sprecati sulle copie.
    /// </summary>
    static class SchedePrisma
    {
        static Bestia Copia(float durata) => new() { aspetto = AspettoCreatura.CopiaDiLuce, finta = true, vita = 1, durata = durata, velocita = 5 };

        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Raggio rifratto", descrizione = "Un laser che rimbalza su ostacoli e margini",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 26, ricarica = 6, preparazione = 0.4f,
                effetto = l => l.Proiettile(38, 0.3f, new Effetti { danno = 44, reazione = Reazione.Testa }, volo: new Volo { rimbalzi = 2, luce = true })
            },
            new Spell
            {
                nome = "Lampo", descrizione = "Acceca per 1,5 secondi chi ti sta davanti",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 11, ricarica = 12, cast = 1, raggioMinaccia = 11,
                effetto = l => l.Mischia(11, 80, new Effetti { danno = 28, controllo = Controllo.Acceca, controlloPer = 1.5f, reazione = Reazione.Testa }, _ => l.Potere(8))
            },
            new Spell
            {
                nome = "Prisma sospeso", descrizione = "Un cristallo fluttuante divide in tre i raggi che lo attraversano",
                genere = Genere.Terreno, mira = ModoMira.Punto, portata = 10, ricarica = 13, preparazione = 0.25f,
                effetto = l => l.Evoca(l.SulFoglio(l.Qui + (l.Punto - l.Qui) * 0.55f), 0.6f, new Bestia { aspetto = AspettoCreatura.Cristallo, vita = 45, ferma = true, velocita = 0, durata = 14 })
            },
            new Spell
            {
                nome = "Copie riflesse", descrizione = "Crea copie di te che si muovono e attaccano per finta",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, ricarica = 15, preparazione = 0.25f,
                quando = (io, altro, d, ora) => d < 16,
                effetto = l => { for (int i = 0; i < 3; i++) l.Evoca(l.SulFoglio(l.Attorno(l.Qui, 1.6f, (i + 0.5f) / 3f)), 0.5f, Copia(8)); l.Io(Stato.Invisibile, 0.5f); }
            },
            new Spell
            {
                nome = "Specchio", descrizione = "Rimanda indietro la prossima spell che ti colpisce",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, ricarica = 13, preparazione = 0.1f, recupero = 0.1f,
                quando = (io, altro, d, ora) => io.s.minacciaIstanza != 0 && io.s.minacciaSpell > 0 || altro.a.azione > 0,
                effetto = l => l.Io(Stato.Specchio, 2.5f)
            },
            new Spell
            {
                nome = "Caleidoscopio", descrizione = "Decine di riflessi sparano raggi insieme da ogni lato",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 16, costo = 100, ricarica = 20, cast = 1.8f, preparazione = 0.7f,
                effetto = l => l.Ripeti(14, 0.17f, i =>
                {
                    Combattente v = l.Avversario;
                    if (v == null) return;
                    Vector3 da = l.SulFoglio(l.Attorno(v.posizione, 8.5f, i * 0.381966f)) + Vector3.up;
                    Vector3 meta = v.Petto + v.passo * 12;
                    l.Tratto(da - Vector3.up, da - Vector3.up + (meta - da).normalized * 1.5f, 0.3f);
                    l.Proiettile(24, 0.32f, new Effetti { danno = 30, reazione = Reazione.Testa }, volo: new Volo { da = da, verso = meta - da, durata = 0.7f, istanzaPropria = true, attraversaMuri = true });
                })
            },
            new Spell
            {
                nome = "Ventaglio di raggi", descrizione = "Sette raggi si aprono davanti a te",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Direzione, portata = 18, ricarica = 10, cast = 1.2f,
                effetto = l => l.Proiettile(32, 0.32f, new Effetti { danno = 34, reazione = Reazione.Pancia }, 7, 0f, 24, new Volo { luce = true, rimbalzi = 1, alMassimo = 2 })
            },
            new Spell
            {
                nome = "Gabbia di specchi", descrizione = "Pareti riflettenti rinchiudono il bersaglio per 2 secondi",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 13, ricarica = 14, cast = 1.3f, raggioMinaccia = 13,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 38, controllo = Controllo.Incatena, controlloPer = 2 }, v =>
                {
                    l.Potere(8);
                    for (int i = 0; i < 6; i++) l.Evoca(l.Attorno(v.posizione, 2.8f, i / 6f), 0.3f, new Bestia { aspetto = AspettoCreatura.Specchi, vita = 0, ferma = true, velocita = 0, durata = 2 });
                })
            },
            new Spell
            {
                nome = "Scambio di riflessi", descrizione = "Ti scambi di posto con una delle tue copie",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, ricarica = 11, preparazione = 0.1f, recupero = 0.05f,
                quando = (io, altro, d, ora) => d < 5,
                effetto = l =>
                {
                    var mie = l.Mie(b => b.aspetto == AspettoCreatura.CopiaDiLuce);
                    Vector3 mio = l.Qui, dove = mie.Count > 0 ? mie[mie.Count - 1].posizione : l.SulFoglio(l.Qui - l.Verso * 7);
                    l.Compare(dove);
                    if (mie.Count > 0) mie[mie.Count - 1].posizione = mio; else l.Evoca(mio, 0.5f, Copia(5));
                    l.Purifica();
                    l.Cura(35);
                }
            },
            new Spell
            {
                nome = "Velo iridato", descrizione = "Sei invisibile per 3 secondi o finché non attacchi",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, ricarica = 16, preparazione = 0.15f,
                effetto = l => { l.Io(Stato.Invisibile, 3); l.Veloce(3); l.CuraNelTempo(45, 3); }
            },
            new Spell
            {
                nome = "Raggio focalizzato", descrizione = "Diventa più forte a ogni rimbalzo",
                genere = Genere.Danno, turno = 4, mira = ModoMira.Direzione, portata = 26, ricarica = 13, cast = 1.5f,
                effetto = l => l.Proiettile(40, 0.4f, new Effetti { danno = 68, reazione = Reazione.Pesante }, volo: new Volo { rimbalzi = 4, cresce = 0.3f, luce = true })
            },
            new Spell
            {
                nome = "Mondo riflesso", descrizione = "L'arena si specchia e le tue copie lanciano spell vere, ma più deboli",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 100, ricarica = 20, cast = 2.2f, preparazione = 0.7f,
                effetto = l =>
                {
                    l.Io(Stato.MondoRiflesso, 8);
                    for (int i = 0; i < 4; i++)
                        l.Evoca(l.SulFoglio(l.Attorno(l.Qui, 2.5f, (i + 0.5f) / 4f)), 0.5f, new Bestia { aspetto = AspettoCreatura.CopiaDiLuce, vita = 40, durata = 8, velocita = 3.5f, portata = 13, ogni = 2.3f, morso = new Effetti { danno = 17, reazione = Reazione.Testa }, mentreMorde = _ => l.Potere(3) });
                }
            },
        };
    }

    /// <summary>Paladino del sole, Luce. Mischia, stelle e costellazioni. Usa l'energia.</summary>
    static class SchedePaladinoDelSole
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Colpo solare", descrizione = "Colpo in mischia che brucia; ogni colpo a segno accende una stella sul campo",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 3, costo = 15, ricarica = 6, raggioMinaccia = 3,
                effetto = l => l.Mischia(3, 130, new Effetti { danno = 40, bruciaAlSecondo = 4, bruciaPer = 3 }, v => l.AccendiStella(v.posizione + l.Gira(90) * 1.8f))
            },
            new Spell
            {
                nome = "Scudo abbagliante", descrizione = "Una carica con lo scudo stordisce per 1 secondo",
                genere = Genere.Controllo, mira = ModoMira.Direzione, portata = 8, costo = 25, ricarica = 12, cast = 1, raggioMinaccia = 7,
                quando = (io, altro, d, ora) => d < 7,
                effetto = l => l.Slancio(8, 0.27f, new Effetti { danno = 30, controllo = Controllo.Stordisce, controlloPer = 1, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Fendente dell'alba", descrizione = "Un arco di luce ampio che colpisce tutti gli avversari davanti a te",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 5, costo = 25, ricarica = 10, cast = 1.3f, raggioMinaccia = 5,
                effetto = l => l.Mischia(5, 150, new Effetti { danno = 80, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Stella cadente", descrizione = "Fa cadere una meteora nel punto scelto e accende una stella",
                genere = Genere.Danno, mira = ModoMira.Punto, portata = 16, costo = 15, ricarica = 7, preparazione = 0.3f,
                effetto = l => l.CadeDallAlto(l.Punto, 2.3f, 0.6f, new Effetti { danno = 50, reazione = Reazione.Pesante }, l.AccendiStella)
            },
            new Spell
            {
                nome = "Costellazione", descrizione = "Quando ci sono almeno tre stelle accese, tutto lo spazio tra loro esplode",
                genere = Genere.Danno, mira = ModoMira.SuDiSe, costo = 15, ricarica = 7, preparazione = 0.45f,
                quando = (io, altro, d, ora) => io.s.stelle >= 3,
                effetto = l => { if (l.EsplodiFigura(68, 16, 1.6f) == 0) { l.Pronta(1); l.Ricarica(10); } else if (l.Autore.s.Ha(Stato.Potenziato, l.Ora)) l.Cura(40); }
            },
            new Spell
            {
                nome = "Volta celeste", descrizione = "L'intera costellazione precipita sull'arena",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 14, costo = 40, ricarica = 45, cast = 2.1f, preparazione = 0.8f, raggioMinaccia = 4.2f, minacciaNelPunto = true,
                effetto = l =>
                {
                    l.Area(l.Punto, 4.2f, new Effetti { danno = 150, reazione = Reazione.Pesante });
                    foreach (Entita s in l.Stelle()) l.CadeDallAlto(s.posizione, 2.6f, 0.5f, new Effetti { danno = 32 });
                    for (int i = 0; i < 3; i++) { Vector3 p = l.Attorno(l.Punto, 3.5f, i / 3f); l.Dopo(0.8f, () => l.AccendiStella(p)); }
                }
            },
            new Spell
            {
                nome = "Martello di mezzogiorno", descrizione = "Un colpo dall'alto che accende due stelle",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 3.4f, costo = 25, ricarica = 11, cast = 1.4f, raggioMinaccia = 3.4f,
                effetto = l => l.Mischia(3.4f, 110, new Effetti { danno = 80, reazione = Reazione.Pesante }, v => { l.AccendiStella(v.posizione + l.Gira(120) * 2); l.AccendiStella(v.posizione + l.Gira(-120) * 2); })
            },
            new Spell
            {
                nome = "Bagliore", descrizione = "Una luce dorata acceca per 1,5 secondi chi ti sta davanti",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 9, costo = 30, ricarica = 14, cast = 1.2f, raggioMinaccia = 9,
                effetto = l => l.Mischia(9, 90, new Effetti { danno = 45, controllo = Controllo.Acceca, controlloPer = 1.5f, reazione = Reazione.Testa })
            },
            new Spell
            {
                nome = "Egida solare", descrizione = "Per 6 secondi ogni colpo parato ti restituisce vita",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 20, ricarica = 16, preparazione = 0.2f,
                effetto = l => { l.Io(Stato.EgidaSolare, 6); l.Scudo(80, 6); }
            },
            new Spell
            {
                nome = "Via Lattea", descrizione = "Una scia di luce ti fa correre più veloce e accende stelle",
                genere = Genere.Terreno, turno = 3, mira = ModoMira.Direzione, portata = 13, costo = 20, ricarica = 13, preparazione = 0.25f,
                effetto = l =>
                {
                    l.Striscia(13, 2.6f, 7, 40, new Suolo { veloceChiLancia = true, dannoAlSecondo = 9 });
                    l.AccendiStella(l.Qui + l.Verso * 4 + l.Gira(90) * 1.5f);
                    l.AccendiStella(l.Qui + l.Verso * 10 - l.Gira(90) * 1.5f);
                }
            },
            new Spell
            {
                nome = "Zodiaco", descrizione = "Per 8 secondi fai più danno, e ogni costellazione completata ti restituisce vita",
                genere = Genere.Potenziamento, turno = 4, mira = ModoMira.SuDiSe, costo = 25, ricarica = 20, cast = 1, preparazione = 0.25f,
                effetto = l => { l.Io(Stato.Potenziato, 8); l.AccendiStella(l.Qui + l.Verso * 2); }
            },
            new Spell
            {
                nome = "Nascita di una stella", descrizione = "Un sole cresce al centro dell'arena, poi esplode",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.5f, preparazione = 0.8f,
                effetto = l =>
                {
                    l.Evoca(l.Centro, 1.5f, new Bestia { aspetto = AspettoCreatura.Sole, vita = 0, ferma = true, velocita = 0, durata = 3.6f });
                    l.Zona(l.Centro, 9, 3.6f, new Suolo { dannoAlSecondo = 26, tira = 2.4f });
                    l.CadeDallAlto(l.Centro, 10.5f, 3.6f, new Effetti { danno = 195, reazione = Reazione.Pesante }, variante: (int)AspettoCreatura.Sole);
                }
            },
        };
    }
}
