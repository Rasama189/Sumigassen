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
        /// <summary>Il primo ostacolo tra due punti: dove si tocca e da che parte guarda la sua faccia.</summary>
        bool Urta(Vector3 da, Vector3 a, out Vector3 punto, out Vector3 normale);
    }

    /// <summary>
    /// Il giudice del duello. Gira solo sul server: decide chi viene colpito, quanto danno subisce e con quali effetti.
    /// Qui c'è il giro di ogni istante e la strada che fa un colpo; stati, entità e minacce stanno nei file accanto.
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

        /// <summary>Un colpo già deciso che arriverà tra poco: la vittima lo vede e può difendersi.</summary>
        sealed class ColpoAnnunciato
        {
            public Combattente autore, vittima;
            public Effetti effetti;
            public int azione;
            public uint istanza, impatto;
            public Func<Vector3> da;
            public Func<bool> arriva;
            public Action<Combattente> poi;
        }

        /// <summary>Una corsa in avanti che colpisce chi trova.</summary>
        sealed class Slancio
        {
            public Combattente autore;
            public Spell spell;
            public Effetti effetti;
            public uint fino, istanza;
            public float raggio;
            public bool trapassa, haColpito;
            public Action<Combattente> poi;
            public Action manca;
            public readonly HashSet<int> colpiti = new();
        }

        internal const float RaggioCorpo = 0.4f;
        internal const int IstantiTraToccate = 15;

        readonly IMondo mondo;
        readonly List<Combattente> combattenti = new();
        readonly List<Entita> entita = new();
        readonly List<ColpoInSospeso> sospesi = new();
        readonly List<ColpoAnnunciato> annunci = new();
        readonly List<Slancio> slanci = new();
        readonly List<(uint quando, Action cosa)> programma = new();
        int ultimaEntita;
        uint ultimoAnnuncio;

        public IReadOnlyList<Combattente> Combattenti => combattenti;
        public IReadOnlyList<Entita> Entita => entita;
        public uint Ora { get; private set; }
        /// <summary>Il centro dell'arena nel mondo.</summary>
        public Vector3 centro;
        /// <summary>Applica la taratura delle sottoclassi. I controlli sui numeri del documento la spengono.</summary>
        public bool tarato = true;
        /// <summary>I colpi possono essere critici. Anche questo si spegne per controllare i numeri del documento.</summary>
        public bool critici = true;
        readonly System.Random sorte;
        /// <summary>Vero se l'ultimo danno inflitto è stato critico.</summary>
        bool ultimoCritico;

        public event Action<Entita> Nata;
        public event Action<Entita> Finita;
        /// <summary>Danno inflitto: autore, vittima, quantità, numero dell'azione (zero per il danno nel tempo).</summary>
        public event Action<Combattente, Combattente, float, int> Danneggiato;
        /// <summary>Qualcuno è arrivato a zero: chi, per mano di chi, con quale azione.</summary>
        public event Action<Combattente, Combattente, int> Eliminato;

        /// <summary>
        /// Scorre le entità anche se nel frattempo ne nascono altre: un colpo può far esplodere una copia, e l'esplosione è un'entità nuova.
        /// Quelle finite si tolgono solo in TogliFinite.
        /// </summary>
        readonly struct Elenco
        {
            readonly List<Entita> lista;
            public Elenco(List<Entita> lista) => this.lista = lista;
            public Scorri GetEnumerator() => new(lista);

            public struct Scorri
            {
                readonly List<Entita> lista;
                int i;
                public Scorri(List<Entita> lista) { this.lista = lista; i = -1; }
                public bool MoveNext() => ++i < lista.Count;
                public readonly Entita Current => lista[i];
            }
        }

        Elenco Tutte => new(entita);

        /// <param name="seme">Da qui nascono i critici e le scosse: con lo stesso seme il duello si ripete uguale.</param>
        public Combattimento(IMondo mondo, int seme = 0)
        {
            this.mondo = mondo;
            sorte = new System.Random(seme);
        }

        public void Aggiungi(Combattente c)
        {
            c.centro = centro;
            c.arena = this;
            c.precedente = c.posizione;
            combattenti.Add(c);
            ASquadre |= c.squadra != 0;
        }

        public void Togli(Combattente c)
        {
            combattenti.Remove(c);
            sospesi.RemoveAll(x => x.autore == c || x.vittima == c);
            annunci.RemoveAll(x => x.autore == c || x.vittima == c);
            slanci.RemoveAll(x => x.autore == c);
            foreach (Entita e in Tutte) if (e.autore == c) e.finita = true;
        }

        /// <summary>Toglie dall'arena ciò che le spell ci hanno lasciato.</summary>
        public void Sgombra()
        {
            sospesi.Clear();
            annunci.Clear();
            slanci.Clear();
            programma.Clear();
            infuse.Clear();
            ricaricaCombo.Clear();
            foreach (Entita e in Tutte) { e.finita = true; e.allaFine = null; }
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
                c.passo = c.posizione - c.precedente;
                c.precedente = c.posizione;
            }
            if (ASquadre) LeggiRisposte();
            FermaICast();
            foreach (Combattente c in combattenti)
            {
                if (c.a.azione == 0 || ora < c.a.impatto + AttesaDellaRete(c) || c.azioneRisolta == c.a.inizio) continue;
                c.azioneRisolta = c.a.inizio;
                giaAspettato = c.a.azione > 0 && c.a.ConBarra;
                Risolvi(c);
                giaAspettato = false;
            }

            for (int i = 0; i < programma.Count; i++)
            {
                if (programma[i].quando > ora) continue;
                Action cosa = programma[i].cosa;
                programma.RemoveAt(i--);
                cosa();
            }

            for (int i = slanci.Count - 1; i >= 0; i--) if (!AvanzaSlancio(slanci[i])) slanci.RemoveAt(i);
            for (int i = 0; i < entita.Count; i++) AvanzaEntita(entita[i]);
            TogliFinite();

            for (int i = 0; i < annunci.Count; i++)
            {
                ColpoAnnunciato x = annunci[i];
                if (x.impatto > ora) continue;
                annunci.RemoveAt(i--);
                if (x.vittima.Vivo && x.arriva()) Sospendi(x.autore, x.vittima, x.effetti, x.azione, x.istanza, x.da(), false, x.poi);
            }

            for (int i = 0; i < sospesi.Count; i++)
            {
                if (sospesi[i].scade > ora) continue;
                ColpoInSospeso colpo = sospesi[i];
                sospesi.RemoveAt(i--);
                Applica(colpo);
            }

            foreach (Combattente c in combattenti) AvanzaStati(c);
            foreach (Combattente c in combattenti) CercaMinaccia(c);
            if (ASquadre) AvanzaCombo();
        }

        /// <summary>Vero se qualcuno gioca in squadra.</summary>
        public bool ASquadre { get; private set; }

        // ---------- cast ----------

        // Vero mentre si risolve una castata: il ritardo di chi si difende è già stato aspettato.
        bool giaAspettato;

        // Una parata premuta all'ultimo istante arriva dalla rete un attimo dopo: la castata la aspetta.
        uint AttesaDellaRete(Combattente c)
        {
            if (c.a.azione <= 0 || !c.a.ConBarra) return 0;
            int attesa = 0;
            foreach (Combattente v in combattenti) if (Nemico(c, v)) attesa = Math.Max(attesa, v.ritardo);
            return (uint)attesa;
        }

        /// <summary>La spell è in lancio e si può ancora fermare. Dura un attimo più della barra, per aspettare la rete.</summary>
        internal bool Fermabile(Combattente c) => c.a.azione > 0 && c.azioneRisolta != c.a.inizio && c.a.ConBarra;

        void FermaICast()
        {
            foreach (Combattente v in combattenti)
            {
                if ((Difesa)v.a.difesa != Difesa.Interrompe) continue;
                foreach (Combattente c in combattenti)
                {
                    if (!Nemico(v, c) || c.a.inizio != v.a.difesaIstanza || !Fermabile(c)) continue;
                    bool resiste = Schede.Trova(c.a.azione).sempre;
                    v.r.parate++;
                    v.r.interruzioni++;
                    if (v.s.Ha(Stato.EgidaSolare, Ora)) Cura(v, 45f);
                    Interrompi(c);
                    if (!resiste) c.s.stati[Stato.Silenziato] = Max(c.s.stati[Stato.Silenziato], Ora + Tempo.Istanti(Numeri.SilenzioParata));
                }
                v.a.difesa = 0;
            }
            // Qualunque silenzio ferma il lancio, anche quello di una zona in cui si è entrati.
            foreach (Combattente c in combattenti)
                if (Fermabile(c) && c.s.SenzaSpell(Ora) && !Schede.Trova(c.a.azione).sempre) Interrompi(c);
        }

        /// <summary>
        /// L'unico modo in cui gli altri fermano un'azione. Una castata non ancora partita perde la risorsa e metà ricarica;
        /// un'ultimate riprende metà della risorsa e torna in quindici secondi.
        /// </summary>
        internal void Interrompi(Combattente c)
        {
            if (Fermabile(c))
            {
                Spell spell = Schede.Trova(c.a.azione);
                float ricarica = spell.Ultimate ? Numeri.RicaricaUltimateInterrotta : Azioni.RicaricaDi(spell, c.set, c.doti) * Numeri.RicaricaInterrotta;
                c.a.ImpostaPronta(c.a.posto, Ora + Tempo.Istanti(ricarica));
                if (spell.Ultimate) Ricarica(c, c.a.pagato * Numeri.RisorsaUltimateInterrotta);
                c.s.interrottoIstante = Ora;
                AzzeraSerie(c);
            }
            c.a.azione = 0;
            c.a.prenotato = false;
        }

        // ---------- azioni ----------

        void Risolvi(Combattente c)
        {
            if (c.a.azione == Azioni.AttaccoBase) { ColpoBase(c); return; }

            // Chi passa la sua energia a un compagno non lancia niente di suo: il resto lo fa la spell dell'altro.
            if (c.a.infonde) return;

            Spell spell = Schede.Trova(c.a.azione);
            if (spell.Ultimate) c.r.ultimate++;
            if (spell.Offensiva)
            {
                c.r.spellLanciate++;
                SiScopre(c);
            }
            if (ASquadre) PreparaCombo(c);
            var lancio = new Lancio(this, c, spell);
            spell.effetto(lancio);
            if (ASquadre) FiniscePreparazione(c, spell, lancio);
            if ((spell.raggioMinaccia > 0f || spell.minacciaInLinea > 0f) && !lancio.haColpito) AzzeraSerie(c);
            if (spell.Ultimate && !lancio.haColpito) UltimateFallita(c);
        }

        void ColpoBase(Combattente c)
        {
            SiScopre(c);
            int passo = c.a.passo;
            bool ultimo = passo == Numeri.DannoBase.Length - 1, colosso = c.s.Ha(Stato.Colosso, Ora);
            var effetti = new Effetti
            {
                danno = Numeri.DannoBase[passo] * (1f + c.doti.base_) * (colosso ? 2f : c.s.Ha(Stato.Avatar, Ora) ? 1.5f : 1f),
                spinta = ultimo ? Numeri.SpintaQuintoColpo : 0f,
                fango = colosso ? 1 : 0,
                reazione = ultimo ? Reazione.Pesante : passo % 2 == 0 ? Reazione.Testa : Reazione.Pancia
            };
            float portata = Numeri.PortataBase + (colosso ? 0.9f : 0f);
            if (!Mischia(c, portata, Numeri.AngoloBase, effetti, Azioni.AttaccoBase, c.a.inizio, null)) SpezzaCatena(c);

            // Le copie d'argilla ripetono i colpi di chi le ha fatte.
            foreach (Entita e in Tutte)
                if (e.bestia?.aspetto == AspettoCreatura.DoppioDArgilla && e.autore == c && !e.finita)
                    foreach (Combattente v in combattenti)
                        if (Nemico(c, v) && Distanza(v.posizione, e.posizione) < 2.8f) Infliggi(c, v, effetti.danno * 0.6f, false, 0);
        }

        // Chi attacca si fa vedere. La notte senza fine nasconde di nuovo subito dopo, ma non mentre si colpisce.
        void SiScopre(Combattente c) => c.s.stati[Stato.Invisibile] = 0;

        static void SpezzaCatena(Combattente c)
        {
            c.a.passo = 0;
            c.a.catenaFino = 0;
            c.a.prenotato = false;
        }

        // Chi vive di potere rischia tutto sull'ultimate: se non prende nessuno resta senza forze.
        void UltimateFallita(Combattente c)
        {
            if (c.Risorsa == Risorsa.Potere) c.s.stati[Stato.Esausto] = Ora + Tempo.Istanti(Numeri.UltimateFallita);
        }

        // ---------- chi può essere colpito ----------

        public bool Nemico(Combattente autore, Combattente v) => v != autore && v.Vivo && (autore.squadra == 0 || autore.squadra != v.squadra);
        /// <summary>Un compagno di squadra ancora in piedi, diverso da sé.</summary>
        public bool Alleato(Combattente a, Combattente b) => a != b && b.Vivo && a.squadra != 0 && a.squadra == b.squadra;

        internal static float Distanza(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        /// <summary>Vero se il primo riesce a vedere il secondo: niente fumo, buio, accecamento o invisibilità.</summary>
        internal bool Vede(Combattente a, Combattente b)
        {
            if (b.s.Ha(Stato.Invisibile, Ora) || a.s.Ha(Stato.Accecato, Ora) || a.s.Ha(Stato.NelFumo, Ora) || b.s.Ha(Stato.NelFumo, Ora)) return false;
            return !a.s.Ha(Stato.NelBuio, Ora) || Distanza(a.posizione, b.posizione) < Numeri.VistaNelBuio;
        }

        internal bool Mischia(Combattente autore, float portata, float angolo, Effetti effetti, int azione, uint istanza, Action<Combattente> poi)
        {
            bool colpito = false;
            Vector3 verso = Quaternion.Euler(0f, autore.a.angolo, 0f) * Vector3.forward;
            foreach (Combattente v in combattenti)
            {
                if (!Nemico(autore, v) || v.s.Ha(Stato.InVolo, Ora)) continue;
                Vector3 d = v.posizione - autore.posizione;
                if (Mathf.Abs(d.y) > 1.8f) continue;
                d.y = 0f;
                if (d.magnitude > portata + RaggioCorpo || Vector3.Angle(verso, d) > angolo / 2f) continue;
                if (!Libero(autore.Petto, v.Petto)) continue;
                Sospendi(autore, v, effetti, azione, istanza, autore.posizione, true, poi);
                colpito = true;
            }
            foreach (Entita e in Tutte)
            {
                if (!Abbattibile(e, autore)) continue;
                Vector3 d = e.posizione - autore.posizione;
                d.y = 0f;
                if (d.magnitude <= portata + e.dati.raggio && Vector3.Angle(verso, d) <= angolo / 2f + 15f) ColpisciBestia(e, autore, effetti.danno, azione);
            }
            InvestiColate(Schede.Trova(azione), autore.Petto + verso * (portata * 0.5f), portata * 0.4f, effetti.danno, effetti.reazione == Reazione.Pesante);
            return colpito;
        }

        /// <summary>Colpisce chi sta in una striscia davanti a un punto. Restituisce vero se ha preso qualcuno.</summary>
        internal bool InLinea(Combattente autore, Vector3 da, Vector3 verso, float lunga, float mezzaLarga, Effetti effetti, int azione, uint istanza, bool attraversaMuri, Action<Combattente> poi)
        {
            bool colpito = false;
            foreach (Combattente v in combattenti)
            {
                if (!Nemico(autore, v) || !NellaLinea(v.posizione, da, verso, lunga, mezzaLarga)) continue;
                if (!attraversaMuri && (!Libero(da + Vector3.up, v.Petto) || MuroInMezzo(autore, da + Vector3.up, v.Petto))) continue;
                Sospendi(autore, v, effetti, azione, istanza, da, false, poi);
                colpito = true;
            }
            foreach (Entita e in Tutte)
                if (Abbattibile(e, autore) && NellaLinea(e.posizione, da, verso, lunga, mezzaLarga + e.dati.raggio)) ColpisciBestia(e, autore, effetti.danno, azione);
            InvestiColate(Schede.Trova(azione), da + Vector3.up * 0.5f, verso, lunga, mezzaLarga, effetti.danno, effetti.reazione == Reazione.Pesante);
            return colpito;
        }

        internal static bool NellaLinea(Vector3 p, Vector3 da, Vector3 verso, float lunga, float mezzaLarga)
        {
            Vector3 d = p - da;
            if (Mathf.Abs(d.y) > 3f) return false;
            d.y = 0f;
            float avanti = Vector3.Dot(d, verso);
            return avanti >= -0.3f && avanti <= lunga + RaggioCorpo && (d - verso * avanti).magnitude <= mezzaLarga + RaggioCorpo;
        }

        internal Combattente TrovaBersaglio(Combattente autore, float portata, bool ancheDietroIMuri = false)
        {
            Combattente migliore = null;
            float punteggio = float.MaxValue;
            Vector3 verso = Quaternion.Euler(0f, autore.a.angolo, 0f) * Vector3.forward;
            // Chi risponde a un segnale oro colpisce quello segnato, anche se ne ha agganciato un altro.
            if (autore.rispostaA == autore.a.inizio && autore.rispostaSu is { Vivo: true } segnato && Distanza(segnato.posizione, autore.posizione) <= portata + 2f) return segnato;
            foreach (Combattente v in combattenti)
            {
                if (!Nemico(autore, v) || !Vede(autore, v)) continue;
                Vector3 d = v.posizione - autore.posizione;
                if (d.magnitude > portata + RaggioCorpo || !ancheDietroIMuri && !Libero(autore.Petto, v.Petto)) continue;
                if (v.id == autore.bersaglio) return v;
                float p = d.magnitude + Vector3.Angle(verso, d) * 0.2f;
                if (p < punteggio) { punteggio = p; migliore = v; }
            }
            return migliore;
        }

        internal bool MuroInMezzo(Combattente autore, Vector3 da, Vector3 a)
        {
            foreach (Entita e in Tutte)
            {
                if (e.autore == autore || e.finita) continue;
                // Un muro di lava ferma i colpi degli altri anche da liquido; da roccia ci pensa Libero, per tutti.
                if (e.pezzo != null ? e.dati.forma == (int)FormaMateria.Muro && e.pezzo.toccata && !Solida(e) && e.Sagoma.Ferma(da, a) : e.Ferma(da, a)) return true;
            }
            return false;
        }

        // ---------- la strada di un colpo ----------

        // Il colpo ha raggiunto la vittima, ma si aspetta quanto serve perché la sua risposta arrivi dalla rete.
        internal void Sospendi(Combattente autore, Combattente vittima, Effetti effetti, int azione, uint istanza, Vector3 da, bool inMischia, Action<Combattente> poi) =>
            sospesi.Add(new ColpoInSospeso
            {
                autore = autore, vittima = vittima, effetti = effetti, azione = azione, istanza = istanza,
                scade = Ora + (giaAspettato ? 0 : (uint)vittima.ritardo), da = da, inMischia = inMischia, poi = poi
            });

        /// <summary>
        /// Prepara un colpo che arriverà tra un po', con il suo avviso. All'impatto si controlla ancora se arriva davvero.
        /// </summary>
        internal void Annuncia(Combattente autore, Combattente vittima, float tra, Effetti effetti, int azione, Func<Vector3> da, Func<bool> arriva, Action<Combattente> poi = null) =>
            annunci.Add(new ColpoAnnunciato
            {
                autore = autore, vittima = vittima, effetti = effetti, azione = azione, istanza = NuovaIstanza(),
                impatto = Ora + Tempo.Istanti(Mathf.Max(Numeri.FinestraNormale + 0.02f, tra)), da = da, arriva = arriva, poi = poi
            });

        /// <summary>Un numero di colpo che nessuna azione può avere: le azioni usano l'istante in cui cominciano.</summary>
        internal uint NuovaIstanza() => 0x80000000u + ++ultimoAnnuncio;

        void Applica(ColpoInSospeso c)
        {
            Combattente v = c.vittima, autore = c.autore;
            if (!v.Vivo) return;
            if (c.effetti.soloATerra && v.posizione.y - Suolo(v.posizione).y > 0.35f) return;

            var difesa = v.a.difesaIstanza == c.istanza ? (Difesa)v.a.difesa : Difesa.Nessuna;
            Spell spell = Schede.Trova(c.azione);
            Vector3 verso = v.posizione - c.da;
            verso.y = 0f;
            verso = verso.sqrMagnitude > 0.01f ? verso.normalized : autore.fronte;

            if (difesa == Difesa.Schivata)
            {
                v.r.schivate++;
                Reagisci(v, 0f, Reazione.Schivata, verso, c.azione);
                if (c.azione == Azioni.AttaccoBase) SpezzaCatena(autore); else AzzeraSerie(autore);
                if (spell?.Ultimate == true) UltimateFallita(autore);
                return;
            }

            if (difesa is Difesa.Parata or Difesa.Perfetta)
            {
                float quota = (spell?.Ultimate == true ? Numeri.DannoParatoUltimate : Numeri.DannoParato) * (1f - v.doti.parata);
                v.r.parate++;
                if (difesa == Difesa.Perfetta) v.r.perfette++;
                float passato = Infliggi(autore, v, c.effetti.danno * quota, true, c.azione, c.effetti);
                Reagisci(v, passato, Reazione.Parata, verso, c.azione);
                if (v.s.Ha(Stato.EgidaSolare, Ora)) Cura(v, 45f);
                if (c.azione == Azioni.AttaccoBase) SpezzaCatena(autore);
                if (difesa == Difesa.Perfetta && !autore.s.Inarrestabile(Ora))
                {
                    autore.s.scopertoFino = Ora + Tempo.Istanti(Numeri.ScopertoDopoPerfetta);
                    Interrompi(autore);
                }
                return;
            }

            if (Contromossa(autore, v, c, verso)) return;
            ApplicaEffetti(autore, v, c.effetti, c.azione, c.istanza, verso, c.inMischia);
            c.poi?.Invoke(v);
        }

        /// <summary>L'azione di un colpo rispedito a chi l'ha lanciato.</summary>
        public const int Rimandato = -2;

        // Specchio e parata del vento: il colpo non arriva e torna indietro.
        bool Contromossa(Combattente autore, Combattente v, ColpoInSospeso c, Vector3 verso)
        {
            if (v.s.Ha(Stato.Specchio, Ora) && c.azione > 0)
            {
                v.s.stati[Stato.Specchio] = 0;
                Reagisci(v, 0f, Reazione.Parata, verso);
                ApplicaEffetti(v, autore, c.effetti, Rimandato, c.istanza, -verso, false);
                CaricaPotere(v, 20f);
                return true;
            }
            if (!v.s.Ha(Stato.ParataDelVento, Ora)) return false;
            v.s.stati[Stato.ParataDelVento] = 0;
            Reagisci(v, 0f, Reazione.Parata, verso);
            ApplicaEffetti(v, autore, new Effetti { danno = 70f, spinta = 2f, reazione = Reazione.Testa }, 0, c.istanza, -verso, false);
            return true;
        }

        internal void ApplicaEffetti(Combattente autore, Combattente v, Effetti e, int azione, uint istanza, Vector3 verso, bool inMischia)
        {
            if (Ora < v.s.bozzoloFino || !v.Vivo) return;

            if (e.rompeScudi && v.s.scudo > 0f) RompiScudo(v, restituisci: false);

            float danno = e.danno;
            if (e.bonusSuRallentati > 0f && v.s.Rallentato(Ora)) danno *= 1f + e.bonusSuRallentati;
            if (e.bonus != null) danno *= e.bonus(autore, v, Ora);
            if (Ora < v.s.congelatoFino && danno >= 50f) v.s.congelatoFino = Ora;
            // Chi scappa per la paura si riprende appena viene colpito.
            if (danno > 0f && v.s.Ha(Stato.Terrorizzato, Ora)) v.s.stati[Stato.Terrorizzato] = 0;

            // Da qui in poi conta il danno vero, con vantaggi e riduzioni: è quello che si vede a schermo.
            danno = Infliggi(autore, v, danno, true, azione, e, puoCriticare: true);
            bool critico = ultimoCritico;
            Reagisci(v, danno, e.reazione, verso, azione);
            v.s.colpitoCritico = critico ? 1 : 0;
            if (!v.Vivo) return;

            if (inMischia)
            {
                if (v.scudoRallentaInMischia > 0f && v.s.scudo > 0f) Rallenta(autore, v.scudoRallentaInMischia, 2f, false);
                if (v.s.Ha(Stato.CampoElettrico, Ora)) { Infliggi(v, autore, 14f, false, 0); Rallenta(autore, 0.3f, 1.5f, false); }
            }
            if (e.bruciaPer > 0f) Ammala(autore, v, azione, e.bruciaAlSecondo, e.bruciaPer, e.malanno);
            if (e.rallenta > 0f) Rallenta(v, e.rallenta, e.rallentaPer, e.rallentaDiPiu);
            if (e.fango > 0) Infanga(v, e.fango);
            if (e.schegge > 0) v.s.schegge = Mathf.Min(Numeri.ScheggeMassime, v.s.schegge + e.schegge);
            if (e.rubaVita > 0f) Cura(autore, danno * e.rubaVita);
            if (e.rubaRisorsa > 0f) RubaRisorsa(autore, v, e.rubaRisorsa);
            if (e.interrompe && !v.s.Inarrestabile(Ora)) Interrompi(v);
            if (e.stato != Stato.Nessuno) v.s.stati[e.stato] = Max(v.s.stati[e.stato], Ora + Tempo.Istanti(e.statoPer));
            if (Ora < autore.s.cuoreGelidoFino) ColpoGelido(autore, v);
            if (autore.s.Ha(Stato.CorpoDiFulmine, Ora)) Fulmina(autore, v);
            Statica(autore, v);
            if (danno > 0f) Elettrizza(autore, v, azione == Azioni.AttaccoBase ? 1 : 2);

            if (e.spinta != 0f) Spingi(v, e.spinta > 0f ? verso : -verso, Mathf.Abs(e.spinta), autore, e.spinta < 0f);
            if (e.controllo != Controllo.Nessuno) Controlla(autore, v, e.controllo, e.controlloPer);

            if (azione > 0) SegnaSpell(autore, v, istanza);
            if (ASquadre && azione > 0) ToccaPerCombo(autore, v, azione, istanza);
        }

        static uint Max(uint a, uint b) => a > b ? a : b;

        // ---------- danno ----------

        /// <summary>Toglie vita, o scudo, e restituisce il danno vero dopo vantaggi e riduzioni.</summary>
        internal float Infliggi(Combattente autore, Combattente v, float danno, bool diretto, int azione, Effetti e = null, bool puoCriticare = false)
        {
            ultimoCritico = false;
            if (danno <= 0f || !v.Vivo || Ora < v.s.bozzoloFino) return 0f;

            // L'attacco base è uguale per tutti: la taratura tocca solo le spell.
            if (tarato && azione != Azioni.AttaccoBase && azione < DaCombo) danno *= Schede.TaraturaDi(autore.sottoclasse);
            danno *= 1f + autore.doti.danno;
            if (Schede.Batte(autore.Elemento, v.Elemento) && !v.doti.senzaDebolezza) danno *= 1f + Numeri.VantaggioElementale;
            // L'acqua batte il fuoco, ma il ghiaccio davanti alla lava si scioglie.
            if (azione != Azioni.AttaccoBase && autore.sottoclasse == Sottoclasse.Lava && v.sottoclasse == Sottoclasse.Ghiaccio) danno *= 1f + Numeri.LavaSulGhiaccio;
            bool critico = puoCriticare && critici && sorte.NextDouble() < Numeri.CriticoProbabilita;
            if (critico) danno *= Numeri.CriticoDanno;
            if (autore.s.Ha(Stato.Potenziato, Ora)) danno *= 1.25f;
            if (autore.s.Ha(Stato.Debole, Ora)) danno *= 0.65f;
            danno *= 1f - v.doti.difesa;
            if (Ora < v.s.basaltoFino) danno *= 0.65f;
            if (v.s.Ha(Stato.Indurito, Ora)) danno *= 0.65f;
            if (v.s.Ha(Stato.Colosso, Ora) || v.s.Ha(Stato.Avatar, Ora)) danno *= 0.6f;
            if (v.s.Ha(Stato.QuartoStato, Ora)) danno *= 0.4f;
            if (Ora < v.s.cuoreDiMagmaFino && SullaPropriaLava(v)) danno *= 0.65f;

            // Nel duello il legame di vita fa pagare metà del danno a chi lo infligge.
            if (v.s.Ha(Stato.LegameDiVita, Ora) && v.legatoA is { Vivo: true } altro && altro != v)
            {
                danno *= 0.6f;
                altro.s.vita = Mathf.Max(1f, altro.s.vita - danno * 0.5f);
                // In squadra la metà la paga il compagno; nel duello la paga chi colpisce, e chi è legato si cura.
                if (!Alleato(v, altro)) { v.r.danni += danno * 0.5f; Cura(v, danno * 0.2f); }
            }

            if (diretto)
            {
                if (v.Risorsa == Risorsa.Energia) Ricarica(v, Numeri.EnergiaPerColpoSubito);
                if (azione == Azioni.AttaccoBase && autore.Risorsa == Risorsa.Energia) Ricarica(autore, Numeri.EnergiaPerColpoBase * (1f + autore.doti.risorsa));
                if (azione == Azioni.AttaccoBase) CaricaPotere(autore, 3f);
                if (autore.sottoclasse == Sottoclasse.Sacerdote) CaricaPotere(autore, danno * 0.12f);
                // Subire un colpo interrompe la propria serie: di spell a segno e di attacchi base.
                AzzeraSerie(v);
                if (!v.s.Inarrestabile(Ora)) SpezzaCatena(v);
                v.ultimoColpoSubito = Ora;
                autore.ultimoDannoInflitto = danno;
                AccorciaMaledizioni(autore, v);
                Rispondi(autore, v, danno);
            }

            bool passaLoScudo = e?.ignoraScudi == true || diretto && autore.filoPerfetto > 0;
            if (diretto && autore.filoPerfetto > 0) autore.filoPerfetto--;
            float suScudo = passaLoScudo ? 0f : Mathf.Min(v.s.scudo, danno);
            if (suScudo > 0f)
            {
                v.s.scudo -= suScudo;
                v.scudoAssorbito += suScudo;
                v.assorbiti += suScudo;
                if (v.s.scudo <= 0f) RompiScudo(v, restituisci: true);
            }

            v.s.vita = Mathf.Max(0f, v.s.vita - (danno - suScudo));
            autore.r.danni += danno;
            v.r.subiti += danno;
            Danneggiato?.Invoke(autore, v, danno, azione);
            if (v.s.vita <= 0f) { autore.r.eliminazioni++; Eliminato?.Invoke(v, autore, azione); }
            // Alla fine: le risposte della vittima possono aver inflitto altro danno nel frattempo.
            ultimoCritico = critico;
            return danno;
        }

        // Le difese che fanno pagare ogni colpo a chi lo dà.
        void Rispondi(Combattente autore, Combattente v, float danno)
        {
            if (v.s.Ha(Stato.ScudoVoltaico, Ora)) v.voltaico += danno;
            if (!v.s.Ha(Stato.SangueDiVetro, Ora) || danno < 5f) return;
            Infliggi(v, autore, 12f, false, 0);
            autore.s.schegge = Mathf.Min(Numeri.ScheggeMassime, autore.s.schegge + 1);
        }

        internal static void Ricarica(Combattente c, float quanto) => c.a.risorsa = Mathf.Clamp(c.a.risorsa + quanto, 0f, Numeri.RisorsaMassima);

        /// <summary>Riempie la barra di potere. Per chi usa mana o energia non fa nulla.</summary>
        internal static void CaricaPotere(Combattente c, float quanto)
        {
            if (c.Risorsa == Risorsa.Potere) Ricarica(c, quanto * (quanto > 0f ? 1f + c.doti.risorsa : 1f));
        }

        internal void RubaRisorsa(Combattente autore, Combattente v, float quanto)
        {
            float preso = Mathf.Min(quanto, v.a.risorsa);
            v.a.risorsa -= preso;
            Ricarica(autore, preso * 0.5f);
        }

        internal void Cura(Combattente c, float quanto)
        {
            if (!c.Vivo || c.s.Ha(Stato.NienteCure, Ora) || quanto <= 0f) return;
            quanto *= 1f + c.doti.cura;
            foreach (Entita e in Tutte)
                if (e.suolo?.cureDeboli == true && e.autore != c && e.Contiene(c.posizione, Ora)) quanto *= 0.5f;
            float prima = c.s.vita;
            c.s.vita = Mathf.Min(c.VitaMassima, prima + quanto);
            c.r.cure += c.s.vita - prima;
            if (c.sottoclasse == Sottoclasse.Sacerdote) CaricaPotere(c, (c.s.vita - prima) * 0.2f);
        }

        internal void RompiScudo(Combattente c, bool restituisci)
        {
            if (restituisci) Cura(c, c.scudoAssorbito * c.scudoQuotaRestituita);
            Action<Combattente> rotto = c.scudoRotto;
            c.s.scudo = c.scudoAssorbito = c.scudoQuotaRestituita = c.scudoRallentaInMischia = 0f;
            c.scudoRotto = null;
            rotto?.Invoke(c);
        }

        void Reagisci(Combattente v, float danno, Reazione reazione, Vector3 verso, int azione = 0)
        {
            v.s.colpitoSpell = azione;
            v.s.colpitoIstante = Ora;
            v.s.colpitoDanno = danno;
            v.s.colpitoReazione = (int)reazione;
            v.s.colpitoCritico = 0;
            v.s.colpitoDa = verso;
        }

        // ---------- stagger ----------

        void SegnaSpell(Combattente autore, Combattente v, uint istanza)
        {
            if (autore.ultimaSpellASegno == istanza) return;
            autore.ultimaSpellASegno = istanza;
            autore.r.spellASegno++;
            if (ASquadre) { StaggerDiSquadra(autore, v, 1); return; }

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
            // In squadra la barra è di tutti: la svuota solo il tempo.
            if (ASquadre) return;
            foreach (Combattente v in combattenti) if (v != autore) v.s.stagger = 0;
        }

        // ---------- corse in avanti ----------

        internal void Lanciati(Combattente autore, Spell spell, uint istanza, float metri, float secondi, float raggio, Effetti effetti, bool trapassa, Action<Combattente> poi, Action manca)
        {
            Vector3 verso = Quaternion.Euler(0f, autore.a.angolo, 0f) * Vector3.forward;
            // Una corsa si ferma prima del margine: buttarsi fuori da soli non deve essere un incidente.
            while (metri > 0.5f && VicinoAlMargine(autore.posizione + verso * metri)) metri -= 0.5f;
            autore.s.spinta = verso * (metri / secondi);
            autore.s.spintaFino = Ora + Tempo.Istanti(secondi);
            slanci.Add(new Slancio { autore = autore, spell = spell, istanza = istanza, effetti = effetti, raggio = raggio, trapassa = trapassa, poi = poi, manca = manca, fino = autore.s.spintaFino });
        }

        bool VicinoAlMargine(Vector3 p) => Mathf.Max(Mathf.Abs(p.x - centro.x), Mathf.Abs(p.z - centro.z)) > Arena.MezzoLato - 1f;

        bool AvanzaSlancio(Slancio x)
        {
            foreach (Combattente v in combattenti)
            {
                if (!Nemico(x.autore, v) || x.colpiti.Contains(v.id)) continue;
                if (Distanza(v.posizione, x.autore.posizione) > x.raggio + RaggioCorpo || Mathf.Abs(v.posizione.y - x.autore.posizione.y) > 1.8f) continue;
                x.colpiti.Add(v.id);
                x.haColpito = true;
                Sospendi(x.autore, v, x.effetti, x.spell.id, x.istanza, x.autore.posizione - x.autore.fronte, true, x.poi);
                if (x.trapassa) continue;
                x.autore.s.spintaFino = Ora;
                return false;
            }
            if (Ora < x.fino && x.autore.Vivo) return true;
            if (!x.haColpito) { AzzeraSerie(x.autore); x.manca?.Invoke(); }
            return false;
        }
    }
}
