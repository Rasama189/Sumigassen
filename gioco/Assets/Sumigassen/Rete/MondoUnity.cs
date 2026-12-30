using Sumi.Regole;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>L'arena vera, vista dalle regole del combattimento. I personaggi non contano come ostacoli.</summary>
    public sealed class MondoUnity : IMondo
    {
        /// <summary>Lo strato delle rocce di lava. Le regole le conoscono già da sole, quindi qui non contano.</summary>
        public const int StratoRoccia = 4;
        const int Fisse = Physics.DefaultRaycastLayers & ~(1 << StratoRoccia);
        static readonly RaycastHit[] urti = new RaycastHit[16];

        public bool Libero(Vector3 da, Vector3 a)
        {
            Vector3 d = a - da;
            int quanti = Physics.RaycastNonAlloc(da, d, urti, d.magnitude, Fisse, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < quanti; i++) if (urti[i].collider is not CharacterController) return false;
            return true;
        }

        public bool Urta(Vector3 da, Vector3 a, out Vector3 punto, out Vector3 normale)
        {
            Vector3 d = a - da;
            int quanti = Physics.RaycastNonAlloc(da, d, urti, d.magnitude + 0.1f, Fisse, QueryTriggerInteraction.Ignore);
            float vicino = float.MaxValue;
            punto = a;
            normale = default;
            for (int i = 0; i < quanti; i++)
                if (urti[i].collider is not CharacterController && urti[i].distance < vicino) { vicino = urti[i].distance; punto = urti[i].point; normale = urti[i].normal; }
            return vicino < float.MaxValue;
        }

        public Vector3 Suolo(Vector3 punto)
        {
            Vector3 da = new Vector3(punto.x, punto.y + 1f, punto.z);
            int quanti = Physics.RaycastNonAlloc(da, Vector3.down, urti, 30f, Fisse, QueryTriggerInteraction.Ignore);
            float quota = float.NegativeInfinity;
            for (int i = 0; i < quanti; i++)
                if (urti[i].collider is not CharacterController && urti[i].point.y > quota) quota = urti[i].point.y;
            return new Vector3(punto.x, float.IsNegativeInfinity(quota) ? 0f : quota, punto.z);
        }
    }
}
