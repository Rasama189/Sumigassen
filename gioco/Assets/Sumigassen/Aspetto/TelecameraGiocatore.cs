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

        InputAction guarda;
        MovimentoInRete seguito;
        float verticale = 12f;

        void Awake() => guarda = InputSystem.actions.FindAction("Player/Look", true);
        void OnEnable() => guarda.Enable();
        void OnDisable() => Cursor.lockState = CursorLockMode.None;

        void Update()
        {
            if (seguito != MovimentoInRete.Locale)
            {
                seguito = MovimentoInRete.Locale;
                Cursor.lockState = seguito != null ? CursorLockMode.Locked : CursorLockMode.None;
            }
            if (seguito == null) return;

            Vector2 mouse = guarda.ReadValue<Vector2>() * sensibilita;
            seguito.AngoloVista = Mathf.Repeat(seguito.AngoloVista + mouse.x, 360f);
            verticale = Mathf.Clamp(verticale - mouse.y, angoloMinimo, angoloMassimo);
            transform.rotation = Quaternion.Euler(verticale, seguito.AngoloVista, 0f);
        }

        // Dopo che la rete ha spostato il personaggio, prima che Cinemachine sposti la telecamera.
        void LateUpdate()
        {
            if (seguito != null) transform.position = seguito.transform.position + Vector3.up * altezza;
        }
    }
}
