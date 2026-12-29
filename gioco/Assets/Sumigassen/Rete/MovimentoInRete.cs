using Sumi.Regole;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sumi.Rete
{
    /// <summary>
    /// Muove un personaggio online. Il client del proprietario prevede subito il risultato, il server lo ricalcola
    /// con le stesse regole e ha l'ultima parola: se i due non coincidono, il client torna indietro e si corregge.
    /// </summary>
    [AutoStaticsCleanup]
    [RequireComponent(typeof(CharacterController))]
    public partial class MovimentoInRete : GhostBehaviour
    {
        const float QuotaDiCaduta = -10f;

        [SerializeField] ParametriMovimento parametri = ParametriMovimento.Base;
        [Tooltip("Gradi al secondo")]
        [SerializeField] float velocitaRotazione = 900f;

        GhostInput<ComandoGiocatore> comando;

        // Tutto ciò che serve a ricalcolare un istante passato deve stare in un GhostField:
        // è quello che la rete riporta indietro quando il client si corregge.
        GhostField<Vector3> velocita;
        GhostField<bool> aTerra;
        GhostField<Vector3> partenza;

        CharacterController controller;
        InputAction muovi;

        /// <summary>Il personaggio comandato da questo PC, se c'è.</summary>
        public static MovimentoInRete Locale { get; private set; }

        /// <summary>Direzione della telecamera su questo PC. La imposta chi gestisce la telecamera.</summary>
        public float AngoloVista { get; set; }

        /// <summary>Il server decide dove il personaggio nasce e dove torna dopo una caduta.</summary>
        public void ImpostaPartenza(Vector3 posizione) => partenza.Value = posizione;

        public override void OnGhostDespawn()
        {
            if (Locale == this) Locale = null;
        }

        // Gira solo sul PC di chi comanda questo personaggio.
        public override void PredictionGatherInput(PredictionGatherInputContext context)
        {
            if (Locale != this)
            {
                Locale = this;
                AngoloVista = transform.eulerAngles.y;
            }
            muovi ??= InputSystem.actions.FindAction("Player/Move", true);
            if (!muovi.enabled) muovi.Enable();

            ComandoGiocatore nuovo = comando.PrepareToCapture();
            nuovo.muovi = muovi.ReadValue<Vector2>();
            nuovo.vista = AngoloVista;
            comando.Capture(nuovo);
        }

        // Gira sul server e sul client che prevede, anche più volte per lo stesso istante.
        public override void PredictionUpdate(PredictionUpdateContext context)
        {
            if (controller == null) controller = GetComponent<CharacterController>();
            float tempo = context.TickedDeltaTime;
            ComandoGiocatore c = comando.GetForCurrentTick();

            // La rete può aver riportato indietro la posizione: il CharacterController se ne accorge solo così.
            Physics.SyncTransforms();

            Vector3 direzione = Movimento.Direzione(c.muovi, c.vista);
            velocita.Value = Movimento.Passo(velocita.Value, direzione, aTerra.Value, parametri, tempo);
            aTerra.Value = (controller.Move(velocita.Value * tempo) & CollisionFlags.Below) != 0;

            if (direzione.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direzione), velocitaRotazione * tempo);

            if (transform.position.y < QuotaDiCaduta)
            {
                transform.position = partenza.Value;
                velocita.Value = Vector3.zero;
            }
        }
    }
}
