using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Forme semplici disegnate dal codice, per personaggi ed effetti provvisori.</summary>
    [NoAutoStaticsCleanup]
    public static class Forme
    {
        static readonly Dictionary<string, Mesh> fatte = new();

        static Mesh Ricorda(string nome, System.Func<Mesh> crea)
        {
            if (fatte.TryGetValue(nome, out Mesh m) && m != null) return m;
            m = crea();
            m.name = nome;
            m.hideFlags = HideFlags.DontSave;
            return fatte[nome] = m;
        }

        /// <summary>Fa ruotare un profilo attorno all'asse verticale. Ogni punto è (raggio, altezza), dal basso in alto.</summary>
        public static Mesh Tornito(string nome, int lati, params Vector2[] profilo) => Ricorda(nome, () =>
        {
            int n = profilo.Length;
            var vertici = new Vector3[n * (lati + 1)];
            var uv = new Vector2[vertici.Length];
            var triangoli = new List<int>();
            for (int i = 0; i < n; i++)
                for (int j = 0; j <= lati; j++)
                {
                    float a = j * Mathf.PI * 2f / lati;
                    vertici[i * (lati + 1) + j] = new Vector3(Mathf.Cos(a) * profilo[i].x, profilo[i].y, Mathf.Sin(a) * profilo[i].x);
                    uv[i * (lati + 1) + j] = new Vector2(i / (n - 1f), j / (float)lati);
                    if (i == n - 1 || j == lati) continue;
                    int q = i * (lati + 1) + j, s = q + lati + 1;
                    triangoli.AddRange(new[] { q, s, q + 1, q + 1, s, s + 1 });
                }
            var m = new Mesh { vertices = vertici, uv = uv, triangles = triangoli.ToArray() };
            m.RecalculateNormals();
            // Dove il giro si chiude le normali vanno unite, altrimenti il contorno si apre.
            Vector3[] normali = m.normals;
            for (int i = 0; i < n; i++)
            {
                int a = i * (lati + 1), b = a + lati;
                normali[a] = normali[b] = (normali[a] + normali[b]).normalized;
                if (profilo[i].x > 0.0001f) continue;
                for (int j = 0; j <= lati; j++) normali[a + j] = i == 0 ? Vector3.down : Vector3.up;
            }
            m.normals = normali;
            m.RecalculateBounds();
            return m;
        });

        /// <summary>Un arto: capsula affusolata che parte da zero e scende.</summary>
        public static Mesh Arto(float lunghezza, float sopra, float sotto) => Tornito($"arto {lunghezza} {sopra} {sotto}", 12,
            new Vector2(0, -lunghezza - sotto * 0.8f), new Vector2(sotto * 0.75f, -lunghezza - sotto * 0.45f), new Vector2(sotto, -lunghezza),
            new Vector2(Mathf.Lerp(sotto, sopra, 0.6f), -lunghezza * 0.4f), new Vector2(sopra, 0), new Vector2(sopra * 0.75f, sopra * 0.5f), new Vector2(0, sopra * 0.85f));

        public static Mesh Uovo => Tornito("uovo", 18, new Vector2(0, -1), new Vector2(0.42f, -0.88f), new Vector2(0.78f, -0.5f), new Vector2(0.98f, 0),
            new Vector2(0.92f, 0.45f), new Vector2(0.62f, 0.82f), new Vector2(0.3f, 0.96f), new Vector2(0, 1));

        public static Mesh Punta => Tornito("punta", 8, new Vector2(0, -0.12f), new Vector2(0.5f, 0), new Vector2(0.42f, 0.25f), new Vector2(0.2f, 0.65f), new Vector2(0, 1));

        public static Mesh Cristallo => Tornito("cristallo", 6, new Vector2(0, -1), new Vector2(0.5f, -0.25f), new Vector2(0.42f, 0.35f), new Vector2(0, 1));

        public static Mesh Roccia => Tornito("roccia", 7, new Vector2(0, -0.95f), new Vector2(0.75f, -0.6f), new Vector2(1f, 0.05f), new Vector2(0.7f, 0.7f), new Vector2(0, 0.9f));

        public static Mesh Colonna => Tornito("colonna", 14, new Vector2(1f, 0), new Vector2(0.8f, 0.3f), new Vector2(0.7f, 0.75f), new Vector2(0.95f, 1f));

        public static Mesh Cupola => Tornito("cupola", 28, new Vector2(1f, 0), new Vector2(0.95f, 0.31f), new Vector2(0.81f, 0.59f), new Vector2(0.59f, 0.81f), new Vector2(0.31f, 0.95f), new Vector2(0, 1f));

        /// <summary>Disco piatto a terra. uv.x è zero al centro e uno sul bordo.</summary>
        public static Mesh Disco => Ricorda("disco", () =>
        {
            const int Lati = 48;
            var v = new List<Vector3> { Vector3.zero };
            var uv = new List<Vector2> { Vector2.zero };
            var t = new List<int>();
            for (int i = 0; i <= Lati; i++)
            {
                float a = i * Mathf.PI * 2f / Lati;
                v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
                uv.Add(Vector2.right);
                if (i > 0) t.AddRange(new[] { 0, i + 1, i });
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            return m;
        });

        /// <summary>Un cubo di lato uno, centrato. Gli spigoli sono netti ma le normali del contorno restano divise.</summary>
        public static Mesh Cubo => Ricorda("cubo", () =>
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (Vector3 su in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Vector3 a = Mathf.Abs(su.y) > 0.5f ? Vector3.forward : Vector3.up, b = Vector3.Cross(su, a);
                int i = v.Count;
                v.Add((su - a - b) / 2f); v.Add((su + a - b) / 2f); v.Add((su + a + b) / 2f); v.Add((su - a + b) / 2f);
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        });

        /// <summary>Anello piatto largo un decimo del raggio.</summary>
        public static Mesh Anello => Tornito("anello", 48, new Vector2(1f, 0), new Vector2(0.9f, 0.001f));

        /// <summary>Striscia a terra: larga uno, lunga uno in avanti a partire dall'origine.</summary>
        public static Mesh Striscia => Ricorda("striscia", () =>
        {
            var m = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(0, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 0, 1), new Vector3(0, 0, 1), new Vector3(0.5f, 0, 1) },
                uv = new[] { Vector2.right, Vector2.zero, Vector2.right, Vector2.right, Vector2.zero, Vector2.right },
                triangles = new[] { 0, 3, 1, 1, 3, 4, 1, 4, 2, 2, 4, 5 }
            };
            m.RecalculateNormals();
            return m;
        });

        /// <summary>Aggiunge a un oggetto un pezzo con la sua forma e il suo materiale.</summary>
        public static Transform Pezzo(Transform padre, string nome, Mesh forma, Material materiale, Vector3 posizione = default, Vector3 scala = default, Vector3 rotazione = default)
        {
            var g = new GameObject(nome) { layer = padre.gameObject.layer };
            g.transform.SetParent(padre, false);
            g.transform.localPosition = posizione;
            g.transform.localRotation = Quaternion.Euler(rotazione);
            g.transform.localScale = scala == default ? Vector3.one : scala;
            g.AddComponent<MeshFilter>().sharedMesh = forma;
            g.AddComponent<MeshRenderer>().sharedMaterial = materiale;
            return g.transform;
        }
    }
}
