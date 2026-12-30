using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Un disegno che compare un tratto dopo l'altro su un foglio, e dice dove sta la punta della matita.
    /// Le linee sono in metri, viste dall'alto: x a destra, y in avanti.
    /// </summary>
    public sealed class Disegno
    {
        readonly struct Tratto
        {
            public readonly Vector2 da, a;
            public readonly float inizio, lungo;
            public readonly Transform segno;
            public Tratto(Vector2 da, Vector2 a, float inizio, float lungo, Transform segno) { this.da = da; this.a = a; this.inizio = inizio; this.lungo = lungo; this.segno = segno; }
        }

        readonly Transform radice;
        readonly Material china;
        readonly List<Tratto> tratti = new();
        float totale;
        Vector2 ultima;

        public Disegno(Transform foglio, Material china)
        {
            radice = new GameObject("Disegno").transform;
            radice.SetParent(foglio, false);
            this.china = china;
        }

        /// <summary>Quanta strada fa la matita fino alla fine dell'ultima linea aggiunta.</summary>
        public float Totale => totale;

        /// <summary>Aggiunge una linea spezzata. Tra una linea e l'altra la matita si alza e si sposta in fretta.</summary>
        public void Linea(float grosso, params Vector2[] punti)
        {
            if (tratti.Count > 0) totale += Vector2.Distance(ultima, punti[0]) * 0.35f;
            for (int i = 1; i < punti.Length; i++)
            {
                float lungo = Vector2.Distance(punti[i - 1], punti[i]);
                if (lungo < 0.0001f) continue;
                Transform t = Forme.Pezzo(radice, "Tratto", Forme.Striscia, china, new Vector3(punti[i - 1].x, 0.0006f, punti[i - 1].y));
                Vector2 d = punti[i] - punti[i - 1];
                t.localRotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
                t.localScale = new Vector3(grosso, 1f, 0f);
                t.gameObject.SetActive(false);
                tratti.Add(new Tratto(punti[i - 1], punti[i], totale, lungo, t));
                totale += lungo;
            }
            ultima = punti[^1];
        }

        public void Cerchio(float grosso, Vector2 centro, float raggio, int lati = 14)
        {
            var p = new Vector2[lati + 1];
            for (int i = 0; i <= lati; i++) p[i] = centro + new Vector2(Mathf.Cos(i * Mathf.PI * 2f / lati), Mathf.Sin(i * Mathf.PI * 2f / lati)) * raggio;
            Linea(grosso, p);
        }

        /// <summary>Mostra il disegno fino a quel punto, da 0 a 1. Restituisce la punta: y è quanto è alzata dal foglio.</summary>
        public Vector3 Avanza(float quanto)
        {
            float dove = Mathf.Clamp01(quanto) * totale;
            Vector3 punta = tratti.Count > 0 ? new Vector3(tratti[0].da.x, 0f, tratti[0].da.y) : default;
            for (int i = 0; i < tratti.Count; i++)
            {
                Tratto t = tratti[i];
                float fatto = Mathf.Clamp(dove - t.inizio, 0f, t.lungo);
                bool siVede = fatto > 0f;
                if (t.segno.gameObject.activeSelf != siVede) t.segno.gameObject.SetActive(siVede);
                if (!siVede)
                {
                    // Tra una linea e la prossima la mano è in aria.
                    if (i > 0 && dove < t.inizio && dove > tratti[i - 1].inizio + tratti[i - 1].lungo)
                    {
                        float da = tratti[i - 1].inizio + tratti[i - 1].lungo, k = (dove - da) / (t.inizio - da);
                        Vector2 p = Vector2.Lerp(tratti[i - 1].a, t.da, k);
                        punta = new Vector3(p.x, Mathf.Sin(k * Mathf.PI) * 0.02f, p.y);
                    }
                    continue;
                }
                Vector3 s = t.segno.localScale;
                if (!Mathf.Approximately(s.z, fatto)) { s.z = fatto; t.segno.localScale = s; }
                Vector2 q = Vector2.Lerp(t.da, t.a, fatto / t.lungo);
                punta = new Vector3(q.x, 0f, q.y);
            }
            return punta;
        }

        public void Cancella()
        {
            if (radice != null) Object.Destroy(radice.gameObject);
            tratti.Clear();
        }

        /// <summary>La pianta di un'arena: prima il margine, poi gli ostacoli. Riporta quando ogni ostacolo è finito, da 0 a 1.</summary>
        public static (Disegno disegno, float[] pronti) DiArena(Transform foglio, Material china, Arena arena, float scala)
        {
            var d = new Disegno(foglio, china);
            float m = Arena.MezzoLato * scala * 0.97f, n = m * 0.955f;
            d.Linea(0.0045f, new Vector2(-m, -m), new Vector2(-m, m), new Vector2(m, m), new Vector2(m, -m), new Vector2(-m, -m));
            var fine = new float[arena.pezzi.Length];
            for (int i = 0; i < arena.pezzi.Length; i++)
            {
                PezzoArena p = arena.pezzi[i];
                var c = new Vector2(p.centro.x, p.centro.z) * scala;
                if (p.forma == FormaPezzo.Colonna) d.Cerchio(0.0035f, c, p.misura.x * scala / 2f);
                else
                {
                    Vector2 V(float x, float z) { Vector3 q = Quaternion.Euler(0f, p.giro, 0f) * new Vector3(x * p.misura.x / 2f, 0f, z * p.misura.z / 2f) * scala; return c + new Vector2(q.x, q.z); }
                    d.Linea(0.0035f, V(-1, -1), V(-1, 1), V(1, 1), V(1, -1), V(-1, -1));
                    if (p.forma == FormaPezzo.Rampa) d.Linea(0.0025f, V(0, -0.8f), V(0, 0.8f), V(0.4f, 0.3f));
                }
                fine[i] = d.totale;
            }
            // Qualche tratto del margine interno, a mano libera.
            d.Linea(0.0018f, new Vector2(-n, -n * 0.2f), new Vector2(-n, n), new Vector2(-n * 0.1f, n));
            d.Linea(0.0018f, new Vector2(n, n * 0.2f), new Vector2(n, -n), new Vector2(n * 0.1f, -n));
            for (int i = 0; i < fine.Length; i++) fine[i] /= d.totale;
            return (d, fine);
        }

        /// <summary>Lo schizzo di un combattente, per quando il disegnatore lavora in pace.</summary>
        public static Disegno Combattente(Transform foglio, Material china, int quale)
        {
            var d = new Disegno(foglio, china);
            float v = quale % 2 == 0 ? 1f : -1f;
            Vector2 P(float x, float y) => new Vector2(x * v, y) * 0.0021f;
            d.Cerchio(0.004f, P(8, 72), 0.03f);
            d.Linea(0.0045f, P(0, 58), P(6, 34), P(-2, 4));
            d.Linea(0.0045f, P(2, 54), P(28, 44), P(52, 60));
            d.Linea(0.004f, P(0, 52), P(-26, 42), P(-34, 20));
            d.Linea(0.0045f, P(-2, 4), P(26, -18), P(18, -58), P(30, -62));
            d.Linea(0.0045f, P(-2, 4), P(-30, -22), P(-46, -60), P(-34, -64));
            d.Linea(0.003f, P(-4, 60), P(-34, 70), P(-62, 56), P(-90, 66));
            d.Linea(0.003f, P(-2, 57), P(-32, 60), P(-60, 44), P(-84, 48));
            if (quale % 3 == 0) d.Linea(0.0035f, P(30, 80), P(72, 42), P(76, 34), P(66, 38), P(26, 76));
            else if (quale % 3 == 1) { d.Cerchio(0.003f, P(66, 66), 0.022f, 10); d.Cerchio(0.0025f, P(66, 66), 0.036f, 12); }
            else d.Linea(0.003f, P(52, 60), P(66, 76), P(62, 62), P(80, 66), P(66, 54), P(78, 46), P(60, 48), P(56, 34), P(52, 50));
            d.Linea(0.002f, P(-80, -70), P(-30, -74), P(40, -70), P(92, -76));
            for (int i = 0; i < 7; i++) d.Linea(0.0016f, P(-70 + i * 9, -78 - i % 3 * 3), P(-60 + i * 9, -92));
            return d;
        }
    }
}
