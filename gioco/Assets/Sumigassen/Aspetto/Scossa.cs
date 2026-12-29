using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Fa tremare la telecamera quando un colpo pesa. Va messa sulla telecamera di Cinemachine.</summary>
    [AutoStaticsCleanup]
    [ExecuteAlways]
    public partial class Scossa : CinemachineExtension
    {
        static float forza;

        /// <summary>Aggiunge una scossa. La forza è circa lo spostamento in metri.</summary>
        public static void Dai(float quanto) => forza = Mathf.Min(0.4f, Mathf.Max(forza, quanto));

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase camera, CinemachineCore.Stage fase, ref CameraState stato, float dt)
        {
            if (fase != CinemachineCore.Stage.Finalize || forza <= 0.001f || !Application.isPlaying) return;
            float t = Time.unscaledTime * 34f;
            float quanto = OpzioniGioco.RiduciLampi ? forza * 0.35f : forza;
            var spostamento = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * (2f * quanto);
            stato.PositionCorrection += stato.GetCorrectedOrientation() * spostamento;
            forza = Mathf.MoveTowards(forza, 0f, Time.unscaledDeltaTime * (0.6f + forza * 5f));
        }
    }
}
