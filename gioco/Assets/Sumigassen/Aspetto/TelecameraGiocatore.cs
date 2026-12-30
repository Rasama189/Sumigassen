using Sumi.Rete;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Sta sul perno che la telecamera segue. Gira con il mouse, insegue il personaggio di questo PC
    /// e gli dice in che direzione si sta guardando.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class TelecameraGiocatore : MonoBehaviour
    {
        [Tooltip("Altezza del perno sopra i piedi del personaggio, in metri")]
        [SerializeField] float altezza = 1.5f;
        [Tooltip("Gradi per ogni punto di spostamento del mouse")]
        [SerializeField] float sensibilita = 0.12f;
        [SerializeField] float angoloMinimo = -30f;
        [SerializeField] float angoloMassimo = 60f;

        [Header("Con un avversario agganciato")]
        [Tooltip("Secondi senza muovere il mouse prima che la telecamera torni sull'avversario")]
        [SerializeField] float attesaRitorno = 0.5f;
        [Tooltip("Più è basso, più in fretta ci torna")]
        [SerializeField] float tempoRitorno = 0.18f;

        const float VerticaleDiBase = 12f;

        InputAction guarda;
        PersonaggioInRete seguito;
        CursorLockMode cursore = CursorLockMode.None;
        Transform inquadrato;
        float verticale = VerticaleDiBase;
        float ultimoMouse = float.NegativeInfinity;
        float velocitaOrizzontale, velocitaVerticale;

        /// <summary>Vero se il giocatore sta puntando con il mouse in questo momento.</summary>
        public bool MouseInUso => Time.unscaledTime - ultimoMouse <= attesaRitorno;

        /// <summary>Tiene d'occhio un avversario. Con null la telecamera torna libera.</summary>
        public void Inquadra(Transform avversario)
        {
            if (avversario != inquadrato) ultimoMouse = float.NegativeInfinity;
            inquadrato = avversario;
        }

        void Awake() => guarda = InputSystem.actions.FindAction("Player/Look", true);
        void OnEnable() => guarda.Enable();
        void OnDisable() => Cursor.lockState = CursorLockMode.None;

        void Update()
        {
            seguito = PersonaggioInRete.Locale;
            // Con una schermata aperta il mouse serve a cliccare, non a guardarsi attorno.
            bool gioca = seguito != null && !seguito.ComandiSospesi;
            CursorLockMode voluto = gioca ? CursorLockMode.Locked : CursorLockMode.None;
            if (voluto != cursore) Cursor.lockState = cursore = voluto;
            if (!gioca) return;

            Vector2 mouse = guarda.ReadValue<Vector2>() * (sensibilita * OpzioniGioco.Mouse);
            seguito.AngoloVista = Mathf.Repeat(seguito.AngoloVista + mouse.x, 360f);
            verticale = Mathf.Clamp(verticale - mouse.y, angoloMinimo, angoloMassimo);

            // Il mouse comanda sempre: serve a puntare le spell. L'inquadratura torna da sola quando sta fermo.
            if (mouse.sqrMagnitude > 0.0001f) ultimoMouse = Time.unscaledTime;
            else if (inquadrato != null && Time.unscaledTime - ultimoMouse > attesaRitorno) TornaSullAvversario();

            transform.rotation = Quaternion.Euler(verticale, seguito.AngoloVista, 0f);
        }

        void TornaSullAvversario()
        {
            Vector3 verso = inquadrato.position - seguito.transform.position;
            float distanza = new Vector2(verso.x, verso.z).magnitude;
            if (distanza < 0.5f) return;

            float orizzontale = Mathf.Atan2(verso.x, verso.z) * Mathf.Rad2Deg;
            float alzo = Mathf.Atan2(verso.y, distanza) * Mathf.Rad2Deg;
            seguito.AngoloVista = Mathf.Repeat(Mathf.SmoothDampAngle(seguito.AngoloVista, orizzontale, ref velocitaOrizzontale, tempoRitorno), 360f);
            verticale = Mathf.SmoothDamp(verticale, Mathf.Clamp(VerticaleDiBase - alzo * 0.6f, angoloMinimo, angoloMassimo), ref velocitaVerticale, tempoRitorno);
        }

        // Dopo che la rete ha spostato il personaggio, prima che Cinemachine sposti la telecamera.
        void LateUpdate()
        {
            if (seguito != null) transform.position = seguito.transform.position + Vector3.up * altezza;
        }
    }
}
