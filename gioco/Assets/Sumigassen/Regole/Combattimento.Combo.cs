using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>L'ingrediente che una spell di reazione lascia addosso a un avversario: per due secondi un compagno può completarla.</summary>
    sealed class Segno
    {
        public Combattente autore;
        public uint fino;
    }

    // Giocare in squadra: cure ai compagni, stagger comune, combo e segnale oro.
    public sealed partial class Combattimento
    {
        /// <summary>I danni di una combo portano il suo numero sommato a questo, per non confondersi con quelli di una spell.</summary>
        public const int DaCombo = 100000;

        sealed class Infusa
        {
            public uint istanza, fino;
            public Combattente a, b;
        }

        readonly List<Infusa> infuse = new();
        readonly Dictionary<(int, int), uint> ricaricaCombo = new();

        /// <summary>Una combo è riuscita: quale, chi l'ha cominciata, chi l'ha completata, su chi, e se era un'infusione.</summary>
        public event Action<Combo, Combattente, Combattente, Combattente, bool> ComboFatta;

        // ---------- cure e protezioni ----------

        internal Combattente ScegliCompagno(Combattente io, float portata)
        {
            if (io.compagno < 0) return null;
            Combattente migliore = null;
            foreach (Combattente v in combattenti)
            {
                if (!Alleato(io, v) || Distanza(v.posizione, io.posizione) > portata) continue;
                if (v.id == io.compagno) return v;
                if (migliore == null || Distanza(v.posizione, io.posizione) < Distanza(migliore.posizione, io.posizione)) migliore = v;
            }
            return migliore;
        }

        // Il compagno scelto con G; senza una scelta, chi ne ha più bisogno. I potenziamenti senza scelta restano a chi li lancia.
        internal Combattente ScegliBeneficiario(Combattente io, Spell spell)
        {
            if (!spell.aCompagno || io.squadra == 0 || io.compagno < 0) return io;
            Combattente migliore = io;
            foreach (Combattente v in combattenti)
            {
                if (!Alleato(io, v) || Distanza(v.posizione, io.posizione) > Numeri.PortataCompagno) continue;
                if (v.id == io.compagno) return v;
                if (spell.genere != Genere.Potenziamento && v.s.vita / v.VitaMassima < migliore.s.vita / migliore.VitaMassima - 0.05f) migliore = v;
            }
            return migliore;
        }

        internal void CuraDa(Combattente autore, Combattente chi, float quanto)
        {
            float prima = chi.s.vita;
            Cura(chi, quanto);
            if (chi == autore) return;
            float data = chi.s.vita - prima;
            autore.curaCompagni += data;
            // Curare un compagno carica il potere come curare sé stessi.
            if (autore.sottoclasse == Sottoclasse.Sacerdote) CaricaPotere(autore, data * 0.2f);
        }

        // ---------- stagger di squadra ----------

        // Lo riempiono tutti insieme, e non si azzera se qualcuno viene colpito.
        void StaggerDiSquadra(Combattente autore, Combattente v, int punti)
        {
            if (v.s.stagger >= Numeri.StaggerSquadra && Ora <= v.s.staggerProntoFino)
            {
                v.s.stagger = 0;
                v.staggerImmuneFino = Ora + Tempo.Istanti(Numeri.StaggerImmune);
                Controlla(autore, v, Controllo.Stordisce, Numeri.StaggerStordisce);
                return;
            }
            if (Ora < v.staggerImmuneFino) return;
            v.s.stagger = Mathf.Min(Numeri.StaggerSquadra, v.s.stagger + punti);
            v.staggerUltimo = Ora;
            if (v.s.stagger >= Numeri.StaggerSquadra) v.s.staggerProntoFino = Ora + Tempo.Istanti(Numeri.StaggerPronto);
        }

        void SvuotaStagger(Combattente c)
        {
            if (c.s.stagger <= 0) return;
            if (c.s.stagger >= Numeri.StaggerSquadra) { if (Ora > c.s.staggerProntoFino) c.s.stagger = 0; return; }
            uint fermo = Ora - c.staggerUltimo;
            if (fermo >= Tempo.Istanti(Numeri.StaggerSiSvuotaDopo) && fermo % Tempo.IstantiAlSecondo == 0) c.s.stagger--;
        }

        // ---------- chi risponde a un segnale ----------

        Combattente Trova(int id)
        {
            foreach (Combattente c in combattenti) if (c.id == id) return c;
            return null;
        }

        // Il segnale dell'istante prima è quello che il giocatore ha visto: chi ha premuto quel tasto sta rispondendo.
        void LeggiRisposte()
        {
            foreach (Combattente c in combattenti)
            {
                if (c.a.azione <= 0 || c.a.inizio == c.rispostaA || c.a.inizio + 3 < Ora) continue;
                if (c.s.comboTipo == 0 || c.a.posto != c.s.comboPosto) continue;
                c.rispostaA = c.a.inizio;
                c.rispostaSu = Trova(c.s.comboBersaglio);
                if (c.rispostaSu == null || c.s.comboTipo != (int)ComboTipo.Reazione) continue;
                // L'ingrediente aspetta chi ha già risposto: se il segnale c'era, premere funziona.
                foreach (Segno s in c.rispostaSu.ingredienti)
                    if (Alleato(c, s.autore)) s.fino = Max(s.fino, c.a.impatto + Tempo.Istanti(1f));
            }
        }

        // Prima dell'effetto: la mira va sul bersaglio segnato, e chi ha ricevuto energia la porta con sé.
        void PreparaCombo(Combattente c)
        {
            if (c.rispostaA == c.a.inizio && c.rispostaSu is { Vivo: true } v && Nemico(c, v))
            {
                Vector3 d = v.posizione - c.posizione;
                c.a.mira = v.posizione;
                c.a.angolo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            }
            foreach (Combattente b in combattenti)
                if (Alleato(c, b) && b.a.infonde && b.a.azione > 0 && b.rispostaSu == c && b.a.impatto == c.a.impatto)
                {
                    infuse.Add(new Infusa { istanza = c.a.inizio, fino = Ora + Tempo.Istanti(3.5f), a = c, b = b });
                    return;
                }
        }

        // Ciò che nasce a terra non aspetta di colpire qualcuno: la combo scatta dove cade.
        void FiniscePreparazione(Combattente c, Spell spell, Lancio lancio)
        {
            if (spell.mira != ModoMira.Punto || spell.raggioMinaccia > 0f || !TutteLeCombo.DaCombo(spell)) return;
            Infusa i = infuse.Find(x => x.istanza == c.a.inizio && x.a == c);
            if (i == null)
            {
                foreach (Combattente v in new List<Combattente>(combattenti)) if (Nemico(c, v) && Distanza(v.posizione, lancio.Punto) <= 3.2f) ToccaPerCombo(c, v, spell.id, c.a.inizio);
                return;
            }
            infuse.Remove(i);
            Vector3 dove = lancio.Punto;
            Combattente primo = null;
            foreach (Combattente v in combattenti) if (Nemico(c, v) && Distanza(v.posizione, dove) <= 4.5f && (primo == null || Distanza(v.posizione, dove) < Distanza(primo.posizione, dove))) primo = v;
            if (primo != null) Scatta(i.a, i.b, primo, true);
        }

        void ToccaPerCombo(Combattente autore, Combattente v, int azione, uint istanza)
        {
            if (!v.Vivo) return;
            Infusa i = infuse.Find(x => x.istanza == istanza && x.a == autore && Ora <= x.fino);
            if (i != null) { infuse.Remove(i); Scatta(i.a, i.b, v, true); return; }

            Spell spell = Schede.Trova(azione);
            if (!TutteLeCombo.DaCombo(spell)) return;
            foreach (Segno s in v.ingredienti)
            {
                if (Ora > s.fino + (uint)autore.ritardo || !Alleato(autore, s.autore) || !ProntaCombo(autore, s.autore)) continue;
                v.ingredienti.Remove(s);
                Scatta(s.autore, autore, v, false);
                return;
            }
            if (spell != TutteLeCombo.Reazione(autore.sottoclasse)) return;
            Segno mio = v.ingredienti.Find(x => x.autore == autore);
            if (mio == null) v.ingredienti.Add(mio = new Segno { autore = autore });
            mio.fino = Ora + Tempo.Istanti(Numeri.IngredienteDura);
        }

        static (int, int) Coppia(Combattente a, Combattente b) => a.id < b.id ? (a.id, b.id) : (b.id, a.id);
        bool ProntaCombo(Combattente a, Combattente b) => !ricaricaCombo.TryGetValue(Coppia(a, b), out uint q) || Ora >= q;

        // ---------- la combo ----------

        void Scatta(Combattente a, Combattente b, Combattente v, bool infusa)
        {
            Combo combo = TutteLeCombo.Di(a.sottoclasse, b.sottoclasse);
            ricaricaCombo[Coppia(a, b)] = Ora + Tempo.Istanti(Numeri.RicaricaCombo);
            float forza = (infusa ? 1.35f : 1f) * (combo.soffice ? 0.65f : 1f) * (combo.leggendaria ? 1.2f : 1f);
            float danno = combo.soffice ? Numeri.DannoSoffice * (infusa ? 1.35f : 1f) : (infusa ? Numeri.DannoInfusione : Numeri.DannoReazione) * (combo.leggendaria ? 1.2f : 1f);

            Entita e = Crea(GenereEntita.Combo, b, a.a.azione > 0 ? a.a.azione : TutteLeCombo.Reazione(a.sottoclasse).id, Suolo(v.posizione), (v.posizione - b.posizione).sqrMagnitude > 0.01f ? Piano(v.posizione - b.posizione) : b.fronte, 1.6f);
            e.dati.raggio = infusa ? 4.5f : 2.2f;
            e.dati.aspetto = combo.id;
            Mostra(e);

            foreach (Combattente c in new[] { a, b })
            {
                c.s.comboFatta = combo.id;
                c.s.comboFattaIstante = Ora;
                c.r.combo++;
            }
            int azione = DaCombo + combo.id;
            foreach (Combattente x in new List<Combattente>(combattenti))
            {
                bool centro_ = x == v;
                if (!Nemico(b, x) || !centro_ && (!infusa || Distanza(x.posizione, v.posizione) > 4.5f)) continue;
                float quanto = centro_ ? 1f : 0.6f;
                float fatto = Infliggi(b, x, danno * quanto, false, azione);
                Reagisci(x, fatto, Reazione.Pesante, Piano(x.posizione - b.posizione), azione);
                if (x.Vivo) Ingrediente(a, x, forza * quanto, azione);
                if (x.Vivo && b.sottoclasse != a.sottoclasse) Ingrediente(b, x, forza * quanto, azione);
                if (x.Vivo) StaggerDiSquadra(b, x, Numeri.StaggerDiCombo);
            }
            ComboFatta?.Invoke(combo, a, b, v, infusa);
        }

        static Vector3 Piano(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        // Cosa aggiunge ogni sottoclasse. I controlli seguono le regole di tutti: ripetuti valgono la metà, mai oltre due secondi.
        void Ingrediente(Combattente da, Combattente v, float forza, int azione)
        {
            switch (da.sottoclasse)
            {
                case Sottoclasse.Lava: Cola(da, 103, NuovaIstanza(), FormaMateria.Pozza, v.posizione, Piano(v.posizione - da.posizione), null, 1.9f * Mathf.Sqrt(forza), 0f, 0f, 0.35f, 0f, 14f * forza, 0f); break;
                case Sottoclasse.Plasma:
                    foreach (Combattente x in new List<Combattente>(combattenti)) if (Nemico(da, x) && Distanza(x.posizione, v.posizione) <= 3f) Infliggi(da, x, 20f * forza, false, azione);
                    break;
                case Sottoclasse.Cenere: Ammala(da, v, azione, 8f * forza, 3f); break;
                case Sottoclasse.Ghiaccio: Controlla(da, v, Controllo.Congela, 0.9f * forza); break;
                case Sottoclasse.ProfonditaMarine: Controlla(da, v, Controllo.Sospende, 0.8f * forza); break;
                case Sottoclasse.BestieMarine: Infliggi(da, v, 22f * forza, false, azione); Rallenta(v, 0.3f, 2f, false); break;
                case Sottoclasse.Fulmine:
                    Controlla(da, v, Controllo.Stordisce, 0.6f * forza);
                    Combattente vicino = null;
                    foreach (Combattente x in combattenti) if (x != v && Nemico(da, x) && Distanza(x.posizione, v.posizione) < 8f) vicino = x;
                    if (vicino != null) { Lampo(da, vicino.posizione, 1.2f, 0); Infliggi(da, vicino, 25f * forza, false, azione); }
                    break;
                case Sottoclasse.LamaDelVento: Controlla(da, v, Controllo.LanciaInAria, 0.8f * forza); break;
                case Sottoclasse.Vuoto: Controlla(da, v, Controllo.Silenzia, 1.2f * forza); RubaRisorsa(da, v, 15f * forza); break;
                case Sottoclasse.Fango: Infanga(v, 3); break;
                case Sottoclasse.Modellatore: Controlla(da, v, Controllo.Radica, 1.1f * forza); break;
                case Sottoclasse.Ossidiana: v.s.schegge = Mathf.Min(Numeri.ScheggeMassime, v.s.schegge + 3); Infliggi(da, v, 12f * forza, false, azione); break;
                case Sottoclasse.Warlock: Ammala(da, v, azione, 6f * forza, 4f); Rallenta(v, 0.3f, 2f, false); CaricaPotere(da, 12f); break;
                case Sottoclasse.Maledizioni: Controlla(da, v, Controllo.Terrorizza, 0.9f * forza); break;
                case Sottoclasse.Ombra: Controlla(da, v, Controllo.Acceca, 1.3f * forza); break;
                case Sottoclasse.Sacerdote:
                    foreach (Combattente x in combattenti) if (x == da || Alleato(da, x)) CuraDa(da, x, 30f * forza);
                    break;
                case Sottoclasse.Prisma: Controlla(da, v, Controllo.Acceca, 0.7f * forza); Infliggi(da, v, 16f * forza, false, azione); break;
                case Sottoclasse.PaladinoDelSole: Ammala(da, v, azione, 7f * forza, 3f); if (!v.s.Inarrestabile(Ora)) Interrompi(v); break;
            }
        }

        // ---------- il segnale oro ----------

        void AvanzaCombo()
        {
            infuse.RemoveAll(i => Ora > i.fino);
            foreach (Combattente c in combattenti) c.ingredienti.RemoveAll(s => Ora > s.fino + 12 || !s.autore.Vivo);
            foreach (Combattente c in combattenti) CercaSegnale(c);
        }

        void CercaSegnale(Combattente b)
        {
            b.s.comboTipo = 0;
            if (b.squadra == 0 || !b.s.PuoAgire(Ora) || b.a.azione != 0 || b.s.SenzaSpell(Ora)) return;
            Spell reazione = TutteLeCombo.Reazione(b.sottoclasse), infusione = TutteLeCombo.Infusione(b.sottoclasse);

            // Prima l'ingrediente addosso a un avversario: dura poco.
            foreach (Combattente v in combattenti)
            {
                if (!Nemico(b, v) || v.ingredienti.Count == 0 || !Vede(b, v)) continue;
                foreach (Segno s in v.ingredienti)
                {
                    if (Ora >= s.fino || !Alleato(b, s.autore) || !ProntaCombo(b, s.autore)) continue;
                    foreach (Spell x in infusione.Preparazione <= reazione.Preparazione ? new[] { infusione, reazione } : new[] { reazione, infusione })
                    {
                        if (!Adatta(b, x, out int posto) || Tempo.Mancano(s.fino, Ora) < Mathf.Min(x.Preparazione, 0.2f) || x.Preparazione > Numeri.IngredienteDura) continue;
                        float distanza = Distanza(v.posizione, b.posizione), arriva = x.portata > 0f ? x.portata : Mathf.Max(3f, x.raggioMinaccia);
                        if (distanza > arriva + 0.3f || !Libero(b.Petto, v.Petto)) continue;
                        Accendi(b, ComboTipo.Reazione, posto, s.fino, v.id, s.autore);
                        return;
                    }
                }
            }
            // Poi un compagno che sta caricando la sua spell da infondere.
            foreach (Combattente a in combattenti)
            {
                if (!Alleato(b, a) || a.a.infonde || !Fermabile(a) || a.a.azione != TutteLeCombo.Infusione(a.sottoclasse).id || !ProntaCombo(a, b)) continue;
                if (a.a.impatto < Ora + Tempo.Istanti(0.25f) || Distanza(a.posizione, b.posizione) > Numeri.PortataInfusione || GiaInfusa(a)) continue;
                if (!Adatta(b, infusione, out int posto) && !Adatta(b, reazione, out posto)) continue;
                Accendi(b, ComboTipo.Infusione, posto, a.a.impatto, a.id, a);
                return;
            }
        }

        bool GiaInfusa(Combattente a)
        {
            foreach (Combattente x in combattenti) if (x.a.infonde && x.a.azione > 0 && x.rispostaSu == a) return true;
            return false;
        }

        // È nel set, è carica e c'è abbastanza risorsa.
        bool Adatta(Combattente b, Spell x, out int posto)
        {
            posto = TutteLeCombo.Posto(b.set, x.id);
            return posto > 0 && Azioni.Impedimento(b.a, b.s, b.set, posto, Ora) == null;
        }

        static void Accendi(Combattente b, ComboTipo tipo, int posto, uint fino, int su, Combattente con)
        {
            b.s.comboTipo = (int)tipo;
            b.s.comboPosto = posto;
            b.s.comboFino = fino;
            b.s.comboBersaglio = su;
            b.s.comboQuale = TutteLeCombo.Di(con.sottoclasse, b.sottoclasse).id;
        }
    }
}
