using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Veste le arene: il foglio con il margine a matita e i bordi strappati, gli ostacoli, e sotto il mare dell'elemento,
    /// così si capisce sempre dove finisce il foglio e cosa c'è fuori.
    /// </summary>
    public class AspettoArena : MonoBehaviour
    {
        [SerializeField] Shader inchiostro;
        [SerializeField] Shader velo;

        const float M = Arena.MezzoLato;

        void Awake() => Studio.Costruisci(inchiostro);
        void OnEnable() => ArenaInScena.Costruita += Vesti;
        void OnDisable() => ArenaInScena.Costruita -= Vesti;

        ArenaVestita mostrata;
        readonly System.Collections.Generic.List<ArenaVestita> tutte = new();

        void Vesti(ArenaInScena a)
        {
            var corpo = a.gameObject.AddComponent<ArenaVestita>();
            corpo.Costruisci(a.Arena, inchiostro, velo);
            corpo.gameObject.name = a.name;
            tutte.Add(corpo);
            corpo.Mostra(false);
        }

        // Si disegna solo l'arena che si sta guardando: durante un torneo ce ne sono fino a otto.
        void LateUpdate()
        {
            tutte.RemoveAll(a => a == null);
            IncontroInRete incontro = IncontroInRete.Attuale;
            ArenaVestita giusta = null;
            if (incontro != null) foreach (ArenaVestita a in tutte) if ((a.transform.position - incontro.Centro).sqrMagnitude < 1f) giusta = a;
            if (giusta == mostrata) return;
            if (mostrata != null) mostrata.Mostra(false);
            mostrata = giusta;
            if (giusta == null) return;
            giusta.Mostra(true);
            Camera c = Camera.main;
            if (c == null) return;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = giusta.Cielo;
        }

        /// <summary>Colori di un'arena: gli ostacoli, la loro cima, ciò che brilla, il mare sotto e l'aria attorno.</summary>
        public readonly struct Tinte
        {
            public readonly Color pietra, cima, vivo, mare, cielo;
            public Tinte(int pietra, int cima, int vivo, int mare, int cielo) { this.pietra = C(pietra); this.cima = C(cima); this.vivo = C(vivo); this.mare = C(mare); this.cielo = C(cielo); }
            static Color C(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

            public static Tinte Di(Elemento e) => e switch
            {
                Elemento.Fuoco => new Tinte(0x55434A, 0x3A2C33, 0xFF7A2A, 0xE8431C, 0xF6D9C4),
                Elemento.Acqua => new Tinte(0x9CC4DE, 0xE9F6FF, 0x62C3F5, 0x1F78D1, 0xD9ECF7),
                Elemento.Aria => new Tinte(0xC7CFD8, 0xF5F7F8, 0x8FD9C8, 0xA9D6E8, 0xE6F2F5),
                Elemento.Terra => new Tinte(0x9A8468, 0xC9B48E, 0x8FA84A, 0x6E5538, 0xEDE4D2),
                Elemento.Oscurita => new Tinte(0x5B5468, 0x3B3548, 0xA36BE0, 0x2A2038, 0xCFC8DB),
                _ => new Tinte(0xEFE3BE, 0xFFF8E2, 0xFFC93D, 0xF3C95A, 0xFBF4DE)
            };
        }
    }

    /// <summary>I pezzi visibili di un'arena. Se ne vanno con lei.</summary>
    public class ArenaVestita : MonoBehaviour
    {
        const float M = Arena.MezzoLato;
        readonly List<Object> daButtare = new();
        Material mare;
        AspettoArena.Tinte tinte;
        float prossimaScintilla;

        public void Costruisci(Arena arena, Shader inchiostro, Shader velo)
        {
            tinte = AspettoArena.Tinte.Di(arena.elemento);
            var caso = new System.Random(arena.nome.Length * 31 + (int)arena.elemento);
            float Tra(float a, float b) => a + (float)caso.NextDouble() * (b - a);

            Material carta = Pieno(inchiostro, Color.Lerp(Tavolozza.Carta, tinte.cielo, 0.35f), 0f);
            Material tratto = Pieno(inchiostro, Tavolozza.China, 0f, contorno: 0f), grigio = Pieno(inchiostro, new Color(0.62f, 0.62f, 0.66f), 0f, contorno: 0f);
            Material rosso = Pieno(inchiostro, Tavolozza.Sigillo, 0.5f, contorno: 0f);
            Material pietra = Pieno(inchiostro, tinte.pietra, 0f), cima = Pieno(inchiostro, tinte.cima, 0f), vivo = Pieno(inchiostro, tinte.vivo, 0.9f);

            Pezzo("Foglio", Tieni(Foglio(caso)), carta);
            // Il margine rosso, come sui quaderni: oltre non si torna.
            for (int lato = 0; lato < 4; lato++)
            {
                Quaternion giro = Quaternion.Euler(0f, lato * 90f, 0f);
                Barra(rosso, giro, new Vector3(0f, 0.012f, M - 0.55f), new Vector3(M * 2f - 1.1f, 0.02f, 0.16f));
                Barra(rosso, giro, new Vector3(0f, 0.012f, M - 0.95f), new Vector3(M * 2f - 1.9f, 0.02f, 0.05f));
                // Schizzi a matita non finiti che escono dal bordo.
                for (int i = 0; i < 16; i++)
                    Barra(caso.Next(3) == 0 ? tratto : grigio, giro, new Vector3(Tra(-M, M), 0.014f, M - Tra(-0.5f, 0.25f)), new Vector3(0.035f, 0.02f, Tra(0.5f, 1.5f)), Tra(-24f, 24f));
            }
            // Quadretti leggeri: danno il senso della distanza mentre ci si muove.
            Material quadretti = Pieno(inchiostro, Color.Lerp(Tavolozza.Carta, tinte.pietra, 0.28f), 0f, contorno: 0f);
            for (int i = -4; i <= 4; i++)
            {
                Barra(quadretti, Quaternion.identity, new Vector3(i * 3f, 0.006f, 0f), new Vector3(0.03f, 0.01f, M * 2f - 2.4f));
                Barra(quadretti, Quaternion.identity, new Vector3(0f, 0.006f, i * 3f), new Vector3(M * 2f - 2.4f, 0.01f, 0.03f));
            }

            foreach (PezzoArena p in arena.pezzi) Ostacolo(p, pietra, cima, vivo, caso);
            Crepe(arena, vivo, tratto, caso);

            mare = Velato(velo, tinte.mare, tinte.vivo);
            Transform distesa = Pezzo("Mare", Forme.Disco, mare);
            distesa.localPosition = Vector3.down * 5f;
            distesa.localScale = new Vector3(260f, 1f, 260f);
            // Isole di pietra che affiorano, tutte fuori dal foglio.
            for (int i = 0; i < 34; i++)
            {
                float a = Tra(0f, 360f), r = Tra(36f, 95f), g = Tra(1.5f, 6f);
                Transform s = Pezzo("Scoglio", i % 3 == 0 ? Forme.Colonna : Forme.Roccia, i % 4 == 0 ? cima : pietra);
                s.localPosition = Quaternion.Euler(0f, a, 0f) * Vector3.forward * r + Vector3.down * 5.2f;
                s.localScale = new Vector3(g, i % 3 == 0 ? Tra(3f, 11f) : g * 0.6f, g);
                s.localRotation = Quaternion.Euler(Tra(-6f, 6f), Tra(0f, 360f), Tra(-6f, 6f));
            }
        }

        public Color Cielo => tinte.cielo;

        public void Mostra(bool si)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = si;
            enabled = si;
        }

        void OnDestroy() { foreach (Object o in daButtare) Destroy(o); }

        void Update()
        {
            if (Time.time < prossimaScintilla) return;
            prossimaScintilla = Time.time + 0.12f;
            Vector2 c = Random.insideUnitCircle.normalized * Random.Range(M + 2f, M + 16f);
            Scintille.Goccia(transform.position + new Vector3(c.x, -4.8f, c.y), Vector3.up * Random.Range(2f, 6f), Color.Lerp(tinte.mare, tinte.vivo, Random.value), Random.Range(0.12f, 0.35f), Random.Range(0.8f, 1.6f));
        }

        // Un foglio con i bordi strappati e un po' di spessore.
        static Mesh Foglio(System.Random caso)
        {
            const int Passi = 40;
            var bordo = new List<Vector3>();
            for (int lato = 0; lato < 4; lato++)
                for (int i = 0; i < Passi; i++)
                {
                    float x = -M + 2f * M * i / Passi, fuori = i == 0 ? 0f : (float)caso.NextDouble() * 0.35f;
                    bordo.Add(Quaternion.Euler(0f, lato * 90f, 0f) * new Vector3(x, 0f, M + fuori));
                }
            var v = new List<Vector3> { Vector3.zero };
            var t = new List<int>();
            v.AddRange(bordo);
            int n = bordo.Count;
            for (int i = 0; i < n; i++) t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % n });
            int giu = v.Count;
            foreach (Vector3 b in bordo) { v.Add(b); v.Add(b * 0.985f + Vector3.down * 0.35f); }
            for (int i = 0; i < n; i++)
            {
                int a = giu + i * 2, b = giu + (i + 1) % n * 2;
                t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
            var m = new Mesh { name = "Foglio" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            return m;
        }

        void Ostacolo(PezzoArena p, Material pietra, Material cima, Material vivo, System.Random caso)
        {
            float Tra(float a, float b) => a + (float)caso.NextDouble() * (b - a);
            Mesh forma = p.forma switch { FormaPezzo.Colonna => Tieni(FormeArena.Cilindro(p.misura)), FormaPezzo.Rampa => Tieni(FormeArena.Rampa(p.misura)), _ => Tieni(Scatola(p.misura)) };
            Transform t = Pezzo("Ostacolo", forma, pietra);
            t.localPosition = p.centro;
            t.localRotation = Quaternion.Euler(0f, p.giro, 0f);
            if (p.forma == FormaPezzo.Rampa) return;
            // La cima è di un altro colore: si vede a colpo d'occhio dove si può salire.
            var tavola = new Vector3(p.misura.x + 0.16f, 0.14f, p.misura.z + 0.16f);
            Transform su = Forme.Pezzo(t, "Cima", p.forma == FormaPezzo.Colonna ? Tieni(FormeArena.Cilindro(tavola)) : Tieni(Scatola(tavola)), cima, Vector3.up * (p.misura.y - 0.13f));
            for (int i = 0; i < 3; i++)
                Forme.Pezzo(t, "Vena", Forme.Cristallo, vivo, new Vector3(Tra(-0.4f, 0.4f) * p.misura.x, Tra(0.2f, 0.7f) * p.misura.y, -p.misura.z / 2f - 0.01f), new Vector3(0.1f, Tra(0.25f, 0.6f), 0.05f), new Vector3(0f, 0f, Tra(-35f, 35f)));
        }

        // Crepe luminose vicino ai margini: solo disegno, non fanno male.
        void Crepe(Arena arena, Material vivo, Material tratto, System.Random caso)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + (float)caso.NextDouble() * 20f, r = 11.5f + (float)caso.NextDouble() * 2f;
                Vector3 p = Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                foreach (int v in new[] { 1, -1 })
                {
                    Transform c = Pezzo("Crepa", Forme.Cristallo, i % 2 == 0 ? vivo : tratto);
                    c.localPosition = p * v + Vector3.up * 0.005f;
                    c.localScale = new Vector3(0.16f, 0.9f, 0.02f);
                    c.localRotation = Quaternion.Euler(90f, a * 1.7f, 0f);
                }
            }
        }

        static Mesh Scatola(Vector3 m)
        {
            float x = m.x / 2f, y = m.y, z = m.z / 2f;
            Vector3[] p = { new(-x, 0, -z), new(x, 0, -z), new(x, 0, z), new(-x, 0, z), new(-x, y, -z), new(x, y, -z), new(x, y, z), new(-x, y, z) };
            int[][] facce = { new[] { 0, 4, 5, 1 }, new[] { 1, 5, 6, 2 }, new[] { 2, 6, 7, 3 }, new[] { 3, 7, 4, 0 }, new[] { 4, 7, 6, 5 } };
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (int[] f in facce)
            {
                int i = v.Count;
                foreach (int q in f) v.Add(p[q]);
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var mesh = new Mesh { name = "Scatola" };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        Mesh Tieni(Mesh m) { daButtare.Add(m); return m; }

        Transform Pezzo(string nome, Mesh forma, Material m) => Forme.Pezzo(transform, nome, forma, m);

        void Barra(Material m, Quaternion giro, Vector3 dove, Vector3 misura, float storta = 0f)
        {
            Transform t = Pezzo("Tratto", Forme.Striscia, m);
            t.localRotation = giro * Quaternion.Euler(0f, storta, 0f);
            t.localPosition = giro * dove - t.localRotation * Vector3.forward * misura.z / 2f;
            t.localScale = new Vector3(misura.x, 1f, misura.z);
        }

        Material Pieno(Shader s, Color c, float luce, float contorno = 0.014f)
        {
            var m = new Material(s);
            m.SetColor("_BaseColor", c);
            m.SetColor("_Ombra", new Color(0.72f, 0.68f, 0.8f));
            m.SetFloat("_Luce", luce);
            m.SetFloat("_Spessore", contorno);
            daButtare.Add(m);
            return m;
        }

        Material Velato(Shader s, Color c, Color chiaro)
        {
            var m = new Material(s);
            m.SetColor("_BaseColor", c);
            m.SetColor("_Chiaro", chiaro);
            m.SetFloat("_Onda", 1f);
            m.SetFloat("_Bordo", 0f);
            daButtare.Add(m);
            return m;
        }
    }
}
