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

        // Una pressione dura un solo fotogramma: InputEvent garantisce che arrivi a un istante, e a uno soltanto.
        public InputEvent scatta;
        public InputEvent salta;

        /// <summary>Il tasto del salto è tenuto premuto: serve ad arrampicarsi.</summary>
        public bool siAggrappa;

        /// <summary>Numero di rete dell'avversario agganciato, zero se non c'è.</summary>
        public int bersaglio;
    }
}
