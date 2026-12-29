using Sumi.Regole;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>L'arena vera, vista dalle regole del combattimento. I personaggi non contano come ostacoli.</summary>
    public sealed class MondoUnity : IMondo
    {
        static readonly RaycastHit[] urti = new RaycastHit[16];

        public bool Libero(Vector3 da, Vector3 a)
        {
            Vector3 d = a - da;
            int quanti = Physics.RaycastNonAlloc(da, d, urti, d.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < quanti; i++) if (urti[i].collider is not CharacterController) return false;
            return true;
        }

        public Vector3 Suolo(Vector3 punto)
        {
            Vector3 da = new Vector3(punto.x, punto.y + 1f, punto.z);
            int quanti = Physics.RaycastNonAlloc(da, Vector3.down, urti, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float quota = float.NegativeInfinity;
            for (int i = 0; i < quanti; i++)
                if (urti[i].collider is not CharacterController && urti[i].point.y > quota) quota = urti[i].point.y;
            return new Vector3(punto.x, float.IsNegativeInfinity(quota) ? 0f : quota, punto.z);
        }
    }
}
