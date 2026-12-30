using System;
using UnityEngine;

namespace Sumi.Regole
{
    // Ciò che resta addosso: controlli, rallentamenti, danni nel tempo, maledizioni.
    public sealed partial class Combattimento
    {
        internal void Controlla(Combattente autore, Combattente v, Controllo tipo, float durata)
        {
            if (v.s.Inarrestabile(Ora) || Ora < v.s.bozzoloFino) return;
            // Con i piedi nella propria lava calda il gelo non attecchisce.
            if (tipo == Controllo.Congela && SullaPropriaLava(v)) return;


            if (Ora > v.ultimoControllo + Tempo.Istanti(Numeri.MemoriaControlli)) v.controlliDiFila = 0;
            v.controlliDiFila++;
            if (v.controlliDiFila > 2) return;
            if (v.controlliDiFila == 2) durata /= 2f;
            durata *= 1f - v.doti.controllo;
            bool blocca = tipo is Controllo.Radica or Controllo.Congela or Controllo.Stordisce or Controllo.LanciaInAria or Controllo.Sospende or Controllo.Terrorizza or Controllo.Burattino;
            if (blocca) durata = Mathf.Min(durata, Numeri.BloccoMassimo);

            uint fino = Ora + Tempo.Istanti(durata);
            v.ultimoControllo = fino;
            AzzeraSerie(v);

            void Segna(Stato s) => v.s.stati[s] = Max(v.s.stati[s], fino);
            switch (tipo)
            {
                case Controllo.Radica: v.s.radicatoFino = fino; return;
                case Controllo.Appesantisce: Segna(Stato.Appesantito); return;
                case Controllo.Inverte: Segna(Stato.Invertito); return;
                case Controllo.Distorce: Segna(Stato.Distorto); return;
                case Controllo.Acceca: Segna(Stato.Accecato); return;
                case Controllo.Incatena:
                    Segna(Stato.Incatenato);
                    v.s.catena = v.posizione;
                    v.s.catenaLunga = Numeri.CatenaLunga;
                    return;
                case Controllo.Silenzia:
                    Segna(Stato.Silenziato);
                    if (v.a.azione <= 0) return;
                    break;
                case Controllo.Congela: v.s.congelatoFino = fino; break;
                case Controllo.Stordisce: v.s.storditoFino = fino; break;
                case Controllo.Sospende: Segna(Stato.Sospeso); break;
                case Controllo.Terrorizza: Segna(Stato.Terrorizzato); v.burattinaio = autore; break;
                case Controllo.Burattino: Segna(Stato.Burattino); v.burattinaio = autore; break;
                case Controllo.LanciaInAria:
                    v.s.inAriaFino = fino;
                    // Metà del tempo per salire, metà per scendere: la gravità fa il resto.
                    v.s.spinta = Vector3.up * 6f;
                    v.s.spintaFino = Ora + Tempo.Istanti(durata * 0.35f);
                    break;
            }
            Interrompi(v);
        }

        internal void Rallenta(Combattente v, float quanto, float durata, bool somma)
        {
            float attuale = Ora < v.s.rallentatoFino ? v.s.rallentamento : 0f;
            v.s.rallentamento = somma ? Mathf.Min(0.6f, attuale + quanto) : Mathf.Max(attuale, quanto);
            v.s.rallentatoFino = Max(v.s.rallentatoFino, Ora + Tempo.Istanti(durata));
        }

        internal void Infanga(Combattente v, int strati)
        {
            v.s.fango = Mathf.Min(3, (Ora < v.s.fangoFino ? v.s.fango : 0) + strati);
            v.s.fangoFino = Ora + Tempo.Istanti(Numeri.DurataFango);
        }

        void ColpoGelido(Combattente autore, Combattente v)
        {
            autore.colpiGelidi++;
            Rallenta(v, 0.15f, 2.5f, true);
            if (autore.colpiGelidi < 4) return;
            autore.colpiGelidi = 0;
            Controlla(autore, v, Controllo.Congela, 1f);
        }

        // La carica statica scoppia al terzo colpo a segno dopo quello che l'ha messa.
        void Statica(Combattente autore, Combattente v)
        {
            if (!v.s.Ha(Stato.CaricaStatica, Ora) || v.s.cariche <= 0) return;
            v.s.cariche--;
            if (v.s.cariche > 0) return;
            v.s.stati[Stato.CaricaStatica] = 0;
            Lampo(autore, v.posizione, 1.8f, 0);
            Infliggi(autore, v, 60f, false, 0, puoCriticare: true);
            if (ultimoCritico) v.s.colpitoCritico = 1;
        }

