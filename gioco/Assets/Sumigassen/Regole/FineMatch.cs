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
        public int spellLanciate, spellASegno, parate, perfette, schivate, ultimate, interruzioni;

        public int Precisione => spellLanciate == 0 ? 0 : Mathf.Min(100, Mathf.RoundToInt(100f * spellASegno / spellLanciate));
    }

    /// <summary>Le regole di fine match: vita a zero, caduta, abbandono, tempo scaduto e parità.</summary>
    public static class FineMatch
    {
        public struct Posizione
        {
            public int id;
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
            public Motivo motivo;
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
