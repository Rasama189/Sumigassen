using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Quello che il combattimento deve sapere dell'arena.</summary>
    public interface IMondo
    {
        /// <summary>Vero se tra due punti non ci sono muri né colonne.</summary>
        bool Libero(Vector3 da, Vector3 a);
        /// <summary>Il punto di pavimento sotto una posizione.</summary>
        Vector3 Suolo(Vector3 punto);
    }

    /// <summary>
    /// Il giudice del duello. Gira solo sul server: decide chi viene colpito, quanto danno subisce e con quali effetti.
    /// </summary>
    public sealed partial class Combattimento
    {
        sealed class ColpoInSospeso
        {
            public Combattente autore, vittima;
            public Effetti effetti;
            public int azione;
            public uint istanza, scade;
            public Vector3 da;
            public bool inMischia;
            public Action<Combattente> poi;
        }

        const float RaggioCorpo = 0.4f;
        const int IstantiTraToccate = 15;

        readonly IMondo mondo;
        readonly List<Combattente> combattenti = new();
        readonly List<Entita> entita = new();
        readonly List<ColpoInSospeso> sospesi = new();
        readonly List<(uint quando, Action cosa)> programma = new();
        int ultimaEntita;

        public IReadOnlyList<Combattente> Combattenti => combattenti;
        public IReadOnlyList<Entita> Entita => entita;
        public uint Ora { get; private set; }
        /// <summary>Il centro dell'arena nel mondo.</summary>
        public Vector3 centro;

        public event Action<Entita> Nata;
        public event Action<Entita> Finita;
        /// <summary>Danno inflitto: autore, vittima, quantità, numero dell'azione (zero per il danno nel tempo).</summary>
        public event Action<Combattente, Combattente, float, int> Danneggiato;

        public Combattimento(IMondo mondo) => this.mondo = mondo;

        public void Aggiungi(Combattente c)
        {
            c.centro = centro;
            combattenti.Add(c);
        }

        public void Togli(Combattente c)
        {
            combattenti.Remove(c);
            sospesi.RemoveAll(x => x.autore == c || x.vittima == c);
            foreach (Entita e in entita) if (e.autore == c) e.finita = true;
        }

        /// <summary>Toglie dall'arena ciò che le spell ci hanno lasciato.</summary>
        public void Sgombra()
        {
            sospesi.Clear();
            programma.Clear();
            foreach (Entita e in entita) e.finita = true;
            TogliFinite();
        }

        /// <summary>Toglie ogni effetto dall'arena e rimette tutti in piedi.</summary>
        public void Ricomincia()
        {
            Sgombra();
            foreach (Combattente c in combattenti) c.Ricomincia();
        }

        /// <summary>Un istante di combattimento. Le azioni e le posizioni dei combattenti sono già aggiornate.</summary>
        public void Avanza(uint ora)
        {
            Ora = ora;

            foreach (Combattente c in combattenti)
            {
                PagaDebito(c);
                if (c.a.azione != 0 && c.a.impatto != 0 && ora >= c.a.impatto && c.azioneRisolta != c.a.inizio)
                {
                    c.azioneRisolta = c.a.inizio;
                    Risolvi(c);
                }
            }

            for (int i = 0; i < programma.Count; i++)
            {
                if (programma[i].quando > ora) continue;
                Action cosa = programma[i].cosa;
                programma.RemoveAt(i--);
                cosa();
            }

            for (int i = 0; i < entita.Count; i++) AvanzaEntita(entita[i]);
            TogliFinite();

            for (int i = 0; i < sospesi.Count; i++)
            {
                if (sospesi[i].scade > ora) continue;
                ColpoInSospeso colpo = sospesi[i];
                sospesi.RemoveAt(i--);
                Applica(colpo);
            }

            foreach (Combattente c in combattenti) AvanzaStati(c);
            foreach (Combattente c in combattenti) CercaMinaccia(c);
        }

        void PagaDebito(Combattente c)
        {
            if (c.a.debito <= 0f) return;
            // Una parata pagata con la vita non elimina da sola.
            c.s.vita = Mathf.Max(1f, c.s.vita - c.a.debito);
            c.a.debito = 0f;
        }

        // ---------- azioni ----------

        void Risolvi(Combattente c)
        {
            if (c.a.azione == Azioni.AttaccoBase)
            {
                int passo = c.a.passo;
                bool ultimo = passo == Numeri.DannoBase.Length - 1;
                var effetti = new Effetti
                {
                    danno = Numeri.DannoBase[passo],
                    spinta = ultimo ? Numeri.SpintaQuintoColpo : 0f,
                    reazione = ultimo ? Reazione.Pesante : passo % 2 == 0 ? Reazione.Testa : Reazione.Pancia
                };
                if (!Mischia(c, Numeri.PortataBase, Numeri.AngoloBase, effetti, Azioni.AttaccoBase, c.a.inizio, null)) SpezzaCatena(c);
                return;
            }

            Spell spell = Schede.Trova(c.a.azione);
            if (spell.Offensiva) c.r.spellLanciate++;
            var lancio = new Lancio(this, c, spell);
            spell.effetto(lancio);
            if (spell.raggioMinaccia > 0f && !lancio.haColpito) AzzeraSerie(c);
        }

        static void SpezzaCatena(Combattente c)
        {
            c.a.passo = 0;
            c.a.catenaFino = 0;
            c.a.prenotato = false;
        }

        internal bool Mischia(Combattente autore, float portata, float angolo, Effetti effetti, int azione, uint istanza, Action<Combattente> poi)
        {
            bool colpito = false;
            Vector3 verso = Quaternion.Euler(0f, autore.a.angolo, 0f) * Vector3.forward;
            foreach (Combattente v in combattenti)
            {
                if (v == autore || !v.Vivo) continue;
                Vector3 d = v.posizione - autore.posizione;
                if (Mathf.Abs(d.y) > 1.8f) continue;
                d.y = 0f;
                if (d.magnitude > portata + RaggioCorpo || Vector3.Angle(verso, d) > angolo / 2f) continue;
                if (!mondo.Libero(autore.Petto, v.Petto)) continue;
                Sospendi(autore, v, effetti, azione, istanza, autore.posizione, true, poi);
                colpito = true;
            }
            return colpito;
        }

        internal Combattente TrovaBersaglio(Combattente autore, float portata)
        {
            Combattente migliore = null;
            float punteggio = float.MaxValue;
            Vector3 verso = Quaternion.Euler(0f, autore.a.angolo, 0f) * Vector3.forward;
            foreach (Combattente v in combattenti)
            {
                if (v == autore || !v.Vivo) continue;
                Vector3 d = v.posizione - autore.posizione;
                if (d.magnitude > portata + RaggioCorpo || !mondo.Libero(autore.Petto, v.Petto)) continue;
                if (v.id == autore.bersaglio) return v;
                float p = d.magnitude + Vector3.Angle(verso, d) * 0.2f;
                if (p < punteggio) { punteggio = p; migliore = v; }
            }
            return migliore;
        }

        internal bool MuroInMezzo(Combattente autore, Vector3 da, Vector3 a)
        {
            foreach (Entita e in entita) if (e.autore != autore && e.Ferma(da, a)) return true;
            return false;
        }

        // Il colpo ha raggiunto la vittima, ma si aspetta quanto serve perché la sua risposta arrivi dalla rete.
        internal void Sospendi(Combattente autore, Combattente vittima, Effetti effetti, int azione, uint istanza, Vector3 da, bool inMischia, Action<Combattente> poi) =>
            sospesi.Add(new ColpoInSospeso
            {
                autore = autore, vittima = vittima, effetti = effetti, azione = azione, istanza = istanza,
                scade = Ora + (uint)vittima.ritardo, da = da, inMischia = inMischia, poi = poi
            });

        void Applica(ColpoInSospeso c)
        {
            Combattente v = c.vittima, autore = c.autore;
            if (!v.Vivo) return;

            var difesa = v.a.difesaIstanza == c.istanza ? (Difesa)v.a.difesa : Difesa.Nessuna;
            Spell spell = Schede.Trova(c.azione);
            Vector3 verso = v.posizione - c.da;
            verso.y = 0f;
            verso = verso.sqrMagnitude > 0.01f ? verso.normalized : autore.fronte;

            if (difesa == Difesa.Schivata)
            {
                v.r.schivate++;
                Reagisci(v, 0f, Reazione.Schivata, verso);
                if (c.azione == Azioni.AttaccoBase) SpezzaCatena(autore); else AzzeraSerie(autore);
                return;
            }

            if (difesa is Difesa.Parata or Difesa.Perfetta)
            {
                v.r.parate++;
                if (difesa == Difesa.Perfetta) v.r.perfette++;
                float quota = spell?.Ultimate == true ? Numeri.DannoParatoUltimate : Numeri.DannoParato;
                Infliggi(autore, v, c.effetti.danno * quota, true, c.azione);
                Reagisci(v, c.effetti.danno * quota, Reazione.Parata, verso);
                if (c.azione == Azioni.AttaccoBase) SpezzaCatena(autore);
                if (difesa == Difesa.Perfetta && Ora >= autore.s.basaltoFino)
                {
                    autore.s.scopertoFino = Ora + Tempo.Istanti(Numeri.ScopertoDopoPerfetta);
                    autore.a.azione = 0;
                }
                return;
            }

            ApplicaEffetti(autore, v, c.effetti, c.azione, c.istanza, verso, c.inMischia);
            c.poi?.Invoke(v);
        }


        internal void ApplicaEffetti(Combattente autore, Combattente v, Effetti e, int azione, uint istanza, Vector3 verso, bool inMischia)
        {
            if (Ora < v.s.bozzoloFino) return;

            if (e.rompeScudi && v.s.scudo > 0f) RompiScudo(v, restituisci: false);

            float danno = e.danno;
            if (e.bonusSuRallentati > 0f && v.s.Rallentato(Ora)) danno *= 1f + e.bonusSuRallentati;
            if (Ora < v.s.congelatoFino && danno >= 50f) v.s.congelatoFino = Ora;

            Infliggi(autore, v, danno, true, azione);
            Reagisci(v, danno, e.reazione, verso);

            if (inMischia && v.scudoRallentaInMischia > 0f && v.s.scudo > 0f) Rallenta(autore, v.scudoRallentaInMischia, 2f, false);
            if (e.bruciaPer > 0f)
            {
                v.s.bruciaAlSecondo = e.bruciaAlSecondo;
                v.s.bruciaFino = Ora + Tempo.Istanti(e.bruciaPer);
            }
            if (e.rallenta > 0f) Rallenta(v, e.rallenta, e.rallentaPer, e.rallentaDiPiu);
            if (Ora < autore.s.cuoreGelidoFino) ColpoGelido(autore, v);

            if (e.spinta != 0f) Spingi(v, e.spinta > 0f ? verso : -verso, Mathf.Abs(e.spinta), autore, e.spinta < 0f);
            if (e.controllo != Controllo.Nessuno) Controlla(autore, v, e.controllo, e.controlloPer);

            if (azione > 0) SegnaSpell(autore, v, istanza);
        }

        // ---------- danno ----------

        internal void Infliggi(Combattente autore, Combattente v, float danno, bool diretto, int azione)
        {
            if (danno <= 0f || !v.Vivo || Ora < v.s.bozzoloFino) return;

            if (Schede.Batte(autore.Elemento, v.Elemento)) danno *= 1f + Numeri.VantaggioElementale;
            if (Ora < v.s.basaltoFino) danno *= 0.65f;
            if (Ora < v.s.cuoreDiMagmaFino && SullaPropriaLava(v)) danno *= 0.65f;

            if (diretto)
            {
                if (Schede.RisorsaDi(v.sottoclasse) == Risorsa.Energia) Ricarica(v, Numeri.EnergiaPerColpoSubito);
                if (azione == Azioni.AttaccoBase && Schede.RisorsaDi(autore.sottoclasse) == Risorsa.Energia) Ricarica(autore, Numeri.EnergiaPerColpoBase);
                // Subire un colpo interrompe la propria serie: di spell a segno e di attacchi base.
                AzzeraSerie(v);
                if (Ora >= v.s.basaltoFino) SpezzaCatena(v);
            }

            float suScudo = Mathf.Min(v.s.scudo, danno);
            if (suScudo > 0f)
            {
                v.s.scudo -= suScudo;
                v.scudoAssorbito += suScudo;
                if (v.s.scudo <= 0f) RompiScudo(v, restituisci: true);
            }

            v.s.vita = Mathf.Max(0f, v.s.vita - (danno - suScudo));
            autore.r.danni += danno;
            Danneggiato?.Invoke(autore, v, danno, azione);
        }

        static void Ricarica(Combattente c, float quanto) => c.a.risorsa = Mathf.Min(Numeri.RisorsaMassima, c.a.risorsa + quanto);

        internal void Cura(Combattente c, float quanto)
        {
            if (!c.Vivo) return;
            float prima = c.s.vita;
            c.s.vita = Mathf.Min(c.VitaMassima, prima + quanto);
            c.r.cure += c.s.vita - prima;
        }

        void RompiScudo(Combattente c, bool restituisci)
        {
            if (restituisci) Cura(c, c.scudoAssorbito * c.scudoQuotaRestituita);
            c.s.scudo = c.scudoAssorbito = c.scudoQuotaRestituita = c.scudoRallentaInMischia = 0f;
        }

        void Reagisci(Combattente v, float danno, Reazione reazione, Vector3 verso)
        {
            v.s.colpitoIstante = Ora;
            v.s.colpitoDanno = danno;
            v.s.colpitoReazione = (int)reazione;
            v.s.colpitoDa = verso;
        }

        // ---------- controlli ----------

        internal void Controlla(Combattente autore, Combattente v, Controllo tipo, float durata)
        {
            if (Ora < v.s.basaltoFino || Ora < v.s.bozzoloFino) return;

            if (Ora > v.ultimoControllo + Tempo.Istanti(Numeri.MemoriaControlli)) v.controlliDiFila = 0;
            v.controlliDiFila++;
            if (v.controlliDiFila > 2) return;
            if (v.controlliDiFila == 2) durata /= 2f;
            durata = Mathf.Min(durata, Numeri.BloccoMassimo);

            uint fino = Ora + Tempo.Istanti(durata);
            v.ultimoControllo = fino;
            AzzeraSerie(v);

            switch (tipo)
            {
                case Controllo.Radica: v.s.radicatoFino = fino; return;
                case Controllo.Congela: v.s.congelatoFino = fino; break;
                case Controllo.Stordisce: v.s.storditoFino = fino; break;
                case Controllo.LanciaInAria:
                    v.s.inAriaFino = fino;
                    // Metà del tempo per salire, metà per scendere: la gravità fa il resto.
                    v.s.spinta = Vector3.up * 6f;
                    v.s.spintaFino = Ora + Tempo.Istanti(durata * 0.35f);
                    break;
            }
            v.a.azione = 0;
            v.a.prenotato = false;
        }

        void Rallenta(Combattente v, float quanto, float durata, bool somma)
        {
            float attuale = Ora < v.s.rallentatoFino ? v.s.rallentamento : 0f;
            v.s.rallentamento = somma ? Mathf.Min(0.6f, attuale + quanto) : Mathf.Max(attuale, quanto);
            v.s.rallentatoFino = (uint)Mathf.Max(v.s.rallentatoFino, Ora + Tempo.Istanti(durata));
        }

        void ColpoGelido(Combattente autore, Combattente v)
        {
            autore.colpiGelidi++;
            Rallenta(v, 0.15f, 2.5f, true);
            if (autore.colpiGelidi < 4) return;
            autore.colpiGelidi = 0;
            Controlla(autore, v, Controllo.Congela, 1f);
        }

        void Spingi(Combattente v, Vector3 verso, float metri, Combattente autore, bool tira)
        {
            // Chi è bloccato non può essere spinto: altrimenti finirebbe fuori dal foglio senza poter reagire.
            if (Ora < v.s.basaltoFino || v.s.Bloccato(Ora) || Ora < v.s.radicatoFino) return;
            if (tira) metri = Mathf.Min(metri, Mathf.Max(0f, Vector3.Distance(v.posizione, autore.posizione) - 1.6f));
            else metri *= Mathf.Lerp(1f, Numeri.SpintaControVitaPiena, v.s.vita / Numeri.Vita);
            v.s.spinta = verso * (metri / Numeri.DurataSpinta);
            v.s.spintaFino = Ora + Tempo.Istanti(Numeri.DurataSpinta);
        }

        // ---------- stagger ----------

        void SegnaSpell(Combattente autore, Combattente v, uint istanza)
        {
            if (autore.ultimaSpellASegno == istanza) return;
            autore.ultimaSpellASegno = istanza;
            autore.r.spellASegno++;

            if (v.s.stagger >= Numeri.StaggerPieno && Ora <= v.s.staggerProntoFino)
            {
                v.s.stagger = 0;
                v.staggerImmuneFino = Ora + Tempo.Istanti(Numeri.StaggerImmune);
                Controlla(autore, v, Controllo.Stordisce, Numeri.StaggerStordisce);
                return;
            }
            if (Ora < v.staggerImmuneFino) return;
            v.s.stagger++;
            if (v.s.stagger >= Numeri.StaggerPieno) v.s.staggerProntoFino = Ora + Tempo.Istanti(Numeri.StaggerPronto);
        }

        /// <summary>La serie di un combattente si legge sulla barra dei suoi avversari.</summary>
        internal void AzzeraSerie(Combattente autore)
        {
            foreach (Combattente v in combattenti) if (v != autore) v.s.stagger = 0;
        }

        // ---------- stati ----------

        void AvanzaStati(Combattente c)
        {
            if (!c.Vivo) return;
            if (Ora < c.s.bruciaFino && Ora % IstantiTraToccate == 0)
                foreach (Combattente autore in combattenti)
                    if (autore != c) { Infliggi(autore, c, c.s.bruciaAlSecondo * IstantiTraToccate * Tempo.Istante, false, 0); break; }

            if (c.s.scudo > 0f && Ora >= c.s.scudoFino) RompiScudo(c, restituisci: true);
            if (Ora < c.s.cuoreDiMagmaFino && SullaPropriaLava(c)) Cura(c, 20f * Tempo.Istante);
            if (c.s.stagger >= Numeri.StaggerPieno && Ora > c.s.staggerProntoFino) c.s.stagger = 0;
            if (Ora >= c.s.cuoreGelidoFino) c.colpiGelidi = 0;
        }

        bool SullaPropriaLava(Combattente c)
        {
            foreach (Entita e in entita) if (e.lava && e.autore == c && e.Contiene(c.posizione, Ora, 0.3f)) return true;
            return false;
        }

        // ---------- minacce ----------

        // Annuncia alla vittima il colpo più vicino a cui può ancora reagire.
        void CercaMinaccia(Combattente v)
        {
            uint istanza = 0, impatto = uint.MaxValue;
            int azione = 0;
            Vector3 da = default;

            void Proponi(uint i, uint quando, int quale, Vector3 origine)
            {
                if (i == 0 || quando < Ora || quando >= impatto || i == v.a.difesaIstanza) return;
                istanza = i; impatto = quando; azione = quale; da = origine;
            }

            if (v.Vivo)
            {
                foreach (ColpoInSospeso c in sospesi)
                    if (c.vittima == v && HaFinestra(c.azione, c.istanza)) Proponi(c.istanza, c.scade, c.azione, c.da);

                foreach (Combattente autore in combattenti)
                    if (autore != v && autore.a.azione != 0 && autore.a.impatto > Ora && Minaccia(autore, v))
                        Proponi(autore.a.inizio, autore.a.impatto + (uint)v.ritardo, autore.a.azione, autore.posizione);

                foreach (Entita e in entita)
                    if (e.dati.genere == (int)GenereEntita.Proiettile && e.autore != v && ArrivaTra(e, v, out float secondi))
                        Proponi(e.istanza, Ora + Tempo.Istanti(secondi) + (uint)v.ritardo, e.dati.spell, e.posizione);
            }

            v.s.minacciaIstanza = istanza;
            if (istanza == 0) return;
            Spell spell = Schede.Trova(azione);
            uint finestra = Tempo.Istanti(spell?.Finestra ?? Numeri.FinestraNormale);
            v.s.minacciaImpatto = impatto;
            v.s.minacciaApertura = impatto > finestra ? impatto - finestra : 0;
            v.s.minacciaSpell = azione;
            Vector3 verso = v.posizione - da;
            verso.y = 0f;
            v.s.minacciaDa = verso.sqrMagnitude > 0.01f ? verso.normalized : Vector3.forward;
        }

        bool HaFinestra(int azione, uint istanza)
        {
            if (azione != Azioni.AttaccoBase) return true;
            foreach (Combattente c in combattenti)
                if (c.a.azione == Azioni.AttaccoBase && c.a.inizio == istanza) return c.a.passo == 0 || c.a.passo == Numeri.DannoBase.Length - 1;
            return true;
        }

        bool Minaccia(Combattente autore, Combattente v)
        {
            // Un po' oltre la portata vera: chi attacca può ancora avvicinarsi prima di colpire.
            const float Margine = 1.5f;
            float distanza = Vector3.Distance(autore.posizione, v.posizione);

            if (autore.a.azione == Azioni.AttaccoBase)
                return HaFinestra(Azioni.AttaccoBase, autore.a.inizio) && distanza <= Numeri.PortataBase + Margine;

            Spell spell = Schede.Trova(autore.a.azione);
            if (spell.raggioMinaccia <= 0f) return false;
            if (spell.minacciaSulGhiaccio) return VicinoAlGhiaccio(autore, v, spell.raggioMinaccia);
            Vector3 centro = spell.minacciaNelPunto ? Limita(autore, autore.a.mira, spell.portata) : autore.posizione;
            return Vector3.Distance(centro, v.posizione) <= spell.raggioMinaccia + RaggioCorpo + (spell.minacciaNelPunto ? 0.5f : Margine);
        }

        internal bool VicinoAlGhiaccio(Combattente autore, Combattente v, float raggio)
        {
            if (Ora < v.s.congelatoFino) return true;
            foreach (Entita e in entita)
                if (e.ghiaccio && e.autore == autore && e.Contiene(v.posizione, Ora, raggio)) return true;
            return false;
        }

        internal Vector3 Limita(Combattente autore, Vector3 punto, float portata)
        {
            Vector3 d = punto - autore.posizione;
            d.y = 0f;
            if (d.magnitude > portata) d = d.normalized * portata;
            return mondo.Suolo(autore.posizione + d + Vector3.up * 2f);
        }

        static bool ArrivaTra(Entita e, Combattente v, out float secondi)
        {
            Vector3 d = v.Petto - e.posizione;
            float lungo = Vector3.Dot(d, e.verso);
            secondi = Mathf.Max(0f, lungo - RaggioCorpo) / e.dati.velocita;
            if (lungo < -0.5f || secondi > 0.6f || lungo > e.portata - e.percorso + 1f) return false;
            return (d - e.verso * lungo).magnitude <= e.dati.raggio + RaggioCorpo + 0.35f;
        }

        // ---------- entità ----------

        internal Entita Crea(GenereEntita genere, Combattente autore, Spell spell, Vector3 posizione, Vector3 verso, float durata)
        {
            var e = new Entita
            {
                numero = ++ultimaEntita, autore = autore, spell = spell, posizione = posizione, origine = posizione, verso = verso, istanza = autore.a.inizio,
                dati = new DatiEntita { genere = (int)genere, spell = spell.id, autore = autore.id, inizio = Ora, fine = Ora + Tempo.Istanti(durata) }
            };
            entita.Add(e);
            return e;
        }

        /// <summary>Da chiamare quando i dati dell'entità sono completi: è qui che la rete la mostra a tutti.</summary>
        internal void Mostra(Entita e) => Nata?.Invoke(e);

        internal void Programma(float secondi, Action cosa) => programma.Add((Ora + Tempo.Istanti(secondi), cosa));

        void AvanzaEntita(Entita e)
        {
            if (e.finita) return;
            if (Ora >= e.dati.fine) { e.finita = true; return; }

            var genere = (GenereEntita)e.dati.genere;
            if (genere == GenereEntita.Proiettile) { AvanzaProiettile(e); return; }
            if (genere is GenereEntita.Segno or GenereEntita.Lampo) return;

            if (e.veloceChiLancia && e.Contiene(e.autore.posizione, Ora)) e.autore.s.veloceFino = Ora + 6;

            foreach (Combattente v in combattenti)
            {
                if (v == e.autore || !v.Vivo || !e.Contiene(v.posizione, Ora)) continue;
                if (Ora >= v.s.basaltoFino)
                {
                    if (e.rallenta > 0f) Rallenta(v, e.rallenta, 0.2f, false);
                    if (e.scivola) v.s.scivolaFino = Ora + 6;
                }
                if (e.dannoAlSecondo <= 0f) continue;
                if (v.toccataDa.TryGetValue(e.numero, out uint prossima) && Ora < prossima) continue;
                v.toccataDa[e.numero] = Ora + IstantiTraToccate;
                Infliggi(e.autore, v, e.dannoAlSecondo * IstantiTraToccate * Tempo.Istante, false, 0);
            }
        }

        void AvanzaProiettile(Entita e)
        {
            Vector3 prima = e.posizione;
            float passo = e.dati.velocita * Tempo.Istante;
            e.posizione += e.verso * passo;
            e.percorso += passo;

            foreach (Combattente v in combattenti)
            {
                if (v == e.autore || !v.Vivo) continue;
                if (DistanzaDalTratto(v.Petto, prima, e.posizione) > e.dati.raggio + RaggioCorpo) continue;
                Sospendi(e.autore, v, e.effetti, e.dati.spell, e.istanza, e.origine, false, null);
                e.finita = true;
                return;
            }

            if (MuroInMezzo(e.autore, prima, e.posizione) || !mondo.Libero(prima, e.posizione)) e.finita = true;
            else if (e.percorso >= e.portata) { e.finita = true; }
            if (e.finita && e.autore.ultimaSpellASegno != e.istanza && !AltriDellaStessaSerie(e)) AzzeraSerie(e.autore);
        }

        bool AltriDellaStessaSerie(Entita e)
        {
            foreach (Entita x in entita) if (x != e && !x.finita && x.istanza == e.istanza && x.dati.genere == e.dati.genere) return true;
            foreach (ColpoInSospeso c in sospesi) if (c.istanza == e.istanza) return true;
            return false;
        }

        static float DistanzaDalTratto(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }

        void TogliFinite()
        {
            for (int i = entita.Count - 1; i >= 0; i--)
            {
                if (!entita[i].finita) continue;
                Entita e = entita[i];
                entita.RemoveAt(i);
                Finita?.Invoke(e);
            }
        }
    }
}
