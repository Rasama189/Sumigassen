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

        public InputEvent attacca;
        public InputEvent para;
        public InputEvent schiva;
        public InputEvent spell1, spell2, spell3, spell4, spell5, spell6, spell7;
        /// <summary>Rinuncia alla spell che sta castando.</summary>
        public InputEvent annulla;
        /// <summary>Chiama una combo ai compagni.</summary>
        public InputEvent chiama;
        /// <summary>Saluta l'avversario.</summary>
        public InputEvent inchina;
        /// <summary>Numero di rete del compagno scelto per le cure. Zero: decide il gioco. -1: solo a sé stessi.</summary>
        public int compagno;

        /// <summary>Numero di rete dell'avversario agganciato, zero se non c'è.</summary>
        public int bersaglio;
        /// <summary>Il punto dell'arena a cui si mira.</summary>
        public Vector3 mira;
        /// <summary>Verso dove partono i colpi, in gradi.</summary>
        public float angolo;
        /// <summary>L'avversario è appena fuori portata: l'attacco base può fare un passo avanti.</summary>
        public bool avvicina;

        /// <summary>Chi si vuole giocare e con quali spell, nella forma di <see cref="Sumi.Regole.Scelta.Codice"/>. Il server la controlla.</summary>
        public int sceltaSottoclasse, sceltaSpell;
        /// <summary>Come si vuole vestire quella sottoclasse, nella forma di <see cref="Sumi.Regole.Abito"/>. Zero: come nasce. Il server lo ripulisce.</summary>
        public ulong abitoA, abitoB;
        /// <summary>Il numero della scelta che si è confermata con Pronto. Zero se si sta ancora scegliendo.</summary>
        public int prontoPer;
        /// <summary>Il numero della ripresa di cui si è chiusa la schermata finale.</summary>
        public int continuaPer;
        /// <summary>I talenti scelti nel torneo, nella forma di Cammino.Codice. Il server li controlla.</summary>
        public int cammino;

        public int SpellPremuta()
        {
            if (spell1.IsSet) return 1;
            if (spell2.IsSet) return 2;
            if (spell3.IsSet) return 3;
            if (spell4.IsSet) return 4;
            if (spell5.IsSet) return 5;
            if (spell6.IsSet) return 6;
            return spell7.IsSet ? 7 : 0;
        }

        public void PremiSpell(int posto)
        {
            switch (posto)
            {
                case 1: spell1.Set(); break;
                case 2: spell2.Set(); break;
                case 3: spell3.Set(); break;
                case 4: spell4.Set(); break;
                case 5: spell5.Set(); break;
                case 6: spell6.Set(); break;
                case 7: spell7.Set(); break;
            }
        }
    }
}
