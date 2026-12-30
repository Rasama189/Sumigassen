using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>
    /// La forma solida di una colata per la fisica di Unity, ricavata dalla <see cref="Sagoma"/> delle regole:
    /// chi cammina, chi si arrampica e la telecamera toccano la stessa roccia che ferma i colpi.
    /// </summary>
    public static class FormeColata
    {
        const int Raggi = 32;

        /// <summary>Le coordinate sono rispetto al centro della sagoma, senza rotazione.</summary>
        public static Mesh Solido(in Sagoma s)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            if (s.Tonda) Tonda(s, v, t);
            else if (s.forma == FormaMateria.Muro) Muro(s, v, t);
            else Passerella(s, v, t);
            var m = new Mesh { name = "Colata", hideFlags = HideFlags.DontSave };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        static void Tonda(in Sagoma s, List<Vector3> v, List<int> t)
        {
            v.Add(Vector3.up * s.altezza);
            for (int i = 0; i < Raggi; i++)
            {
                float a = i * 2f * Mathf.PI / Raggi;
                Vector3 d = s.verso * Mathf.Cos(a) + s.lato * Mathf.Sin(a);
                float r = s.RaggioVerso(d), dentro = Mathf.Max(0.02f, r - s.Rampa);
                v.Add(d * dentro + Vector3.up * (s.altezza * Mathf.Clamp01((r - dentro) / s.Rampa)));
                v.Add(d * r);
                v.Add(d * r + Vector3.down * 0.3f);
            }
            for (int i = 0; i < Raggi; i++)
            {
                int a = 1 + i * 3, b = 1 + (i + 1) % Raggi * 3;
                Triangolo(t, 0, a, b);
                Quadrato(t, a, a + 1, b + 1, b);
                Quadrato(t, a + 1, a + 2, b + 2, b + 1);
            }
        }

        static void Muro(in Sagoma s, List<Vector3> v, List<int> t)
        {
            const int File = 8;
            float mezzo = s.larghezza / 2f;
            for (int i = 0; i <= File; i++)
            {
                float u = i / (float)File, basso = s.Terreno(u) - s.centro.y - 0.1f;
                Vector3 x = s.lato * Mathf.Lerp(-mezzo, mezzo, u), z = s.verso * Sagoma.MezzoMuro;
                v.Add(x - z + Vector3.up * basso);
                v.Add(x - z + Vector3.up * s.altezza);
                v.Add(x + z + Vector3.up * s.altezza);
                v.Add(x + z + Vector3.up * basso);
            }
            Fila(t, File, 4);
        }

        static void Passerella(in Sagoma s, List<Vector3> v, List<int> t)
        {
            int file = Mathf.Max(6, Mathf.CeilToInt(s.lunghezza / 0.6f));
            for (int i = 0; i <= file; i++)
            {
                float x = s.lunghezza * i / file, alto = s.altezza * Mathf.Clamp01(Mathf.Min(x, s.lunghezza - x) / s.Rampa), basso = s.Terreno(i / (float)file) - s.centro.y;
                Vector3 asse = s.verso * x + Vector3.up * basso;
                float fuori = s.larghezza / 2f, dentro = Mathf.Max(0.05f, fuori - s.Rampa);
                v.Add(asse - s.lato * fuori);
                v.Add(asse - s.lato * dentro + Vector3.up * alto);
                v.Add(asse + s.lato * dentro + Vector3.up * alto);
                v.Add(asse + s.lato * fuori);
            }
            Fila(t, file, 4);
        }

        // Unisce una sezione di quattro punti alla successiva e chiude i due capi.
        static void Fila(List<int> t, int file, int punti)
        {
            for (int i = 0; i < file; i++)
                for (int k = 0; k < punti - 1; k++) Quadrato(t, i * punti + k, i * punti + k + 1, (i + 1) * punti + k + 1, (i + 1) * punti + k);
            Quadrato(t, 0, 3, 2, 1);
            int f = file * punti;
            Quadrato(t, f, f + 1, f + 2, f + 3);
        }

        static void Triangolo(List<int> t, int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        static void Quadrato(List<int> t, int a, int b, int c, int d) { Triangolo(t, a, b, c); Triangolo(t, a, c, d); }
    }
}
