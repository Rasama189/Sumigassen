using Sumi.Regole;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Legge W A S D e mouse, muove il personaggio e gira la telecamera.
    /// Versione per giocare da soli: con la rete il movimento passerà dal server, con le stesse regole.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ControlloGiocatore : MonoBehaviour
    {
        const float QuotaDiCaduta = -10f;

        [Header("Parti del personaggio")]
        [Tooltip("La parte che si gira verso dove si corre")]
        [SerializeField] Transform corpo;
        [Tooltip("Il punto che la telecamera segue e attorno a cui gira")]
        [SerializeField] Transform perno;

        [Header("Movimento")]
        [SerializeField] ParametriMovimento parametri = ParametriMovimento.Base;
        [Tooltip("Gradi al secondo")]
        [SerializeField] float velocitaRotazione = 900f;

        [Header("Telecamera")]
        [Tooltip("Gradi per ogni punto di spostamento del mouse")]
        [SerializeField] float sensibilita = 0.12f;
        [SerializeField] float angoloMinimo = -30f;
        [SerializeField] float angoloMassimo = 60f;

        CharacterController controller;
        InputAction muovi, guarda;
        Vector3 partenza, velocita;
        float vistaOrizzontale, vistaVerticale = 12f;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            muovi = InputSystem.actions.FindAction("Player/Move", true);
            guarda = InputSystem.actions.FindAction("Player/Look", true);
            partenza = transform.position;
            vistaOrizzontale = transform.eulerAngles.y;
        }

        void OnEnable()
        {
            muovi.Enable();
            guarda.Enable();
            Cursor.lockState = CursorLockMode.Locked;
        }

        void OnDisable() => Cursor.lockState = CursorLockMode.None;

        void Update()
        {
            GiraTelecamera();
            Muovi(Time.deltaTime);
            if (transform.position.y < QuotaDiCaduta) TornaAllaPartenza();
        }

        void GiraTelecamera()
        {
            Vector2 mouse = guarda.ReadValue<Vector2>() * sensibilita;
            vistaOrizzontale += mouse.x;
            vistaVerticale = Mathf.Clamp(vistaVerticale - mouse.y, angoloMinimo, angoloMassimo);
            perno.rotation = Quaternion.Euler(vistaVerticale, vistaOrizzontale, 0f);
        }

        void Muovi(float tempo)
        {
            Vector3 direzione = Movimento.Direzione(muovi.ReadValue<Vector2>(), vistaOrizzontale);
            velocita = Movimento.Passo(velocita, direzione, controller.isGrounded, parametri, tempo);
            controller.Move(velocita * tempo);

            if (direzione.sqrMagnitude > 0.01f)
                corpo.rotation = Quaternion.RotateTowards(corpo.rotation, Quaternion.LookRotation(direzione), velocitaRotazione * tempo);
        }

        void TornaAllaPartenza()
        {
            // Il CharacterController va spento, altrimenti annulla lo spostamento.
            controller.enabled = false;
            transform.position = partenza;
            controller.enabled = true;
            velocita = Vector3.zero;
        }
    }
}
