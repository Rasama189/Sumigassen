using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Come è finito un match.</summary>
    public enum Motivo { Nessuno, Vita, Caduta, Tempo, Abbandono }

    /// <summary>Quello che un combattente ha fatto nel match, per la schermata finale.</summary>
    [Serializable]
    public struct Riepilogo
    {
        public float danni, cure, subiti;
        public int spellLanciate, spellASegno, parate, perfette, schivate, ultimate, interruzioni, combo, eliminazioni;

        public int Precisione => spellLanciate == 0 ? 0 : Mathf.Min(100, Mathf.RoundToInt(100f * spellASegno / spellLanciate));
    }

    /// <summary>Le regole di fine match: vita a zero, caduta, abbandono, tempo scaduto e parità.</summary>
    public static class FineMatch
    {
        public struct Posizione
        {
            public int id;
            /// <summary>Zero se ognuno gioca per sé.</summary>
            public int squadra;
            /// <summary>Vita rimasta, da 0 a 1 rispetto a quella di partenza.</summary>
            public float vita;
            public float danni;
            public bool caduto, assente;
            public bool Eliminato => vita <= 0f || caduto || assente;
        }

        public struct Esito
        {
            /// <summary>Zero in caso di parità.</summary>
            public int vincitore;
            /// <summary>La squadra che ha vinto, zero in parità o se non ci sono squadre.</summary>
            public int squadra;
            public Motivo motivo;
        }


        /// <summary>
        /// Con le squadre: il match continua finché ne restano almeno due in piedi. Allo scadere si somma la vita di chi è rimasto.
        /// </summary>
        public static bool DecidiSquadre(IReadOnlyList<Posizione> tutti, bool tempoScaduto, out Esito esito)
        {
            // Ogni squadra diventa una posizione sola, con la vita e i danni di tutti.
            var squadre = new List<Posizione>();
            foreach (Posizione p in tutti)
            {
                int i = squadre.FindIndex(x => x.id == p.squadra);
                Posizione s = i >= 0 ? squadre[i] : new Posizione { id = p.squadra, caduto = true, assente = true };
                s.vita += p.Eliminato ? 0f : p.vita;
                s.danni += p.danni;
                // La squadra è fuori per caduta o abbandono solo se è successo a tutti.
                s.caduto &= p.caduto || p.vita <= 0f;
                s.assente &= p.assente;
                if (i >= 0) squadre[i] = s; else squadre.Add(s);
            }
            for (int i = 0; i < squadre.Count; i++)
            {
                Posizione s = squadre[i];
                // "Caduto" vale solo per raccontare com'è finita: qui conta se l'ultimo rimasto è uscito dal foglio.
                bool qualcunoCaduto = false;
                foreach (Posizione p in tutti) if (p.squadra == s.id && p.caduto) qualcunoCaduto = true;
                s.caduto &= qualcunoCaduto && s.vita <= 0f;
                squadre[i] = s;
            }
            bool finito = Decidi(squadre, tempoScaduto, out esito);
            esito.squadra = esito.vincitore;
            esito.vincitore = 0;
            return finito;
        }

        /// <summary>Restituisce falso finché il match continua.</summary>
        public static bool Decidi(IReadOnlyList<Posizione> tutti, bool tempoScaduto, out Esito esito)
        {
            esito = default;
            Motivo motivo = Motivo.Nessuno;
            foreach (Posizione p in tutti)
            {
                if (!p.Eliminato) continue;
                Motivo suo = p.assente ? Motivo.Abbandono : p.caduto ? Motivo.Caduta : Motivo.Vita;
                // Se più cose succedono insieme si racconta la più grave.
                if (suo > motivo) motivo = suo;
            }
            if (motivo == Motivo.Nessuno && !tempoScaduto) return false;
            esito.motivo = motivo == Motivo.Nessuno ? Motivo.Tempo : motivo;

            // Vince chi ha la percentuale di vita più alta. A pari vita, o se si cade insieme, chi ha inflitto più danni.
            bool pari = true;
            Posizione migliore = tutti[0];
            for (int i = 1; i < tutti.Count; i++)
            {
                int c = Confronta(tutti[i], migliore);
                if (c > 0) { migliore = tutti[i]; pari = false; }
                else if (c < 0) pari = false;
            }
            esito.vincitore = pari && tutti.Count > 1 ? 0 : migliore.id;
            return true;
        }

        static int Confronta(Posizione a, Posizione b)
        {
            float va = a.Eliminato ? 0f : a.vita, vb = b.Eliminato ? 0f : b.vita;
            // Chi se n'è andato perde contro chi è rimasto, anche se entrambi sono a terra.
            if (a.assente != b.assente) return a.assente ? -1 : 1;
            if (Mathf.Abs(va - vb) > 0.0005f) return va > vb ? 1 : -1;
            if (Mathf.Abs(a.danni - b.danni) > 0.05f) return a.danni > b.danni ? 1 : -1;
            return 0;
        }

        public static string Racconta(Motivo m) => m switch
        {
            Motivo.Vita => "Vita a zero",
            Motivo.Caduta => "Fuori dal foglio",
            Motivo.Tempo => "Tempo scaduto",
            Motivo.Abbandono => "Abbandono",
            _ => ""
        };
    }
}
