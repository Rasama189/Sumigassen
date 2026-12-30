using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sumi.Aspetto
{
    /// <summary>Una goccia di materia. Le gocce vicine si fondono in un'unica superficie.</summary>
    public struct Goccia
    {
        public Vector3 centro;
        public float raggio;
        /// <summary>Quanto è alta rispetto a quanto è larga: 1 è tonda, 0,3 è una focaccia.</summary>
        public float alta;

        public Goccia(Vector3 centro, float raggio, float alta = 1f) { this.centro = centro; this.raggio = raggio; this.alta = alta; }
    }

    /// <summary>
    /// Costruisce la superficie che avvolge un gruppo di gocce. Ogni goccia lascia una densità in una griglia;
    /// dove la densità passa la soglia nasce la pelle del fluido.
    /// </summary>
    public sealed class Fluido
    {
        const float Alone = 1.7f, Soglia = 0.28f;
        const int CelleMassime = 90000;

        public readonly Mesh superficie = new() { name = "Fluido", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };

        float[] densita = new float[0];
        int[] vertice = new int[0];
        readonly List<Vector3> vertici = new(), normali = new();
        readonly List<int> triangoli = new();
        readonly float[] angoli = new float[8];

        public int Vertici => vertici.Count;

        public void Aggiorna(List<Goccia> gocce, float cella)
        {
            vertici.Clear();
            normali.Clear();
            triangoli.Clear();
            superficie.Clear();

            Vector3 min = Vector3.one * float.MaxValue, max = -min;
            foreach (Goccia g in gocce)
            {
                if (g.raggio < 0.02f) continue;
                var r = new Vector3(g.raggio, g.raggio * g.alta, g.raggio) * Alone;
                min = Vector3.Min(min, g.centro - r);
                max = Vector3.Max(max, g.centro + r);
            }
            if (min.x > max.x) return;

            // Se il corpo è molto lungo le celle si allargano: la spesa resta la stessa.
            Vector3 lati = max - min;
            float volume = (lati.x / cella + 3f) * (lati.y / cella + 3f) * (lati.z / cella + 3f);
            if (volume > CelleMassime) cella *= Mathf.Pow(volume / CelleMassime, 1f / 3f);
            min -= Vector3.one * cella;
            int nx = Mathf.CeilToInt(lati.x / cella) + 3, ny = Mathf.CeilToInt(lati.y / cella) + 3, nz = Mathf.CeilToInt(lati.z / cella) + 3;
            int quante = nx * ny * nz;
            if (densita.Length < quante) { densita = new float[quante]; vertice = new int[quante]; }
            System.Array.Clear(densita, 0, quante);

            foreach (Goccia g in gocce) if (g.raggio >= 0.02f) Deposita(g, min, cella, nx, ny, nz);
            Avvolgi(min, cella, nx, ny, nz);

            superficie.SetVertices(vertici);
            superficie.SetNormals(normali);
            superficie.SetTriangles(triangoli, 0, false);
            superficie.bounds = new Bounds((min + max) / 2f, max - min + Vector3.one);
        }

        void Deposita(in Goccia g, Vector3 min, float cella, int nx, int ny, int nz)
        {
            float r = g.raggio * Alone, ry = r * g.alta;
            Vector3 c = (g.centro - min) / cella;
            float px = r / cella, py = ry / cella;
            int x0 = Mathf.Max(0, Mathf.CeilToInt(c.x - px)), x1 = Mathf.Min(nx - 1, Mathf.FloorToInt(c.x + px));
            int y0 = Mathf.Max(0, Mathf.CeilToInt(c.y - py)), y1 = Mathf.Min(ny - 1, Mathf.FloorToInt(c.y + py));
            int z0 = Mathf.Max(0, Mathf.CeilToInt(c.z - px)), z1 = Mathf.Min(nz - 1, Mathf.FloorToInt(c.z + px));
            float ix = 1f / px, iy = 1f / py;
            for (int z = z0; z <= z1; z++)
            {
                float dz = (z - c.z) * ix;
                for (int y = y0; y <= y1; y++)
                {
                    float dy = (y - c.y) * iy, resto = 1f - dz * dz - dy * dy;
                    if (resto <= 0f) continue;
                    int riga = (z * ny + y) * nx;
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x - c.x) * ix, w = resto - dx * dx;
                        if (w > 0f) densita[riga + x] += w * w * w;
                    }
                }
            }
        }

        // Un vertice per ogni cella attraversata dalla pelle, un quadrato per ogni spigolo attraversato.
        void Avvolgi(Vector3 min, float cella, int nx, int ny, int nz)
        {
            int sy = nx, sz = nx * ny;
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int q = z * sz + y * sy + x, dentro = 0;
                        for (int i = 0; i < 8; i++)
                        {
                            float v = angoli[i] = densita[q + (i & 1) + (i >> 1 & 1) * sy + (i >> 2) * sz] - Soglia;
                            if (v > 0f) dentro++;
                        }
                        if (dentro is 0 or 8) { vertice[q] = -1; continue; }
                        vertice[q] = vertici.Count;
                        Vector3 p = Centro();
                        vertici.Add(min + (new Vector3(x, y, z) + p) * cella);
                        normali.Add(Normale(p));
                    }

            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        int q = z * sz + y * sy + x;
                        bool qui = densita[q] > Soglia;
                        if (qui != densita[q + 1] > Soglia) Quadrato(q, sy, sz, qui);
                        if (qui != densita[q + sy] > Soglia) Quadrato(q, sz, 1, qui);
                        if (qui != densita[q + sz] > Soglia) Quadrato(q, 1, sy, qui);
                    }
        }

        void Quadrato(int q, int u, int v, bool dritto)
        {
            int a = vertice[q - u - v], b = vertice[q - v], c = vertice[q], d = vertice[q - u];
            if (a < 0 || b < 0 || c < 0 || d < 0) return;
            if (!dritto) (b, d) = (d, b);
            triangoli.Add(a); triangoli.Add(b); triangoli.Add(c);
            triangoli.Add(a); triangoli.Add(c); triangoli.Add(d);
        }

        Vector3 Centro()
        {
            Vector3 somma = default;
            int quanti = 0;
            for (int i = 0; i < 8; i++)
                for (int asse = 0; asse < 3; asse++)
                {
                    int j = i | 1 << asse;
                    if (j == i || angoli[i] > 0f == angoli[j] > 0f) continue;
                    var p = new Vector3(i & 1, i >> 1 & 1, i >> 2);
                    p[asse] = angoli[i] / (angoli[i] - angoli[j]);
                    somma += p;
                    quanti++;
                }
            return somma / quanti;
        }

        // La pelle guarda dove la densità cala.
        Vector3 Normale(Vector3 p)
        {
            float x = p.x, y = p.y, z = p.z;
            float L(int a, int b, float t) => angoli[a] + (angoli[b] - angoli[a]) * t;
            float gx = Mathf.Lerp(Mathf.Lerp(angoli[1] - angoli[0], angoli[3] - angoli[2], y), Mathf.Lerp(angoli[5] - angoli[4], angoli[7] - angoli[6], y), z);
            float gy = Mathf.Lerp(L(2, 3, x) - L(0, 1, x), L(6, 7, x) - L(4, 5, x), z);
            float gz = Mathf.Lerp(L(4, 5, x) - L(0, 1, x), L(6, 7, x) - L(2, 3, x), y);
            var n = new Vector3(-gx, -gy, -gz);
            return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
        }

        public void Distruggi()
        {
            if (Application.isPlaying) Object.Destroy(superficie); else Object.DestroyImmediate(superficie);
        }
    }
}
