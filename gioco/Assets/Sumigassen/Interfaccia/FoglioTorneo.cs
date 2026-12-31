using System;
using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// Il torneo tra un incontro e l'altro: a sinistra il tabellone, a destra ciò che si può fare adesso.
    /// Prepara solo richieste: il server le controlla all'inizio del turno.
    /// </summary>
    public class FoglioTorneo : VisualElement
    {
        // Da soli sono cinque colonne, a squadre quattro più larghe: gli ottavi non ci sono.
        float Colonna => squadre ? 290f : 232f;
        bool squadre;
        const float Alto = 846f, Cima = 150f, Sinistra = 60f;

        readonly Label titolo, tempo, sotto;
        readonly VisualElement linee, destra;
        readonly Button[] posti = new Button[Tabellone.Partecipanti];
        readonly Button[] incontri = new Button[Tabellone.Incontri];
        readonly Action<int> guarda;
        readonly Action scegliSpell, esci;
        string ultima = "";

        public FoglioTorneo(Action<int> guarda, Action scegliSpell, Action esci)
        {
            this.guarda = guarda;
            this.scegliSpell = scegliSpell;
            this.esci = esci;
            AddToClassList("menu-foglio");
            titolo = this.Dentro(new Label(), "torneo-titolo");
            sotto = this.Dentro(new Label(), "torneo-sotto");
            tempo = this.Dentro(new Label(), "torneo-tempo");
            linee = this.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "menu-macchia");
            linee.generateVisualContent += Disegna;

            for (int i = 0; i < posti.Length; i++)
            {
                posti[i] = this.Dentro(Pezzi.Bottone("", () => { }), "torneo-nome");
                posti[i].pickingMode = PickingMode.Ignore;
            }
            for (int i = 0; i < incontri.Length; i++)
            {
                int quale = i, turno = Tabellone.TurnoDi(i);
                incontri[i] = this.Dentro(Pezzi.Bottone("", () => this.guarda(quale - Tabellone.PrimoIncontro(turno) + 1)), "torneo-nome");
            }
            destra = this.Dentro(new VisualElement(), "torneo-destra");
            Disponi();
        }

        // Mette le caselle al loro posto: cambia solo passando da un torneo da soli a uno a squadre.
        void Disponi()
        {
            void Metti(Button b, int turno, int riga, bool si)
            {
                Vector2 p = Dove(turno, riga);
                float mezza = squadre ? 38f : 19f;
                b.style.left = p.x;
                b.style.top = p.y - mezza;
                b.EnableInClassList("squadra", squadre);
                b.Mostra(si);
            }
            for (int i = 0; i < posti.Length; i++) Metti(posti[i], squadre ? 1 : 0, squadre ? i / 2 : i, !squadre || i % 2 == 0);
            for (int i = 0; i < incontri.Length; i++) { int turno = Tabellone.TurnoDi(i); Metti(incontri[i], turno, i - Tabellone.PrimoIncontro(turno), !squadre || turno > 1); }
            linee.MarkDirtyRepaint();
        }

        // La posizione di una casella: turno zero sono i sedici nomi di partenza. A squadre gli otto nomi stanno al posto degli ottavi.
        Vector2 Dove(int turno, int riga)
        {
            float passo = Alto / (Tabellone.Partecipanti >> turno);
            return new Vector2(Sinistra + (squadre ? turno - 1 : turno) * Colonna, Cima + passo * (riga + 0.5f));
        }

        void Disegna(MeshGenerationContext c)
        {
            Painter2D p = c.painter2D;
            TorneoInRete t = TorneoInRete.Attuale;
            for (int turno = squadre ? 2 : 1; turno <= Tabellone.Turni; turno++)
                for (int k = 0; k < Tabellone.QuantiIncontri(turno); k++)
                    for (int v = 0; v < 2; v++)
                    {
                        int i = Tabellone.PrimoIncontro(turno) + k;
                        Vector2 da = Dove(turno - 1, k * 2 + v), a = Dove(turno, k);
                        da.x += Colonna - 34f;
                        bool passato = false;
                        if (t != null && t.Stato.tabellone.Giocato(i)) { (int su, int giu) = t.Stato.tabellone.Sfidanti(i); passato = t.Stato.tabellone.Vincitore(i) == (v == 0 ? su : giu); }
                        p.BeginPath();
                        p.MoveTo(da);
                        p.LineTo(new Vector2(da.x + 12f, da.y));
                        p.LineTo(new Vector2(da.x + 12f, a.y));
                        p.LineTo(new Vector2(a.x - 4f, a.y));
                        p.strokeColor = passato ? Tavolozza.China : Tavolozza.Grigio;
                        p.lineWidth = passato ? 5f : 3f;
                        p.lineJoin = LineJoin.Round;
                        p.Stroke();
                    }
        }

        // ---------- aggiornamento ----------

        public void Aggiorna(TorneoInRete t, PersonaggioInRete io, string codice, uint ora)
        {
            StatoTorneo s = t.Stato;
            if (squadre != t.ASquadre) { squadre = t.ASquadre; Disponi(); }
            int mio = t.LineaDi(io), uscito = mio < 0 ? 0 : s.tabellone.UscitoAl(mio);
            float mancano = Tempo.Mancano(s.fine, ora);
            titolo.Scrivi(t.Fase switch
            {
                FaseTorneo.Iscrizione => squadre ? $"Torneo {t.Taglia} contro {t.Taglia}" : "Torneo da sedici",
                FaseTorneo.Scelta => "Scegli con chi giocare",
                FaseTorneo.Pausa => "Tra poco: " + Tabellone.NomeTurno(s.turno + 1).ToLowerInvariant(),
                FaseTorneo.Finito => "Il torneo è finito",
                _ => Tabellone.NomeTurno(s.turno)
            });
            sotto.Scrivi(t.Fase switch
            {
                FaseTorneo.Iscrizione when squadre => "Otto squadre, tre turni a eliminazione diretta. I posti vuoti vanno al computer.",
                FaseTorneo.Iscrizione => "Quattro turni a eliminazione diretta. I posti vuoti vanno al computer.",
                FaseTorneo.Turno => "La pausa parte quando finisce l'ultimo incontro. Clicca un incontro in corso per guardarlo.",
                FaseTorneo.Pausa => "Allo scadere si parte con le scelte fatte fino a quel momento.",
                _ => ""
            });
            tempo.Scrivi(t.Fase is FaseTorneo.Pausa or FaseTorneo.Scelta ? $"{Mathf.CeilToInt(mancano) / 60}:{Mathf.CeilToInt(mancano) % 60:00}" : "");
            tempo.EnableInClassList("fretta", mancano <= 10f);

            for (int i = 0; i < posti.Length; i++) Casella(posti[i], t, i, mio, s.tabellone.UscitoAl(i) == 1, false);
            for (int i = 0; i < incontri.Length; i++)
            {
                int turno = Tabellone.TurnoDi(i), v = s.tabellone.Vincitore(i);
                IncontroInRete vivo = t.Fase == FaseTorneo.Turno && turno == s.turno ? IncontroInRete.Trova(i - Tabellone.PrimoIncontro(turno) + 1) : null;
                bool inCorso = vivo != null && vivo.Fase is Fase.InCorso or Fase.ContoAllaRovescia;
                if (inCorso) { incontri[i].Scrivi("Guarda"); incontri[i].EnableInClassList("vivo", true); incontri[i].EnableInClassList("mio", false); incontri[i].EnableInClassList("perso", false); }
                else Casella(incontri[i], t, v, mio, v >= 0 && s.tabellone.UscitoAl(v) == turno + 1, false);
                incontri[i].pickingMode = inCorso ? PickingMode.Position : PickingMode.Ignore;
            }

            // Il pannello si ricostruisce solo quando cambia qualcosa: altrimenti i pulsanti non si potrebbero cliccare.
            string chiave = $"{s.taglia} {s.fase} {s.turno} {s.tabellone.giocati} {s.tabellone.sotto} {io.CamminoScelto.Codice} {io.CamminoConfermato.Codice} {Chi()} {s.capo} {mio} {s.vintoBene} {Premi()} {AmiciInLinea()}";
            if (chiave == ultima) return;
            ultima = chiave;
            linee.MarkDirtyRepaint();
            destra.Clear();
            if (t.Fase is FaseTorneo.Iscrizione or FaseTorneo.Scelta) premi.Clear();
            if (t.Fase == FaseTorneo.Iscrizione) Iscrizione(t, io, codice);
            else if (t.Fase == FaseTorneo.Finito) Finito(t, io, mio);
            else if (uscito != 0) Eliminato(uscito);
            else InGara(t, io, mio);
            var piede = destra.Dentro(new VisualElement(), "torneo-piede");
            Bottone(piede, "Esci dal torneo", esci, chiaro: true);
        }

        // Chi c'è e con chi sta: durante le iscrizioni cambia senza che cambi altro.
        static string Chi()
        {
            string t = "";
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) t += p.Numero + "." + p.Squadra + ",";
            return t;
        }

        static void Casella(Button b, TorneoInRete t, int posto, int mio, bool perso, bool vivo)
        {
            if (t.ASquadre)
            {
                bool classi = t.Fase is not (FaseTorneo.Iscrizione or FaseTorneo.Scelta);
                b.Scrivi(string.Join("\n", t.Linea(posto).ConvertAll(x => classi ? $"{x.Nome} <size=12>{Schede.NomeDi(x.Sottoclasse)}</size>" : x.Nome)));
                b.EnableInClassList("mio", posto >= 0 && posto == mio);
                b.EnableInClassList("perso", perso);
                b.EnableInClassList("vivo", vivo);
                return;
            }
            PersonaggioInRete p = t.PersonaggioAl(posto);
            bool conClasse = p != null && t.Fase is not (FaseTorneo.Iscrizione or FaseTorneo.Scelta);
            b.Scrivi(p == null ? "" : conClasse ? $"{p.Nome}\n<size=13>{Schede.NomeDi(p.Sottoclasse)}</size>" : p.Nome);
            b.EnableInClassList("mio", posto >= 0 && posto == mio);
            b.EnableInClassList("perso", perso);
            b.EnableInClassList("vivo", vivo);
        }

        // ---------- il pannello di destra ----------

        Button Bottone(VisualElement dove, string testo, Action quando, bool chiaro = false)
        {
            var b = dove.Dentro(Pezzi.Bottone(testo, quando), "menu-bottone");
            if (chiaro) b.AddToClassList("chiaro");
            return b;
        }

        void Testo(string testo, string classe = "menu-nota") => destra.Dentro(new Label(testo), classe);

        void Iscrizione(TorneoInRete t, PersonaggioInRete io, string codice)
        {
            bool comando = io.Numero == t.Stato.capo;
            int inTutto = Tabellone.Posti(t.Taglia);
            Testo("Codice da dare agli amici", "menu-etichetta");
            Testo(CodiceStanza.Mostra(codice), "codice-grande");
            int umani = 0;
            foreach (PersonaggioInRete _ in PersonaggioInRete.Tutti) umani++;
            Testo($"Siete in {umani} su {inTutto}", "torneo-sezione");
            if (!t.ASquadre) foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) Testo(p.Nome, "torneo-iscritto");
            else
            {
                for (int q = 1; q <= Tabellone.Squadre; q++)
                {
                    var suoi = new List<string>();
                    foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (p.Squadra == q) suoi.Add(p == io ? $"<b>{p.Nome} (tu)</b>" : p.Nome);
                    if (suoi.Count > 0) Testo($"Squadra {q}:  {string.Join(", ", suoi)}", "torneo-iscritto");
                }
                Bottone(destra, "Cambia squadra", () => AvvioSessione.Attuale.Ordina(Ordine.CambiaSquadra), chiaro: true).AddToClassList("piccolo");
            }
            Invita();
            Testo(comando ? $"Se cominci ora, {inTutto - umani} posti vanno al computer." : "Comincia chi ha aperto il torneo.");
            if (comando) Bottone(destra, "Comincia il torneo", () => AvvioSessione.Attuale.Ordina(Ordine.CominciaTorneo));
        }

        // I premi del torneo arrivano quando si esce o si vince, e una seconda volta alla fine se si è stati i migliori in qualcosa.
        readonly List<Anagrafe.Premio> premi = new();

        int Premi()
        {
            Anagrafe a = Anagrafe.Attuale;
            if (a == null || a.Premi.Count == 0) return premi.Count;
            premi.AddRange(a.Premi);
            a.Premi.Clear();
            return premi.Count;
        }

        static string AmiciInLinea()
        {
            string t = "";
            if (TorneoInRete.Attuale.Fase == FaseTorneo.Iscrizione && Anagrafe.Attuale?.Io != null) foreach (Anagrafe.Amico x in Anagrafe.Attuale.Ultime.amici) if (x.inLinea) t += x.id;
            return t;
        }

        void MostraPremi()
        {
            if (premi.Count == 0) { Anagrafe.Attuale?.AspettaPremi(); return; }
            foreach (Anagrafe.Premio p in premi) destra.Add(new RigaPremi(p));
        }

        void Invita()
        {
            if (AmiciInLinea().Length == 0) return;
            Testo("Amici in linea", "menu-etichetta");
            foreach (Anagrafe.Amico x in Anagrafe.Attuale.Ultime.amici)
            {
                if (!x.inLinea) continue;
                string id = x.id;
                Button b = null;
                b = Bottone(destra, "Invita " + x.nome, () => { Anagrafe.Attuale.Invita(id); b.SetEnabled(false); }, chiaro: true);
                b.AddToClassList("piccolo");
            }
        }

        void Eliminato(int turno)
        {
            MostraPremi();
            Testo(squadre ? turno switch { 2 => "La tua squadra è uscita ai quarti", 3 => "La tua squadra è uscita in semifinale", _ => "Avete perso la finale" } : turno switch { 1 => "Sei uscito agli ottavi", 2 => "Sei uscito ai quarti", 3 => "Sei uscito in semifinale", _ => "Hai perso la finale" }, "torneo-sezione");
            Testo("Puoi guardare gli incontri in corso: cliccane uno nel tabellone. Oppure esci e comincia un altro torneo.");
        }

        void Finito(TorneoInRete t, PersonaggioInRete io, int mio)
        {
            int campione = t.Stato.tabellone.Campione;
            List<PersonaggioInRete> loro = t.Linea(campione);
            if (squadre)
            {
                Testo(campione == mio ? "Avete vinto il torneo" : "Il torneo va a", "torneo-campione");
                Testo(string.Join("\n", loro.ConvertAll(p => $"{p.Nome} · {Schede.NomeDi(p.Sottoclasse)}")), "torneo-sezione");
            }
            else
            {
                Testo(campione == mio ? "Hai vinto il torneo" : $"Vince {(loro.Count > 0 ? loro[0].Nome : "")}", "torneo-campione");
                if (loro.Count > 0) Testo(Schede.NomeDi(loro[0].Sottoclasse), "torneo-sezione");
            }
            if (campione != mio && mio >= 0) Testo(t.Stato.tabellone.UscitoAl(mio) == 4 ? "Sei arrivato in finale." : $"Sei uscito in: {Tabellone.NomeTurno(t.Stato.tabellone.UscitoAl(mio)).ToLowerInvariant()}.");
            MostraPremi();
            if (io.Numero == t.Stato.capo) Bottone(destra, "Un altro torneo", () => AvvioSessione.Attuale.Ordina(Ordine.CominciaTorneo));
        }

        void InGara(TorneoInRete t, PersonaggioInRete io, int mio)
        {
            StatoTorneo s = t.Stato;
            if (t.Fase == FaseTorneo.Scelta)
            {
                Testo("Tre spell di base e un'ultimate", "torneo-sezione");
                Testo("L'arena si scopre solo quando tutti hanno scelto.");
                Bottone(destra, "Scegli personaggio e spell", scegliSpell);
                return;
            }
            // Durante un turno chi ha già vinto prepara il successivo.
            int turno = s.turno + 1;
            if (turno > Tabellone.Turni) { Testo("Aspettiamo la fine dell'incontro.", "torneo-sezione"); return; }

            List<int> avversari = s.tabellone.ProssimiAvversari(mio, turno);
            Testo(squadre ? avversari.Count == 1 ? "La prossima squadra" : "La prossima squadra sarà una di queste" : avversari.Count == 1 ? "Il prossimo avversario" : "Il prossimo avversario sarà uno di questi", "menu-etichetta");
            foreach (int a in avversari) Testo(string.Join(squadre ? ",  " : "", t.Linea(a).ConvertAll(p => squadre ? $"{p.Nome} <size=18>{Schede.NomeDi(p.Sottoclasse)}</size>" : $"{p.Nome} · {Schede.NomeDi(p.Sottoclasse)}")), squadre ? "torneo-iscritto" : "torneo-sezione");

            bool bene = (s.vintoBene >> t.PostoDi(io) & 1) != 0;
            turno = t.Crescita(turno);
            if (bene && turno < 4) Testo("Hai vinto bene: puoi scegliere anche tra le spell del turno dopo.", "torneo-bene");

            Cammino fatto = io.CamminoConfermato, voluto = RegoleTorneo.Ripulisci(io.CamminoScelto, fatto, turno);
            if (turno == 2)
            {
                Testo("Un talento: apre una strada e chiude le altre", "menu-etichetta");
                var riga = destra.Dentro(new VisualElement(), "torneo-talenti");
                for (int i = 0; i < 3; i++) { int quale = i + 1; Talento(riga, RegoleTorneo.Strade[i].nome, RegoleTorneo.Strade[i].effetto, voluto.strada == quale, () => Cambia(io, c => { c.strada = quale; return c; })); }
                Testo("Ultimate superiore", "menu-etichetta");
                var due = destra.Dentro(new VisualElement(), "torneo-talenti");
                Talento(due, "Aspetta la finale", squadre ? "Prima della finale riceverai un potenziamento a scelta" : "In semifinale avrai una spell in più e prima della finale un potenziamento", !voluto.anticipo, () => { Cambia(io, c => { c.anticipo = false; return c; }); Ultimate(io, false); });
                Talento(due, "Prendila adesso", squadre ? "Subito più potenza, ma rinunci al potenziamento finale" : "Subito più potenza, ma salti la spell della semifinale e il potenziamento finale", voluto.anticipo, () => { Cambia(io, c => { c.anticipo = true; return c; }); Ultimate(io, true); });
            }
            // A squadre il secondo talento e il potenziamento arrivano insieme, prima della finale.
            if (turno == 3 || turno == 4 && squadre)
            {
                Testo("Avanti sulla tua strada", "menu-etichetta");
                var riga = destra.Dentro(new VisualElement(), "torneo-talenti");
                Talento[] passi = RegoleTorneo.Passi[Mathf.Max(0, voluto.strada - 1)];
                for (int i = 0; i < 2; i++) { int quale = i + 1; Talento(riga, passi[i].nome, passi[i].effetto, voluto.passo == quale, () => Cambia(io, c => { c.passo = quale; return c; })); }
            }
            if (turno == 4 && voluto.anticipo) Testo(squadre ? "Hai già l'ultimate superiore: niente potenziamento finale." : "Hai già l'ultimate superiore: in finale recuperi la spell saltata, ma niente potenziamento.");
            else if (turno == 4)
            {
                Testo("Il potenziamento finale: uno solo", "menu-etichetta");
                (string nome, string effetto) = RegoleTorneo.SenzaDebolezza(io.Sottoclasse);
                var su = destra.Dentro(new VisualElement(), "torneo-talenti");
                Finale(su, io, voluto, Potenziamento.UltimateSuperiore, "Ultimate superiore", "Si aggiunge alle ultimate che puoi scegliere");
                Finale(su, io, voluto, Potenziamento.SenzaDebolezza, nome, effetto + ". Annulla lo svantaggio del 15%");
                var giu = destra.Dentro(new VisualElement(), "torneo-talenti");
                Finale(giu, io, voluto, Potenziamento.Danno, "Inchiostro denso", "Fai l'8% di danno in più");
                Finale(giu, io, voluto, Potenziamento.Vita, "Foglio robusto", "Hai il 10% di vita in più");
            }

            Bottone(destra, $"Scegli le spell: {RegoleTorneo.NormaliConcesse(turno, voluto)} e l'ultimate", scegliSpell);
        }

        void Finale(VisualElement dove, PersonaggioInRete io, Cammino voluto, Potenziamento quale, string nome, string effetto) =>
            Talento(dove, nome, effetto, voluto.Finale == quale, () => { Cambia(io, c => { c.finale = (int)quale; return c; }); Ultimate(io, quale == Potenziamento.UltimateSuperiore); });

        // Chi prende o lascia l'ultimate superiore se la ritrova già al suo posto, senza doverla cercare tra le spell.
        static void Ultimate(PersonaggioInRete io, bool superiore)
        {
            foreach (Spell s in Schede.Di(io.Sottoclasse))
                if (s.Ultimate && s.superiore == superiore) io.Scelta = new Scelta(io.Sottoclasse, (io.Scelta.sottoclasse == io.Sottoclasse ? io.Scelta.set : io.Set).Con(SetSpell.Posti, s.id));
        }

        static void Cambia(PersonaggioInRete io, Func<Cammino, Cammino> come) => io.CamminoScelto = come(io.CamminoScelto);

        static void Talento(VisualElement dove, string nome, string effetto, bool preso, Action quando)
        {
            var b = dove.Dentro(Pezzi.Bottone("", quando), "talento");
            b.EnableInClassList("preso", preso);
            b.Dentro(new Label(nome) { pickingMode = PickingMode.Ignore }, "talento-nome");
            b.Dentro(new Label(effetto) { pickingMode = PickingMode.Ignore }, "talento-effetto");
        }
    }
}
