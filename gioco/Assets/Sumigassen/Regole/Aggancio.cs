using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Un avversario che si potrebbe agganciare.</summary>
    public struct Candidato
    {
        public int id;
        public Vector3 posizione;
        /// <summary>Falso se è invisibile, nel fumo o dietro un ostacolo.</summary>
        public bool visibile;
    }

    /// <summary>Decide chi si aggancia quando si preme il tasto.</summary>
    public static class Aggancio
    {
        public const int Nessuno = 0;

        /// <summary>Oltre questa distanza, in metri, non si aggancia e un aggancio si scioglie.</summary>
        public const float Portata = 35f;

        // Quanti gradi fuori dallo sguardo pesano come un avversario al limite della portata.
        const float PesoAngolo = 60f;

        /// <summary>
        /// Senza un bersaglio sceglie quello più vicino al centro dello sguardo. Con un bersaglio passa al successivo,
        /// e se non ce ne sono altri lo lascia.
        /// </summary>
        public static int Premi(IReadOnlyList<Candidato> candidati, Vector3 posizione, Vector3 sguardo, int attuale)
        {
            int migliore = Nessuno, successivo = Nessuno, primo = Nessuno;
            float punteggioMigliore = float.MaxValue;
            sguardo.y = 0f;

            foreach (Candidato c in candidati)
            {
                Vector3 verso = c.posizione - posizione;
                if (!c.visibile || c.id == attuale || !Resta(posizione, c.posizione)) continue;

                if (primo == Nessuno || c.id < primo) primo = c.id;
                if (c.id > attuale && (successivo == Nessuno || c.id < successivo)) successivo = c.id;

                float distanza = verso.magnitude;
                verso.y = 0f;
                float punteggio = Vector3.Angle(sguardo, verso) / PesoAngolo + distanza / Portata;
                if (punteggio < punteggioMigliore) { punteggioMigliore = punteggio; migliore = c.id; }
            }

            if (attuale == Nessuno) return migliore;
            return successivo != Nessuno ? successivo : primo;
        }

        /// <summary>Un aggancio già fatto resta anche dietro un ostacolo, ma non oltre la portata.</summary>
        public static bool Resta(Vector3 posizione, Vector3 bersaglio) =>
            (bersaglio - posizione).sqrMagnitude <= Portata * Portata;
    }
}