        // Ogni colpo del corpo di fulmine fa cadere un fulmine sullo stesso bersaglio, non più di uno ogni terzo di secondo.
        void Fulmina(Combattente autore, Combattente v)
        {
            if (Ora < autore.colpoDaMovimento) return;
            autore.colpoDaMovimento = Ora + 20;
            Lampo(autore, v.posizione, 1.3f, 0);
            Infliggi(autore, v, 26f, false, 0, puoCriticare: true);
            if (ultimoCritico) v.s.colpitoCritico = 1;
            Elettrizza(autore, v, 1);
        }

        // ---------- fulminato ----------

        /// <summary>I colpi del Fulmine caricano la barra. Piena, per sei secondi ogni secondo si rischia una scossa che immobilizza.</summary>
        internal void Elettrizza(Combattente autore, Combattente v, int quanto)
        {
            if (autore.sottoclasse != Sottoclasse.Fulmine || !v.Vivo || Ora < v.fulminabileDa || v.s.Ha(Stato.Fulminato, Ora)) return;
            v.s.caricaFulmine = (Ora < v.s.caricaFulmineFino ? v.s.caricaFulmine : 0) + quanto;
            v.s.caricaFulmineFino = Ora + Tempo.Istanti(Numeri.CaricaFulmineDura);
            if (v.s.caricaFulmine < Numeri.CaricaFulmine) return;
            v.s.caricaFulmine = 0;
            v.s.caricaFulmineFino = 0;
            v.s.stati[Stato.Fulminato] = Ora + Tempo.Istanti(Numeri.FulminatoDura);
            v.fulminatoProssima = Ora + Tempo.IstantiAlSecondo;
            v.fulminabileDa = Ora + Tempo.Istanti(Numeri.FulminatoDura + Numeri.FulminatoImmune);
        }

        void AvanzaFulminato(Combattente c)
        {
            if (Ora >= c.s.caricaFulmineFino) c.s.caricaFulmine = 0;
            // L'ultima scossa può arrivare nell'istante in cui lo stato finisce: sei secondi, sei tiri.
            if (c.fulminatoProssima == 0 || Ora < c.fulminatoProssima) return;
            if (Ora > c.s.stati[Stato.Fulminato]) { c.fulminatoProssima = 0; return; }
            c.fulminatoProssima += Tempo.IstantiAlSecondo;
            if (sorte.NextDouble() >= Numeri.FulminatoProbabilita || c.s.Inarrestabile(Ora) || Ora < c.s.bozzoloFino) return;
            // La sorte decide già da sé: non conta tra i controlli ripetuti, che si dimezzano.
            c.s.storditoFino = Max(c.s.storditoFino, Ora + Tempo.Istanti(Numeri.FulminatoBlocca * (1f - c.doti.controllo)));
            Interrompi(c);
        }

        internal void Spingi(Combattente v, Vector3 verso, float metri, Combattente autore, bool tira)
        {
            // Chi è bloccato non può essere spinto: altrimenti finirebbe fuori dal foglio senza poter reagire.
            if (v.s.Inarrestabile(Ora) || v.s.Bloccato(Ora) || v.s.Inchiodato(Ora)) return;
            if (tira) metri = Mathf.Min(metri, Mathf.Max(0f, Vector3.Distance(v.posizione, autore.posizione) - 1.6f));
            else metri *= Mathf.Lerp(1f, Numeri.SpintaControVitaPiena, v.s.vita / v.VitaMassima);
            v.s.spinta = verso * (metri / Numeri.DurataSpinta);
            v.s.spintaFino = Ora + Tempo.Istanti(Numeri.DurataSpinta);
        }

        // ---------- danni nel tempo e maledizioni ----------

        /// <summary>Un danno nel tempo. Ripetere la stessa spell lo rinnova, spell diverse si sommano.</summary>
        internal Malanno Ammala(Combattente autore, Combattente v, int spell, float alSecondo, float durata, Stato stato = Stato.Nessuno, bool maledizione = false, Func<bool> finche = null, Action allaFine = null)
        {
            Malanno m = v.malanni.Find(x => x.autore == autore && x.spell == spell);
            if (m == null) v.malanni.Add(m = new Malanno { autore = autore, spell = spell });
            m.alSecondo = alSecondo;
            m.inizio = Ora;
            m.fino = Ora + Tempo.Istanti(durata);
            m.stato = stato;
            m.maledizione = maledizione;
            m.finche = finche;
            m.allaFine = allaFine;
            return m;
        }

