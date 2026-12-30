using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Fulmine, Aria. Danno istantaneo a distanza. Usa il mana.</summary>
    static class SchedeFulmine
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Scarica", descrizione = "Colpisce subito il bersaglio e salta su un secondo avversario vicino",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 18, costo = 15, ricarica = 6, preparazione = 0.4f, raggioMinaccia = 18,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 50, reazione = Reazione.Testa }, v => l.Contagia(v, 6, new Effetti { danno = 25 }))
            },
            new Spell
            {
                nome = "Folgore", descrizione = "Stordisce per 1 secondo",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 15, costo = 25, ricarica = 12, cast = 1, raggioMinaccia = 15,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, controllo = Controllo.Stordisce, controlloPer = 1 })
            },
            new Spell
            {
                nome = "Saetta", descrizione = "Un colpo dal cielo, più forte quanto più a lungo lo carichi",
                genere = Genere.Danno, mira = ModoMira.Punto, portata = 20, costo = 25, ricarica = 10, cast = 1.4f, raggioMinaccia = 1.9f, minacciaNelPunto = true,
                effetto = l => l.Area(l.Punto, 1.9f, new Effetti { danno = 80, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Carica statica", descrizione = "Marca il bersaglio, che esplode dopo tre colpi a segno",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 17, costo = 15, ricarica = 9, preparazione = 0.4f, raggioMinaccia = 17,
                quando = (io, altro, d, ora) => d < 14 && !altro.s.Ha(Stato.CaricaStatica, ora),
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 15 }, v => { l.Su(v, Stato.CaricaStatica, 9); v.s.cariche = 3; })
            },
            new Spell
            {
                nome = "Campo elettrico", descrizione = "Chi ti colpisce in mischia prende la scossa e rallenta",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 20, ricarica = 15, preparazione = 0.2f,
                quando = (io, altro, d, ora) => d < 5,
                effetto = l => { l.Io(Stato.CampoElettrico, 6); l.Scudo(60, 6); }
            },
            new Spell
            {
                nome = "Tempesta", descrizione = "Per 4 secondi i fulmini cadono dove punti",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 20, costo = 40, ricarica = 45, cast = 1.8f, preparazione = 0.6f, canale = 4, gira = 200,
                effetto = l => l.Ripeti(9, 0.44f, i =>
                {
                    if (l.Autore.a.azione != l.Spell.id) return;
                    Vector3 d = l.Autore.a.mira - l.Qui;
                    d.y = 0;
                    l.CadeDallAlto(l.SulFoglio(l.Qui + Vector3.ClampMagnitude(d, 20)), 2.1f, 0.42f, new Effetti { danno = 40, reazione = Reazione.Testa });
                })
            },
            new Spell
            {
                nome = "Catena di folgori", descrizione = "Rimbalza tra i bersagli fino a quattro volte; se ce n'è uno solo, ricade su di lui",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 17, costo = 25, ricarica = 10, cast = 1.1f, raggioMinaccia = 17,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 42, reazione = Reazione.Testa }, v => { l.Contagia(v, 7, new Effetti { danno = 35 }); l.Annuncia(v, 0.5f, new Effetti { danno = 35 }, () => true); })
            },
            new Spell
            {
                nome = "Rete elettrica", descrizione = "Una trappola a terra paralizza per 1,5 secondi",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Punto, portata = 14, costo = 30, ricarica = 14, preparazione = 0.35f,
                effetto = l => l.Zona(l.Punto, 2.1f, 12, new Suolo { ritardo = 0.7f, trappola = new Effetti { danno = 45, controllo = Controllo.Stordisce, controlloPer = 1.5f } })
            },
            new Spell
            {
                nome = "Sovraccarico", descrizione = "Le prossime tre spell partono senza carica, ma costano di più",
                genere = Genere.Potenziamento, turno = 3, mira = ModoMira.SuDiSe, costo = 10, ricarica = 20, preparazione = 0.15f, recupero = 0.05f,
                quando = (io, altro, d, ora) => io.a.risorsa > 70 && d < 16,
                effetto = l => { l.Autore.a.sovraccarichi = 3; l.Io(Stato.Potenziato, 5); }
            },
            new Spell
            {
                nome = "Scudo voltaico", descrizione = "Accumula i colpi subiti e li restituisce in una scarica",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 25, ricarica = 16, preparazione = 0.2f,
                quando = (io, altro, d, ora) => d < 7,
                effetto = l => { l.Io(Stato.ScudoVoltaico, 4); l.Scudo(90, 4); }
            },
            new Spell
            {
                nome = "Lancia del tuono", descrizione = "Attraversa l'arena da parte a parte",
                genere = Genere.Danno, turno = 4, mira = ModoMira.Direzione, portata = 32, costo = 30, ricarica = 14, cast = 1.5f, minacciaInLinea = 0.45f,
                effetto = l => l.Linea(32, 0.9f, new Effetti { danno = 90, reazione = Reazione.Pesante }, attraversaMuri: true)
            },
            new Spell
            {
                nome = "Corpo di fulmine", descrizione = "Per 6 secondi ogni tuo colpo fa cadere un fulmine",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2, preparazione = 0.5f, raggioMinaccia = 5,
                quando = (io, altro, d, ora) => d < 12,
                effetto = l =>
                {
                    l.Area(l.Qui, 5, new Effetti { danno = 70, reazione = Reazione.Pesante });
                    l.Riuscita();
                    l.Io(Stato.CorpoDiFulmine, 6);
                    l.Io(Stato.Potenziato, 6);
                    l.Veloce(6);
                    l.Ricarica(60);
                }
            },
        };
    }

    /// <summary>Lama del vento, Aria. Mischia velocissima. Usa l'energia.</summary>
    static class SchedeLamaDelVento
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Taglio d'aria", descrizione = "Tre colpi in sequenza; il terzo lancia una lama a distanza",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 3, costo = 15, ricarica = 6, preparazione = 0.4f, recupero = 0.45f, raggioMinaccia = 3,
                effetto = l =>
                {
                    l.Mischia(3, 120, new Effetti { danno = 14, reazione = Reazione.Testa });
                    l.Dopo(0.18f, () => l.Mischia(3, 120, new Effetti { danno = 14 }));
                    l.Dopo(0.4f, () => l.Proiettile(24, 0.6f, new Effetti { danno = 26 }, volo: new Volo { durata = 0.5f }));
                }
            },
            new Spell
            {
                nome = "Spazzata ascendente", descrizione = "Lancia in aria l'avversario per 1 secondo",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 3.2f, costo = 25, ricarica = 12, cast = 1, raggioMinaccia = 3.2f,
                effetto = l => l.Mischia(3.2f, 130, new Effetti { danno = 30, controllo = Controllo.LanciaInAria, controlloPer = 1, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Parata del vento", descrizione = "Devia il prossimo colpo e risponde con un taglio",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 15, ricarica = 11, preparazione = 0.08f, recupero = 0.1f,
                quando = (io, altro, d, ora) => io.s.minacciaIstanza != 0 || d < 3,
                effetto = l => l.Io(Stato.ParataDelVento, 1.6f)
            },
            new Spell
            {
                nome = "Affondo del falco", descrizione = "Attacco in corsa; se colpisce si può ripetere subito",
                genere = Genere.Danno, mira = ModoMira.Direzione, portata = 9, costo = 15, ricarica = 8, preparazione = 0.4f, raggioMinaccia = 8,
                quando = (io, altro, d, ora) => d < 8,
                effetto = l =>
                {
                    bool prima = l.Ora > l.Autore.ultimoFalco + Tempo.Istanti(3);
                    l.Autore.ultimoFalco = l.Ora;
                    l.Slancio(8.5f, 0.26f, new Effetti { danno = 42, reazione = Reazione.Pancia }, poi: _ => { if (prima) l.Pronta(0.4f); });
                }
            },
            new Spell
            {
                nome = "Respiro profondo", descrizione = "Recuperi vita ed energia se non vieni colpito per 2 secondi",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 0, ricarica = 16, preparazione = 0.2f,
                effetto = l =>
                {
                    uint da = l.Ora;
                    l.Io(Stato.Respira, 2);
                    l.Cura(15);
                    l.Dopo(2, () => { if (l.Autore.ultimoColpoSubito <= da) { l.Cura(100); l.Ricarica(30); } });
                }
            },
            new Spell
            {
                nome = "Mille lame", descrizione = "Una raffica di tagli da ogni direzione, chiusa da un colpo finale",
                genere = Genere.Ultimate, mira = ModoMira.Direzione, portata = 10, costo = 40, ricarica = 45, cast = 1.8f, preparazione = 0.6f, raggioMinaccia = 9,
                effetto = l => l.Slancio(10, 0.3f, new Effetti { danno = 40, controllo = Controllo.Stordisce, controlloPer = 1.3f }, 1.3f, poi: v =>
                {
                    for (int i = 1; i <= 6; i++) { int giro = i; l.Dopo(i * 0.16f, () => { l.Colpisci(v, new Effetti { danno = 17, reazione = giro % 2 == 0 ? Reazione.Testa : Reazione.Pancia }); l.Tratto(l.Attorno(v.posizione, 2, giro * 0.37f), l.Attorno(v.posizione, 2, giro * 0.37f + 0.5f), 0.35f); }); }
                    l.Dopo(1.2f, () => l.Colpisci(v, new Effetti { danno = 62, spinta = 4, reazione = Reazione.Pesante }, 2.5f));
                })
            },
            new Spell
            {
                nome = "Danza dei venti", descrizione = "Una serie di colpi che continua finché vai a segno",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 3, costo = 25, ricarica = 11, cast = 1, recupero = 0.25f, raggioMinaccia = 3,
                effetto = l =>
                {
                    void Passo(int n)
                    {
                        if (!l.Autore.s.PuoAgire(l.Ora) || !l.Mischia(3.2f, 170, new Effetti { danno = 17 + n * 2, reazione = n % 2 == 0 ? Reazione.Testa : Reazione.Pancia }) || n >= 5) return;
                        l.Dopo(0.26f, () => Passo(n + 1));
                    }
                    Passo(0);
                }
            },
            new Spell
            {
                nome = "Raffica contraria", descrizione = "Spinge via l'avversario e interrompe la sua spell",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 8, costo = 30, ricarica = 13, preparazione = 0.4f, raggioMinaccia = 8,
                effetto = l => l.Mischia(8, 60, new Effetti { danno = 45, spinta = 7, interrompe = true, controllo = Controllo.Silenzia, controlloPer = 1, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Lama di ritorno", descrizione = "Colpisce all'andata e di nuovo al ritorno",
                genere = Genere.Danno, turno = 3, mira = ModoMira.Direzione, portata = 13, costo = 25, ricarica = 10, cast = 1,
                effetto = l => l.Proiettile(18, 0.6f, new Effetti { danno = 42 }, volo: new Volo { perfora = true, ritorna = true })
            },
            new Spell
            {
                nome = "Occhio del ciclone", descrizione = "Per 3 secondi il vento devia tutti i proiettili e ti fa correre",
                genere = Genere.Difesa, turno = 3, mira = ModoMira.SuDiSe, costo = 20, ricarica = 14, preparazione = 0.15f,
                quando = (io, altro, d, ora) => d > 5,
                effetto = l => { l.Io(Stato.Deviazione, 3); l.Io(Stato.Indurito, 3); l.Veloce(3); }
            },
            new Spell
            {
                nome = "Taglio silenzioso", descrizione = "Un solo colpo, più forte contro chi è già ferito",
                genere = Genere.Danno, turno = 4, mira = ModoMira.Bersaglio, portata = 3.6f, costo = 30, ricarica = 14, cast = 1.5f, raggioMinaccia = 3.6f,
                effetto = l => l.Mischia(3.6f, 110, new Effetti { danno = 82, bonus = (io, v, ora) => 1 + 0.6f * (1 - v.s.vita / v.VitaMassima), reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Tempesta di spade", descrizione = "Per 6 secondi decine di lame d'aria seguono ogni tuo movimento",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2, preparazione = 0.6f,
                quando = (io, altro, d, ora) => d < 5,
                effetto = l => { l.Io(Stato.TempestaDiSpade, 6); l.Veloce(6); l.Zona(l.Qui, 3.3f, 6, new Suolo { segue = l.Autore, dannoAlSecondo = 64 }); }
            },
        };
    }

    /// <summary>Vuoto, Aria. Soffoca e silenzia chi lancia spell. Usa il mana.</summary>
    static class SchedeVuoto
    {
        public static Spell[] Tutte() => new[]
        {
            new Spell
            {
                nome = "Implosione", descrizione = "L'aria attorno al bersaglio collassa",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 16, costo = 15, ricarica = 6, raggioMinaccia = 16,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 50 })
            },
            new Spell
            {
                nome = "Senza fiato", descrizione = "Per 2 secondi l'avversario non può lanciare incantesimi, ma può colpire in mischia",
                genere = Genere.Controllo, mira = ModoMira.Bersaglio, portata = 14, costo = 25, ricarica = 12, cast = 1, raggioMinaccia = 14,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 30, controllo = Controllo.Silenzia, controlloPer = 2 })
            },
            new Spell
            {
                nome = "Strappo", descrizione = "Ferisce e porta via un po' di mana o energia",
                genere = Genere.Danno, mira = ModoMira.Bersaglio, portata = 13, costo = 15, ricarica = 8, raggioMinaccia = 13,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45, rubaRisorsa = 18, reazione = Reazione.Testa })
            },
            new Spell
            {
                nome = "Zona senz'aria", descrizione = "Più a lungo ci resti, più vita perdi; dentro le cure valgono meno",
                genere = Genere.Terreno, mira = ModoMira.Punto, portata = 13, costo = 20, ricarica = 11, cast = 1, preparazione = 0.4f,
                effetto = l => l.Zona(l.Punto, 3.4f, 7, new Suolo { dannoAlSecondo = 11, cresce = 7, cureDeboli = true })
            },
            new Spell
            {
                nome = "Decompressione", descrizione = "Cancella i proiettili in arrivo e toglie un vantaggio all'avversario",
                genere = Genere.Difesa, mira = ModoMira.SuDiSe, costo = 20, ricarica = 12, preparazione = 0.12f, recupero = 0.1f,
                quando = (io, altro, d, ora) => altro.s.scudo > 20 || altro.s.Ha(Stato.Potenziato, ora) || io.s.vita < Numeri.Vita * 0.6f,
                effetto = l =>
                {
                    int quanti = l.CancellaProiettili(10);
                    foreach (Combattente v in l.Avversari()) if (Combattimento.Distanza(v.posizione, l.Qui) < 14) l.ToglieVantaggio(v);
                    l.Scudo(55 + 20 * quanti, 4);
                }
            },
            new Spell
            {
                nome = "Orizzonte vuoto", descrizione = "Una sfera risucchia e silenzia tutti gli avversari, poi implode",
                genere = Genere.Ultimate, mira = ModoMira.Punto, portata = 14, costo = 40, ricarica = 45, cast = 2.1f, preparazione = 0.6f,
                effetto = l =>
                {
                    l.Zona(l.Punto, 6.5f, 1.5f, new Suolo { tira = 4.6f, stato = Stato.Silenziato, rallenta = 0.3f }, (int)AspettoCreatura.Globo);
                    l.CadeDallAlto(l.Punto, 4, 1.45f, new Effetti { danno = 200, reazione = Reazione.Pesante }, variante: (int)AspettoCreatura.Globo);
                }
            },
            new Spell
            {
                nome = "Colpo sordo", descrizione = "Fa molto più male a chi è silenziato",
                genere = Genere.Danno, turno = 2, mira = ModoMira.Bersaglio, portata = 11, costo = 25, ricarica = 10, cast = 1.2f, raggioMinaccia = 11,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 68, bonus = (io, v, ora) => v.s.SenzaSpell(ora) ? 1.6f : 1, reazione = Reazione.Pesante })
            },
            new Spell
            {
                nome = "Vuoto pneumatico", descrizione = "Attira gli avversari e li tiene sospesi per 1 secondo",
                genere = Genere.Controllo, turno = 2, mira = ModoMira.Bersaglio, portata = 13, costo = 30, ricarica = 14, cast = 1.3f, raggioMinaccia = 13,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 45, spinta = -7 }, v => l.Dopo(0.27f, () => l.Controlla(v, Controllo.Sospende, 1)))
            },
            new Spell
            {
                nome = "Furto del respiro", descrizione = "Toglie vita al bersaglio e la dà a te",
                genere = Genere.Danno, turno = 3, mira = ModoMira.Bersaglio, portata = 12, costo = 25, ricarica = 12, cast = 1.2f, raggioMinaccia = 12,
                effetto = l => l.ColpisciBersaglio(new Effetti { danno = 60, rubaVita = 0.75f })
            },
            new Spell
            {
                nome = "Eco spenta", descrizione = "Annulla la spell in preparazione e la blocca per 5 secondi",
                genere = Genere.Controllo, turno = 3, mira = ModoMira.Bersaglio, portata = 18, costo = 15, ricarica = 11, preparazione = 0.1f, recupero = 0.1f,
                quando = (io, altro, d, ora) => altro.a.StaCastando(ora) && altro.a.impatto > ora + 9,
                effetto = l =>
                {
                    Combattente v = l.Bersaglio;
                    if (v == null || v.a.azione <= 0 || v.azioneRisolta == v.a.inizio) return;
                    int posto = v.a.posto;
                    l.Interrompi(v);
                    v.a.ImpostaPronta(posto, System.Math.Max(v.a.Pronta(posto), l.Ora + Tempo.Istanti(5)));
                    l.Colpisci(v, new Effetti { danno = 30, interrompe = true, controllo = Controllo.Silenzia, controlloPer = 0.8f });
                    l.Lampo(v.posizione, 1.5f);
                    l.Riuscita();
                }
            },
            new Spell
            {
                nome = "Campana di vuoto", descrizione = "Dentro la cupola nessuno può lanciare spell, nemmeno tu",
                genere = Genere.Terreno, turno = 4, mira = ModoMira.Punto, portata = 12, costo = 25, ricarica = 17, cast = 1.4f, preparazione = 0.45f,
                effetto = l => l.Zona(l.Punto, 4.6f, 6, new Suolo { stato = Stato.Silenziato, ancheChiLancia = true, dannoAlSecondo = 14 }, (int)AspettoCreatura.Globo)
            },
            new Spell
            {
                nome = "Collasso", descrizione = "Per 6 secondi l'arena resta senz'aria: gli avversari perdono vita e colpiscono solo in mischia",
                genere = Genere.Ultimate, superiore = true, turno = 4, mira = ModoMira.SuDiSe, costo = 40, ricarica = 45, cast = 2.5f, preparazione = 0.8f,
                effetto = l => l.Zona(l.Centro, 24, 6, new Suolo { ovunque = true, stato = Stato.Silenziato, dannoAlSecondo = 38 })
            },
        };
    }
}
