using Sumi.Rete;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.InputSystem;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Sta sul perno che la telecamera segue. Gira con il mouse, insegue il personaggio di questo PC
    /// e gli dice in che direzione si sta guardando.
    /// </summary>
    [NoAutoStaticsCleanup]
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
            seguito = Vista.Protagonista;
            spettatore = seguito != PersonaggioInRete.Locale;
            // Con una schermata aperta il mouse serve a cliccare, non a guardarsi attorno.
            PersonaggioInRete mio = PersonaggioInRete.Locale;
            bool gioca = seguito != null && (spettatore ? !SchermataAperta : mio.Incontro != 0 && !mio.ComandiSospesi);
            CursorLockMode voluto = gioca ? CursorLockMode.Locked : CursorLockMode.None;
            if (voluto != cursore) Cursor.lockState = cursore = voluto;
            if (!gioca) return;

            Vector2 mouse = guarda.ReadValue<Vector2>() * (sensibilita * OpzioniGioco.Mouse);
            if (spettatore)
            {
                GuardaLIncontro(mouse);
                return;
            }
            seguito.AngoloVista = Mathf.Repeat(seguito.AngoloVista + mouse.x, 360f);
            verticale = Mathf.Clamp(verticale - mouse.y, angoloMinimo, angoloMassimo);

            // Il mouse comanda sempre: serve a puntare le spell. L'inquadratura torna da sola quando sta fermo.
            if (mouse.sqrMagnitude > 0.0001f) ultimoMouse = Time.unscaledTime;
            else if (inquadrato != null && Time.unscaledTime - ultimoMouse > attesaRitorno) TornaSullAvversario();

            transform.rotation = Quaternion.Euler(verticale, seguito.AngoloVista, 0f) * Ubriaca();
        }

        /// <summary>Vero mentre chi guarda ha davanti il tabellone: il mouse serve a cliccare.</summary>
        public static bool SchermataAperta { get; set; }

        bool spettatore;
        float angoloSpettatore;

        // Da spettatori la telecamera sta dietro a chi si segue e tiene l'altro in vista; il mouse la sposta di lato.
        void GuardaLIncontro(Vector2 mouse)
        {
            if (mouse.sqrMagnitude > 0.0001f) { ultimoMouse = Time.unscaledTime; angoloSpettatore += mouse.x; verticale = Mathf.Clamp(verticale - mouse.y, angoloMinimo, angoloMassimo); }
            else if (Time.unscaledTime - ultimoMouse > attesaRitorno)
            {
                foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
                {
                    if (!seguito.Contro(p)) continue;
                    Vector3 d = p.transform.position - seguito.transform.position;
                    if (new Vector2(d.x, d.z).magnitude > 0.5f) angoloSpettatore = Mathf.SmoothDampAngle(angoloSpettatore, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, ref velocitaOrizzontale, tempoRitorno * 3f);
                    verticale = Mathf.SmoothDamp(verticale, VerticaleDiBase, ref velocitaVerticale, tempoRitorno * 3f);
                    break;
                }
            }
            transform.rotation = Quaternion.Euler(verticale, angoloSpettatore, 0f);
        }

        // La visione distorta fa ondeggiare lo sguardo. Con i lampi ridotti resta ferma.
        Quaternion Ubriaca()
        {
            if (OpzioniGioco.RiduciLampi || !seguito.Combattente.Ha(Sumi.Regole.Stato.Distorto, AnimaFigura.OraDi(seguito))) return Quaternion.identity;
            float t = Time.unscaledTime;
            return Quaternion.Euler(Mathf.Sin(t * 1.9f) * 3f, Mathf.Sin(t * 2.3f) * 5f, Mathf.Sin(t * 1.4f) * 13f);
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
            // La lava e le altre materie si aprono davanti a chi si guarda.
            Vector3 petto = seguito != null ? seguito.transform.position + Vector3.up : default;
            Shader.SetGlobalVector(FulcroId, new Vector4(petto.x, petto.y, petto.z, seguito != null ? 1f : 0f));
        }

        static readonly int FulcroId = Shader.PropertyToID("_Fulcro");
    }
}