        internal int Maledizioni(Combattente autore, Combattente v)
        {
            int n = 0;
            foreach (Malanno m in v.malanni) if (m.maledizione && m.autore == autore) n++;
            return n;
        }

        // Ogni colpo a segno contro chi ha lanciato la maledizione la accorcia di un secondo.
        static void AccorciaMaledizioni(Combattente autore, Combattente v)
        {
            foreach (Malanno m in autore.malanni)
                if (m.maledizione && m.autore == v) m.fino = m.fino > Tempo.IstantiAlSecondo ? m.fino - Tempo.IstantiAlSecondo : 0;
        }

        /// <summary>Toglie l'effetto negativo più pesante. Restituisce falso se non c'era niente da togliere.</summary>
        internal bool Purifica(Combattente c)
        {
            if (c.s.Bloccato(Ora) && Ora >= c.s.bozzoloFino) { c.s.congelatoFino = c.s.storditoFino = c.s.inAriaFino = 0; c.s.stati[Stato.Sospeso] = 0; return true; }
            if (c.s.Inchiodato(Ora)) { c.s.radicatoFino = c.s.saldatoFino = 0; return true; }
            if (c.s.Ha(Stato.Fulminato, Ora)) { c.s.stati[Stato.Fulminato] = 0; c.fulminatoProssima = 0; return true; }
            Malanno peggiore = null;
            foreach (Malanno m in c.malanni) if (peggiore == null || m.maledizione && !peggiore.maledizione || m.alSecondo > peggiore.alSecondo) peggiore = m;
            if (peggiore != null)
            {
                c.malanni.Remove(peggiore);
                // Dissolta appena lanciata: chi l'ha fatta perde un po' di potere.
                if (peggiore.maledizione && Ora - peggiore.inizio < Tempo.Istanti(3f)) CaricaPotere(peggiore.autore, -10f);
                if (peggiore.stato != Stato.Nessuno) c.s.stati[peggiore.stato] = 0;
                return true;
            }
            for (int i = 1; i <= (int)Stati.UltimoSubito; i++)
            {
                if (!c.s.Ha((Stato)i, Ora) || (Stato)i is Stato.Esausto or Stato.NelFumo) continue;
                c.s.stati[(Stato)i] = 0;
                return true;
            }
            if (Ora < c.s.rallentatoFino) { c.s.rallentatoFino = 0; return true; }
            if (Ora < c.s.fangoFino && c.s.fango > 0) { c.s.fango = 0; c.s.fangoFino = 0; return true; }
            if (c.s.schegge > 0) { c.s.schegge = 0; return true; }
            return false;
        }

        /// <summary>Toglie un vantaggio all'avversario: prima lo scudo, poi il resto.</summary>
        internal void ToglieVantaggio(Combattente v)
        {
            if (v.s.scudo > 0f) { v.scudoRotto = null; RompiScudo(v, false); return; }
            for (int i = (int)Stati.UltimoSubito + 1; i <= Stati.Quanti; i++)
            {
                if (!v.s.Ha((Stato)i, Ora)) continue;
                v.s.stati[(Stato)i] = 0;
                return;
            }
            if (Ora < v.s.cuoreGelidoFino) v.s.cuoreGelidoFino = 0;
            else if (Ora < v.s.cuoreDiMagmaFino) v.s.cuoreDiMagmaFino = 0;
        }

        // ---------- ogni istante ----------

        void AvanzaStati(Combattente c)
        {
            if (!c.Vivo) return;
            AvanzaMalanni(c);
            if (!c.Vivo) return;

            if (c.s.scudo > 0f && Ora >= c.s.scudoFino) RompiScudo(c, restituisci: true);
            if (Ora < c.s.cuoreDiMagmaFino && SullaPropriaLava(c)) Cura(c, 24f * Tempo.Istante);
            if (ASquadre) SvuotaStagger(c);
            else if (c.s.stagger >= Numeri.StaggerPieno && Ora > c.s.staggerProntoFino) c.s.stagger = 0;
            if (Ora >= c.s.cuoreGelidoFino) c.colpiGelidi = 0;
            if (Ora >= c.s.fangoFino) c.s.fango = 0;
            if (!c.s.Ha(Stato.CaricaStatica, Ora)) c.s.cariche = 0;
            AvanzaFulminato(c);

            // Lo scudo voltaico restituisce in una volta tutto quello che ha preso.
            if (c.voltaico > 0f && !c.s.Ha(Stato.ScudoVoltaico, Ora))
            {
                float carica = Mathf.Min(130f, 25f + c.voltaico * 0.9f);
                c.voltaico = 0f;
                Lampo(c, c.posizione, 5f, 0);
                foreach (Combattente v in combattenti) if (Nemico(c, v) && Distanza(v.posizione, c.posizione) < 5.4f) Infliggi(c, v, carica, false, 0);
            }

            Trascina(c);
            ACatena(c);
            if (c.s.Ha(Stato.PesoOceano, Ora)) PesoDelMovimento(c);
        }

