using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Il combattimento conta il tempo in istanti: sessanta al secondo, uguali su server e client.</summary>
    public static class Tempo
    {
        public const int IstantiAlSecondo = 60;
        public const float Istante = 1f / IstantiAlSecondo;

        public static uint Istanti(float secondi) => (uint)Mathf.RoundToInt(secondi * IstantiAlSecondo);
        public static float Secondi(uint istanti) => istanti * Istante;

        /// <summary>Secondi che mancano a un istante futuro, zero se è passato.</summary>
        public static float Mancano(uint quando, uint ora) => quando > ora ? Secondi(quando - ora) : 0f;
    }
}
