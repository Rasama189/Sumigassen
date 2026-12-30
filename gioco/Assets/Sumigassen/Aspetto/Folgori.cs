using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Le saette: una spezzata che cambia forma a ogni sguardo, con i rami, tracciata in tre strati come nei manga: china, giallo e bianco.
    /// Sono tutte in una forma sola, rifatta a ogni fotogramma: cento saette costano quanto una.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class Folgori : MonoBehaviour
    {
        sealed class Saetta
        {
            public Vector3 da, a;
            public float nata, dura, larga;
            public int rami, seme;
        }

        const float Rifa = 0.055f;
        const int Massime = 90;

        static Folgori attuale;
        readonly List<Saetta> vive = new();
        readonly List<Vector3> vertici = new(), normali = new(), punti = new();
        readonly List<int>[] strati = { new(), new(), new() };
        readonly Material[] colori = new Material[3];
        Mesh forma;
        Camera occhio;
        System.Random caso;

        /// <summary>Quante se ne stanno vedendo: serve alle prove.</summary>
        public static int Vive => attuale != null ? attuale.vive.Count : 0;

        /// <param name="larga">Metri, nel punto più grosso.</param>
        public static void Fai(Shader inchiostro, Vector3 da, Vector3 a, float larga = 0.16f, float dura = 0.3f, int rami = 3)
        {
            if (inchiostro == null || (a - da).sqrMagnitude < 0.0025f) return;
            if (attuale == null)
            {
                attuale = new GameObject("Folgori").AddComponent<Folgori>();
                attuale.Monta(inchiostro);
            }
            if (attuale.vive.Count >= Massime) attuale.vive.RemoveAt(0);
            attuale.vive.Add(new Saetta { da = da, a = a, larga = larga, dura = dura, rami = rami, nata = Time.time, seme = Random.Range(0, 1 << 20) });
        }

        /// <summary>Un fulmine vero: cade dal cielo, si apre a terra e lascia correre le scariche.</summary>
        public static void DalCielo(Shader inchiostro, Vector3 punto, float raggio, float forza = 1f)
        {
            Vector3 cielo = punto + new Vector3(Random.Range(-3f, 3f), 17f, Random.Range(-3f, 3f));
            Fai(inchiostro, cielo, punto, 0.3f * forza, 0.42f, 6);
            Fai(inchiostro, cielo + Random.insideUnitSphere * 1.5f, punto + Vector3.up * 0.1f, 0.12f * forza, 0.3f, 3);
            ATerra(inchiostro, punto, raggio, 5);
        }

        /// <summary>Scariche che corrono sul foglio, dal centro verso fuori.</summary>
        public static void ATerra(Shader inchiostro, Vector3 punto, float raggio, int quante)
        {
            float giro = Random.value * 360f;
            for (int i = 0; i < quante; i++)
                Fai(inchiostro, punto + Vector3.up * 0.15f, punto + Vector3.up * 0.12f + Quaternion.Euler(0f, giro + (i + Random.value * 0.6f) * 360f / quante, 0f) * Vector3.forward * raggio * Random.Range(0.75f, 1.15f), 0.09f, Random.Range(0.22f, 0.36f), 2);
        }

        /// <summary>Piccole scariche addosso a un corpo.</summary>
        public static void Addosso(Shader inchiostro, Vector3 piedi, float scala = 1f, float larga = 0.045f)
        {
            Vector3 Punto() => piedi + new Vector3(Random.Range(-0.42f, 0.42f), Random.Range(0.15f, 1.85f), Random.Range(-0.42f, 0.42f)) * scala;
            Fai(inchiostro, Punto(), Punto(), larga, Random.Range(0.1f, 0.18f), 1);
        }

        void Monta(Shader inchiostro)
        {
            forma = new Mesh { name = "Folgori", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            forma.MarkDynamic();
            (Color colore, float luce)[] come = { (Tavolozza.China, 0f), (new Color(1f, 0.82f, 0.08f), 0.7f), (Color.white, 1f) };
            for (int i = 0; i < 3; i++)
            {
                colori[i] = new Material(inchiostro) { hideFlags = HideFlags.DontSave };
                colori[i].SetColor("_BaseColor", come[i].colore);
                colori[i].SetColor("_Ombra", Color.white);
                colori[i].SetFloat("_Luce", come[i].luce);
                colori[i].SetFloat("_Spessore", 0f);
                colori[i].SetColor("_Contorno", come[i].colore);
            }
            gameObject.AddComponent<MeshFilter>().sharedMesh = forma;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterials = colori;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (forma != null) Destroy(forma);
            foreach (Material m in colori) if (m != null) Destroy(m);
            if (attuale == this) attuale = null;
        }

        void LateUpdate()
        {
            for (int i = vive.Count - 1; i >= 0; i--) if (Time.time - vive[i].nata > vive[i].dura) vive.RemoveAt(i);
            if (vive.Count == 0 && vertici.Count == 0) return;
            vertici.Clear();
            normali.Clear();
            foreach (List<int> s in strati) s.Clear();
            if (occhio == null || !occhio.isActiveAndEnabled) occhio = Camera.main;
            if (occhio != null) foreach (Saetta s in vive) Traccia(s);
            forma.Clear();
            forma.subMeshCount = 3;
            forma.SetVertices(vertici);
            forma.SetNormals(normali);
            for (int i = 0; i < 3; i++) forma.SetTriangles(strati[i], i, false);
            forma.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }

        void Traccia(Saetta s)
        {
            float eta = Time.time - s.nata, t = eta / s.dura;
            // Scende in un attimo, resta accesa, e prima di spegnersi ha un ritorno. Con i lampi ridotti niente ritorno.
            float testa = Mathf.Clamp01(eta / 0.045f), vivo = OpzioniGioco.RiduciLampi ? 1f - t * t : t < 0.45f ? 1f : t < 0.58f ? 0.25f : 1f - Mathf.InverseLerp(0.58f, 1f, t);
            float larga = s.larga * Mathf.Max(0.12f, vivo);
            caso = new System.Random(s.seme + (OpzioniGioco.RiduciLampi ? 0 : Mathf.FloorToInt(eta / Rifa) * 7919));

            float lunga = Vector3.Distance(s.da, s.a);
            int passi = lunga > 6f ? 24 : lunga > 1.5f ? 14 : 7;
            Spezza(s.da, s.a, passi, Mathf.Clamp(lunga * 0.075f, 0.05f, 0.75f));
            int fino = Mathf.Max(1, Mathf.CeilToInt(passi * testa));
            var tronco = new Vector3[fino + 1];
            for (int i = 0; i <= fino; i++) tronco[i] = punti[i];
            Nastro(tronco, larga, larga * 0.7f);

            Vector3 verso = (s.a - s.da).normalized;
            for (int r = 0; r < s.rami; r++)
            {
                int da = 1 + (int)((passi - 3) * (r + Numero()) / s.rami);
                if (da >= fino) continue;
                Vector3 fuori = Vector3.Slerp(verso, Traverso(verso), 0.3f + 0.35f * Numero());
                Spezza(tronco[da], tronco[da] + fuori * lunga * (0.12f + 0.2f * Numero()), 5, Mathf.Clamp(lunga * 0.03f, 0.03f, 0.3f));
                Nastro(punti.ToArray(), larga * 0.5f, 0f);
            }
        }

        float Numero() => (float)caso.NextDouble();

        Vector3 Traverso(Vector3 verso)
        {
            Vector3 v = Vector3.Cross(verso, new Vector3(Numero() - 0.5f, Numero() - 0.5f, Numero() - 0.5f));
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.Cross(verso, Vector3.up).normalized;
        }

        // Ogni angolo va dalla parte opposta di quello prima: è lo zig zag che la fa sembrare una saetta e non una corda.
        void Spezza(Vector3 da, Vector3 a, int passi, float storta)
        {
            punti.Clear();
            Vector3 verso = (a - da).normalized, prima = Traverso(verso);
            for (int i = 0; i <= passi; i++)
            {
                if (i == 0 || i == passi) { punti.Add(i == 0 ? da : a); continue; }
                Vector3 ora = Vector3.ProjectOnPlane(-prima + Traverso(verso) * 0.9f, verso).normalized;
                prima = ora;
                float u = (i + (Numero() - 0.5f) * 0.6f) / passi;
                punti.Add(Vector3.Lerp(da, a, u) + ora * storta * (0.35f + 0.65f * Numero()));
            }
        }

        // Tre nastri rivolti a chi guarda, uno davanti all'altro. La china sporge della stessa misura da ogni parte.
        void Nastro(Vector3[] p, float inizio, float fine)
        {
            Vector3 qui = occhio.transform.position;
            for (int strato = 0; strato < 3; strato++)
                for (int i = 0; i + 1 < p.Length; i++)
                {
                    Vector3 verso = p[i + 1] - p[i], guarda = (qui - p[i]).normalized;
                    Vector3 lato = Vector3.Cross(verso, guarda);
                    if (lato.sqrMagnitude < 1e-8f) continue;
                    lato.Normalize();
                    float Largo(int k)
                    {
                        // Vicino a chi guarda si assottiglia: la propria saetta non deve coprire chi si colpisce.
                        float vicino = Mathf.Clamp(Vector3.Distance(qui, p[k]) / 11f, 0.16f, 1f), w = Mathf.Lerp(inizio, fine, k / (p.Length - 1f));
                        return vicino * (strato == 0 ? w * 0.5f + 0.012f + inizio * 0.2f : strato == 1 ? w * 0.5f : w * 0.22f);
                    }
                    // Ogni pezzo entra un poco nel successivo, così negli angoli non restano buchi.
                    Vector3 dentro = verso.normalized * Largo(i) * 0.6f, avanti = guarda * (0.03f * strato);
                    int n = vertici.Count;
                    vertici.Add(p[i] - dentro - lato * Largo(i) + avanti);
                    vertici.Add(p[i] - dentro + lato * Largo(i) + avanti);
                    vertici.Add(p[i + 1] + dentro - lato * Largo(i + 1) + avanti);
                    vertici.Add(p[i + 1] + dentro + lato * Largo(i + 1) + avanti);
                    for (int k = 0; k < 4; k++) normali.Add(guarda);
                    strati[strato].AddRange(new[] { n, n + 1, n + 2, n + 2, n + 1, n + 3 });
                }
        }
    }
}
