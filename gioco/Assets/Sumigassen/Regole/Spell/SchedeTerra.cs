using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Fango, Terra. Impantana e trattiene. Usa l'energia.</summary>
    static class SchedeFango
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Pugno di melma", descrizione = "Ogni colpo aggiunge fango addosso e rallenta, fino a tre volte",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 2.9f, costo = 15, ricarica = 6, raggioMinaccia = 2.9f,
                effetto = l => l.Mischia(2.9f, 130, new Effetti { danno = 50, fango = 1 })
            },
            new Spell
            {
                nome = "Sabbie mobili", descrizione = "Chi resta nella zona affonda e si blocca per 1,5 secondi",
                genere = Genere.Controllo, mira = ModoMira.Punto, portata = 11, costo = 25, ricarica = 12, cast = 1.2f, preparazione = 0.4f,
                effetto = l => l.Zona(l.Punto, 3, 6, new Suolo { rallenta = 0.4f, dannoAlSecondo = 5, dopo = 1.1f, dopoTanto = v => l.Colpisci(v, new Effetti { danno = 25, controllo = Controllo.Radica, controlloPer = 1.5f, fango = 1 }) })
            },
            new Spell
            {
                nome = "Palla d'argilla", descrizione = "Tiro a distanza, più forte contro chi ha già fango addosso",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 22, costo = 15, ricarica = 6,
                effetto = l => l.Proiettile(21, 0.45f, new Effetti { danno = 45, bonus = (io, v, ora) => ora < v.s.fangoFino ? 1.15f + 0.1f * v.s.fango : 1 })
            },
            new Spell
            {
                nome = "Colata", descrizione = "Un'onda di fango respinge; sul terreno bagnato non si può scattare",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 8, costo = 25, ricarica = 12, cast = 1.1f, raggioMinaccia = 8,
                effetto = l =>
                {
                    l.Mischia(8, 60, new Effetti { danno = 30, spinta = 4, fango = 1, controllo = Controllo.Appesantisce, controlloPer = 2.5f });
                    l.Zona(l.Qui + l.Verso * 4.5f, 3.2f, 5, new Suolo { rallenta = 0.2f, stato = Stato.Appesantito });
                }
            },
            new Spell
            {
                nome = "Impacco d'argilla", descrizione = "Recuperi vita e crei un piccolo scudo",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 25, ricarica = 15, preparazione = 0.3f,
                effetto = l => { l.Cura(60); l.Scudo(55, 6); }
            },
            new Spell
            {
                nome = "Palude viva", descrizione = "Il pavimento diventa palude e mani di fango afferrano gli avversari",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 10, costo = 40, ricarica = 45, cast = 2.2f, preparazione = 0.7f,
                effetto = l => l.Zona(l.Punto, 9, 6, new Suolo { dannoAlSecondo = 28, rallenta = 0.35f, dopo = 1.6f, dopoTanto = v => l.Colpisci(v, new Effetti { danno = 32, fango = 1, controllo = Controllo.Radica, controlloPer = 1 }) }, (int)AspettoCreatura.Mano)
            },
            new Spell
            {
                nome = "Bomba di melma", descrizione = "Esplode e ricopre di fango chi è vicino",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Punto, portata = 18, costo = 25, ricarica = 10, cast = 1.4f,
                effetto = l => l.Proiettile(17, 0.5f, new Effetti { danno = 75, fango = 2, reazione = Reazione.Pesante }, volo: new Volo { scoppio = 3, durata = Mathf.Max(0.3f, Vector3.Distance(l.Qui, l.Punto) / 17) })
            },
            new Spell
            {
                nome = "Frusta di fango", descrizione = "Afferra l'avversario e lo tira verso di te",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 12, costo = 30, ricarica = 14, cast = 1.1f, raggioMinaccia = 12,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45, spinta = -12, fango = 1 }, v => l.Dopo(0.27f, () => l.Controlla(v, Controllo.Radica, 0.7f)))
            },
            new Spell
            {
                nome = "Pelle d'argilla", descrizione = "Assorbe i colpi e si rigenera quando sei sul fango",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 17, preparazione = 0.25f,
                effetto = l =>
                {
                    l.Scudo(115, 8);
                    for (int i = 1; i <= 8; i++) l.Dopo(i, () => { if (l.Autore.s.scudo > 0 && l.SulFango(l.Autore)) l.Autore.s.scudo = Mathf.Min(150, l.Autore.s.scudo + 20); });
                }
            },
            new Spell
            {
                nome = "Fossa", descrizione = "Il bersaglio sprofonda fino alla vita: per 3 secondi non salta e non scatta",
                genere = Genere.Controllo, turno = 3, mira = ModoMira.Bersaglio, portata = 10, costo = 30, ricarica = 14, cast = 1.3f, raggioMinaccia = 10,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 50, controllo = Controllo.Appesantisce, controlloPer = 3, rallenta = 0.5f, rallentaPer = 3, fango = 1 })
            },
            new Spell
            {
                nome = "Doppio d'argilla", descrizione = "Una copia di fango combatte con te e ripete i tuoi colpi in mischia",
                genere = Genere.Potenziamento, turno = 4, mira = ModoMira.SuDiSe, costo = 30, ricarica = 22, cast = 1.2f, preparazione = 0.4f,
                effetto = l => l.Evoca(l.Qui + l.Gira(60) * 1.5f, 0.6f, new Bestia { aspetto = AspettoCreatura.DoppioDArgilla, vita = 90, durata = 10, velocita = 5, portata = 2.1f, ogni = 2, morso = new Effetti { danno = 13, fango = 1 } })
            },
            new Spell
            {
                nome = "Colosso di fango", descrizione = "Per 8 secondi diventi un gigante di melma: niente ti ferma e i tuoi pugni valgono doppio",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.5f, preparazione = 0.7f, raggioMinaccia = 5,
                quando = (io, altro, d, ora) => d < 7,
                effetto = l =>
                {
                    l.Area(l.Qui, 5, new Effetti { danno = 80, fango = 2, spinta = 2, reazione = Reazione.Pesante });
                    l.Riuscita();
                    l.Io(Stato.Colosso, 8);
                    l.Io(Stato.Inarrestabile, 8);
                }
            },
        };
    }

    /// <summary>Modellatore, Terra. Trasforma il campo di gioco. Usa il mana.</summary>
    static class SchedeModellatore
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Spuntone", descrizione = "Una punta di roccia esce sotto il bersaglio; chi è in aria la evita",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 17, costo = 15, ricarica = 6, raggioMinaccia = 17,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 50, soloATerra = true })
            },
            new Spell
            {
                nome = "Squarcio", descrizione = "Apre una crepa; chi ci cade resta bloccato per 1,5 secondi",
                genere = Genere.Controllo, mira = ModoMira.Punto, portata = 14, costo = 25, ricarica = 12, cast = 1.2f, raggioMinaccia = 2.2f, minacciaNelPunto = true,
                effetto = l => l.Area(l.Punto, 2.2f, new Effetti { danno = 30, soloATerra = true, controllo = Controllo.Radica, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Macigno", descrizione = "Strappa un blocco dal terreno e lo scaglia",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 22, costo = 25, ricarica = 10, cast = 1.5f,
                effetto = l => l.Proiettile(22, 0.75f, new Effetti { danno = 80, spinta = 2, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Colonna di roccia", descrizione = "Crea un riparo che ferma colpi e persone",
                genere = Genere.Terreno, mira = ModoMira.Punto, portata = 10, costo = 15, ricarica = 10, preparazione = 0.3f,
                quando = (io, altro, d, ora) => d > 6 && d < 14 && io.s.vita < Numeri.Vita * 0.8f,
                effetto = l =>
                {
                    Vector3 dove = Combattimento.Distanza(l.Punto, l.Qui) < 2.5f ? l.Qui + l.Verso * 2.5f : l.Punto;
                    foreach (Combattente v in l.Avversari()) if (Combattimento.Distanza(v.posizione, dove) < 1.8f) { l.Colpisci(v, new Effetti { danno = 25, spinta = 3 }); dove += l.Verso * 1.2f; }
                    l.Muro(dove, 3.2f, 9, solido: true, altezza: 2.6f, aspetto: AspettoCreatura.Colonna);
                    l.Scudo(40, 5);
                }
            },
            new Spell
            {
                nome = "Ridisegna", descrizione = "Cancella ciò che le spell hanno lasciato in un punto e ne recupera la forza; se non c'è nulla, disegna un muro",
                genere = Genere.Difesa, mira = ModoMira.Punto, portata = 14, costo = 10, ricarica = 12, preparazione = 0.25f,
                quando = (io, altro, d, ora) => io.s.vita < Numeri.Vita * 0.75f,
                effetto = l =>
                {
                    int tolte = l.Cancella(l.Punto, 3.5f) + l.Cancella(l.Qui, 2);
                    l.Cura(35 + 25 * Mathf.Min(3, tolte));
                    if (tolte > 0) { l.Ricarica(15); l.Lampo(l.Punto, 3); }
                    else l.Muro(l.SulFoglio(l.Qui + l.Verso * 3), 4, 6, solido: true, altezza: 2.2f, aspetto: AspettoCreatura.Colonna);
                }
            },
            new Spell
            {
                nome = "Montagna", descrizione = "Alza una montagna che travolge gli avversari e resta fino a fine match",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 15, costo = 40, ricarica = 45, cast = 2.3f, preparazione = 0.75f, raggioMinaccia = 3.8f, minacciaNelPunto = true,
                effetto = l =>
                {
                    l.Area(l.Punto, 3.8f, new Effetti { danno = 200, controllo = Controllo.LanciaInAria, controlloPer = 0.8f, reazione = Reazione.Pesante });
                    // La montagna sorge un po' più in là se qualcuno è ancora nel mezzo: nessuno resta murato.
                    l.Dopo(1.1f, () =>
                    {
                        Vector3 p = l.Punto;
                        foreach (Combattente v in l.Avversari()) if (Combattimento.Distanza(v.posizione, p) < 3.2f) p += (p - v.posizione).normalized * 3.2f + l.Verso * 0.5f;
                        if (Combattimento.Distanza(l.Qui, p) < 3.2f) return;
                        l.Muro(l.SulFoglio(p), 3.6f, 180, solido: true, altezza: 4.5f, aspetto: AspettoCreatura.Montagna);
                    });
                }
            },
            new Spell
            {
                nome = "Fila di spuntoni", descrizione = "Una linea di punte corre verso il bersaglio; chi salta la evita",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Direzione, portata = 18, costo = 25, ricarica = 10, cast = 1.1f,
                effetto = l => l.Proiettile(19, 0.85f, new Effetti { danno = 75, soloATerra = true, reazione = Reazione.Pancia }, volo: new Volo { perfora = true, insegue = 25 })
            },
            new Spell
            {
                nome = "Morsa di pietra", descrizione = "Due lastre si chiudono e bloccano per 1,5 secondi",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 13, costo = 30, ricarica = 14, cast = 1.3f, raggioMinaccia = 13,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45, controllo = Controllo.Stordisce, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Terremoto", descrizione = "Ferisce chiunque tocchi terra; chi salta lo evita",
                genere = Genere.Danno, turno = 3, mira = ModoMira.SuDiSe, costo = 30, ricarica = 13, cast = 1.4f, preparazione = 0.8f, raggioMinaccia = 13,
                effetto = l => l.Area(l.Qui, 13, new Effetti { danno = 80, soloATerra = true, rallenta = 0.3f, rallentaPer = 1.5f, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Fortezza", descrizione = "Un anello di mura ti protegge",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 18, preparazione = 0.3f,
                quando = (io, altro, d, ora) => io.s.vita < Numeri.Vita * 0.65f && d > 4,
                effetto = l => { l.Anello(l.Qui, 2.6f, 6, 4.5f, 2.6f, AspettoCreatura.Mura); l.Io(Stato.Indurito, 5); l.Scudo(70, 5); }
            },
            new Spell
            {
                nome = "Isola volante", descrizione = "Stacchi un pezzo di arena e ti sposti lì sopra: per 4 secondi la mischia e ciò che è a terra non ti raggiungono",
                genere = Genere.Difesa, turno = 4, mira = ModoMira.SuDiSe, costo = 30, ricarica = 20, preparazione = 0.3f,
                quando = (io, altro, d, ora) => d < 5 || io.s.vita < Numeri.Vita * 0.4f,
                effetto = l => { l.Io(Stato.InVolo, 4); l.Veloce(4); l.Area(l.Qui, 3, new Effetti { danno = 25, spinta = 4 }); l.Riuscita(); }
            },
            new Spell
            {
                nome = "Nuovo mondo", descrizione = "Ridisegni l'intera arena e travolgi chi si trova in mezzo",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.5f, preparazione = 0.9f,
                effetto = l =>
                {
                    l.Cancella(l.Centro, 30);
                    l.Ripeti(5, 0.9f, i =>
                    {
                        Combattente v = l.Avversario;
                        if (v != null) l.CadeDallAlto(l.SulFoglio(v.posizione + v.passo * 20), 3, 0.75f, new Effetti { danno = 85, reazione = Reazione.Pesante }, variante: (int)AspettoCreatura.Colonna);
                        for (int k = 0; k < 2; k++)
                        {
                            Vector3 p = l.SulFoglio(l.Attorno(l.Centro, 5 + 2 * ((i + k) % 4), (i * 0.37f + k * 0.5f) % 1));
                            l.CadeDallAlto(p, 2.2f, 0.9f, new Effetti { danno = 60, reazione = Reazione.Pesante }, dove =>
                            {
                                foreach (Combattente c in l.Avversari()) if (Combattimento.Distanza(c.posizione, dove) < 2.6f) return;
                                if (Combattimento.Distanza(l.Qui, dove) > 2.6f) l.Muro(dove, 2.6f, 14, solido: true, altezza: 2.4f, aspetto: AspettoCreatura.Colonna);
                            }, (int)AspettoCreatura.Colonna);
                        }
                    });
                }
            },
        };
    }

    /// <summary>Ossidiana, Terra. Guerriero pesante, tra mischia e distanza. Usa l'energia.</summary>
    static class SchedeOssidiana
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Lama nera", descrizione = "Colpo in mischia che lascia una scheggia conficcata nel bersaglio",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 3, costo = 15, ricarica = 6, raggioMinaccia = 3,
                effetto = l => l.Mischia(3, 130, new Effetti { danno = 50, schegge = 1 })
            },
            new Spell
            {
                nome = "Morsa di vetro", descrizione = "Cristalli neri crescono sulle gambe e bloccano per 1,5 secondi",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 10, costo = 25, ricarica = 12, cast = 1.1f, raggioMinaccia = 10,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, schegge = 1, controllo = Controllo.Radica, controlloPer = 1.5f })
            },
            new Spell
            {
                nome = "Ventaglio di schegge", descrizione = "Tre schegge a distanza che restano conficcate",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 18, costo = 15, ricarica = 7,
                effetto = l => l.Proiettile(23, 0.35f, new Effetti { danno = 16, schegge = 1, reazione = Reazione.Testa }, 3, 0.05f, 5)
            },
            new Spell
            {
                nome = "Frantumazione", descrizione = "Spezza la lama in schegge volanti e fa esplodere quelle già conficcate",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 13, costo = 20, ricarica = 9, cast = 1.2f, raggioMinaccia = 13,
                quando = (io, altro, d, ora) => d < 11 && altro.s.schegge >= 2,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 32 }, v => { int n = l.StaccaSchegge(v); if (n > 0) l.Colpisci(v, new Effetti { danno = 15 * n, reazione = Reazione.Pesante }, 1.2f + 0.2f * n); })
            },
            new Spell
            {
                nome = "Armatura nera", descrizione = "Riduce i danni; quando cede esplode in schegge",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 25, ricarica = 16, preparazione = 0.25f,
                effetto = l => { l.Io(Stato.Indurito, 6); l.Scudo(70, 6, rotto: _ => l.Area(l.Qui, 3.8f, new Effetti { danno = 35, schegge = 2 })); }
            },
            new Spell
            {
                nome = "Cattedrale di vetro", descrizione = "Un cerchio di lame enormi si chiude sull'avversario e va in frantumi",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 13, costo = 40, ricarica = 45, cast = 2, preparazione = 0.8f, raggioMinaccia = 3.8f, minacciaNelPunto = true,
                effetto = l => l.Area(l.Punto, 3.8f, new Effetti { danno = 185, schegge = 3, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Lame gemelle", descrizione = "Due spade colpiscono insieme e lasciano due schegge",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 3.2f, costo = 25, ricarica = 10, cast = 1.1f, raggioMinaccia = 3.2f,
                effetto = l => l.Mischia(3.2f, 140, new Effetti { danno = 75, schegge = 2, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Arpione nero", descrizione = "Si conficca nel bersaglio, lo ferma per 1 secondo e ti tira da lui",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Direzione, portata = 15, costo = 30, ricarica = 14, cast = 1,
                effetto = l => l.Proiettile(26, 0.45f, new Effetti { danno = 45, schegge = 1, controllo = Controllo.Radica, controlloPer = 1 }, volo: new Volo { colpito = v => l.Raggiungi(v) })
            },
            new Spell
            {
                nome = "Filo perfetto", descrizione = "I prossimi tre colpi ignorano scudi e armature e fanno più male",
                genere = Genere.Potenziamento, turno = 3, mira = ModoMira.SuDiSe, costo = 20, ricarica = 17, preparazione = 0.2f,
                quando = (io, altro, d, ora) => d < 5,
                effetto = l => { l.FiloPerfetto(3); l.Io(Stato.Potenziato, 5); }
            },
            new Spell
            {
                nome = "Sangue di vetro", descrizione = "Ogni colpo che subisci fa partire delle schegge",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 17, preparazione = 0.2f,
                quando = (io, altro, d, ora) => d < 8,
                effetto = l => { l.Io(Stato.SangueDiVetro, 6); l.Scudo(60, 6); }
            },
            new Spell
            {
                nome = "Giardino di lame", descrizione = "Dal suolo crescono lame che feriscono chi le attraversa",
                genere = Genere.Terreno, turno = 4, mira = ModoMira.Punto, portata = 12, costo = 25, ricarica = 14, cast = 1.3f, preparazione = 0.45f,
                effetto = l => l.Zona(l.Punto, 3.8f, 8, new Suolo { dannoAlSecondo = 20, rallenta = 0.15f, dopo = 1, dopoTanto = v => v.s.schegge = Mathf.Min(Numeri.ScheggeMassime, v.s.schegge + 1) }, (int)AspettoCreatura.Lame)
            },
            new Spell
            {
                nome = "Avatar d'ossidiana", descrizione = "Per 8 secondi hai un'armatura completa, che alla fine esplode",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.2f, preparazione = 0.7f,
                quando = (io, altro, d, ora) => d < 9,
                effetto = l =>
                {
                    l.Io(Stato.Avatar, 8);
                    l.Io(Stato.Inarrestabile, 8);
                    l.Zona(l.Qui, 2.6f, 8, new Suolo { segue = l.Autore, dannoAlSecondo = 14 });
                    l.Dopo(8, () => l.Area(l.Qui, 6, new Effetti { danno = 120, schegge = 3, reazione = Reazione.Pesante }));
                }
            },
        };
    }
}
