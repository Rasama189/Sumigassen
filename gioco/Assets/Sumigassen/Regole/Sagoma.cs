using UnityEngine;

namespace Sumi.Regole
{
    public enum FormaMateria { Nessuna, Pozza, Blocco, Muro, Passerella, Altopiano }

    /// <summary>
    /// La forma solida di una colata: per ogni punto del foglio dice a che altezza sono la cima e la base.
    /// La usano le regole, il simulatore, le collisioni e il disegno, così tutti toccano la stessa roccia.
    /// </summary>
    public readonly struct Sagoma
    {
        public const int Campioni = 16;
        /// <summary>Metà dello spessore di un muro.</summary>
        public const float MezzoMuro = 0.55f;
        /// <summary>I bordi in discesa: metri in orizzontale per ogni metro di altezza. Ci si sale camminando.</summary>
        const float Pendenza = 1.3f;
        /// <summary>L'unità con cui viaggiano in rete le quote del profilo, in metri.</summary>
        const float Grana = 0.04f;

        public readonly FormaMateria forma;
        public readonly Vector3 centro, verso, lato;
        public readonly float raggio, lunghezza, larghezza, altezza;
        readonly uint p1, p2, p3, p4;

        public Sagoma(in DatiEntita d, Vector3 centro, Vector3 verso)
        {
            forma = (FormaMateria)d.forma;
            this.centro = centro;
            verso.y = 0f;
            this.verso = verso.sqrMagnitude > 0.0001f ? verso.normalized : Vector3.forward;
            lato = Vector3.Cross(Vector3.up, this.verso);
            raggio = d.raggio;
            lunghezza = d.lunghezza;
            larghezza = d.larghezza;
            altezza = d.altezza;
            (p1, p2, p3, p4) = (d.profilo1, d.profilo2, d.profilo3, d.profilo4);
        }

        public bool Tonda => forma is FormaMateria.Pozza or FormaMateria.Blocco or FormaMateria.Altopiano;

        /// <summary>Il raggio, attorno al centro, che contiene tutto il pezzo.</summary>
        public float Ingombro => forma switch
        {
            FormaMateria.Muro => larghezza / 2f + MezzoMuro,
            FormaMateria.Passerella => lunghezza + larghezza,
            _ => raggio
        };

        // ---------- profilo: sedici numeri da 0 a 255 ----------

        int Valore(int i) => (int)(((i / 4) switch { 0 => p1, 1 => p2, 2 => p3, _ => p4 }) >> i % 4 * 8 & 255);

        public static void Scrivi(ref DatiEntita d, int i, float valore, bool quota)
        {
            uint v = (uint)Mathf.Clamp(Mathf.RoundToInt(quota ? valore / Grana : valore * 255f), 0, 255), buco = ~(255u << i % 4 * 8), messo = v << i % 4 * 8;
            switch (i / 4)
            {
                case 0: d.profilo1 = d.profilo1 & buco | messo; break;
                case 1: d.profilo2 = d.profilo2 & buco | messo; break;
                case 2: d.profilo3 = d.profilo3 & buco | messo; break;
                default: d.profilo4 = d.profilo4 & buco | messo; break;
            }
        }

        /// <summary>Quota del terreno sotto un muro o una passerella, a una frazione della sua lunghezza.</summary>
        public float Terreno(float u)
        {
            float x = Mathf.Clamp01(u) * (Campioni - 1);
            int i = Mathf.Min((int)x, Campioni - 2);
            return Mathf.Lerp(Valore(i), Valore(i + 1), x - i) * Grana;
        }

        /// <summary>Quanto è larga una forma tonda in una direzione: si ferma sui bordi e contro le pareti.</summary>
        public float RaggioVerso(Vector3 d)
        {
            float giro = Mathf.Repeat(Mathf.Atan2(Vector3.Dot(d, lato), Vector3.Dot(d, verso)) / (2f * Mathf.PI), 1f) * Campioni;
            int i = (int)giro;
            return raggio * Mathf.Lerp(Valore(i % Campioni), Valore((i + 1) % Campioni), giro - i) / 255f;
        }

        /// <summary>La direzione di uno dei sedici campioni di una forma tonda.</summary>
        public Vector3 Direzione(int i)
        {
            float a = i * 2f * Mathf.PI / Campioni;
            return verso * Mathf.Cos(a) + lato * Mathf.Sin(a);
        }

        public float Rampa => forma switch { FormaMateria.Blocco => 0.12f, FormaMateria.Muro => 0.05f, _ => Mathf.Max(0.12f, altezza * Pendenza) };

        /// <summary>Vero se il pezzo occupa quel punto. La cima e la base sono quote nel mondo.</summary>
        public bool Cima(Vector3 p, out float cima, out float sotto) => Cima(p, float.MaxValue, out cima, out sotto);

        /// <param name="arrivata">Fin dove è arrivata una colata che sta ancora avanzando, in metri.</param>
        public bool Cima(Vector3 p, float arrivata, out float cima, out float sotto)
        {
            cima = sotto = centro.y;
            Vector3 d = p - centro;
            d.y = 0f;
            if (Tonda)
            {
                float lontano = d.magnitude;
                if (lontano > raggio) return false;
                float r = lontano < 0.01f ? raggio : Mathf.Min(arrivata, RaggioVerso(d));
                if (lontano >= r) return false;
                cima = centro.y + altezza * Mathf.Clamp01((r - lontano) / Rampa);
                return true;
            }
            float avanti = Vector3.Dot(d, verso), fianco = Vector3.Dot(d, lato);
            if (forma == FormaMateria.Muro)
            {
                if (Mathf.Abs(avanti) >= MezzoMuro || Mathf.Abs(fianco) >= larghezza / 2f) return false;
                cima = centro.y + altezza;
                sotto = Terreno(fianco / larghezza + 0.5f);
                return true;
            }
            if (forma != FormaMateria.Passerella) return false;
            float lunga = Mathf.Min(lunghezza, arrivata), bordo = Mathf.Min(larghezza / 2f - Mathf.Abs(fianco), Mathf.Min(avanti, lunga - avanti));
            if (bordo <= 0f) return false;
            sotto = Terreno(avanti / Mathf.Max(0.01f, lunghezza));
            cima = sotto + altezza * Mathf.Clamp01(bordo / Rampa);
            return true;
        }

        /// <summary>Distanza in orizzontale tra un punto e il bordo del pezzo. Zero se ci è dentro.</summary>
        public float Distanza(Vector3 p)
        {
            Vector3 d = p - centro;
            d.y = 0f;
            if (Tonda) return Mathf.Max(0f, d.magnitude - (d.sqrMagnitude < 0.0001f ? raggio : RaggioVerso(d)));
            float avanti = Vector3.Dot(d, verso), fianco = Mathf.Abs(Vector3.Dot(d, lato));
            float fuori = forma == FormaMateria.Muro ? Mathf.Abs(avanti) - MezzoMuro : Mathf.Max(-avanti, avanti - lunghezza);
            return new Vector2(Mathf.Max(0f, fuori), Mathf.Max(0f, fianco - larghezza / 2f)).magnitude;
        }

        /// <summary>Vero se il tratto tra due punti entra nel pezzo.</summary>
        public bool Ferma(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a, mezzo = (a + b) / 2f - centro;
            mezzo.y = 0f;
            float lungo = d.magnitude;
            if (mezzo.magnitude > Ingombro + lungo / 2f) return false;
            int passi = Mathf.Max(1, Mathf.CeilToInt(lungo / 0.2f));
            for (int i = 0; i <= passi; i++)
            {
                Vector3 p = a + d * (i / (float)passi);
                if (Cima(p, out float cima, out float sotto) && p.y < cima - 0.02f && p.y > sotto - 0.05f) return true;
            }
            return false;
        }

        /// <summary>
        /// Chi si trova dentro la roccia ne esce in cima. È la stessa regola sul server e su chi prevede i propri passi.
        /// </summary>
        public bool Rialza(ref Vector3 p)
        {
            if (!Cima(p, out float cima, out float sotto) || p.y >= cima - 0.2f || p.y < sotto - 0.6f) return false;
            p.y = cima + 0.02f;
            return true;
        }
    }
}
