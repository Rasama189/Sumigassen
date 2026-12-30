using System.Collections.Generic;
using Sumi.Regole;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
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
    /// dove la densità passa la soglia nasce la pelle del fluido. Il conto gira su un altro processore, così non ferma il gioco.
    /// </summary>
    public sealed class Fluido
    {
        public readonly Mesh superficie = new() { name = "Fluido", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };

        NativeList<Goccia> gocce = new(128, Allocator.Persistent);
        NativeList<Vector3> vertici = new(1024, Allocator.Persistent), normali = new(1024, Allocator.Persistent);
        NativeList<int> triangoli = new(4096, Allocator.Persistent);
        NativeList<float> densita = new(4096, Allocator.Persistent);
        NativeList<int> vertice = new(4096, Allocator.Persistent);
        NativeReference<Bounds> misure = new(Allocator.Persistent);
        JobHandle lavoro;
        bool inCorso;

        public int Vertici => superficie.vertexCount;

        /// <summary>Fa partire il conto. La superficie cambia solo con <see cref="Finisci"/>.</summary>
        /// <param name="giro">Come è girato l'oggetto: le gocce sono nel mondo, la griglia segue l'oggetto.</param>
        /// <param name="adagia">Da zero a uno: quanto la cima segue la forma solida delle regole, su cui si cammina.</param>
        public void Prepara(List<Goccia> nuove, float cella, Quaternion giro, Sagoma sagoma = default, float adagia = 0f)
        {
            if (inCorso) Finisci();
            gocce.Clear();
            foreach (Goccia g in nuove) if (g.raggio >= 0.02f) gocce.Add(g);
            lavoro = new Avvolgi
            {
                gocce = gocce, vertici = vertici, normali = normali, triangoli = triangoli, densita = densita, vertice = vertice, misure = misure,
                cella = cella, giro = giro, inverso = Quaternion.Inverse(giro), sagoma = sagoma, adagia = adagia
            }.Schedule();
            inCorso = true;
        }

        public void Finisci()
        {
            if (!inCorso) return;
            inCorso = false;
            lavoro.Complete();
            superficie.Clear();
            if (vertici.Length == 0) return;
            superficie.SetVertices(vertici.AsArray());
            superficie.SetNormals(normali.AsArray());
            superficie.SetIndices(triangoli.AsArray(), MeshTopology.Triangles, 0, false);
            superficie.bounds = misure.Value;
        }

        public void Aggiorna(List<Goccia> nuove, float cella)
        {
            Prepara(nuove, cella, Quaternion.identity);
            Finisci();
        }

        public void Distruggi()
        {
            lavoro.Complete();
            gocce.Dispose();
            vertici.Dispose();
            normali.Dispose();
            triangoli.Dispose();
            densita.Dispose();
            vertice.Dispose();
            misure.Dispose();
            if (Application.isPlaying) Object.Destroy(superficie); else Object.DestroyImmediate(superficie);
        }

        [BurstCompile(FloatMode = FloatMode.Fast)]
        struct Avvolgi : IJob
        {
            const float Alone = 1.7f, Soglia = 0.28f;
            const int CelleMassime = 110000;

            public NativeList<Goccia> gocce;
            public NativeList<Vector3> vertici, normali;
            public NativeList<int> triangoli, vertice;
            public NativeList<float> densita;
            public NativeReference<Bounds> misure;
            public float cella, adagia;
            public Quaternion giro, inverso;
            public Sagoma sagoma;

            public unsafe void Execute()
            {
                vertici.Clear();
                normali.Clear();
                triangoli.Clear();
                Vector3 min = Vector3.one * float.MaxValue, max = -min;
                for (int i = 0; i < gocce.Length; i++)
                {
                    Goccia g = gocce[i];
                    g.centro = inverso * g.centro;
                    gocce[i] = g;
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
                densita.Clear();
                densita.Resize(nx * ny * nz, NativeArrayOptions.ClearMemory);
                vertice.ResizeUninitialized(nx * ny * nz);

                float* d = densita.GetUnsafePtr();
                int* v = vertice.GetUnsafePtr();
                for (int i = 0; i < gocce.Length; i++) Deposita(gocce[i], min, d, nx, ny, nz);
                Pelle(min, d, v, nx, ny, nz);
                misure.Value = new Bounds((min + max) / 2f, max - min + Vector3.one);
            }

            unsafe void Deposita(in Goccia g, Vector3 min, float* d, int nx, int ny, int nz)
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
                        float* riga = d + (z * ny + y) * nx;
                        for (int x = x0; x <= x1; x++)
                        {
                            float dx = (x - c.x) * ix, w = Mathf.Max(0f, resto - dx * dx);
                            riga[x] += w * w * w;
                        }
                    }
                }
            }

            // Un vertice per ogni cella attraversata dalla pelle, un quadrato per ogni spigolo attraversato.
            unsafe void Pelle(Vector3 min, float* d, int* v, int nx, int ny, int nz)
            {
                int sy = nx, sz = nx * ny;
                float* a = stackalloc float[8];
                for (int z = 0; z < nz - 1; z++)
                    for (int y = 0; y < ny - 1; y++)
                        for (int x = 0; x < nx - 1; x++)
                        {
                            int q = z * sz + y * sy + x, dentro = 0;
                            for (int i = 0; i < 8; i++)
                            {
                                a[i] = d[q + (i & 1) + (i >> 1 & 1) * sy + (i >> 2) * sz] - Soglia;
                                if (a[i] > 0f) dentro++;
                            }
                            if (dentro is 0 or 8) { v[q] = -1; continue; }
                            v[q] = vertici.Length;
                            Vector3 p = Centro(a), n = Normale(a, p), qui = min + (new Vector3(x, y, z) + p) * cella;
                            if (adagia > 0f && n.y > 0.2f) qui = Posa(qui, n);
                            vertici.Add(qui);
                            normali.Add(n);
                        }

                for (int z = 1; z < nz - 1; z++)
                    for (int y = 1; y < ny - 1; y++)
                        for (int x = 1; x < nx - 1; x++)
                        {
                            int q = z * sz + y * sy + x;
                            bool qui = d[q] > Soglia;
                            if (qui != d[q + 1] > Soglia) Quadrato(v, q, sy, sz, qui);
                            if (qui != d[q + sy] > Soglia) Quadrato(v, q, sz, 1, qui);
                            if (qui != d[q + sz] > Soglia) Quadrato(v, q, 1, sy, qui);
                        }
            }

            // Raffreddandosi la cima si assesta dove le regole dicono che si cammina, con appena qualche gobba.
            Vector3 Posa(Vector3 p, Vector3 n)
            {
                Vector3 mondo = giro * p;
                if (!sagoma.Cima(mondo, out float cima, out _)) return p;
                float gobba = 0.025f * Mathf.Sin(mondo.x * 3.1f + mondo.z * 1.7f) * Mathf.Sin(mondo.z * 2.7f - mondo.x);
                p.y = Mathf.Lerp(p.y, cima + gobba, adagia * Mathf.SmoothStep(0f, 1f, (n.y - 0.2f) / 0.35f));
                return p;
            }

            unsafe void Quadrato(int* v, int q, int u, int w, bool dritto)
            {
                int a = v[q - u - w], b = v[q - w], c = v[q], e = v[q - u];
                if (a < 0 || b < 0 || c < 0 || e < 0) return;
                if (!dritto) (b, e) = (e, b);
                triangoli.Add(a); triangoli.Add(b); triangoli.Add(c);
                triangoli.Add(a); triangoli.Add(c); triangoli.Add(e);
            }

            static unsafe Vector3 Centro(float* a)
            {
                Vector3 somma = default;
                int quanti = 0;
                for (int i = 0; i < 8; i++)
                    for (int asse = 0; asse < 3; asse++)
                    {
                        int j = i | 1 << asse;
                        if (j == i || a[i] > 0f == a[j] > 0f) continue;
                        float t = a[i] / (a[i] - a[j]);
                        somma += new Vector3(asse == 0 ? t : i & 1, asse == 1 ? t : i >> 1 & 1, asse == 2 ? t : i >> 2);
                        quanti++;
                    }
                return somma / Mathf.Max(1, quanti);
            }

            // La pelle guarda dove la densità cala.
            static unsafe Vector3 Normale(float* a, Vector3 p)
            {
                float x = p.x, y = p.y, z = p.z;
                float gx = Mathf.Lerp(Mathf.Lerp(a[1] - a[0], a[3] - a[2], y), Mathf.Lerp(a[5] - a[4], a[7] - a[6], y), z);
                float gy = Mathf.Lerp(Mathf.Lerp(a[2], a[3], x) - Mathf.Lerp(a[0], a[1], x), Mathf.Lerp(a[6], a[7], x) - Mathf.Lerp(a[4], a[5], x), z);
                float gz = Mathf.Lerp(Mathf.Lerp(a[4], a[5], x) - Mathf.Lerp(a[0], a[1], x), Mathf.Lerp(a[6], a[7], x) - Mathf.Lerp(a[2], a[3], x), y);
                var n = new Vector3(-gx, -gy, -gz);
                return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
            }
        }
    }
}
