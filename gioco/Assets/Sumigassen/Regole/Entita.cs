using System;
using UnityEngine;

namespace Sumi.Regole
{
    public enum GenereEntita { Proiettile, Zona, Striscia, Muro, Segno, Lampo, Raggio, Creatura, Stella, Linea, Colata, Combo }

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
        /// <summary>Per le creature, nella forma di <see cref="AspettoCreatura"/>. Per il resto, una variante della spell.</summary>
        public int aspetto;
        /// <summary>Ferma anche i corpi, non solo i proiettili.</summary>
        public bool solido;
        public float altezza;
        public uint inizio;
        public uint fine;

        // Solo per le colate.
        /// <summary>Nella forma di <see cref="FormaMateria"/>.</summary>
        public int forma;
        /// <summary>Da dove parte il getto: la mano di chi lancia, o sottoterra per ciò che erutta.</summary>
        public Vector3 origine;
        public Calore calore;
        /// <summary>L'istante in cui ha toccato terra la prima volta.</summary>
        public uint tocca;
        /// <summary>Quanto è rovinata, da 0 a 3.</summary>
        public int crepe;
        /// <summary>Come si adatta al terreno: vedi <see cref="Sagoma"/>.</summary>
        public uint profilo1, profilo2, profilo3, profilo4;

        /// <summary>Fin dove è arrivata una colata che si sta ancora aprendo, in metri.</summary>
        public float Arrivata(uint ora)
        {
            float t = Tempo.Secondi(ora > tocca ? ora - tocca : 0);
            return velocita > 0f ? t * velocita : t >= 0.3f ? float.MaxValue : raggio * t / 0.3f;
        }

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

        public bool Ghiaccio => suolo?.ghiaccio == true;
        public bool Ovunque => suolo?.ovunque == true;
        /// <summary>La rete deve seguirne la posizione.</summary>
        public bool SiMuove => (GenereEntita)dati.genere is GenereEntita.Proiettile or GenereEntita.Raggio or GenereEntita.Creatura || suolo?.segue != null;

        public Volo volo;
        public Suolo suolo;
        public Bestia bestia;
        public Pezzo pezzo;
        public Sagoma Sagoma => new(dati, posizione, verso);
        /// <summary>Le colate già toccate da questo proiettile.</summary>
        public System.Collections.Generic.HashSet<int> colateToccate;
        public float vita;
        public uint prossimoMorso;
        public int rimbalzi;
        public bool tornando;
        public readonly System.Collections.Generic.HashSet<int> giaColpiti = new();
        /// <summary>Da quale istante ognuno è dentro senza uscire.</summary>
        public readonly System.Collections.Generic.Dictionary<int, uint> dentroDa = new();
        /// <summary>Chiamata quando l'entità finisce, per qualsiasi motivo.</summary>
        public Action allaFine;


        public Effetti effetti;
        public Spell spell;
        public uint istanza;
        public float percorso, portata;
        public Vector3 origine;

        const float Altezza = 1.3f;

        /// <summary>Vero se un punto a terra è dentro la zona, la striscia o a contatto con il muro.</summary>
        public bool Contiene(Vector3 p, uint ora, float margine = 0f)
        {
            if (suolo?.ovunque == true) return true;
            if (pezzo != null) return Sagoma.Distanza(p) <= margine && p.y > posizione.y - 0.6f && p.y < posizione.y + dati.altezza + Altezza;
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
            return Mathf.Abs(Vector3.Dot(taglio, Vector3.Cross(Vector3.up, verso))) <= dati.larghezza / 2f && taglio.y - posizione.y < (dati.altezza > 0f ? dati.altezza : 3f);
        }
    }
}
