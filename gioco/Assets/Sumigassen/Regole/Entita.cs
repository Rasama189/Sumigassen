using System;
using UnityEngine;

namespace Sumi.Regole
{
    public enum GenereEntita { Proiettile, Zona, Striscia, Muro, Segno, Lampo }

    /// <summary>La parte di un'entità che serve a disegnarla. Viaggia in rete una volta sola, alla nascita.</summary>
    [Serializable]
    public struct DatiEntita
    {
        public int genere;
        public int spell;
        public int autore;
        public float raggio;
        public float lunghezza;
        public float larghezza;
        public float velocita;
        public uint inizio;
        public uint fine;

        /// <summary>Le strisce crescono in avanti fino alla lunghezza piena.</summary>
        public float LunghezzaOra(uint ora) => velocita <= 0f ? lunghezza : Mathf.Min(lunghezza, velocita * Tempo.Secondi(ora > inizio ? ora - inizio : 0));
    }

    /// <summary>Qualcosa che una spell lascia nell'arena: un proiettile, una pozza, un muro, un'esplosione.</summary>
    public sealed class Entita
    {
        public int numero;
        public DatiEntita dati;
        public Combattente autore;
        public Vector3 posizione;
        public Vector3 verso = Vector3.forward;
        public bool finita;
        /// <summary>La rete deve seguirne la posizione.</summary>
        public bool SiMuove => dati.genere == (int)GenereEntita.Proiettile;

        public bool lava, ghiaccio, ovunque;
        public float dannoAlSecondo, rallenta;
        public bool scivola, veloceChiLancia;

        public Effetti effetti;
        public Spell spell;
        public uint istanza;
        public float percorso, portata;
        public Vector3 origine;

        const float Altezza = 1.3f;

        /// <summary>Vero se un punto a terra è dentro la zona, la striscia o a contatto con il muro.</summary>
        public bool Contiene(Vector3 p, uint ora, float margine = 0f)
        {
            if (ovunque) return true;
            if (Mathf.Abs(p.y - posizione.y) > Altezza) return false;
            Vector3 d = p - posizione;
            d.y = 0f;
            switch ((GenereEntita)dati.genere)
            {
                case GenereEntita.Zona:
                case GenereEntita.Segno:
                    return d.sqrMagnitude <= (dati.raggio + margine) * (dati.raggio + margine);
                case GenereEntita.Striscia:
                    float avanti = Vector3.Dot(d, verso), lato = Vector3.Dot(d, Vector3.Cross(Vector3.up, verso));
                    return avanti >= -margine && avanti <= dati.LunghezzaOra(ora) + margine && Mathf.Abs(lato) <= dati.larghezza / 2f + margine;
                case GenereEntita.Muro:
                    float spessore = Vector3.Dot(d, verso), lungo = Vector3.Dot(d, Vector3.Cross(Vector3.up, verso));
                    return Mathf.Abs(spessore) <= 0.6f + margine && Mathf.Abs(lungo) <= dati.larghezza / 2f + margine;
                default:
                    return false;
            }
        }

        /// <summary>Vero se il tratto tra due punti attraversa il muro.</summary>
        public bool Ferma(Vector3 da, Vector3 a)
        {
            if (dati.genere != (int)GenereEntita.Muro) return false;
            float d0 = Vector3.Dot(da - posizione, verso), d1 = Vector3.Dot(a - posizione, verso);
            if (d0 * d1 > 0f || Mathf.Approximately(d0, d1)) return false;
            Vector3 taglio = Vector3.Lerp(da, a, d0 / (d0 - d1)) - posizione;
            return Mathf.Abs(Vector3.Dot(taglio, Vector3.Cross(Vector3.up, verso))) <= dati.larghezza / 2f && taglio.y < 3f;
        }
    }
}
