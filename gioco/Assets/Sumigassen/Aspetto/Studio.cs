using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// La stanza di chi gioca: il disegnatore di spalle alla scrivania, gli scaffali con le miniature, la lampada e la finestra.
    /// Fa da sfondo al menu, e quando comincia un match è da qui che si entra nel foglio.
    /// </summary>
    [AutoStaticsCleanup]
    [DefaultExecutionOrder(120)]
    public partial class Studio : MonoBehaviour
    {
        static readonly Vector3 Lontano = new(0f, -800f, 0f);
        // Le misure sono in metri veri. Lo zero è sul pavimento, davanti alla scrivania.
        static readonly Vector3 CentroFoglio = new(0.42f, 0.762f, 0.42f);
        // Da dove si guarda la stanza, e verso dove.
        static readonly Vector3 Dietro = new(0.78f, 2.02f, -2.12f), Avanti = new(0.2f, 1.5f, 1f);
        const float LatoFoglio = 0.66f, Scala = LatoFoglio / (Arena.MezzoLato * 2f + 2f);
        const float SecondiPerDisegno = 26f;

        public static Studio Attuale { get; private set; }
        /// <summary>Vero mentre si sta entrando nel foglio: niente HUD e niente comandi.</summary>
        public static bool InScena => Attuale != null && Attuale.entra;
        /// <summary>Vero mentre la stanza copre il gioco, dal menu o durante l'ingresso.</summary>
        public static bool Copre => Attuale != null && (Attuale.entra || Attuale.acceso);

        Shader inchiostro;
        Camera occhio;
        readonly List<Object> daButtare = new();
        readonly Dictionary<Posto, int> arredo = new();
        Material parete, legno, legnoScuro, tela, manica, pelle, matita, puntaMatita, paralume, luce, cornice, china, capelli, china2;
        readonly Material[] cielo = new Material[14];
        Transform foglio, spallaD, avambraccioD, spallaS, avambraccioS, mano, busto, testa, stelle;
        int tempo;
        float prossimaGoccia;

        // Il disegno in corso e la miniatura che entra.
        Disegno disegno;
        float disegnoDa;
        int quale;
        bool acceso, entra;
        int chiaveIngresso;
        float[] pronti;
        readonly List<Transform> rilievi = new(), macchie = new();
        readonly List<float> larghezze = new();
        readonly List<(Material m, Color grigio, Color colore)> tinte = new();
        Figura eroe;
        Vector3 puntaPrima;
        Color cartaDiBase;

        public static void Costruisci(Shader inchiostro)
        {
            if (Attuale != null || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-server") >= 0) return;
            var g = new GameObject("Studio");
            g.transform.position = Lontano;
            var s = g.AddComponent<Studio>();
            s.inchiostro = inchiostro;
            s.Monta();
            Attuale = s;
        }

        void OnDestroy()
        {
            eroe?.Distruggi();
            manichino?.Distruggi();
            SmettiDiDisegnare();
            foreach (Object o in daButtare) if (o != null) Destroy(o);
            foreach (var s in statuine.Values) foreach (Object o in s.pezzi) Destroy(o);
            if (Attuale == this) Attuale = null;
        }

        /// <summary>Il nome dell'arena, da mostrare quando il colore l'ha svelata. Altrimenti vuoto.</summary>
        public string Svelata { get; private set; } = "";

        /// <summary>Mostra la stanza dietro al menu.</summary>
        public void Accendi(bool si) => acceso = si;

        // ---------- costruzione ----------

        Material Nuovo(Color c, float contorno = 0.006f, float brilla = 0f)
        {
            var m = new Material(inchiostro) { hideFlags = HideFlags.DontSave };
            m.SetColor("_BaseColor", c);
            m.SetColor("_Ombra", new Color(0.7f, 0.64f, 0.76f));
            m.SetFloat("_Spessore", contorno);
            m.SetFloat("_Luce", brilla);
            daButtare.Add(m);
            return m;
        }

        static void Tingi(Material m, Color c) => m.SetColor("_BaseColor", c);

        Transform Scatola(string nome, Material m, Vector3 dove, Vector3 misura, Vector3 giro = default, Transform padre = null) => Forme.Pezzo(padre != null ? padre : transform, nome, Forme.Cubo, m, dove, misura, giro);

        void Monta()
        {
            parete = Nuovo(Color.gray, 0f);
            legno = Nuovo(Color.gray);
            legnoScuro = Nuovo(Color.gray);
            tela = Nuovo(Color.white, 0.003f);
            manica = Nuovo(Color.gray);
            pelle = Nuovo(Color.gray, 0.004f);
            matita = Nuovo(Color.gray, 0.002f);
            puntaMatita = Nuovo(Color.gray, 0.002f);
            paralume = Nuovo(Color.gray);
            luce = Nuovo(Color.white, 0f, 1.2f);
            cornice = Nuovo(new Color(0.23f, 0.17f, 0.17f));
            china = Nuovo(Tavolozza.China, 0f);
            china2 = Nuovo(new Color(0.16f, 0.13f, 0.17f));
            capelli = Nuovo(new Color(0.2f, 0.13f, 0.13f));

            Scatola("Parete", parete, new Vector3(0f, 1.8f, 2.05f), new Vector3(9f, 5f, 0.1f));
            Scatola("Pavimento", legnoScuro, new Vector3(0f, -0.05f, 0f), new Vector3(9f, 0.1f, 5f));
            Finestra();
            Scaffali();
            Scrivania();
            Disegnatore();

            // La telecamera della stanza sta sopra quella del gioco: quando è accesa copre tutto.
            occhio = new GameObject("Telecamera dello studio").AddComponent<Camera>();
            occhio.transform.SetParent(transform, false);
            occhio.fieldOfView = 47f;
            occhio.allowMSAA = true;
            occhio.nearClipPlane = 0.02f;
            occhio.farClipPlane = 14f;
            occhio.depth = 5f;
            occhio.clearFlags = CameraClearFlags.SolidColor;
            occhio.enabled = false;

            foreach (Posto p in System.Enum.GetValues(typeof(Posto))) Metti(Negozio.DiBase(p).id);
            NuovoSchizzo();
        }

        void Finestra()
        {
            var centro = new Vector3(-1.42f, 1.78f, 1.98f);
            const float Larga = 1.15f, Alta = 1.35f;
            for (int i = 0; i < cielo.Length; i++)
            {
                cielo[i] = Nuovo(Color.white, 0f, 0.55f);
                Scatola("Cielo", cielo[i], centro + Vector3.up * (Alta * (0.5f - (i + 0.5f) / cielo.Length)), new Vector3(Larga, Alta / cielo.Length + 0.002f, 0.02f));
            }
            stelle = new GameObject("Stelle").transform;
            stelle.SetParent(transform, false);
            var caso = new System.Random(5);
            for (int i = 0; i < 40; i++)
                Forme.Pezzo(stelle, "Stella", Forme.Uovo, luce, centro + new Vector3(((float)caso.NextDouble() - 0.5f) * Larga * 0.94f, ((float)caso.NextDouble() - 0.35f) * Alta * 0.7f, -0.015f), Vector3.one * (0.004f + 0.006f * (float)caso.NextDouble()));
            // Colline lontane.
            Material colline = Nuovo(new Color(0.24f, 0.2f, 0.32f), 0f);
            for (int i = 0; i < 5; i++) Forme.Pezzo(transform, "Collina", Forme.Uovo, colline, centro + new Vector3(-0.46f + i * 0.23f, -Alta / 2f + 0.03f, -0.014f), new Vector3(0.17f, 0.12f + i % 3 * 0.05f, 0.004f));
            foreach (float x in new[] { -0.5f, 0f, 0.5f }) Scatola("Telaio", cornice, centro + new Vector3(x * Larga, 0f, -0.03f), new Vector3(x == 0f ? 0.035f : 0.08f, Alta + 0.08f, 0.06f));
            foreach (float y in new[] { -0.5f, 0.1f, 0.5f }) Scatola("Telaio", cornice, centro + new Vector3(0f, y * Alta, -0.03f), new Vector3(Larga + 0.08f, y is > 0f and < 0.4f ? 0.035f : 0.08f, 0.06f));
            Scatola("Davanzale", legno, centro + new Vector3(0f, -Alta / 2f - 0.06f, -0.1f), new Vector3(Larga + 0.24f, 0.05f, 0.22f));
        }

        void Scaffali()
        {
            const int PerFila = 9;
            var tutte = (Sottoclasse[])System.Enum.GetValues(typeof(Sottoclasse));
            Material piede = Nuovo(new Color(0.13f, 0.13f, 0.17f), 0.003f);
            for (int fila = 0; fila < 2; fila++)
            {
                float y = 1.53f + fila * 0.52f;
                Scatola("Mensola", legno, new Vector3(0.95f, y, 1.86f), new Vector3(2.75f, 0.035f, 0.26f));
                for (int k = -1; k <= 1; k += 2) Scatola("Staffa", legnoScuro, new Vector3(0.95f + k * 1.1f, y - 0.06f, 1.88f), new Vector3(0.03f, 0.1f, 0.2f));
                for (int i = 0; i < PerFila; i++)
                {
                    int n = fila * PerFila + i;
                    if (n >= tutte.Length) break;
                    // Il perno sta ai piedi: quando la miniatura arriva, cresce da lì.
                    Transform posto = miniature[n] = new GameObject("Miniatura " + tutte[n]).transform;
                    posto.SetParent(transform, false);
                    posto.localPosition = new Vector3(-0.27f + i * 0.305f, y + 0.018f, 1.83f);
                    Vector3 dove = Vector3.zero;
                    Forme.Pezzo(posto, "Basetta", Forme.Tornito("basetta", 20, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.92f, 0.22f), new Vector2(0f, 0.22f)), piede, dove, Vector3.one * 0.082f);
                }
            }
        }

        // Le statuine si fanno la prima volta che servono, e si rifanno quando il personaggio cambia abito.
        readonly Dictionary<int, (Transform statuina, List<Object> pezzi, Abito abito)> statuine = new();

        void Statuina(int n)
        {
            var chi = (Sottoclasse)n;
            Abito abito = Armadio.Di(chi);
            if (statuine.TryGetValue(n, out var prima))
            {
                if (prima.abito.Equals(abito)) return;
                Destroy(prima.statuina.gameObject);
                foreach (Object o in prima.pezzi) Destroy(o);
            }
            var f = new Figura(transform, inchiostro, chi, 0, abito);
            Posa.Guardia(n * 1.7f, Stili.Di(chi).mosse != Mosse.Pugni).Applica(f);
            f.Contorna(Tavolozza.China, 0.0035f);
            var pezzi = new List<Object>();
            Transform s = f.Fondi(miniature[n], pezzi);
            s.localPosition = Vector3.up * 0.018f;
            s.localRotation = Quaternion.Euler(0f, 180f + (n % 9 - 4) * 5f, 0f);
            s.localScale = Vector3.one * 0.205f;
            statuine[n] = (s, pezzi, abito);
        }

        void Scrivania()
        {
            Scatola("Piano", legno, new Vector3(0.42f, 0.73f, 0.45f), new Vector3(3.1f, 0.05f, 0.95f));
            Scatola("Fianco", legnoScuro, new Vector3(-1.05f, 0.35f, 0.45f), new Vector3(0.06f, 0.72f, 0.85f));
            Scatola("Fianco", legnoScuro, new Vector3(1.9f, 0.35f, 0.45f), new Vector3(0.06f, 0.72f, 0.85f));

            foglio = new GameObject("Foglio").transform;
            foglio.SetParent(transform, false);
            foglio.localPosition = CentroFoglio;
            Scatola("Carta", tela, Vector3.down * 0.003f, new Vector3(LatoFoglio, 0.005f, LatoFoglio), default, foglio);

            // La lampada a braccio.
            Vector3 piede = new(1.18f, 0.755f, 0.7f), gomito = piede + new Vector3(0.14f, 0.42f, 0.04f), capo = piede + new Vector3(-0.2f, 0.62f, -0.12f);
            Forme.Pezzo(transform, "Base", Forme.Tornito("basetta", 20, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.92f, 0.22f), new Vector2(0f, 0.22f)), paralume, piede, new Vector3(0.1f, 0.12f, 0.1f));
            Asta(piede, gomito, 0.011f);
            Asta(gomito, capo, 0.011f);
            Transform cappello = Forme.Pezzo(transform, "Paralume", Forme.Tornito("paralume", 24, new Vector2(1f, 0f), new Vector2(0.94f, 0.02f), new Vector2(0.45f, 0.75f), new Vector2(0.3f, 0.95f), new Vector2(0f, 1f)), paralume, capo + new Vector3(-0.02f, -0.1f, -0.03f), Vector3.one * 0.13f, new Vector3(-14f, 0f, 16f));
            Forme.Pezzo(cappello, "Lampadina", Forme.Uovo, luce, new Vector3(0f, 0.1f, 0f), Vector3.one * 0.36f);

            // Cose da disegnatore: boccetta, barattolo con le matite, libri, una pila di fogli.
            Forme.Pezzo(transform, "Boccetta", Forme.Tornito("boccetta", 16, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1.25f), new Vector2(0.5f, 1.6f), new Vector2(0f, 1.6f)), china2, new Vector3(0.98f, 0.756f, 0.3f), Vector3.one * 0.036f);
            Forme.Pezzo(transform, "Barattolo", Forme.Tornito("barattolo", 18, new Vector2(0f, 0f), new Vector2(0.9f, 0f), new Vector2(1f, 1.9f), new Vector2(0.85f, 1.9f), new Vector2(0f, 1.6f)), paralume, new Vector3(-0.32f, 0.756f, 0.72f), Vector3.one * 0.05f);
            for (int i = 0; i < 6; i++)
            {
                Material m = Nuovo(Tavolozza.Di((Elemento)i), 0.002f);
                Vector3 da = new(-0.32f + (i % 3 - 1) * 0.022f, 0.8f, 0.72f + (i / 3 - 0.5f) * 0.03f);
                Lega(Forme.Pezzo(transform, "Matita", Forme.Tornito("matita", 6, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1.02f)), m), da, da + new Vector3((i - 2.5f) * 0.018f, 0.15f, (i % 2 - 0.5f) * 0.04f), 0.006f);
            }
            for (int i = 0; i < 4; i++) Scatola("Libro", Nuovo(new[] { Tavolozza.Sigillo, Tavolozza.Acqua, Tavolozza.Oro, Tavolozza.Aria }[i]), new Vector3(-0.72f + i % 2 * 0.015f, 0.775f + i * 0.036f, 0.55f), new Vector3(0.24f - i * 0.015f, 0.034f, 0.32f - i * 0.02f), new Vector3(0f, i * 7f - 9f, 0f));
            for (int i = 0; i < 3; i++) Scatola("Fogli", tela, new Vector3(1.5f, 0.759f + i * 0.004f, 0.42f), new Vector3(0.3f, 0.003f, 0.4f), new Vector3(0f, i * 8f - 6f, 0f));
        }

        void Asta(Vector3 a, Vector3 b, float grossa) => Lega(Forme.Pezzo(transform, "Asta", Forme.Tornito("matita", 6, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1.02f)), paralume), a, b, grossa);

        // Stende un pezzo lungo uno, che cresce verso l'alto, tra due punti.
        static void Lega(Transform t, Vector3 a, Vector3 b, float grosso)
        {
            t.localPosition = a;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            t.localScale = new Vector3(grosso, Vector3.Distance(a, b), grosso);
        }

        static readonly Vector3 SpallaD = new(0.47f, 1.1f, -0.2f), SpallaS = new(0.03f, 1.1f, -0.2f), ManoS = new(0.02f, 0.79f, 0.32f);

        void Disegnatore()
        {
            // Lo schienale, il busto e la testa vista da dietro.
            busto = new GameObject("Disegnatore").transform;
            busto.SetParent(transform, false);
            busto.localPosition = new Vector3(0.25f, 0.52f, -0.24f);
            Forme.Pezzo(busto, "Busto", Forme.Tornito("busto grande", 20, new Vector2(0f, -0.06f), new Vector2(0.17f, -0.05f), new Vector2(0.175f, 0.12f), new Vector2(0.21f, 0.38f), new Vector2(0.215f, 0.52f), new Vector2(0.15f, 0.62f), new Vector2(0.06f, 0.66f), new Vector2(0f, 0.665f)), manica, default, new Vector3(1.1f, 1f, 0.74f), new Vector3(7f, 0f, 0f));
            Forme.Pezzo(busto, "Collo", Forme.Arto(0.09f, 0.055f, 0.06f), pelle, new Vector3(0f, 0.73f, 0.08f));
            testa = new GameObject("Testa").transform;
            testa.SetParent(busto, false);
            testa.localPosition = new Vector3(0f, 0.755f, 0.1f);
            Forme.Pezzo(testa, "Viso", Forme.Uovo, pelle, new Vector3(0f, 0.03f, 0.03f), new Vector3(0.095f, 0.12f, 0.1f));
            Forme.Pezzo(testa, "Capelli", Forme.Uovo, capelli, new Vector3(0f, 0.06f, -0.005f), new Vector3(0.115f, 0.125f, 0.122f));
            for (int i = 0; i < 15; i++)
            {
                float a = -96f + i * 13.7f;
                Vector3 fuori = Quaternion.Euler(0f, a, 0f) * Vector3.back;
                Forme.Pezzo(testa, "Ciocca", Forme.Punta, capelli, fuori * 0.082f + Vector3.up * (0.02f + i % 3 * 0.03f), new Vector3(0.062f, 0.095f + i % 2 * 0.025f, 0.04f)).localRotation = Quaternion.LookRotation(fuori) * Quaternion.Euler(162f - i % 3 * 10f, 0f, 0f);
            }
            for (int i = 0; i < 6; i++) Forme.Pezzo(testa, "Ciuffo", Forme.Punta, capelli, new Vector3(Mathf.Sin(i * 1.05f) * 0.05f, 0.15f, Mathf.Cos(i * 1.05f) * 0.05f), new Vector3(0.06f, 0.09f, 0.05f), new Vector3(Mathf.Cos(i * 1.05f) * 50f, 0f, -Mathf.Sin(i * 1.05f) * 50f));
            foreach (int lato in new[] { -1, 1 }) Forme.Pezzo(testa, "Orecchio", Forme.Uovo, pelle, new Vector3(0.1f * lato, 0.01f, 0.02f), new Vector3(0.015f, 0.03f, 0.02f));

            Material sedia = Nuovo(new Color(0.27f, 0.2f, 0.24f));
            Forme.Pezzo(transform, "Schienale", Forme.Cubo, sedia, new Vector3(0.25f, 0.72f, -0.46f), new Vector3(0.42f, 0.34f, 0.035f), new Vector3(-6f, 0f, 0f));

            Mesh braccio = Forme.Tornito("manica", 14, new Vector2(0f, -0.12f), new Vector2(0.8f, -0.05f), new Vector2(1.05f, 0.05f), new Vector2(0.9f, 0.5f), new Vector2(0.82f, 0.96f), new Vector2(0.6f, 1.05f), new Vector2(0f, 1.07f));
            spallaD = Forme.Pezzo(transform, "Braccio D", braccio, manica);
            avambraccioD = Forme.Pezzo(transform, "Avambraccio D", braccio, manica);
            spallaS = Forme.Pezzo(transform, "Braccio S", braccio, manica);
            avambraccioS = Forme.Pezzo(transform, "Avambraccio S", braccio, manica);
            Forme.Pezzo(transform, "Mano S", Forme.Uovo, pelle, ManoS + new Vector3(0.03f, -0.006f, 0.05f), new Vector3(0.042f, 0.02f, 0.055f), new Vector3(0f, 25f, 0f));
            for (int i = 0; i < 4; i++) Forme.Pezzo(transform, "Dito S", Forme.Arto(0.045f, 0.011f, 0.009f), pelle, ManoS + new Vector3(0.018f + i * 0.02f, -0.008f, 0.09f - i * 0.004f), default, new Vector3(-84f, 25f - i * 6f, 0f));

            // La mano che disegna ha lo zero sulla punta della matita.
            mano = new GameObject("Mano D").transform;
            mano.SetParent(transform, false);
            Transform asta = Forme.Pezzo(mano, "Matita", Forme.Tornito("matita", 6, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1.02f)), matita);
            Vector3 lungo = new Vector3(0.42f, 0.86f, -0.36f).normalized;
            Lega(asta, lungo * 0.026f, lungo * 0.2f, 0.0058f);
            Lega(Forme.Pezzo(mano, "Punta", Forme.Tornito("punta matita", 8, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1.01f)), puntaMatita), Vector3.zero, lungo * 0.027f, 0.0058f);
            Forme.Pezzo(mano, "Palmo", Forme.Uovo, pelle, new Vector3(0.074f, 0.034f, -0.052f), new Vector3(0.034f, 0.026f, 0.046f), new Vector3(8f, -38f, 24f));
            Vector3 presa = lungo * 0.05f;
            foreach (var (da, a, g) in new[] { (new Vector3(0.05f, 0.055f, -0.02f), presa + new Vector3(0.002f, 0.008f, 0.004f), 0.0105f), (new Vector3(0.052f, 0.04f, -0.055f), presa + new Vector3(-0.004f, -0.002f, -0.01f), 0.0115f), (new Vector3(0.066f, 0.03f, -0.012f), new Vector3(0.036f, 0.022f, 0.004f), 0.0105f), (new Vector3(0.08f, 0.024f, -0.018f), new Vector3(0.052f, 0.012f, 0.002f), 0.0095f) })
                Lega(Forme.Pezzo(mano, "Dito", Forme.Tornito("dito", 10, new Vector2(0f, -0.1f), new Vector2(0.8f, 0f), new Vector2(1f, 0.3f), new Vector2(0.9f, 0.85f), new Vector2(0.5f, 1.04f), new Vector2(0f, 1.08f)), pelle), da, a, g);
        }

        // Da spalla a mano passando per il gomito, che cade in basso e in fuori.
        void Braccio(Transform su, Transform giu, Vector3 spalla, Vector3 polso, float lato)
        {
            const float Omero = 0.31f, Ulna = 0.3f;
            Vector3 d = polso - spalla;
            float l = Mathf.Min(d.magnitude, Omero + Ulna - 0.01f), a = (Omero * Omero - Ulna * Ulna + l * l) / (2f * l), h = Mathf.Sqrt(Mathf.Max(0f, Omero * Omero - a * a));
            Vector3 dir = d.normalized, piega = Vector3.ProjectOnPlane(new Vector3(0.75f * lato, -0.8f, -0.25f), dir).normalized;
            Vector3 gomito = spalla + dir * a + piega * h;
            Lega(su, spalla, gomito, 0.062f);
            Lega(giu, gomito, polso, 0.05f);
        }

        // ---------- scaffali ----------

        // Le miniature delle sottoclassi, con la basetta. Si vedono solo quelle che si possiedono.
        readonly Dictionary<int, Transform> miniature = new();
        int sugliScaffali = -1;

        /// <summary>Mette sugli scaffali solo i personaggi che si possiedono. Quelli appena presi saltano fuori dal foglio.</summary>
        public void Possiede(int insieme)
        {
            // Una statuina per fotogramma: farle tutte insieme bloccherebbe la stanza.
            foreach (int chi in miniature.Keys)
                if (Artista.Ha(insieme, chi) && (!statuine.TryGetValue(chi, out var fatta) || !fatta.abito.Equals(Armadio.Di((Sottoclasse)chi)))) { Statuina(chi); break; }
            if (insieme == sugliScaffali) return;
            foreach (var (chi, t) in miniature)
            {
                bool si = Artista.Ha(insieme, chi), prima = sugliScaffali >= 0 && Artista.Ha(sugliScaffali, chi);
                t.gameObject.SetActive(si);
                t.localScale = Vector3.one;
                if (si && !prima && sugliScaffali >= 0) nuove[t] = Time.unscaledTime;
            }
            sugliScaffali = insieme;
        }

        readonly Dictionary<Transform, float> nuove = new();
        const float SecondiPerArrivare = 0.7f;

        void Arrivano()
        {
            if (nuove.Count == 0) return;
            Transform finita = null;
            foreach (var (t, da) in nuove)
            {
                float k = Mathf.Clamp01((Time.unscaledTime - da) / SecondiPerArrivare);
                // Cresce oltre misura e poi si assesta, come una cosa posata con decisione.
                t.localScale = Vector3.one * (1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f));
                if (k >= 1f) finita = t;
            }
            if (finita != null) nuove.Remove(finita);
        }

        // ---------- arredo ----------

        /// <summary>Usa un articolo del negozio nel suo posto.</summary>
        public void Metti(int articolo)
        {
            Articolo a = Negozio.Trova(articolo);
            if (a == null || a.posto == Posto.Aspetto || arredo.TryGetValue(a.posto, out int prima) && prima == articolo) return;
            arredo[a.posto] = articolo;
            Color c = Stili.Colore(a);
            switch (a.posto)
            {
                case Posto.Manica: Tingi(manica, c); break;
                case Posto.Mano: Tingi(pelle, c); break;
                case Posto.Matita: Tingi(matita, c); Tingi(puntaMatita, Stili.Colore(a, 1)); break;
                case Posto.Tela: Tingi(tela, c); cartaDiBase = c; break;
                case Posto.Lampada: Tingi(paralume, c); Tingi(luce, Stili.Colore(a, 1)); break;
                case Posto.Finestra:
                    for (int i = 0; i < cielo.Length; i++) Tingi(cielo[i], Color.Lerp(c, Stili.Colore(a, 1), i / (cielo.Length - 1f)));
                    tempo = a.colori[2];
                    stelle.gameObject.SetActive(tempo == 2);
                    break;
            }
            // La luce della finestra e quella della lampada cambiano un poco i colori della stanza.
            if (a.posto is not (Posto.Parete or Posto.Scrivania or Posto.Finestra or Posto.Lampada) || arredo.Count < 8) return;
            Articolo f = Negozio.Trova(arredo[Posto.Finestra]);
            Color aria = Color.Lerp(Color.white, Stili.Colore(f, 1), tempo == 2 ? 0.45f : 0.18f);
            Color muro = Stili.Colore(Negozio.Trova(arredo[Posto.Parete])) * aria, tavolo = Stili.Colore(Negozio.Trova(arredo[Posto.Scrivania])) * Color.Lerp(aria, Color.white, 0.5f);
            Tingi(parete, muro);
            Tingi(legno, tavolo);
            Tingi(legnoScuro, tavolo * 0.68f);
            occhio.backgroundColor = muro;
        }

        // ---------- ciò che succede ----------

        void NuovoSchizzo()
        {
            disegno?.Cancella();
            disegno = Disegno.Combattente(foglio, china, quale++);
            disegnoDa = Time.unscaledTime;
        }

        void LateUpdate()
        {
            PersonaggioInRete chi = Vista.Protagonista;
            IncontroInRete incontro = IncontroInRete.Attuale;
            float da = 0f;
            bool ora = chi != null && incontro != null && incontro.StaEntrando(AnimaFigura.OraDi(chi), out da);
            if (ora && chiaveIngresso != Chiave(incontro)) PreparaIngresso(incontro, chi);
            if (!ora && entra) FineIngresso();
            entra = ora;
            bool siVede = acceso || entra;
            if (occhio.enabled != siVede) occhio.enabled = siVede;
            if (!siVede) { occhioAcceso = false; return; }

            if (entra)
            {
                if (StaDisegnando) SmettiDiDisegnare();
                occhio.fieldOfView = CampoLargo;
                occhioAcceso = true;
                Entra(da, incontro.Stato.ingresso);
            }
            else if (StaDisegnando) DisegnaIlPersonaggio();
            else Lavora();
            Arrivano();
            Meteo();
        }

        static int Chiave(IncontroInRete i) => i.Stato.numero * 1000 + i.Stato.ripresa * 8 + i.Stato.arena + 1;

        void Lavora()
        {
            float t = Time.unscaledTime, k = (t - disegnoDa) / SecondiPerDisegno;
            if (k > 1.12f) { NuovoSchizzo(); k = 0f; }
            // Ogni tanto si ferma a guardare: il ritmo non è sempre uguale.
            float passo = Mathf.Clamp01(k + Mathf.Sin(k * 40f) * 0.006f);
            Muovi(disegno.Avanza(passo), k > 1f ? 0.05f : 0f);
            busto.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 0.6f, Mathf.Sin(t * 0.37f) * 1.5f, 0f);
            testa.localRotation = Quaternion.Euler(22f + Mathf.Sin(t * 0.5f) * 2f, 9f + Mathf.Sin(t * 0.31f) * 5f, -5f);
            Vector3 respiro = new(Mathf.Sin(t * 0.21f) * 0.02f, Mathf.Sin(t * 0.33f) * 0.012f, 0f);
            GuardaLaStanza(respiro);
        }

        void Muovi(Vector3 punta, float alza)
        {
            Vector3 voluta = foglio.localPosition + punta + Vector3.up * (0.001f + alza);
            puntaPrima = Vector3.Lerp(voluta, puntaPrima, Mathf.Exp(-34f * Time.unscaledDeltaTime));
            mano.localPosition = puntaPrima;
            Braccio(spallaD, avambraccioD, SpallaD, puntaPrima + new Vector3(0.1f, 0.036f, -0.1f), 1f);
            Braccio(spallaS, avambraccioS, SpallaS, ManoS, -1f);
        }

        void Guarda(Vector3 da, Vector3 verso, float rotola = 0f)
        {
            occhio.transform.localPosition = da;
            Vector3 d = verso - da;
            Vector3 su = Mathf.Abs(d.normalized.y) > 0.98f ? Vector3.forward : Vector3.up;
            occhio.transform.localRotation = Quaternion.LookRotation(d, su) * Quaternion.Euler(0f, 0f, rotola);
        }

        // ---------- ingresso nel foglio ----------

        void PreparaIngresso(IncontroInRete incontro, PersonaggioInRete chi)
        {
            PulisciIngresso();
            chiaveIngresso = Chiave(incontro);
            Arena arena = incontro.Foglio;
            var t = AspettoArena.Tinte.Di(arena.elemento);
            disegno?.Cancella();
            (disegno, pronti) = Disegno.DiArena(foglio, china, arena, Scala);

            Color grigio = new(0.86f, 0.85f, 0.82f);
            Material corpo = Nuovo(grigio, 0.0022f), cima = Nuovo(grigio, 0.0022f), mare = Nuovo(t.mare, 0f, 0.3f), vivo = Nuovo(t.vivo, 0f, 0.6f);
            tinte.Add((corpo, grigio, t.pietra));
            tinte.Add((cima, Color.white, t.cima));
            foreach (PezzoArena p in arena.pezzi)
            {
                Transform r = new GameObject("Rilievo").transform;
                r.SetParent(foglio, false);
                r.localPosition = p.centro * Scala;
                r.localRotation = Quaternion.Euler(0f, p.giro, 0f);
                Mesh forma = p.forma switch { FormaPezzo.Colonna => FormeArena.Cilindro(p.misura), FormaPezzo.Rampa => FormeArena.Rampa(p.misura), _ => null };
                if (forma != null) { daButtare.Add(forma); Forme.Pezzo(r, "Corpo", forma, corpo, default, Vector3.one * Scala); }
                else Forme.Pezzo(r, "Corpo", Forme.Cubo, corpo, Vector3.up * p.misura.y * Scala / 2f, p.misura * Scala);
                if (p.forma != FormaPezzo.Rampa) Forme.Pezzo(r, "Cima", p.forma == FormaPezzo.Colonna ? Forme.Disco : Forme.Cubo, cima, Vector3.up * (p.misura.y * Scala + 0.0012f), p.forma == FormaPezzo.Colonna ? new Vector3(p.misura.x * 0.5f, 1f, p.misura.x * 0.5f) * Scala : new Vector3(p.misura.x * Scala, 0.002f, p.misura.z * Scala));
                r.gameObject.SetActive(false);
                rilievi.Add(r);
            }
            // Il colore arriva a macchie, dal bordo verso il centro.
            var caso = new System.Random(chiaveIngresso);
            float m = LatoFoglio / 2f;
            for (int i = 0; i < 26; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, r = i < 18 ? 0.95f : 0.35f + 0.4f * (float)caso.NextDouble();
                float largo = i < 18 ? 0.045f + 0.04f * (float)caso.NextDouble() : 0.012f + 0.014f * (float)caso.NextDouble();
                // Le macchie grandi toccano il bordo senza uscire: l'inchiostro resta sul foglio.
                var dove = new Vector2(Mathf.Clamp(Mathf.Cos(a) * 1.3f, -1f, 1f), Mathf.Clamp(Mathf.Sin(a) * 1.3f, -1f, 1f)) * (i < 18 ? m - largo * 1.12f : m * r);
                Transform x = Forme.Pezzo(foglio, "Macchia", Forme.Disco, i % 4 == 0 ? vivo : mare, new Vector3(dove.x, 0.0002f + i * 0.00001f, dove.y), Vector3.zero);
                x.localScale = Vector3.zero;
                larghezze.Add(largo);
                macchie.Add(x);
            }
            eroe = new Figura(transform, inchiostro, chi.Sottoclasse, chi.Aspetto, chi.Abito);
            eroe.Contorna(Tavolozza.China, 0.003f);
            puntaPrima = CentroFoglio + new Vector3(0.1f, 0.06f, -0.1f);
            Suoni.Fai("inizio", Camera.main != null ? Camera.main.transform.position : default, 0.6f);
        }

        static float Morbido(float da, float a, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(da, a, t));

        // Dura sei secondi la prima volta e due nei turni dopo. Le tappe sono in frazioni, così sono le stesse per tutti.
        void Entra(float t, float durata)
        {
            bool breve = durata < 4f;
            float quando(float intero, float corto) => breve ? corto : intero;

            // La telecamera si alza da dietro la scrivania e si ferma sopra il foglio. Alla fine ci si tuffa.
            Vector3 sopra = CentroFoglio + new Vector3(0f, 0.98f, -0.16f);
            float su = breve ? 1f : Morbido(0f, 1.3f, t), tuffo = Mathf.Pow(Mathf.InverseLerp(quando(5.35f, 1.55f), durata, t), 2f);
            Vector3 dove = Vector3.Lerp(Dietro, sopra, su) + Vector3.up * (Mathf.Sin(su * Mathf.PI) * 0.28f);
            Vector3 verso = Vector3.Lerp(Avanti, CentroFoglio, su);
            dove = Vector3.Lerp(dove, CentroFoglio + new Vector3(0f, 0.05f, -0.012f), tuffo);
            Guarda(dove, verso, tuffo * 25f);

            // La mano traccia lo scenario: tratti neutri, e ogni ostacolo si alza appena è finito.
            float k = breve ? 0.72f + 0.28f * Mathf.Clamp01(t / 0.9f) : Mathf.Clamp01((t - 0.75f) / 3f), fine = quando(3.75f, 0.9f);
            Vector3 punta = disegno.Avanza(k);
            float via = Morbido(fine, fine + 0.5f, t);
            Muovi(Vector3.Lerp(punta, new Vector3(0.5f, 0.12f, -0.35f), via), 0f);
            for (int i = 0; i < rilievi.Count; i++)
            {
                float nato = breve ? 1f : Mathf.Clamp01((k - pronti[i]) * 9f);
                bool c = nato > 0f;
                if (rilievi[i].gameObject.activeSelf != c) rilievi[i].gameObject.SetActive(c);
                // Esce dal foglio con un piccolo rimbalzo.
                if (c) rilievi[i].localScale = new Vector3(1f, Mathf.Max(0.02f, 1f + 2.2f * Mathf.Pow(nato - 1f, 3f) + 1.2f * Mathf.Pow(nato - 1f, 2f)), 1f);
            }

            // Il colore dell'elemento arriva per ultimo.
            float inizioColore = quando(3.6f, 0.45f), colore = Morbido(inizioColore, inizioColore + quando(1f, 0.6f), t);
            Svelata = colore > 0.5f && tuffo < 0.3f ? IncontroInRete.Attuale.Foglio.nome : "";
            foreach (var (m, da, a) in tinte) Tingi(m, Color.Lerp(da, a, colore));
            for (int i = 0; i < macchie.Count; i++)
            {
                float largo = larghezze[i], c = Morbido(i * 0.012f, 0.55f + i * 0.012f, colore);
                macchie[i].localScale = new Vector3(largo * c, 1f, largo * c * (0.7f + i % 3 * 0.2f));
            }

            // La miniatura si anima, salta e viene risucchiata.
            float salta = quando(4.2f, 0.85f), arriva = salta + quando(0.75f, 0.45f), giu = arriva + quando(0.45f, 0.3f);
            Vector3 posa = CentroFoglio + new Vector3(0.44f, 0.005f, -0.02f), entraIn = CentroFoglio + new Vector3(0f, 0.01f, -9f * Scala);
            float volo = Mathf.InverseLerp(salta, arriva, t), dentro = Mathf.InverseLerp(arriva, giu, t);
            Posa.Tra(Posa.Guardia(Time.unscaledTime * 1.6f, true), Posa.InAria(volo < 0.5f ? 4f : -4f), Mathf.Clamp01(volo * 5f)).Applica(eroe);
            eroe.radice.localPosition = Vector3.Lerp(posa, entraIn, Mathf.SmoothStep(0f, 1f, volo)) + Vector3.up * (Mathf.Sin(volo * Mathf.PI) * 0.2f - dentro * 0.05f);
            eroe.radice.localRotation = Quaternion.Euler(0f, Mathf.Lerp(200f, 360f, volo) + dentro * dentro * 720f, 0f);
            float stringe = Mathf.Pow(1f - dentro, 1.5f);
            eroe.radice.localScale = new Vector3(0.12f * stringe, 0.12f * (1f + dentro * 0.9f) * Mathf.Sqrt(Mathf.Max(0f, 1f - dentro)), 0.12f * stringe);
            if (dentro is > 0f and < 1f && Time.unscaledTime > prossimaGoccia)
            {
                prossimaGoccia = Time.unscaledTime + 0.02f;
                Vector2 c = Random.insideUnitCircle.normalized;
                Scintille.Goccia(transform.position + entraIn + new Vector3(c.x, 0.04f, c.y) * 0.09f, new Vector3(-c.x, 0.4f, -c.y) * 0.3f, Random.value < 0.5f ? Tavolozza.China : Stili.Di(sottoclasseEroe).effetto, 0.01f, 0.25f);
            }
        }

        Sottoclasse sottoclasseEroe => Vista.Protagonista != null ? Vista.Protagonista.Sottoclasse : default;

        void FineIngresso()
        {
            // Nel torneo il turno dopo può avere lo stesso numero e la stessa arena: va preparato da capo.
            chiaveIngresso = 0;
            PulisciIngresso();
            NuovoSchizzo();
        }

        void PulisciIngresso()
        {
            Svelata = "";
            foreach (Transform r in rilievi) if (r != null) Destroy(r.gameObject);
            foreach (Transform m in macchie) if (m != null) Destroy(m.gameObject);
            rilievi.Clear();
            macchie.Clear();
            larghezze.Clear();
            tinte.Clear();
            eroe?.Distruggi();
            eroe = null;
        }

        // Pioggia e neve fuori dalla finestra.
        void Meteo()
        {
            if (entra || tempo is not (1 or 3) || Time.unscaledTime < prossimaGoccia) return;
            bool piove = tempo == 1;
            prossimaGoccia = Time.unscaledTime + (piove ? 0.02f : 0.09f);
            Vector3 dove = transform.position + new Vector3(-1.42f + Random.Range(-0.52f, 0.52f), 1.78f + Random.Range(0f, 0.6f), 1.955f);
            Scintille.Goccia(dove, piove ? new Vector3(-0.15f, -2.6f, 0f) : new Vector3(Random.Range(-0.1f, 0.1f), -0.28f, 0f), piove ? new Color(0.75f, 0.85f, 0.95f) : Color.white, piove ? 0.008f : 0.014f, piove ? 0.28f : 1.8f);
        }
    }
}
