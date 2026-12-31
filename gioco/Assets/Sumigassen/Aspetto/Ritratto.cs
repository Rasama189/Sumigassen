using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Il personaggio mostrato nelle schermate: una figura in posa, lontana dall'arena, ripresa da una telecamera tutta sua.
    /// Consuma solo mentre è acceso.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class Ritratto : MonoBehaviour
    {
        const int Larghezza = 640, Altezza = 1000;
        static readonly Vector3 Lontano = new(0f, -400f, 0f);

        [SerializeField] Shader inchiostro;

        Figura figura;
        Sottoclasse vestito;
        int aspetto;
        Abito abito;
        float gira, giraVoluto, vicino, vicinoVoluto, quota = 1f, quotaVoluta = 1f;
        Camera camera_;

        public RenderTexture Immagine { get; private set; }

        void Awake()
        {
            transform.SetPositionAndRotation(Lontano, Quaternion.identity);
            Immagine = new RenderTexture(Larghezza, Altezza, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Ritratto" };
            camera_ = new GameObject("Telecamera del ritratto").AddComponent<Camera>();
            camera_.transform.SetParent(transform, false);
            camera_.transform.localPosition = new Vector3(0.35f, 1.15f, 4.6f);
            camera_.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 1f, 0f) - camera_.transform.localPosition);
            camera_.fieldOfView = 28f;
            camera_.farClipPlane = 12f;
            camera_.clearFlags = CameraClearFlags.SolidColor;
            camera_.backgroundColor = Color.clear;
            // Con l'HDR la trasparenza dello sfondo andrebbe persa.
            camera_.allowHDR = false;
            camera_.targetTexture = Immagine;
            camera_.enabled = false;
        }

        void OnDestroy()
        {
            figura?.Distruggi();
            if (Immagine != null) Immagine.Release();
            Destroy(Immagine);
        }

        public void Mostra(Sottoclasse chi, int conAspetto = 0) => Mostra(chi, conAspetto, Armadio.Di(chi));

        public void Mostra(Sottoclasse chi, int conAspetto, Abito conAbito)
        {
            if (figura == null || vestito != chi || aspetto != conAspetto || !abito.Equals(conAbito))
            {
                figura?.Distruggi();
                (vestito, aspetto, abito) = (chi, conAspetto, conAbito);
                figura = new Figura(transform, inchiostro, chi, aspetto, abito);
                figura.Contorna(Tavolozza.China, 0.014f);
            }
            camera_.enabled = true;
        }

        /// <summary>Gira il personaggio di tanti gradi, come se si trascinasse con il mouse.</summary>
        public void Gira(float gradi) => giraVoluto += gradi;

        /// <summary>Che cosa guardare da vicino: 0 tutto il corpo, 1 il viso, 2 il busto, 3 le gambe, 4 la schiena.</summary>
        public void Inquadra(int cosa)
        {
            (vicinoVoluto, quotaVoluta) = cosa switch { 1 => (1f, 1.62f), 2 => (0.42f, 1.22f), 3 => (0.45f, 0.5f), _ => (0f, 1f) };
            float voluto = cosa == 4 ? 180f : 0f;
            giraVoluto = gira + Mathf.DeltaAngle(gira, voluto);
        }

        public void Spegni() => camera_.enabled = false;

        void LateUpdate()
        {
            if (figura == null || !camera_.enabled) return;
            float t = 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime);
            gira = Mathf.Lerp(gira, giraVoluto, t);
            vicino = Mathf.Lerp(vicino, vicinoVoluto, t);
            quota = Mathf.Lerp(quota, quotaVoluta, t);
            figura.radice.localRotation = Quaternion.Euler(0f, gira, 0f);
            Vector3 verso = new(0f, quota, 0f), da = Vector3.Lerp(new Vector3(0.35f, 1.15f, 4.6f), new Vector3(0.1f, quota + 0.04f, 1.35f), vicino);
            camera_.transform.localPosition = da;
            camera_.transform.localRotation = Quaternion.LookRotation(verso - da);
            Posa.Guardia(Time.unscaledTime, Stili.Di(vestito).mosse != Mosse.Pugni).Applica(figura);
        }
    }
}
