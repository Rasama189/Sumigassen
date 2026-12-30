using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// Segue un match dal Via alla fine e ricorda ciò che serve alle medaglie: chi ha colpito chi, come e da dove.
    /// Gira solo sul server, o nel simulatore. Non cambia nulla del combattimento.
    /// </summary>
    public sealed class Cronaca
    {
        const float SecondiDaUnColpo = 4f, AltoAbbastanza = 1f, Lontano = 18f;
        /// <summary>Sotto questa parte della vita degli avversari, una vittoria per caduta altrui è regalata.</summary>
        const float DannoPerMeritare = 0.2f;

        sealed class Nota
        {
            public readonly Fatti f = new();
            public readonly HashSet<int> spell = new(), combo = new();
            public readonly List<uint> quando = new();
            public Combattente ultimoNemico;
            public uint ultimoColpo;
            public int diFila;
            public bool fuori, eliminato, vuoto;
            public uint eliminatoA;
            public uint azioneVista;
            /// <summary>I compagni aiutati mentre erano sotto il 20% di vita.</summary>
            public readonly HashSet<Combattente> aiutati = new();
            public float curaPrima;
        }

        readonly Combattimento arena;
        readonly Elemento elementoArena;
        readonly int taglia;
        readonly Dictionary<Combattente, Nota> note = new();
        uint inizio, ora;

        public Cronaca(Combattimento arena, int taglia, Elemento elementoArena)
        {
            this.arena = arena;
            this.taglia = taglia;
            this.elementoArena = elementoArena;
            arena.Danneggiato += Colpito;
            arena.Eliminato += Eliminato;
            arena.ComboFatta += Combo;
        }

        /// <summary>Da chiamare quando il match comincia davvero.</summary>
        public void Comincia(uint quando)
        {
            note.Clear();
            inizio = ora = quando;
            foreach (Combattente c in arena.Combattenti) note[c] = new Nota();
        }

        Nota Di(Combattente c) => note.TryGetValue(c, out Nota n) ? n : note[c] = new Nota();
        float Resta => Numeri.DurataMatch - Tempo.Secondi(ora - inizio);

        /// <summary>Da chiamare a ogni istante, dopo il combattimento.</summary>
        public void Istante(uint quando)
        {
            ora = quando;
            foreach (Combattente c in arena.Combattenti)
            {
                Nota n = Di(c);
                if (!c.Vivo || n.eliminato) continue;
                if (c.a.azione > 0 && c.a.inizio != n.azioneVista && !c.a.infonde) { n.azioneVista = c.a.inizio; n.spell.Add(c.a.azione); }

                Vector3 d = c.posizione - c.centro;
                if (d.y <= Arena.QuotaEliminazione) { Cade(c, n); continue; }
                bool nelVuoto = d.y < -0.4f && (Mathf.Abs(d.x) > Arena.MezzoLato - 0.5f || Mathf.Abs(d.z) > Arena.MezzoLato - 0.5f);
                if (nelVuoto) n.vuoto = true;
                else if (n.vuoto && d.y > -0.05f) { n.vuoto = false; n.f.salvatoDalMargine = true; }

                if (c.curaCompagni > n.curaPrima + 5f)
                    foreach (Combattente v in arena.Combattenti) if (arena.Alleato(c, v) && v.s.vita / v.VitaMassima < 0.25f) n.aiutati.Add(v);
                if (c.curaCompagni > n.curaPrima + 5f) n.curaPrima = c.curaCompagni;
            }
        }

        void Colpito(Combattente autore, Combattente v, float danno, int azione)
        {
            Nota a = Di(autore), b = Di(v);
            if (autore == v) return;
            b.ultimoNemico = autore;
            b.ultimoColpo = ora;
            // Il danno nel tempo non conta come colpo, né per chi lo fa né per chi lo subisce.
            if (azione == 0) return;
            a.diFila++;
            a.f.colpiDiFila = Math.Max(a.f.colpiDiFila, a.diFila);
            b.diFila = 0;
        }

        void Combo(Combo c, Combattente a, Combattente b, Combattente _, bool __)
        {
            foreach (Combattente x in new[] { a, b }) { Nota n = Di(x); n.f.combo++; n.combo.Add(c.id); }
        }

        void Eliminato(Combattente v, Combattente autore, int azione)
        {
            Nota n = Di(v);
            if (n.eliminato) return;
            n.eliminato = true;
            n.eliminatoA = ora;
            if (autore == v) return;
            Nota a = Di(autore);
            Fatti f = a.f;
            Conta(autore, a);
            Spell spell = azione > 0 && azione < Combattimento.DaCombo ? Schede.Trova(azione) : null;
            float distanza = Vector3.Distance(autore.posizione, v.posizione);
            f.conUltimate |= spell?.Ultimate == true;
            f.inMischia |= azione == Azioni.AttaccoBase || spell != null && spell.portata is > 0f and < 4f && distanza < 4.5f;
            f.daLontano |= distanza >= Lontano;
            f.inAria |= autore.posizione.y - arena.Suolo(autore.posizione).y > 0.5f;
            f.dallAlto |= autore.posizione.y - v.posizione.y >= AltoAbbastanza;
            f.rimandato |= azione == Combattimento.Rimandato;
            if (azione < Combattimento.DaCombo || TutteLeCombo.Trova(azione - Combattimento.DaCombo) is not { } combo) return;
            f.conLeggendaria |= combo.leggendaria;
            f.conSoffice |= combo.soffice;
        }

        void Conta(Combattente chi, Nota a)
        {
            a.f.eliminazioni++;
            a.quando.Add(ora);
            int k = a.quando.Count;
            a.f.doppietta |= k >= 2 && Tempo.Secondi(ora - a.quando[k - 2]) <= 5f;
            a.f.tripletta |= k >= 3 && Tempo.Secondi(ora - a.quando[k - 3]) <= 10f;
            a.f.allUltimo |= Resta is >= 0f and <= 5f;
        }

        // Fuori dal foglio: è merito di chi lo ha appena colpito, oppure è tutta colpa sua.
        void Cade(Combattente c, Nota n)
        {
            n.eliminato = true;
            n.eliminatoA = ora;
            if (n.ultimoNemico is { } chi && Tempo.Secondi(ora - n.ultimoColpo) <= SecondiDaUnColpo)
            {
                Nota a = Di(chi);
                a.f.fattiCadere++;
                Conta(chi, a);
                chi.r.eliminazioni++;
            }
            else n.f.cadutoDaSolo = true;
        }

        /// <summary>Tira le somme. Chi ha vinto lo dice chi arbitra.</summary>
        public Dictionary<Combattente, Fatti> Chiudi(Func<Combattente, bool> haVinto, bool pari, Motivo motivo, Func<Combattente, bool> assente)
        {
            var tutti = new Dictionary<Combattente, Fatti>();
            bool qualcunoAssente = false;
            foreach (Combattente c in arena.Combattenti) qualcunoAssente |= assente(c);
            foreach (Combattente c in arena.Combattenti)
            {
                Nota n = Di(c);
                Fatti f = n.f;
                f.vinto = !pari && haVinto(c);
                f.pari = pari;
                f.taglia = taglia;
                f.durata = Mathf.Min(Numeri.DurataMatch, Tempo.Secondi(ora - inizio));
                f.vita = n.eliminato ? 0f : Mathf.Clamp01(c.s.vita / c.VitaMassima);
                f.tempoScaduto = motivo == Motivo.Tempo && !n.eliminato;
                f.abbandono = assente(c);
                // Vincere perché l'altro se n'è andato non è un'impresa. In squadra il match va avanti, e le imprese restano.
                f.abbandonoAltrui = taglia == 1 && qualcunoAssente && !f.abbandono;
                f.subiti = c.r.subiti;
                f.assorbiti = c.assorbiti;
                f.cure = c.r.cure + c.curaCompagni;
                f.ultimate = c.r.ultimate;
                f.spellLanciate = c.r.spellLanciate;
                f.precisione = c.r.Precisione;
                f.spellDiverse = n.spell.Count;
                f.difese = c.r.schivate + c.r.parate;
                f.comboDiverse = n.combo.Count;
                f.purificati = c.purificati;

                bool compagni = false, compagnoVivo = false, piuDiTutti = true, tuttiDaSoli = true;
                float fatto = c.r.danni, daFare = 0f;
                foreach (Combattente x in arena.Combattenti)
                {
                    if (x == c) continue;
                    Nota m = Di(x);
                    bool amico = c.squadra != 0 && x.squadra == c.squadra;
                    if (amico)
                    {
                        compagni = true;
                        fatto += x.r.danni;
                        f.compagnoPerso |= m.eliminato;
                        compagnoVivo |= !m.eliminato;
                        piuDiTutti &= c.r.subiti > x.r.subiti;
                        f.salvatoCompagno |= n.aiutati.Contains(x) && !m.eliminato;
                        continue;
                    }
                    tuttiDaSoli &= m.f.cadutoDaSolo;
                    daFare += x.VitaMassima;
                    if (!m.eliminato) f.vitaAltrui = Mathf.Max(f.vitaAltrui, x.s.vita / x.VitaMassima);
                    f.controcorrente |= Schede.Batte(x.Elemento, c.Elemento);
                    f.ospite |= x.Elemento == elementoArena;
                    f.insieme |= n.eliminato && m.eliminato && n.eliminatoA == m.eliminatoA && taglia == 1;
                }
                f.regalata = f.vinto && tuttiDaSoli && fatto < daFare * DannoPerMeritare;
                f.piuDanniDiTutti = compagni && piuDiTutti;
                f.rimastoSolo = compagni && !compagnoVivo;
                tutti[c] = f;
            }
            return tutti;
        }
    }
}
