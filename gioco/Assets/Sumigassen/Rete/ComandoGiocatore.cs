using Unity.Netcode;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>Quello che il giocatore chiede di fare in un istante. È l'unica cosa che il client manda al server.</summary>
    public struct ComandoGiocatore : IInputComponentData
    {
        /// <summary>W A S D: x è destra e sinistra, y è avanti e indietro.</summary>
        public Vector2 muovi;

        /// <summary>Direzione in cui guarda la telecamera, in gradi.</summary>
        public float vista;
    }
}
