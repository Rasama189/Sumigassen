using System;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Numeri che decidono come si muove un personaggio.</summary>
    [Serializable]
    public struct ParametriMovimento
    {
        [Tooltip("Velocità massima, in metri al secondo")]
        public float velocita;
        [Tooltip("Quanto in fretta si raggiunge la velocità e ci si ferma")]
        public float accelerazione;
        [Tooltip("Spinta verso il basso, in metri al secondo quadrato")]
        public float gravita;

        public static ParametriMovimento Base => new ParametriMovimento { velocita = 6f, accelerazione = 50f, gravita = 25f };
    }

    /// <summary>
    /// Regole del movimento. Non sanno nulla di tasti, telecamera o rete:
    /// con gli stessi dati danno sempre lo stesso risultato, sul PC del giocatore e sul server.
    /// </summary>
    public static class Movimento
    {
        const float SpintaATerra = -2f;

        /// <summary>Trasforma il comando (W A S D) in una direzione nel mondo, rispetto a dove guarda la telecamera.</summary>
        public static Vector3 Direzione(Vector2 comando, float angoloVista)
        {
            // Senza questo limite, premendo W e D insieme si correrebbe più veloci.
            comando = Vector2.ClampMagnitude(comando, 1f);
            return Quaternion.Euler(0f, angoloVista, 0f) * new Vector3(comando.x, 0f, comando.y);
        }

        /// <summary>Calcola la nuova velocità dopo un intervallo di tempo.</summary>
        public static Vector3 Passo(Vector3 velocita, Vector3 direzione, bool aTerra, ParametriMovimento p, float tempo)
        {
            var orizzontale = new Vector3(velocita.x, 0f, velocita.z);
            orizzontale = Vector3.MoveTowards(orizzontale, direzione * p.velocita, p.accelerazione * tempo);

            // A terra resta una piccola spinta verso il basso, per non staccarsi dalle discese.
            float verticale = aTerra && velocita.y <= 0f ? SpintaATerra : velocita.y - p.gravita * tempo;

            return new Vector3(orizzontale.x, verticale, orizzontale.z);
        }
    }
}
