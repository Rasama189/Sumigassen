using System.Collections.Generic;
using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sumi.Aspetto
{
    /// <summary>Con Tab aggancia un avversario: lo segnala a terra, lo fa inquadrare e lo comunica al server.</summary>
    [DefaultExecutionOrder(-20)]
    [RequireComponent(typeof(TelecameraGiocatore))]
    public class AggancioGiocatore : MonoBehaviour
    {
        const float AltezzaPetto = 1.1f;

        [Tooltip("Il segnale che compare sotto l'avversario agganciato")]
        [SerializeField] Transform segnale;

        readonly List<Candidato> candidati = new();
        TelecameraGiocatore telecamera;
        InputAction aggancia;
        PersonaggioInRete bersaglio, compagno;

        /// <summary>L'avversario agganciato su questo PC, se c'è.</summary>
        public PersonaggioInRete Bersaglio => bersaglio;

        /// <summary>Il compagno scelto con G, se c'è.</summary>
        public PersonaggioInRete Compagno => compagno;

        // G passa da un compagno all'altro; dopo l'ultimo la scelta torna al gioco.
        void ScegliCompagno(PersonaggioInRete io)
        {
            if (compagno != null && (!io.Con(compagno) || compagno.Combattente.vita <= 0f)) compagno = null;
            if (io.Squadra != 0 && Tasti.Azione("Compagno").WasPressedThisFrame())
            {
                bool dopo = compagno == null;
                PersonaggioInRete nuovo = null;
                foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
                {
                    if (!io.Con(p) || p.Combattente.vita <= 0f) continue;
                    if (dopo) { nuovo = p; break; }
                    dopo = p == compagno;
                }
                compagno = nuovo;
            }
            io.CompagnoScelto = compagno != null ? compagno.Numero : 0;
        }

        void Awake()
        {
            telecamera = GetComponent<TelecameraGiocatore>();
            aggancia = InputSystem.actions.FindAction("Player/Aggancia", true);
            segnale.gameObject.SetActive(false);
        }

        void OnEnable() => aggancia.Enable();

        void Update()
        {
            PersonaggioInRete io = PersonaggioInRete.Locale;
            if (io == null || io.ComandiSospesi) return;

            ScegliCompagno(io);
            if (bersaglio != null && bersaglio.Combattente.vita <= 0f) bersaglio = null;
            if (aggancia.WasPressedThisFrame()) Scegli(io);
            else if (bersaglio != null && (!Vista.SiVede(bersaglio) || !io.Contro(bersaglio) || !Aggancio.Resta(io.transform.position, bersaglio.transform.position))) bersaglio = null;

            // Se l'avversario è uscito dalla partita, bersaglio risulta null e l'aggancio si scioglie da solo.
            io.BersaglioScelto = bersaglio != null ? Numero(bersaglio) : Aggancio.Nessuno;
            telecamera.Inquadra(bersaglio != null ? bersaglio.transform : null);
        }

        void LateUpdate()
        {
            segnale.gameObject.SetActive(bersaglio != null);
            if (bersaglio == null) return;

            // Il segnale resta a terra anche se l'avversario salta, così si vede dove cadrà.
            Vector3 piedi = bersaglio.transform.position;
            bool suolo = Physics.Raycast(piedi + Vector3.up * 0.2f, Vector3.down, out RaycastHit urto, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 normale = suolo ? urto.normal : Vector3.up;
            segnale.SetPositionAndRotation((suolo ? urto.point : piedi) + normale * 0.04f, Quaternion.LookRotation(-normale));
        }

        void Scegli(PersonaggioInRete io)
        {
            System.Collections.Generic.IReadOnlyList<PersonaggioInRete> tutti = PersonaggioInRete.Tutti;
            candidati.Clear();
            foreach (PersonaggioInRete altro in tutti)
                if (io.Contro(altro) && altro.Combattente.vita > 0f)
                    candidati.Add(new Candidato { id = Numero(altro), posizione = altro.transform.position, visibile = Vista.SiVede(altro) && SiVede(io, altro) });

            int attuale = bersaglio != null ? Numero(bersaglio) : Aggancio.Nessuno;
            int scelto = Aggancio.Premi(candidati, io.transform.position, transform.forward, attuale);
            bersaglio = null;
            foreach (PersonaggioInRete p in tutti) if (scelto != Aggancio.Nessuno && Numero(p) == scelto) bersaglio = p;
        }

        static int Numero(PersonaggioInRete personaggio) => personaggio.Numero;

        // Muri e colonne nascondono, gli altri personaggi no.
        static bool SiVede(PersonaggioInRete io, PersonaggioInRete altro)
        {
            Vector3 da = io.transform.position + Vector3.up * AltezzaPetto;
            Vector3 verso = altro.transform.position + Vector3.up * AltezzaPetto - da;
            foreach (RaycastHit urto in Physics.RaycastAll(da, verso, verso.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (urto.collider is not CharacterController) return false;
            return true;
        }
    }
}