        void AvanzaMalanni(Combattente c)
        {
            uint fine = 0, sangue = 0;
            bool tocca = Ora % IstantiTraToccate == 0;
            for (int i = c.malanni.Count - 1; i >= 0; i--)
            {
                Malanno m = c.malanni[i];
                if (Ora >= m.fino || !m.autore.Vivo || m.finche != null && !m.finche())
                {
                    c.malanni.RemoveAt(i);
                    if (Ora >= m.fino) m.allaFine?.Invoke();
                    if (!c.Vivo) return;
                    continue;
                }
                if (m.stato == Stato.Nessuno) fine = Max(fine, m.fino); else sangue = Max(sangue, m.fino);
                if (m.stato != Stato.Nessuno && m.stato != Stato.Maledetto) c.s.stati[m.stato] = Max(c.s.stati[m.stato], Ora + 3);
                if (m.maledizione)
                {
                    c.s.stati[Stato.Maledetto] = Max(c.s.stati[Stato.Maledetto], Ora + 3);
                    CaricaPotere(m.autore, Numeri.PotereDaMaledizione * Tempo.Istante);
                }
                if (tocca && m.alSecondo > 0f) Infliggi(m.autore, c, m.alSecondo * IstantiTraToccate * Tempo.Istante, false, 0);
                if (!c.Vivo) return;
            }
            c.s.bruciaFino = fine;
        }

        // Il terrore porta lontano da chi l'ha causato, il burattinaio fa ripetere i suoi passi. Mai fuori dal foglio.
        void Trascina(Combattente c)
        {
            bool paura = c.s.Ha(Stato.Terrorizzato, Ora);
            if (c.burattinaio == null || !paura && !c.s.Ha(Stato.Burattino, Ora)) { c.s.trascinato = default; return; }
            Vector3 v = paura ? c.posizione - c.burattinaio.posizione : c.burattinaio.passo;
            v.y = 0f;
            v = paura || v.magnitude > 0.02f ? v.normalized : default;
            Vector3 fuori = c.posizione - centro;
            const float Margine = Arena.MezzoLato - 2.5f;
            if (Mathf.Abs(fuori.x) > Margine && v.x * fuori.x > 0f) v.x = 0f;
            if (Mathf.Abs(fuori.z) > Margine && v.z * fuori.z > 0f) v.z = 0f;
            c.s.trascinato = v;
        }

        void ACatena(Combattente c)
        {
            if (!c.s.Ha(Stato.Incatenato, Ora)) return;
            Vector3 d = c.s.catena - c.posizione;
            d.y = 0f;
            if (d.magnitude <= c.s.catenaLunga || Ora < c.s.spintaFino) return;
            c.s.spinta = d.normalized * 9f;
            c.s.spintaFino = Ora + 5;
        }

        // Chi porta il peso dell'oceano si ferisce ogni volta che scatta o salta.
        void PesoDelMovimento(Combattente c)
        {
            if (Ora < c.colpoDaMovimento || c.passo.magnitude < 1.5f && c.passo.y < 0.08f || Ora < c.s.spintaFino) return;
            foreach (Combattente autore in combattenti)
            {
                if (!Nemico(c, autore)) continue;
                c.colpoDaMovimento = Ora + 25;
                Infliggi(autore, c, 32f, false, 0);
                Lampo(autore, c.posizione, 1.4f, 0);
                return;
            }
        }

        bool SullaPropriaLava(Combattente c)
        {
            // Sulla roccia non vale: il calore serve ancora vivo.
            foreach (Entita e in colate) if (e.autore == c && !e.finita && Ora >= e.dati.calore.da && Ora < e.dati.calore.Roccia && NellaColata(e, c.posizione, 0.3f)) return true;
            return false;
        }

        /// <summary>Vero se è infangato o cammina su un terreno infangato da qualcuno.</summary>
        internal bool SulFango(Combattente c)
        {
            foreach (Entita e in Tutte) if (e.autore.sottoclasse == Sottoclasse.Fango && e.suolo != null && e.Contiene(c.posizione, Ora, 0.3f)) return true;
            return false;
        }
    }
}
