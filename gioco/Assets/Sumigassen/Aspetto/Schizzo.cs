using System.Collections.Generic;
using Sumi.Regole;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Il disegno di un personaggio così com'è vestito. Lo si fotografa due volte, solo linee e a colori, poi si segue ogni linea
    /// come farebbe una mano: così sul foglio la matita passa davvero dove il segno compare.
    /// </summary>
    public sealed class Schizzo
    {
        const int Largo = 512, Alto = 768, Fitto = 5;
        /// <summary>Quanti metri di personaggio stanno in altezza nel disegno.</summary>
        public const float Metri = 2.5f;
        const float Sotto = 0.16f;

        readonly RenderTexture linee, colore;
        readonly Texture2D tempo;
        readonly Material materiale;
        readonly Transform telo;
        readonly List<Vector2> percorso = new();
        readonly float alto;
        int indice;

        static readonly int AvantiId = Shader.PropertyToID("_Avanti"), TintaId = Shader.PropertyToID("_Tinta"), SvanisceId = Shader.PropertyToID("_Svanisce");

        /// <summary>Dove poggiano i piedi, sul foglio.</summary>
        public Vector3 Piedi => new(0f, 0f, (Sotto / Metri - 0.5f) * alto);
        /// <summary>Quanto è grande il personaggio disegnato rispetto a quello vero.</summary>
        public float Scala => alto / Metri;

        public Schizzo(Transform foglio, float alto, Shader inchiostro, Sottoclasse chi, int aspetto, Abito abito)
        {
            this.alto = alto;
            linee = new RenderTexture(Largo, Alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Linee", hideFlags = HideFlags.DontSave };
            colore = new RenderTexture(Largo, Alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Colore", hideFlags = HideFlags.DontSave };
            tempo = new Texture2D(Largo / Fitto, Alto / Fitto, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            Fotografa(inchiostro, chi, aspetto, abito);
            Traccia();

            materiale = new Material(Resources.Load<Shader>("Schizzo")) { hideFlags = HideFlags.DontSave };
            materiale.SetTexture("_Linee", linee);
            materiale.SetTexture("_Colore", colore);
            materiale.SetTexture("_Tempo", tempo);
            telo = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            Object.Destroy(telo.GetComponent<Collider>());
            telo.name = "Schizzo";
            telo.SetParent(foglio, false);
            telo.localPosition = new Vector3(0f, 0.0012f, 0f);
            telo.localRotation = Quaternion.Euler(90f, 0f, 0f);
            telo.localScale = new Vector3(alto * Largo / Alto, alto, 1f);
            var r = telo.GetComponent<MeshRenderer>();
            r.sharedMaterial = materiale;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Avanza(0f, 0f, 0f);
        }

        void Fotografa(Shader inchiostro, Sottoclasse chi, int aspetto, Abito abito)
        {
            var qui = new GameObject("Posa per lo schizzo").transform;
            // Girato verso la luce della stanza, come sarà quando si alza.
            qui.SetPositionAndRotation(new Vector3(0f, -1200f, 0f), Quaternion.Euler(0f, 180f, 0f));
            var f = new Figura(qui, inchiostro, chi, aspetto, abito);
            var c = new GameObject("Occhio dello schizzo").AddComponent<Camera>();
            c.transform.SetParent(qui, false);
            c.transform.SetLocalPositionAndRotation(new Vector3(0f, Metri / 2f - Sotto, 6f), Quaternion.Euler(0f, 180f, 0f));
            c.orthographic = true;
            c.orthographicSize = Metri / 2f;
            c.farClipPlane = 12f;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Color.clear;
            c.allowHDR = false;
            c.enabled = false;
            f.Contorna(Tavolozza.China, 0.026f);
            Posa.Guardia(0.4f, Stili.Di(chi).mosse != Mosse.Pugni).Applica(f);
            c.targetTexture = colore;
            c.Render();
            f.SoloLinee();
            c.targetTexture = linee;
            c.Render();
            c.targetTexture = null;
            f.Distruggi();
            Object.Destroy(qui.gameObject);
        }

        // Segue i segni punto per punto: va dritto finché può, poi salta alla linea più vicina.
        void Traccia()
        {
            int w = tempo.width, h = tempo.height;
            RenderTexture piccola = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32), prima = RenderTexture.active;
            Graphics.Blit(linee, piccola);
            RenderTexture.active = piccola;
            var copia = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copia.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prima;
            RenderTexture.ReleaseTemporary(piccola);
            Color32[] p = copia.GetPixels32();
            Object.Destroy(copia);

            var segno = new bool[p.Length];
            int quanti = 0, ora = -1;
            for (int i = p.Length - 1; i >= 0; i--)
                if (segno[i] = p[i].a > 70 && p[i].r + p[i].g + p[i].b < 330) { quanti++; if (ora < 0) ora = i; }
            var quando = new float[p.Length];
            for (int i = 0; i < quando.Length; i++) quando[i] = -1f;
            var ordine = new List<int>(quanti);
            Vector2Int verso = Vector2Int.down;
            while (ora >= 0)
            {
                segno[ora] = false;
                ordine.Add(ora);
                int x = ora % w, y = ora / w, meglio = -1;
                float voto = float.MaxValue;
                for (int r = 1; r < Mathf.Max(w, h) && meglio < 0; r++)
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h || !segno[ny * w + nx]) continue;
                            // A parità di distanza si continua nella stessa direzione.
                            float v = dx * dx + dy * dy - 0.9f * (dx * verso.x + dy * verso.y);
                            if (v < voto) { voto = v; meglio = ny * w + nx; }
                        }
                if (meglio >= 0) verso = new Vector2Int(System.Math.Sign(meglio % w - x), System.Math.Sign(meglio / w - y));
                ora = meglio;
            }
            for (int i = 0; i < ordine.Count; i++)
            {
                quando[ordine[i]] = i / (float)ordine.Count;
                percorso.Add(new Vector2((ordine[i] % w + 0.5f) / w, (ordine[i] / w + 0.5f) / h));
            }
            // Ogni altro punto compare insieme al segno più vicino.
            var coda = new Queue<int>(ordine);
            while (coda.Count > 0)
            {
                int i = coda.Dequeue(), x = i % w, y = i / w;
                foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = x + dx, ny = y + dy, n = ny * w + nx;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || quando[n] >= 0f) continue;
                    quando[n] = quando[i];
                    coda.Enqueue(n);
                }
            }
            tempo.SetPixelData(quando, 0);
            tempo.Apply(false);
        }

        /// <summary>Mostra il disegno fino a quel punto. Restituisce dove sta la punta della matita: y è quanto è alzata.</summary>
        public Vector3 Avanza(float fatte, float tinta, float svanisce)
        {
            materiale.SetFloat(AvantiId, fatte);
            materiale.SetFloat(TintaId, tinta);
            materiale.SetFloat(SvanisceId, svanisce);
            if (percorso.Count == 0) return default;
            int i = Mathf.Clamp(Mathf.FloorToInt(fatte * percorso.Count), 0, percorso.Count - 1);
            Vector2 p = percorso[i];
            // Quando passa da una linea all'altra la mano si alza un poco.
            float salto = Mathf.Abs(i - indice) < 400 ? Vector2.Distance(p, percorso[Mathf.Max(0, i - 6)]) : 0f;
            indice = i;
            return new Vector3((p.x - 0.5f) * alto * Largo / Alto, Mathf.Min(0.02f, Mathf.Max(0f, salto - 0.05f) * 0.2f), (p.y - 0.5f) * alto);
        }

        public void Distruggi()
        {
            if (telo != null) Object.Destroy(telo.gameObject);
            Object.Destroy(materiale);
            Object.Destroy(tempo);
            linee.Release();
            colore.Release();
            Object.Destroy(linee);
            Object.Destroy(colore);
        }
    }
}
