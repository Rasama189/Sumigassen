using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    // La lava come materia: si lancia, brucia, salda, diventa roccia che si impila, crolla e reagisce agli altri elementi.
    public sealed partial class Combattimento
    {
        const float GradinoGiu = 0.45f, GradinoSu = 0.6f;

        readonly List<Entita> colate = new();
        /// <summary>Le colate in scena, liquide o di roccia.</summary>
        public IReadOnlyList<Entita> Colate => colate;

        // ---------- il mondo con la roccia sopra ----------

        internal bool Solida(Entita e) => !e.finita && Ora >= e.dati.calore.Roccia;

        /// <summary>Vero se tra due punti non c'è nulla di solido: né l'arena né la roccia.</summary>
        public bool Libero(Vector3 da, Vector3 a) => mondo.Libero(da, a) && RocciaInMezzo(da, a) == null;

        internal Entita RocciaInMezzo(Vector3 da, Vector3 a)
        {
            foreach (Entita e in colate) if (Solida(e) && e.Sagoma.Ferma(da, a)) return e;
            return null;
        }

        /// <summary>Il punto su cui ci si appoggia sotto una posizione: il foglio, un ostacolo o la roccia.</summary>
        public Vector3 Suolo(Vector3 punto)
        {
            Vector3 s = mondo.Suolo(punto);
            foreach (Entita e in colate)
                if (Solida(e) && e.Sagoma.Cima(punto, out float cima, out _) && cima <= punto.y + 1f && cima > s.y) s.y = cima;
            return s;
        }

        /// <summary>Se un corpo è rimasto dentro la roccia lo porta in cima.</summary>
        public Vector3 Rialza(Vector3 p)
        {
            foreach (Entita e in colate) if (Solida(e)) e.Sagoma.Rialza(ref p);
            return p;
        }

        /// <summary>Vero se in quel punto c'è lava altrui ancora calda.</summary>
        internal bool Scotta(Combattente chi, Vector3 p)
        {
            foreach (Entita e in colate)
                if (!e.finita && Nemico(e.autore, chi) && Ora >= e.dati.tocca && !Solida(e) && NellaColata(e, p, 0.3f)) return true;
            return false;
        }

        // Dove si appoggia altra lava: basta che il pezzo sotto abbia toccato terra, non serve che sia già freddo.
        float Appoggio(Vector3 p, out Entita sopra)
        {
            float quota = mondo.Suolo(p).y;
            sopra = null;
            foreach (Entita e in colate)
                if (!e.finita && e.pezzo.toccata && e.Sagoma.Cima(p, out float cima, out _) && cima <= p.y + 1f && cima > quota) { quota = cima; sopra = e; }
            return quota;
        }

        bool SulFoglio(float x, float z) => Mathf.Abs(x - centro.x) < Arena.MezzoLato - 0.1f && Mathf.Abs(z - centro.z) < Arena.MezzoLato - 0.1f;

        // ---------- nascita ----------

        /// <summary>
        /// Una colata nuova. Tocca terra quando il getto arriva, poi si raffredda da sola. Restituisce null se lì non c'è più spazio in altezza.
        /// </summary>
        public Entita Cola(Combattente autore, int spell, uint istanza, FormaMateria forma, Vector3 punto, Vector3 verso, Vector3? da, float raggio, float larghezza, float lunghezza, float altezza, float velocita, float scotta, float ritardo)
        {
            // Il centro resta sul foglio: nessun pezzo nasce nel vuoto.
            float m = Arena.MezzoLato - (forma == FormaMateria.Passerella ? 0.3f : 1.2f);
            punto.x = centro.x + Mathf.Clamp(punto.x - centro.x, -m, m);
            punto.z = centro.z + Mathf.Clamp(punto.z - centro.z, -m, m);
            punto.y = Appoggio(punto + Vector3.up * 0.5f, out Entita sotto);
            // Sopra una roccia la lava si allarga meno: così si costruisce, invece di colare via tutta.
            if (sotto != null && forma == FormaMateria.Pozza) raggio *= 0.75f;
            altezza = Mathf.Min(altezza, Numeri.AltezzaRoccia - (punto.y - centro.y));
            if (altezza < 0.15f) return null;

            Entita e = Crea(GenereEntita.Colata, autore, spell, punto, verso, 60f);
            e.istanza = istanza;
            e.pezzo = new Pezzo { scotta = scotta, sotto = sotto?.numero ?? 0 };
            e.dati.forma = (int)forma;
            e.dati.raggio = raggio;
            e.dati.larghezza = larghezza;
            e.dati.lunghezza = lunghezza;
            e.dati.altezza = altezza;
            e.dati.velocita = velocita;
            e.dati.origine = da ?? punto + Vector3.down * 1.2f;
            float arriva = forma == FormaMateria.Passerella ? 0.3f : new Getto(e.dati.origine, punto).Volo;
            e.dati.tocca = Ora + Tempo.Istanti(ritardo + arriva);
            e.dati.calore = Calore.Nuovo(e.dati.tocca);
            Adagia(e);
            if (forma == FormaMateria.Passerella && e.dati.lunghezza < 1.5f) { entita.Remove(e); return null; }
            Scade(e);
            colate.Add(e);
            Mostra(e);
            return e;
        }

        static void Scade(Entita e) => e.dati.fine = e.dati.calore.Roccia + Tempo.Istanti(Numeri.DurataRoccia);

        // Densa com'è, la lava segue i dislivelli piccoli e si ferma sui bordi alti, contro le pareti e al margine del foglio.
        void Adagia(Entita e)
        {
            Sagoma s = e.Sagoma;
            Vector3 c = e.posizione;
            if (s.Tonda)
            {
                const int Passi = 12;
                for (int i = 0; i < Sagoma.Campioni; i++)
                {
                    Vector3 d = s.Direzione(i);
                    float prima = c.y, quanto = 1f;
                    for (int k = 1; k <= Passi; k++)
                    {
                        Vector3 p = c + d * (s.raggio * k / Passi);
                        p.y = c.y + 1.5f;
                        float qui = SulFoglio(p.x, p.z) ? Appoggio(p, out _) : -9f;
                        if (qui > prima - GradinoGiu && qui < prima + GradinoSu) { prima = qui; continue; }
                        quanto = Mathf.Max(0.12f, (k - 0.6f) / Passi);
                        break;
                    }
                    Sagoma.Scrivi(ref e.dati, i, quanto, false);
                }
                return;
            }
            if (s.forma == FormaMateria.Muro)
            {
                for (int i = 0; i < Sagoma.Campioni; i++)
                {
                    Vector3 p = c + s.lato * ((i / (Sagoma.Campioni - 1f) - 0.5f) * s.larghezza);
                    p.y = c.y + 1f;
                    Sagoma.Scrivi(ref e.dati, i, SulFoglio(p.x, p.z) ? Mathf.Clamp(Appoggio(p, out _) - centro.y, 0f, c.y - centro.y + s.altezza) : c.y - centro.y, true);
                }
                return;
            }
            // Una passerella prima misura fin dove arriva, poi divide quel tratto nei sedici campioni.
            float lunga = 0f, quota = c.y;
            for (float x = 0.5f; x <= s.lunghezza; x += 0.5f)
            {
                Vector3 p = c + s.verso * x;
                p.y = quota + 1.5f;
                if (!SulFoglio(p.x, p.z)) break;
                float qui = Appoggio(p, out _);
                if (qui > quota + GradinoSu) break;
                quota = qui;
                lunga = x;
            }
            e.dati.lunghezza = lunga;
            quota = c.y;
            for (int i = 0; i < Sagoma.Campioni; i++)
            {
                Vector3 p = c + s.verso * (lunga * i / (Sagoma.Campioni - 1f));
                p.y = quota + 1.5f;
                quota = Mathf.Min(Appoggio(p, out _), quota + GradinoSu);
                Sagoma.Scrivi(ref e.dati, i, quota - centro.y, true);
            }
        }

        // ---------- ogni istante ----------


        bool NellaColata(Entita e, Vector3 p, float margine = 0f)
        {
            Sagoma s = e.Sagoma;
            if (margine > 0f && s.Distanza(p) <= margine && p.y > e.posizione.y - 0.6f && p.y < e.posizione.y + e.dati.altezza + 0.4f) return true;
            return s.Cima(p, e.dati.Arrivata(Ora), out float cima, out float sotto) && p.y < Mathf.Max(cima, sotto + 0.15f) + 0.25f && p.y > sotto - 0.6f;
        }

        void AvanzaColata(Entita e)
        {
            Pezzo x = e.pezzo;
            if (!x.toccata)
            {
                BruciaIlGetto(e);
                if (Ora < e.dati.calore.da) return;
                x.toccata = true;
                IncontraITerreni(e);
            }
            if (Ora >= e.dati.calore.Roccia)
            {
                if (x.solida) return;
                x.solida = true;
                foreach (Combattente v in combattenti)
                {
                    if (!v.Vivo || !NellaColata(e, v.posizione)) continue;
                    // Chi è dentro nel momento in cui indurisce resta preso. Chi l'ha creata no: si ritrova solo in cima.
                    if (Nemico(e.autore, v)) Salda(v);
                    v.nellaLavaDa = 0;
                }
                return;
            }

            bool crosta = e.dati.calore.Fase(Ora) == FaseMateria.Crosta;
            foreach (Combattente v in combattenti)
            {
                if (!Nemico(e.autore, v) || v.s.Ha(Stato.InVolo, Ora) || !NellaColata(e, v.posizione)) continue;
                Scotta(e, v);
                if (!v.s.Inarrestabile(Ora) && crosta) Rallenta(v, Numeri.RallentaCrosta, 0.2f, false);

                // Stare in due pezzi insieme conta una volta sola, sia per il danno sia per la saldatura.
                if (v.nellaLavaUltimo == Ora) continue;
                if (v.nellaLavaDa == 0 || Ora > v.nellaLavaUltimo + 2) v.nellaLavaDa = Ora;
                v.nellaLavaUltimo = Ora;
                if (Ora - v.nellaLavaDa >= Tempo.Istanti(Numeri.PrimaDiSaldare)) { Salda(v); v.nellaLavaDa = Ora; }
                if ((Ora - v.nellaLavaDa) % IstantiTraToccate == 0) Infliggi(e.autore, v, x.alSecondo * (crosta ? 0.5f : 1f) * IstantiTraToccate * Tempo.Istante, false, 0);
            }
        }

        // Finché è allungata brucia chi tocca tutto il corpo, non solo la testa.
        void BruciaIlGetto(Entita e)
        {
            if (e.dati.origine.y < e.posizione.y || Ora < e.dati.inizio) return;
            var g = new Getto(e.dati.origine, e.posizione);
            float t = Tempo.Secondi(Ora - e.dati.inizio), testa = g.Testa(t), coda = g.Coda(t);
            for (int i = 0; i <= 8; i++)
            {
                Vector3 p = g.Punto(Mathf.Lerp(coda, testa, i / 8f));
                foreach (Combattente v in combattenti)
                {
                    // Il corpo va dai piedi alla testa: conta il punto più vicino.
                    Vector3 corpo = v.posizione + Vector3.up * Mathf.Clamp(p.y - v.posizione.y, 0.2f, 1.7f);
                    if (Nemico(e.autore, v) && !v.s.Ha(Stato.InVolo, Ora) && Vector3.Distance(corpo, p) < 0.45f + RaggioCorpo) Scotta(e, v);
                }
            }
        }

        void Scotta(Entita e, Combattente v)
        {
            if (e.pezzo.scotta <= 0f || !e.pezzo.scottati.Add(v.id)) return;
            Vector3 verso = v.posizione - e.autore.posizione;
            verso.y = 0f;
            float danno = Infliggi(e.autore, v, e.pezzo.scotta, false, e.dati.spell);
            Reagisci(v, danno, Reazione.Pancia, verso.sqrMagnitude > 0.01f ? verso.normalized : e.autore.fronte, e.dati.spell);
        }

        internal void Salda(Combattente v)
        {
            if (Ora < v.saldabileDa || v.s.Inarrestabile(Ora) || Ora < v.s.bozzoloFino) return;
            uint dura = Tempo.Istanti(Numeri.DurataSaldatura * (1f - v.doti.controllo));
            v.s.saldatoFino = Ora + dura;
            v.saldabileDa = v.s.saldatoFino + Tempo.Istanti(Numeri.TraDueSaldature);
        }

        // ---------- danni e crollo ----------

        /// <summary>Colpisce la roccia. I colpi pesanti ne fanno il doppio.</summary>
        internal void Scheggia(Entita e, float danno, bool pesante)
        {
            if (danno <= 0f || e.finita || !Solida(e)) return;
            e.pezzo.vita -= danno * (pesante ? 2f : 1f);
            if (e.pezzo.vita <= 0f) { e.finita = true; return; }
            int crepe = Mathf.Clamp(3 - (int)(e.pezzo.vita / Numeri.VitaRoccia * 3.999f), 0, 3);
            if (crepe == e.dati.crepe) return;
            e.dati.crepe = crepe;
            Aggiornata(e);
        }

        // Se cede quello sotto, cadono anche quelli sopra. Lo chiama TogliFinite per ogni colata che finisce.
        void CrollaCioCheRegge(Entita e)
        {
            foreach (Entita x in colate)
                if (x.pezzo.sotto == e.numero && !x.finita) { x.finita = true; CrollaCioCheRegge(x); }
        }

        // ---------- reazioni ----------

        /// <summary>Una spell tocca un punto: la roccia si scheggia e la materia reagisce all'elemento.</summary>
        internal void InvestiColate(Spell spell, Vector3 punto, float raggio, float danno, bool pesante)
        {
            for (int i = 0; i < colate.Count; i++)
                if (Tocca(colate[i], punto, raggio)) Investi(colate[i], spell, danno, pesante);
        }

        internal void InvestiColate(Spell spell, Vector3 da, Vector3 verso, float lunga, float mezzaLarga, float danno, bool pesante)
        {
            for (int i = 0; i < colate.Count; i++)
                for (float x = 0f; x <= lunga; x += 0.5f)
                    if (Tocca(colate[i], da + verso * x, mezzaLarga)) { Investi(colate[i], spell, danno, pesante); break; }
        }

        static bool Tocca(Entita e, Vector3 p, float raggio) =>
            !e.finita && e.pezzo.toccata && p.y > e.posizione.y - 2f && p.y < e.posizione.y + e.dati.altezza + 1.8f && e.Sagoma.Distanza(p) <= raggio;

        void Investi(Entita e, Spell spell, float danno, bool pesante)
        {
            if (!Reagisce(e, spell)) Scheggia(e, danno, pesante);
        }

        /// <summary>Acqua e aria raffreddano, il fuoco riscioglie. Vale per le spell di chiunque.</summary>
        internal bool Reagisce(Entita e, Spell spell)
        {
            if (spell == null || e.finita) return false;
            switch (Schede.ElementoDi(spell.sottoclasse))
            {
                case Elemento.Acqua:
                    if (!e.dati.calore.Affretta(Ora, Calore.RitmoAcqua)) return false;
                    Vapora(e.autore, e.posizione, e.dati, e.dati.spell);
                    break;
                case Elemento.Aria:
                    if (!e.dati.calore.Affretta(Ora, Calore.RitmoAria)) return false;
                    break;
                case Elemento.Fuoco:
                    if (!spell.Riscioglie || !Solida(e)) return false;
                    e.dati.calore.Riscalda(Ora);
                    e.dati.crepe = 0;
                    e.pezzo.solida = false;
                    e.pezzo.vita = Numeri.VitaRoccia;
                    e.pezzo.scottati.Clear();
                    CrollaCioCheRegge(e);
                    break;
                default: return false;
            }
            Scade(e);
            Aggiornata(e);
            return true;
        }

        // La lava che cade sul ghiaccio lo scioglie; sull'acqua indurisce subito; mentre tutto gela si raffredda in fretta.
        void IncontraITerreni(Entita e)
        {
            foreach (Entita x in Tutte)
            {
                if (x.finita || x.suolo == null || x.spell == null || Schede.ElementoDi(x.spell.sottoclasse) != Elemento.Acqua) continue;
                if (x.Ovunque) { if (x.Ghiaccio && e.dati.calore.Affretta(Ora, Calore.RitmoAria)) { Scade(e); Aggiornata(e); } continue; }
                if ((GenereEntita)x.dati.genere is not (GenereEntita.Zona or GenereEntita.Striscia) || x.suolo.fumo || x.suolo.segue != null || !x.Contiene(e.posizione, Ora, e.dati.raggio * 0.6f)) continue;
                if (x.Ghiaccio) { x.finita = true; Vapora(e.autore, e.posizione, e.dati, e.dati.spell); }
                else Reagisce(e, x.spell);
            }
        }

        // Nasconde chi c'è dentro, chiunque sia.
        void Vapora(Combattente autore, Vector3 dove, in DatiEntita d, int spell)
        {
            float raggio = Mathf.Clamp((FormaMateria)d.forma == FormaMateria.Muro ? d.larghezza / 2f : d.forma == (int)FormaMateria.Passerella ? 3f : d.raggio, 1.5f, 5f) + 0.4f;
            Entita z = Crea(GenereEntita.Zona, autore, spell, dove, autore.fronte, Numeri.DurataVapore);
            z.dati.raggio = raggio;
            z.dati.aspetto = (int)AspettoCreatura.Vapore;
            z.suolo = new Suolo { fumo = true, stato = Stato.NelFumo, ancheChiLancia = true };
            Mostra(z);
        }
    }
}
