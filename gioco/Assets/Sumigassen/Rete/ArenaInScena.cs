using System;
using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>
    /// Il foglio su cui si combatte, montato dai dati. Qui ci sono solo gli ostacoli che contano per i movimenti e per i colpi,
    /// uguali sul server e su ogni PC. L'aspetto lo aggiunge chi ascolta <see cref="Costruita"/>.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class ArenaInScena : MonoBehaviour
    {
        public static event Action<ArenaInScena> Costruita;

        public Arena Arena { get; private set; }
        public Vector3 Centro => transform.position;

        public static ArenaInScena Monta(int arena, int incontro)
        {
            var g = new GameObject("Arena " + incontro);
            g.transform.position = Arena.Centro(incontro);
            var a = g.AddComponent<ArenaInScena>();
            a.Arena = Arene.Trova(arena);

            var foglio = Pezzo(g.transform, "Foglio").AddComponent<BoxCollider>();
            foglio.size = new Vector3(Arena.MezzoLato * 2f, 1f, Arena.MezzoLato * 2f);
            foglio.center = Vector3.down * 0.5f;
            foreach (PezzoArena p in a.Arena.pezzi) Ostacolo(g.transform, p);
            Physics.SyncTransforms();
            Costruita?.Invoke(a);
            return a;
        }

        static GameObject Pezzo(Transform padre, string nome)
        {
            var g = new GameObject(nome);
            g.transform.SetParent(padre, false);
            return g;
        }

        static void Ostacolo(Transform padre, PezzoArena p)
        {
            GameObject g = Pezzo(padre, p.forma.ToString());
            g.transform.localPosition = p.centro;
            g.transform.localRotation = Quaternion.Euler(0f, p.giro, 0f);
            if (p.forma == FormaPezzo.Blocco)
            {
                var b = g.AddComponent<BoxCollider>();
                b.size = p.misura;
                b.center = Vector3.up * p.misura.y / 2f;
                return;
            }
            var m = g.AddComponent<MeshCollider>();
            m.convex = true;
            m.sharedMesh = p.forma == FormaPezzo.Colonna ? FormeArena.Cilindro(p.misura) : FormeArena.Rampa(p.misura);
        }
    }

    /// <summary>Le forme degli ostacoli che non sono scatole, usate sia per gli urti sia per l'aspetto.</summary>
    public static class FormeArena
    {
        /// <summary>Un prisma a sedici lati con la base a zero.</summary>
        public static Mesh Cilindro(Vector3 misura)
        {
            const int Lati = 16;
            var v = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            float r = misura.x / 2f;
            for (int i = 0; i < Lati; i++)
            {
                Vector3 a = Punto(i), b = Punto(i + 1), su = Vector3.up * misura.y;
                Faccia(v, t, a, a + su, b + su, b);
                Triangolo(v, t, su, b + su, a + su);
                Triangolo(v, t, Vector3.zero, a, b);
            }
            return Chiudi(v, t);

            Vector3 Punto(int i) { float g = i * Mathf.PI * 2f / Lati; return new Vector3(Mathf.Cos(g) * r, 0f, Mathf.Sin(g) * r); }
        }

        /// <summary>Un cuneo che sale in avanti, fino all'altezza piena.</summary>
        public static Mesh Rampa(Vector3 m)
        {
            float x = m.x / 2f, z = m.z / 2f;
            Vector3 a = new(-x, 0, -z), b = new(x, 0, -z), c = new(x, 0, z), d = new(-x, 0, z), e = new(-x, m.y, z), f = new(x, m.y, z);
            var v = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            Faccia(v, t, a, e, f, b);
            Faccia(v, t, c, f, e, d);
            Faccia(v, t, a, b, c, d);
            Triangolo(v, t, a, d, e);
            Triangolo(v, t, b, f, c);
            return Chiudi(v, t);
        }

        static void Faccia(System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Triangolo(v, t, a, b, c); Triangolo(v, t, a, c, d); }

        static void Triangolo(System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        static Mesh Chiudi(System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<int> t)
        {
            var m = new Mesh { name = "Ostacolo", hideFlags = HideFlags.DontSave };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
