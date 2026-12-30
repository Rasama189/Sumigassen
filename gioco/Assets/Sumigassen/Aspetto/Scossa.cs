using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// I colpi di scena della telecamera: trema quando un colpo pesa, scatta in avanti quando si lancia,
    /// si avvicina mentre si casta un'ultimate. Va messa sulla telecamera di Cinemachine.
    /// </summary>
    [AutoStaticsCleanup]
    [ExecuteAlways]
    public partial class Scossa : CinemachineExtension
    {
        static float forza, avanti, dramma;
        static int drammaFino;

        /// <summary>Aggiunge una scossa. La forza è circa lo spostamento in metri.</summary>
        public static void Dai(float quanto) => forza = Mathf.Min(0.4f, Mathf.Max(forza, quanto));

        /// <summary>Una spinta in avanti che torna subito indietro, in metri.</summary>
        public static void Spingi(float metri) => avanti = Mathf.Min(0.9f, Mathf.Max(avanti, metri));

        /// <summary>Da chiamare a ogni fotogramma finché dura il momento: la telecamera si stringe, si abbassa e si inclina.</summary>
        public static void Dramma() => drammaFino = Time.frameCount + 2;

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase camera, CinemachineCore.Stage fase, ref CameraState stato, float dt)
        {
            if (fase != CinemachineCore.Stage.Finalize || !Application.isPlaying) return;
            float passo = Time.unscaledDeltaTime, calma = OpzioniGioco.RiduciLampi ? 0.35f : 1f;
            dramma = Mathf.MoveTowards(dramma, Time.frameCount <= drammaFino ? 1f : 0f, passo * (Time.frameCount <= drammaFino ? 1.1f : 4f));
            if (forza <= 0.001f && avanti <= 0.001f && dramma <= 0.001f) return;

            Quaternion verso = stato.GetCorrectedOrientation();
            float t = Time.unscaledTime * 34f, d = Mathf.SmoothStep(0f, 1f, dramma) * calma;
            var spostamento = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * (2f * forza * calma);
            spostamento += new Vector3(0.25f * d, -0.3f * d, avanti * calma + 1.1f * d);
            stato.PositionCorrection += verso * spostamento;
            if (d > 0f)
            {
                stato.OrientationCorrection *= Quaternion.Euler(-3f * d, 0f, 4f * d);
                LensSettings lente = stato.Lens;
                lente.FieldOfView -= 7f * d;
                stato.Lens = lente;
            }
            forza = Mathf.MoveTowards(forza, 0f, passo * (0.6f + forza * 5f));
            avanti = Mathf.MoveTowards(avanti, 0f, passo * (0.5f + avanti * 9f));
        }
    }
}
