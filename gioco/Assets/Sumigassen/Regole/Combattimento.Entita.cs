using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    // Ciò che le spell lasciano nell'arena, e gli avvisi dei colpi in arrivo.
    public sealed partial class Combattimento
    {
        internal Entita Crea(GenereEntita genere, Combattente autore, int spell, Vector3 posizione, Vector3 verso, float durata)
        {
            var e = new Entita
            {
                numero = ++ultimaEntita, autore = autore, spell = Schede.Trova(spell), posizione = posizione, origine = posizione, verso = verso, istanza = autore.a.inizio,
                dati = new DatiEntita { genere = (int)genere, spell = spell, autore = autore.id, inizio = Ora, fine = Ora + Tempo.Istanti(durata) }
            };
            entita.Add(e);
            return e;
        }

        /// <summary>Da chiamare quando i dati dell'entità sono completi: è qui che la rete la mostra a tutti.</summary>
        internal void Mostra(Entita e) => Nata?.Invoke(e);

        /// <summary>I dati di un'entità già in scena sono cambiati.</summary>
        internal void Aggiornata(Entita e) => Cambiata?.Invoke(e);
        public event Action<Entita> Cambiata;

        internal void Programma(float secondi, Action cosa) => programma.Add((Ora + Tempo.Istanti(secondi), cosa));

        /// <summary>Solo da vedere. Senza una spell usa i colori di chi lo fa.</summary>
        internal void Lampo(Combattente autore, Vector3 dove, float raggio, int spell)
        {
            Entita l = Crea(GenereEntita.Lampo, autore, spell != 0 ? spell : Schede.Di(autore.sottoclasse)[0].id, dove, autore.fronte, 0.6f);
            l.dati.raggio = raggio;
            Mostra(l);
        }

        internal Vector3 Limita(Combattente autore, Vector3 punto, float portata)
        {
            Vector3 d = punto - autore.posizione;
            d.y = 0f;
            if (d.magnitude > portata) d = d.normalized * portata;
            return Suolo(autore.posizione + d + Vector3.up * 2f);
        }

        internal Vector3 SulFoglio(Vector3 p, float margine = 1.2f)
        {
            Vector3 d = p - centro;
            float m = Arena.MezzoLato - margine;
            return Suolo(new Vector3(centro.x + Mathf.Clamp(d.x, -m, m), p.y + 2f, centro.z + Mathf.Clamp(d.z, -m, m)));
        }

        // ---------- ogni istante ----------

        void AvanzaEntita(Entita e)
        {
            if (e.finita) return;
            if (Ora >= e.dati.fine) { e.finita = true; return; }

            switch ((GenereEntita)e.dati.genere)
            {
                case GenereEntita.Proiettile: AvanzaProiettile(e); return;
                case GenereEntita.Raggio: AvanzaRaggio(e); return;
                case GenereEntita.Creatura: AvanzaBestia(e); return;
                case GenereEntita.Colata: AvanzaColata(e); return;
                case GenereEntita.Segno or GenereEntita.Lampo or GenereEntita.Stella or GenereEntita.Linea or GenereEntita.Combo: return;
            }
            if (e.suolo != null) AvanzaSuolo(e);
        }

        void AvanzaSuolo(Entita e)
        {
            Suolo z = e.suolo;
            if (z.segue != null)
            {
                if (!z.segue.Vivo) { e.finita = true; return; }
                e.posizione = z.segue.posizione;
            }
            if (z.ritardo > 0f && Ora < e.dati.inizio + Tempo.Istanti(z.ritardo)) return;
            bool chiLanciaDentro = e.Contiene(e.autore.posizione, Ora);
            if (z.veloceChiLancia && chiLanciaDentro) e.autore.s.veloceFino = Ora + 6;
            if (z.curaChiLancia > 0f && chiLanciaDentro) Cura(e.autore, z.curaChiLancia * Tempo.Istante);
            if (z.ancheChiLancia && z.stato != Stato.Nessuno && chiLanciaDentro) e.autore.s.stati[z.stato] = Max(e.autore.s.stati[z.stato], Ora + 6);

            foreach (Combattente v in combattenti)
            {
                if (!Nemico(e.autore, v)) continue;
                if (v.s.Ha(Stato.InVolo, Ora) || !e.Contiene(v.posizione, Ora)) { e.dentroDa.Remove(v.id); continue; }
                if (!e.dentroDa.TryGetValue(v.id, out uint da)) e.dentroDa[v.id] = da = Ora;

                if (z.trappola != null)
                {
                    e.finita = true;
                    Lampo(e.autore, e.posizione, e.dati.raggio, e.dati.spell);
                    ApplicaEffetti(e.autore, v, z.trappola, e.dati.spell, e.istanza, e.autore.fronte, false);
                    return;
                }
                if (!v.s.Inarrestabile(Ora))
                {
                    if (z.rallenta > 0f) Rallenta(v, z.rallenta, 0.2f, false);
                    if (z.scivola) v.s.scivolaFino = Ora + 6;
                    if (z.tira > 0f) Attira(v, e.posizione, z.tira);
                }
                if (z.stato != Stato.Nessuno) v.s.stati[z.stato] = Max(v.s.stati[z.stato], Ora + 6);
                if (z.dopoTanto != null && Ora - da >= Tempo.Istanti(z.dopo)) { e.dentroDa[v.id] = Ora; z.dopoTanto(v); }

                if (z.dannoAlSecondo <= 0f) continue;
                if (v.toccataDa.TryGetValue(e.numero, out uint prossima) && Ora < prossima) continue;
                v.toccataDa[e.numero] = Ora + IstantiTraToccate;
                float danno = (z.dannoAlSecondo + z.cresce * Tempo.Secondi(Ora - da)) * IstantiTraToccate * Tempo.Istante;
                Infliggi(e.autore, v, danno, false, 0);
                if (z.dannoDiCreatura) CaricaPotere(e.autore, danno * Numeri.PotereDaCreatura);
                if (!v.Vivo) return;
            }
        }

        // Una corrente che porta verso un punto: si può correre contro, con fatica.
        internal void Attira(Combattente v, Vector3 dove, float metriAlSecondo)
        {
            Vector3 d = dove - v.posizione;
            d.y = 0f;
            v.s.corrente = d.magnitude > 0.4f ? d.normalized * metriAlSecondo : default;
            v.s.correnteFino = Ora + 3;
        }

        // ---------- proiettili ----------

        void AvanzaProiettile(Entita e)
        {
            Volo volo = e.volo;
            if (volo.insegue > 0f) Insegui(e, volo.insegue);
            Vector3 prima = e.posizione;
            float passo = e.dati.velocita * Tempo.Istante;
            e.dati.raggio += volo.allarga * Tempo.Istante;
            e.posizione += e.verso * passo;
            e.percorso += passo;

            foreach (Combattente v in combattenti)
            {
                if (!Nemico(e.autore, v) || e.giaColpiti.Contains(v.id)) continue;
                if (DistanzaDalTratto(v.Petto, prima, e.posizione) > e.dati.raggio + RaggioCorpo) continue;
                if (v.s.Ha(Stato.Deviazione, Ora) && e.spell?.Ultimate != true) { Lampo(v, e.posizione, 0.8f, 0); e.finita = true; return; }
                e.giaColpiti.Add(v.id);
                if (volo.alMassimo > 0)
                {
                    volo.presi.TryGetValue(v.id, out int gia);
                    if (gia >= volo.alMassimo) { e.finita = true; return; }
                    volo.presi[v.id] = gia + 1;
                }
                Effetti colpo = volo.cresce > 0f && e.rimbalzi > 0 ? e.effetti.Con(1f + volo.cresce * e.rimbalzi) : e.effetti;
                if (e.autore.sottoclasse == Sottoclasse.Prisma) CaricaPotere(e.autore, 5f + 7f * e.rimbalzi);
                Sospendi(e.autore, v, colpo, e.dati.spell, e.istanza, e.origine, false, volo.colpito);
                if (volo.perfora) continue;
                Scoppia(e);
                return;
            }
            foreach (Entita x in Tutte)
            {
                if (volo.luce && x.bestia?.aspetto == AspettoCreatura.Cristallo && x.autore == e.autore && !e.tornando && DistanzaDalTratto(x.posizione + Vector3.up, prima, e.posizione) < 1.1f) { Dividi(e, x); return; }
                if (!Abbattibile(x, e.autore) || DistanzaDalTratto(x.posizione + Vector3.up, prima, e.posizione) > e.dati.raggio + x.dati.raggio) continue;
                ColpisciBestia(x, e.autore, e.effetti.danno, e.dati.spell);
                if (volo.perfora) continue;
                Scoppia(e);
                break;
            }
            if (e.finita) return;

            foreach (Entita x in colate)
            {
                if (!Tocca(x, e.posizione, e.dati.raggio + 0.15f) || e.colateToccate?.Contains(x.numero) == true) continue;
                (e.colateToccate ??= new()).Add(x.numero);
                Reagisce(x, e.spell);
            }
            if (!volo.attraversaMuri)
            {
                bool muro = MuroInMezzo(e.autore, prima, e.posizione);
                Entita roccia = RocciaInMezzo(prima, e.posizione);
                if (roccia != null) Scheggia(roccia, e.effetti.danno, e.effetti.reazione == Reazione.Pesante);
                if (muro || roccia != null || !Libero(prima, e.posizione) || e.rimbalzi < volo.rimbalzi && FuoriDalFoglio(e.posizione))
                {
                    if (e.rimbalzi < volo.rimbalzi) { Rimbalza(e, prima, muro); return; }
                    Scoppia(e);
                }
            }
            if (!e.finita && e.percorso >= e.portata)
            {
                if (volo.ritorna && !e.tornando)
                {
                    e.tornando = true;
                    e.percorso = 0f;
                    e.portata += 4f;
                    e.giaColpiti.Clear();
                    e.istanza = NuovaIstanza();
                }
                else Scoppia(e);
            }
            if (!e.finita && e.tornando && volo.ritorna)
            {
                Vector3 d = e.autore.Petto - e.posizione;
                if (d.magnitude < 1f) e.finita = true; else e.verso = d.normalized;
            }
            if (e.finita && e.autore.ultimaSpellASegno != e.istanza && !AltriDellaStessaSerie(e)) AzzeraSerie(e.autore);
        }

        bool FuoriDalFoglio(Vector3 p) => Mathf.Abs(p.x - centro.x) > Arena.MezzoLato || Mathf.Abs(p.z - centro.z) > Arena.MezzoLato;

        void Rimbalza(Entita e, Vector3 prima, bool muro)
        {
            Vector3 normale;
            if (!muro && FuoriDalFoglio(e.posizione))
                normale = Mathf.Abs(e.posizione.x - centro.x) > Mathf.Abs(e.posizione.z - centro.z) ? Vector3.right * -Mathf.Sign(e.posizione.x - centro.x) : Vector3.forward * -Mathf.Sign(e.posizione.z - centro.z);
            else if (muro || !mondo.Urta(prima, e.posizione, out _, out normale)) normale = -e.verso;
            normale.y = 0f;
            normale = normale.sqrMagnitude > 0.01f ? normale.normalized : -e.verso;
            e.verso = Vector3.Reflect(e.verso, normale);
            e.verso.y *= 0.3f;
            e.verso = e.verso.normalized;
            e.posizione = prima;
            e.percorso = 0f;
            e.rimbalzi++;
            e.giaColpiti.Clear();
            Lampo(e.autore, prima - Vector3.up, 0.6f, e.dati.spell);
        }

        // Il cristallo apre un raggio in tre, che da lì in poi non si dividono più.
        void Dividi(Entita e, Entita cristallo)
        {
            e.finita = true;
            e.allaFine = null;
            Combattente v = TrovaBersaglio(e.autore, 60f, true);
            Vector3 verso = v != null ? (v.Petto - (cristallo.posizione + Vector3.up)).normalized : e.verso;
            for (int i = -1; i <= 1; i++)
            {
                Entita n = Crea(GenereEntita.Proiettile, e.autore, e.dati.spell, cristallo.posizione + Vector3.up, Quaternion.Euler(0f, i * 9f, 0f) * verso, 2f);
                n.volo = e.volo;
                n.effetti = e.effetti.Con(0.6f);
                n.dati.velocita = e.dati.velocita;
                n.dati.raggio = e.dati.raggio;
                n.portata = e.portata;
                n.rimbalzi = e.rimbalzi;
                n.tornando = true;
                n.istanza = e.istanza;
                Mostra(n);
            }
        }

        void Insegui(Entita e, float gradi)
        {
            Combattente v = null;
            foreach (Combattente c in combattenti) if (Nemico(e.autore, c) && !c.s.Ha(Stato.Invisibile, Ora) && (v == null || Vector3.Distance(c.posizione, e.posizione) < Vector3.Distance(v.posizione, e.posizione))) v = c;
            if (v == null) return;
            e.verso = Vector3.RotateTowards(e.verso, (v.Petto - e.posizione).normalized, gradi * Mathf.Deg2Rad * Tempo.Istante, 0f).normalized;
        }

        internal void Scoppia(Entita e)
        {
            e.finita = true;
            Volo volo = e.volo;
            if (volo.scoppio > 0f)
            {
                Lampo(e.autore, Suolo(e.posizione), volo.scoppio, e.dati.spell);
                InvestiColate(e.spell, e.posizione, volo.scoppio, e.effetti.danno, e.effetti.reazione == Reazione.Pesante);
                foreach (Combattente v in combattenti)
                    if (Nemico(e.autore, v) && !e.giaColpiti.Contains(v.id) && Vector3.Distance(v.Petto, e.posizione) <= volo.scoppio + RaggioCorpo)
                        Sospendi(e.autore, v, e.effetti, e.dati.spell, e.istanza, e.posizione, false, volo.colpito);
            }
            volo.finisce?.Invoke(Suolo(e.posizione));
        }

        /// <summary>Toglie i proiettili degli altri vicini a un punto.</summary>
        internal int CancellaProiettili(Combattente c, float raggio)
        {
            int n = 0;
            foreach (Entita e in Tutte)
            {
                if (e.dati.genere != (int)GenereEntita.Proiettile || e.autore == c || e.finita || Vector3.Distance(e.posizione, c.Petto) > raggio) continue;
                e.finita = true;
                n++;
            }
            return n;
        }

        bool AltriDellaStessaSerie(Entita e)
        {
            foreach (Entita x in Tutte) if (x != e && !x.finita && x.istanza == e.istanza && x.dati.genere == e.dati.genere) return true;
            foreach (ColpoInSospeso c in sospesi) if (c.istanza == e.istanza) return true;
            return false;
        }

        static float DistanzaDalTratto(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }

        // ---------- raggi continui ----------

        // Esce da chi lancia e gira con lui. Se smette di lanciare, si spegne.
        void AvanzaRaggio(Entita e)
        {
            Combattente c = e.autore;
            if (c.a.inizio != e.istanza || c.a.azione == 0) { e.finita = true; return; }
            e.posizione = c.posizione;
            e.verso = Quaternion.Euler(0f, c.a.angolo, 0f) * Vector3.forward;
            if ((Ora - e.dati.inizio) % IstantiTraToccate != 0) return;
            foreach (Combattente v in combattenti)
            {
                if (!Nemico(c, v) || !NellaLinea(v.posizione, e.posizione, e.verso, e.dati.lunghezza, e.dati.larghezza / 2f)) continue;
                if (!Libero(c.Petto, v.Petto) || MuroInMezzo(c, c.Petto, v.Petto)) continue;
                e.giaColpiti.Add(v.id);
                ApplicaEffetti(c, v, e.effetti, e.dati.spell, e.istanza, e.verso, false);
            }
            foreach (Entita x in Tutte)
                if (Abbattibile(x, c) && NellaLinea(x.posizione, e.posizione, e.verso, e.dati.lunghezza, e.dati.larghezza / 2f + x.dati.raggio)) ColpisciBestia(x, c, e.effetti.danno, e.dati.spell);
        }

        // ---------- creature ----------

        bool Abbattibile(Entita e, Combattente chi) => !e.finita && e.bestia != null && e.vita > 0f && e.autore != chi && e.bestia.vita > 0f;

        internal void ColpisciBestia(Entita e, Combattente chi, float danno, int azione)
        {
            // Un colpo solo per istante: le spell a più colpi non la cancellano in un attimo.
            if (danno <= 0f || e.finita) return;
            e.vita -= danno;
            if (e.bestia.finta && e.autore.sottoclasse == Sottoclasse.Prisma) CaricaPotere(e.autore, 10f);
            if (e.vita > 0f) return;
            e.finita = true;
            Lampo(e.autore, e.posizione, 1.2f, e.dati.spell);
            e.bestia.abbattuta?.Invoke(chi);
        }

        void AvanzaBestia(Entita e)
        {
            Bestia b = e.bestia;
            Combattente preda = null;
            foreach (Combattente v in combattenti)
                if (Nemico(e.autore, v) && !v.s.Ha(Stato.InVolo, Ora) && (!v.s.Ha(Stato.Invisibile, Ora) || b.aspetto == AspettoCreatura.Segugio) && (preda == null || Distanza(v.posizione, e.posizione) < Distanza(preda.posizione, e.posizione))) preda = v;
            if (preda == null || b.velocita <= 0f && b.morso == null && b.dannoAttorno <= 0f) return;

            bool furia = e.autore.s.Ha(Stato.Frenesia, Ora);
            Vector3 d = preda.posizione - e.posizione;
            d.y = 0f;
            float distanza = d.magnitude, passo = b.velocita * (furia ? 1.4f : 1f) * Tempo.Istante;
            if (d.sqrMagnitude > 0.01f) e.verso = d.normalized;
            if (b.finta) { MuoviCopia(e, preda, passo); return; }
            if (!b.ferma && distanza > b.portata * 0.75f) e.posizione = Suolo(e.posizione + e.verso * Mathf.Min(passo, distanza) + Vector3.up);

            if (b.dannoAttorno > 0f && distanza <= b.portata + RaggioCorpo && (Ora - e.dati.inizio) % IstantiTraToccate == 0)
            {
                float danno = b.dannoAttorno * IstantiTraToccate * Tempo.Istante;
                Infliggi(e.autore, preda, danno, false, 0);
                Morso(e, danno);
            }
            if (b.morso == null || Ora < e.prossimoMorso || distanza > b.portata + 0.5f) return;
            e.prossimoMorso = Ora + Tempo.Istanti(b.ogni * (furia ? 0.65f : 1f));
            Combattente vittima = preda;
            Annuncia(e.autore, vittima, Numeri.PreparazioneMorso, b.morso, e.dati.spell, () => e.posizione, () => !e.finita && Distanza(vittima.posizione, e.posizione) <= b.portata + 1f,
                v => { Morso(e, b.morso.danno); b.mentreMorde?.Invoke(v); });
        }

        void Morso(Entita e, float danno)
        {
            CaricaPotere(e.autore, danno * Numeri.PotereDaCreatura);
            if (e.autore.s.Ha(Stato.Frenesia, Ora)) Cura(e.autore, danno * 0.5f);
        }

        // Una copia gira attorno all'avversario come farebbe chi l'ha creata.
        void MuoviCopia(Entita e, Combattente preda, float passo)
        {
            if (e.bestia.ferma) return;
            Vector3 d = preda.posizione - e.posizione;
            d.y = 0f;
            float voluta = 4f + e.numero % 3 * 1.5f;
            Vector3 lato = Vector3.Cross(Vector3.up, e.verso) * (e.numero % 2 == 0 ? 1f : -1f);
            Vector3 v = d.magnitude > voluta + 1f ? e.verso + lato * 0.4f : d.magnitude < voluta - 1f ? -e.verso + lato : lato;
            e.posizione = SulFoglio(e.posizione + v.normalized * passo, 1f);
        }

        void TogliFinite()
        {
            for (int i = entita.Count - 1; i >= 0; i--)
            {
                if (i >= entita.Count || !entita[i].finita) continue;
                Entita e = entita[i];
                entita.RemoveAt(i);
                if (e.pezzo != null) { CrollaCioCheRegge(e); colate.Remove(e); }
                e.bestia?.sparita?.Invoke(e.posizione);
                e.allaFine?.Invoke();
                Finita?.Invoke(e);
            }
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

                foreach (ColpoAnnunciato x in annunci)
                    if (x.vittima == v && x.arriva()) Proponi(x.istanza, x.impatto + (uint)v.ritardo, x.azione, x.da());

                foreach (Combattente autore in combattenti)
                    if (Nemico(v, autore) && autore.a.azione != 0 && autore.a.impatto + (uint)v.ritardo > Ora && autore.azioneRisolta != autore.a.inizio && InTempo(autore) && Minaccia(autore, v))
                        Proponi(autore.a.inizio, autore.a.impatto + (uint)v.ritardo, autore.a.azione, autore.posizione);

                foreach (Entita e in Tutte)
                    if (e.dati.genere == (int)GenereEntita.Proiettile && e.autore != v && !e.finita && !e.giaColpiti.Contains(v.id) && ArrivaTra(e, v, out float secondi))
                        Proponi(e.istanza, Ora + Tempo.Istanti(secondi) + (uint)v.ritardo, e.dati.spell, e.posizione);
            }

            AnnunciaCast(v);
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

        // Una castata si schiva solo alla fine: prima c'è tutta la barra per fermarla.
        bool InTempo(Combattente autore) => autore.a.azione <= 0 || !Schede.Trova(autore.a.azione).Castata || autore.a.impatto <= Ora + Tempo.Istanti(Numeri.FinestraNormale);

        // Dice a chi si difende quale cast può fermare. Nel fumo, al buio o dietro una colonna non si vede e non si ferma.
        void AnnunciaCast(Combattente v)
        {
            v.s.castIstanza = 0;
            if (!v.Vivo) return;
            foreach (Combattente autore in combattenti)
            {
                if (!Nemico(v, autore) || !Fermabile(autore) || !Vede(v, autore) || !Libero(v.Petto, autore.Petto)) continue;
                v.s.castIstanza = autore.a.inizio;
                v.s.castImpatto = autore.a.impatto + (uint)v.ritardo;
                v.s.castSpell = autore.a.azione;
                return;
            }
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
            if (spell.minacciaInLinea > 0f)
                return NellaLinea(v.posizione, autore.posizione, Quaternion.Euler(0f, autore.a.angolo, 0f) * Vector3.forward, spell.portata + 0.5f, spell.minacciaInLinea + 0.6f);
            if (spell.raggioMinaccia <= 0f) return false;
            if (spell.minacciaSulGhiaccio) return VicinoAlGhiaccio(autore, v, spell.raggioMinaccia);
            Vector3 centroMinaccia = spell.minacciaNelPunto ? Limita(autore, autore.a.mira, spell.portata) : autore.posizione;
            return Vector3.Distance(centroMinaccia, v.posizione) <= spell.raggioMinaccia + RaggioCorpo + (spell.minacciaNelPunto ? 0.5f : Margine);
        }

        internal bool VicinoAlGhiaccio(Combattente autore, Combattente v, float raggio)
        {
            if (Ora < v.s.congelatoFino) return true;
            foreach (Entita e in Tutte)
                if (e.Ghiaccio && e.autore == autore && e.Contiene(v.posizione, Ora, raggio)) return true;
            return false;
        }

        static bool ArrivaTra(Entita e, Combattente v, out float secondi)
        {
            Vector3 d = v.Petto - e.posizione;
            float lungo = Vector3.Dot(d, e.verso), scoppio = e.volo.scoppio;
            secondi = Mathf.Max(0f, lungo - RaggioCorpo) / e.dati.velocita;
            if (lungo < -0.5f || secondi > 0.6f || !e.tornando && lungo > e.portata - e.percorso + 1f + scoppio) return false;
            return (d - e.verso * lungo).magnitude <= e.dati.raggio + RaggioCorpo + 0.35f + scoppio * 0.7f;
        }
    }
}
