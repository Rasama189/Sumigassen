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
        const float PortataParete = 0.25f;

        [SerializeField] ParametriMovimento parametri = ParametriMovimento.Base;
        [Tooltip("Gradi al secondo")]
        [SerializeField] float velocitaRotazione = 900f;

        GhostInput<ComandoGiocatore> comando;

        // Tutto ciò che serve a ricalcolare un istante passato deve stare in un GhostField:
        // è quello che la rete riporta indietro quando il client si corregge.
        GhostField<StatoMovimento> stato;
        GhostField<Vector3> partenza;
        GhostField<int> bersaglio;

        CharacterController controller;
        InputAction muovi, salta, scatta;

        /// <summary>Il personaggio comandato da questo PC, se c'è.</summary>
        public static MovimentoInRete Locale { get; private set; }

        /// <summary>Direzione della telecamera su questo PC. La imposta chi gestisce la telecamera.</summary>
        public float AngoloVista { get; set; }

        /// <summary>L'avversario scelto su questo PC. Lo imposta chi gestisce l'aggancio.</summary>
        public int BersaglioScelto { get; set; }

        /// <summary>L'avversario agganciato secondo il server: è quello che conta per colpi e spell.</summary>
        public int Bersaglio => bersaglio.Value;

        /// <summary>Ricariche e velocità, in sola lettura: le usa l'interfaccia.</summary>
        public StatoMovimento Stato => stato.Value;

        /// <summary>Il server decide dove il personaggio nasce e dove torna dopo una caduta.</summary>
        public void ImpostaPartenza(Vector3 posizione) => partenza.Value = posizione;

        public override void OnGhostSpawn()
        {
            int istanti = Netcode.ClientServerTickRate.SimulationTickRate;
            if (istanti != Movimento.IstantiAlSecondo)
                Debug.LogError($"La rete gira a {istanti} istanti al secondo, le regole a {Movimento.IstantiAlSecondo}: le ricariche sarebbero sbagliate.");
        }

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
                muovi = Azione("Player/Move");
                salta = Azione("Player/Jump");
                scatta = Azione("Player/Sprint");
            }

            ComandoGiocatore nuovo = comando.PrepareToCapture();
            nuovo.muovi = muovi.ReadValue<Vector2>();
            nuovo.vista = AngoloVista;
            nuovo.siAggrappa = salta.IsPressed();
            nuovo.bersaglio = BersaglioScelto;
            if (salta.WasPressedThisFrame()) nuovo.salta.Set();
            if (scatta.WasPressedThisFrame()) nuovo.scatta.Set();
            comando.Capture(nuovo);
        }

        static InputAction Azione(string nome)
        {
            InputAction azione = InputSystem.actions.FindAction(nome, true);
            azione.Enable();
            return azione;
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
            Vector3 fronte = transform.forward;
            var richiesta = new RichiestaMovimento
            {
                direzione = direzione,
                fronte = fronte,
                scatta = c.scatta.IsSet,
                salta = c.salta.IsSet,
                siAggrappa = c.siAggrappa,
                pareteDavanti = c.siAggrappa && PareteDavanti(direzione.sqrMagnitude > 0.01f ? direzione.normalized : fronte)
            };

            StatoMovimento s = stato.Value;
            Vector3 spostamento = Movimento.Avanza(ref s, richiesta, parametri, Netcode.Tick.TickIndexForValidTick, tempo);
            s.aTerra = (controller.Move(spostamento) & CollisionFlags.Below) != 0;

            if (direzione.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direzione), velocitaRotazione * tempo);

            if (transform.position.y < QuotaDiCaduta)
            {
                transform.position = partenza.Value;
                s.velocita = Vector3.zero;
            }
            stato.Value = s;
            bersaglio.Value = c.bersaglio;
        }

        // Cerca all'altezza dei piedi, così la presa dura finché non si è superato il bordo.
        bool PareteDavanti(Vector3 verso)
        {
            float raggio = controller.radius * 0.8f;
            Vector3 piedi = transform.position + Vector3.up * (raggio + 0.05f);
            float distanza = controller.radius - raggio + controller.skinWidth + PortataParete;
            return Physics.SphereCast(piedi, raggio, verso, out RaycastHit urto, distanza, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(urto.normal.y) < 0.3f
                && urto.collider is not CharacterController;
        }
    }
}
