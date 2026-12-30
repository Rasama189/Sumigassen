using System;
using System.Collections.Generic;
using Sumi.Regole;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Rete
{
    public enum FaseTorneo { Iscrizione, Scelta, Turno, Pausa, Finito }

    [Serializable]
    public struct StatoTorneo
    {
        public int fase;
        /// <summary>Il turno che si gioca, o che si sta per giocare. Da 1 a 4.</summary>
        public int turno;
        /// <summary>L'arena del torneo. Vale solo dal primo turno: prima resta un segreto.</summary>
        public int arena;
        public uint fine;
        public Tabellone tabellone;
        /// <summary>Un bit per posto: ha vinto bene l'ultimo incontro.</summary>
        public int vintoBene;
        /// <summary>Cambia a ogni scelta: chi era pronto prima non lo è più.</summary>
        public int scelta;
        /// <summary>Numero di rete di chi ha aperto il torneo.</summary>
        public int capo;
        // Chi occupa ogni posto del tabellone, con il numero di rete del suo personaggio.
        public int p0, p1, p2, p3, p4, p5, p6, p7, p8, p9, p10, p11, p12, p13, p14, p15;

        public int this[int posto]
        {
            readonly get => posto switch
            {
                0 => p0, 1 => p1, 2 => p2, 3 => p3, 4 => p4, 5 => p5, 6 => p6, 7 => p7,
                8 => p8, 9 => p9, 10 => p10, 11 => p11, 12 => p12, 13 => p13, 14 => p14, 15 => p15, _ => 0
            };
            set
            {
                switch (posto)
                {
                    case 0: p0 = value; break; case 1: p1 = value; break; case 2: p2 = value; break; case 3: p3 = value; break;
                    case 4: p4 = value; break; case 5: p5 = value; break; case 6: p6 = value; break; case 7: p7 = value; break;
                    case 8: p8 = value; break; case 9: p9 = value; break; case 10: p10 = value; break; case 11: p11 = value; break;
                    case 12: p12 = value; break; case 13: p13 = value; break; case 14: p14 = value; break; case 15: p15 = value; break;
                }
            }
        }
    }

    /// <summary>
    /// Il torneo da sedici. Sul server fa partire tutti gli incontri di un turno insieme, ognuno sul suo foglio, segna chi passa
    /// e fa scorrere la pausa di un minuto esatto. Sui client racconta il tabellone.
    /// </summary>
    [AutoStaticsCleanup]
    [DefaultExecutionOrder(110)]
    public partial class TorneoInRete : GhostBehaviour
    {
        /// <summary>Quanto si resta a guardare com'è finita prima di tornare al tabellone.</summary>
        const float SecondiDopoLIncontro = 5f;

        GhostField<StatoTorneo> stato;

        public static TorneoInRete Attuale { get; private set; }
        public StatoTorneo Stato => stato.Value;
        public FaseTorneo Fase => (FaseTorneo)stato.Value.fase;

        // ---------- solo sul server ----------

        Stanza stanza;
        readonly System.Random caso = new();
        readonly PersonaggioInRete[] posti = new PersonaggioInRete[Tabellone.Partecipanti];
        readonly Sottoclasse[] classi = new Sottoclasse[Tabellone.Partecipanti];
        readonly Cammino[] cammini = new Cammino[Tabellone.Partecipanti];
        readonly IncontroInRete[] incontri = new IncontroInRete[Tabellone.Partecipanti / 2];
        readonly uint[] daLiberare = new uint[Tabellone.Partecipanti / 2];

        /// <summary>Il cammino di un partecipante, per le medaglie che guardano tutto il torneo.</summary>
        sealed class Memoria
        {
            public readonly FattiTorneo f = new() { sempreSopraMeta = true, senzaDanni = true, soloSpellDiBase = true, cambiatoOgniTurno = true };
            public readonly List<int> medaglie = new();
            public readonly List<PersonaggioInRete> battuti = new();
            public PersonaggioInRete eliminatoDa;
            public int eliminazioni, cadute;
            public float cure, assorbiti, durata;
            public SetSpell set;
        }

        readonly Memoria[] memorie = new Memoria[Tabellone.Partecipanti];
        string numero;
        int umani;

        public override void OnGhostSpawn() => Attuale = this;
        public override void OnGhostDespawn() { if (Attuale == this) Attuale = null; }

        public override void OnDestroy()
        {
            if (Attuale == this) Attuale = null;
            base.OnDestroy();
        }

        public void Prepara(Stanza stanza, int capo)
        {
            this.stanza = stanza;
            stato.Value = new StatoTorneo { turno = 1, arena = -1, capo = capo, scelta = 1 };
        }

        public void ImpostaCapo(int capo)
        {
            StatoTorneo s = stato.Value;
            s.capo = capo;
            stato.Value = s;
        }

        /// <summary>Chiude le iscrizioni: i posti sono dati, si sceglie con chi giocare.</summary>
        public void Comincia(IReadOnlyList<PersonaggioInRete> iscritti, uint ora)
        {
            StatoTorneo s = stato.Value;
            for (int i = 0; i < Tabellone.Partecipanti; i++)
            {
                int posto = Tabellone.OrdineDeiPosti[i];
                posti[posto] = iscritti[i];
                s[posto] = iscritti[i].Numero;
                cammini[posto] = default;
                memorie[posto] = new Memoria();
            }
            numero = Guid.NewGuid().ToString("N");
            umani = 0;
            foreach (PersonaggioInRete p in iscritti) if (p.Bot == null) umani++;
            s.tabellone = default;
            s.vintoBene = 0;
            s.turno = 1;
            stato.Value = s;
            CambiaFase(FaseTorneo.Scelta, ora + Tempo.Istanti(RegoleTorneo.SecondiScelta));
        }

        void CambiaFase(FaseTorneo fase, uint fine)
        {
            StatoTorneo s = stato.Value;
            s.fase = (int)fase;
            s.fine = fine;
            if (fase is FaseTorneo.Scelta or FaseTorneo.Pausa) s.scelta++;
            stato.Value = s;
        }

        public override void PredictionUpdate(PredictionUpdateContext context)
        {
            if (!IsServer) return;
            uint ora = Netcode.Tick.TickIndexForValidTick;
            switch (Fase)
            {
                case FaseTorneo.Scelta:
                    SegnaPronti();
                    if (ora >= stato.Value.fine || TuttiPronti()) IniziaTurno(ora);
                    break;
                case FaseTorneo.Turno:
                    SeguiGliIncontri(ora);
                    break;
                case FaseTorneo.Pausa:
                    SegnaPronti();
                    Libera(ora);
                    if (ora < stato.Value.fine) break;
                    StatoTorneo s = stato.Value;
                    s.turno++;
                    stato.Value = s;
                    IniziaTurno(ora);
                    break;
                case FaseTorneo.Finito:
                    Libera(ora);
                    break;
            }
        }

        void SegnaPronti()
        {
            foreach (PersonaggioInRete p in posti) if (p != null) p.ImpostaPronto(p.Bot != null || p.ProntoChiesto == stato.Value.scelta);
        }

        // Solo la prima scelta può finire prima del tempo: la pausa tra i turni dura sempre un minuto esatto.
        bool TuttiPronti()
        {
            foreach (PersonaggioInRete p in posti) if (p != null && !p.Pronto) return false;
            return true;
        }

        void IniziaTurno(uint ora)
        {
            StatoTorneo s = stato.Value;
            if (s.arena < 0) s.arena = stanza.ArenaScelta;
            stato.Value = s;
            Sgombra();

            for (int k = 0; k < Tabellone.QuantiIncontri(s.turno); k++)
            {
                (int a, int b) = s.tabellone.Sfidanti(Tabellone.PrimoIncontro(s.turno) + k);
                IncontroInRete incontro = Instantiate(stanza.PrefabIncontro).GetComponent<IncontroInRete>();
                incontro.Prepara(k + 1, s.arena, daSolo: false);
                int turno = s.turno;
                incontro.Concluso += i => Ricorda(i, turno, a, b);
                incontri[k] = incontro;
                daLiberare[k] = 0;
                Schiera(a, k + 1, incontro.Partenza(0), ora);
                Schiera(b, k + 1, incontro.Partenza(1), ora);
                incontro.Via(ora);
            }
            CambiaFase(FaseTorneo.Turno, 0);
        }

        // Mette un partecipante in campo con le sue scelte, dopo averle controllate.
        void Schiera(int posto, int incontro, Vector3 partenza, uint ora)
        {
            PersonaggioInRete p = posti[posto];
            if (p == null) return;
            int turno = stato.Value.turno;
            bool bene = (stato.Value.vintoBene >> posto & 1) != 0;
            Scelta scelta;
            if (p.Bot != null)
            {
                if (turno == 1) classi[posto] = Scelta.ACaso(caso).sottoclasse;
                (scelta, cammini[posto]) = RegoleTorneo.ACaso(caso, classi[posto], turno, cammini[posto], bene);
            }
            else
            {
                Sottoclasse chiesta = p.SceltaChiesta.sottoclasse;
                if (turno == 1) classi[posto] = Schede.Esiste(chiesta) ? chiesta : default;
                cammini[posto] = RegoleTorneo.Completa(RegoleTorneo.Ripulisci(p.CamminoChiesto, cammini[posto], turno), classi[posto], turno);
                scelta = RegoleTorneo.Riempi(p.SceltaChiesta, classi[posto], turno, cammini[posto], bene);
                // Chi è scollegato quando comincia l'incontro ha i soliti venti secondi per tornare.
                if (stanza.Scollegato(p)) p.ImpostaAssenza(ora + Tempo.Istanti(Stanza.SecondiPerRientrare));
            }
            Memoria m = memorie[posto];
            if (turno > 1 && Uguali(m.set, scelta.set)) m.f.cambiatoOgniTurno = false;
            if (!RegoleTorneo.SoloDiBase(scelta.set)) m.f.soloSpellDiBase = false;
            m.set = scelta.set;
            p.ImpostaCammino(cammini[posto]);
            p.ImpostaDoti(RegoleTorneo.DotiDi(cammini[posto]));
            p.Configura(scelta);
            p.ImpostaIncontro(incontro, partenza);
        }

        void SeguiGliIncontri(uint ora)
        {
            StatoTorneo s = stato.Value;
            for (int k = 0; k < Tabellone.QuantiIncontri(s.turno); k++)
            {
                int i = Tabellone.PrimoIncontro(s.turno) + k;
                IncontroInRete incontro = incontri[k];
                if (s.tabellone.Giocato(i) || incontro == null || incontro.Fase != Sumi.Rete.Fase.Finito) continue;

                (int a, int b) = s.tabellone.Sfidanti(i);
                // A pari vita e pari danni passa chi sta sopra nel tabellone.
                int vince = posti[b] != null && incontro.Stato.vincitore == posti[b].Numero ? b : a, perde = vince == a ? b : a;
                s.tabellone.Segna(i, vince);
                s.vintoBene &= ~(1 << vince);
                if (posti[vince] != null && incontro.Fatti.TryGetValue(posti[vince], out Fatti f) && Medaglie.VintoBene(Medaglie.DelMatch(f))) s.vintoBene |= 1 << vince;
                daLiberare[k] = ora + Tempo.Istanti(SecondiDopoLIncontro);
            }
            stato.Value = s;
            Libera(ora);
            if (!s.tabellone.TurnoFinito(s.turno)) return;
            if (s.turno == Tabellone.Turni) CambiaFase(FaseTorneo.Finito, 0);
            else CambiaFase(FaseTorneo.Pausa, ora + Tempo.Istanti(RegoleTorneo.SecondiPausa));
        }

        // La stessa spell in un altro posto non è un cambio.
        static bool Uguali(SetSpell a, SetSpell b)
        {
            for (int i = 1; i <= SetSpell.Posti; i++)
            {
                bool ce = b[i] == 0;
                for (int k = 1; k <= SetSpell.Posti && !ce; k++) ce = a[k] == b[i];
                if (!ce) return false;
            }
            return true;
        }

        // Un incontro è definitivo: si aggiorna la memoria di chi l'ha giocato, e chi esce riceve subito il suo.
        void Ricorda(IncontroInRete incontro, int turno, int a, int b)
        {
            // Una stanza svuotata nel frattempo non ha più niente da dire.
            if (numero == null || memorie[a] == null || memorie[b] == null || !stato.Value.tabellone.Giocato(Tabellone.PrimoIncontro(turno) + incontro.Stato.numero - 1)) return;
            int vince = stato.Value.tabellone.Vincitore(Tabellone.PrimoIncontro(turno) + incontro.Stato.numero - 1), perde = vince == a ? b : a;
            bool finale = turno == Tabellone.Turni;
            foreach (int posto in new[] { vince, perde })
            {
                Memoria m = memorie[posto];
                PersonaggioInRete p = posti[posto];
                if (p == null || !incontro.Fatti.TryGetValue(p, out Fatti f)) continue;
                m.f.turno = turno;
                m.f.campione = finale && posto == vince;
                m.f.sempreSopraMeta &= f.vita > 0.5f;
                m.f.senzaDanni &= f.subiti <= 0.01f;
                m.medaglie.AddRange(Medaglie.DelMatch(f));
                m.eliminazioni += f.eliminazioni + (f.fattiCadere > 0 && f.eliminazioni == 0 ? 1 : 0);
                m.cadute += f.fattiCadere;
                m.cure += f.cure;
                m.assorbiti += f.assorbiti;
                m.durata += f.durata;
                if (posto == vince) m.battuti.Add(posti[perde]);
                else m.eliminatoDa = posti[vince];
                if (posto == vince && !finale) continue;
                m.medaglie.AddRange(Medaglie.DelTorneo(m.f));
                stanza.RaccontaTorneo(numero, umani, p, m.f, m.medaglie, m.battuti, m.eliminatoDa, f.abbandono);
            }
            if (finale) Primati();
        }

        // Chi è stato il migliore di tutti si sa solo alla fine. A pari merito vince chi è arrivato più avanti.
        void Primati()
        {
            var premi = new Dictionary<PersonaggioInRete, List<int>>();
            void Il(Func<Memoria, float> quanto, Func<Memoria, bool> puo, Action<FattiTorneo> segna)
            {
                int primo = -1;
                for (int i = 0; i < memorie.Length; i++)
                {
                    Memoria m = memorie[i];
                    if (m == null || posti[i] == null || !puo(m)) continue;
                    if (primo < 0 || quanto(m) > quanto(memorie[primo]) || quanto(m) == quanto(memorie[primo]) && (m.f.turno, m.f.campione ? 1 : 0).CompareTo((memorie[primo].f.turno, memorie[primo].f.campione ? 1 : 0)) > 0) primo = i;
                }
                if (primo < 0) return;
                var solo = new FattiTorneo { turno = memorie[primo].f.turno };
                segna(solo);
                if (!premi.TryGetValue(posti[primo], out List<int> suoi)) premi[posti[primo]] = suoi = new List<int>();
                // La medaglia da finalista l'ha già avuta con il suo risultato.
                foreach (int id in Medaglie.DelTorneo(solo)) if (id != 37) suoi.Add(id);
            }
            Il(m => m.eliminazioni, m => m.eliminazioni > 0, f => f.piuEliminazioni = true);
            Il(m => -m.durata, m => m.f.Finalista, f => f.piuVeloce = true);
            Il(m => m.cadute, m => m.cadute > 0, f => f.piuCadute = true);
            Il(m => m.cure, m => m.cure > 0f, f => f.piuCure = true);
            Il(m => m.assorbiti, m => m.assorbiti > 0f, f => f.piuAssorbiti = true);
            stanza.RaccontaPrimati(numero, umani, premi);
        }

        // Dopo qualche secondo chi ha finito esce dal foglio: può scegliere i talenti o guardare gli altri.
        void Libera(uint ora)
        {
            for (int k = 0; k < daLiberare.Length; k++)
            {
                if (daLiberare[k] == 0 || ora < daLiberare[k]) continue;
                daLiberare[k] = 0;
                foreach (PersonaggioInRete p in posti) if (p != null && p.Incontro == k + 1) { p.ImpostaAssenza(0); p.TogliDiScena(); }
            }
        }

        void Sgombra()
        {
            for (int k = 0; k < incontri.Length; k++)
            {
                if (incontri[k] != null) Destroy(incontri[k].gameObject);
                incontri[k] = null;
                daLiberare[k] = 0;
            }
            foreach (PersonaggioInRete p in posti) if (p != null && p.Incontro != 0) { p.ImpostaAssenza(0); p.TogliDiScena(); }
        }

        /// <summary>Riapre le iscrizioni con chi è rimasto nella stanza.</summary>
        public void Ricomincia()
        {
            Sgombra();
            Array.Clear(posti, 0, posti.Length);
            Array.Clear(memorie, 0, memorie.Length);
            numero = null;
            stato.Value = new StatoTorneo { turno = 1, arena = -1, capo = stato.Value.capo, scelta = stato.Value.scelta + 1 };
        }

        // ---------- per chi guarda ----------

        public PersonaggioInRete PersonaggioAl(int posto)
        {
            int numero = posto < 0 ? 0 : stato.Value[posto];
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (numero != 0 && p.Numero == numero) return p;
            return null;
        }

        /// <summary>Il posto di un personaggio nel tabellone, -1 se non c'è.</summary>
        public int PostoDi(PersonaggioInRete p)
        {
            for (int i = 0; p != null && i < Tabellone.Partecipanti; i++) if (stato.Value[i] == p.Numero) return i;
            return -1;
        }
    }
}
