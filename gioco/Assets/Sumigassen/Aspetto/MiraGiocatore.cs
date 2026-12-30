using Sumi.Regole;
using Sumi.Rete;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Decide dove vanno colpi e spell: verso l'avversario agganciato, oppure dove punta il centro dello schermo
    /// se il giocatore sta usando il mouse per mirare.
    /// </summary>
    [DefaultExecutionOrder(-5)]
    [RequireComponent(typeof(TelecameraGiocatore), typeof(AggancioGiocatore))]
    public class MiraGiocatore : MonoBehaviour
    {
        const float Massima = 40f;
        const float RaggioAutomatico = 5f;

        static readonly RaycastHit[] urti = new RaycastHit[16];
        TelecameraGiocatore telecamera;
        AggancioGiocatore aggancio;

        void Awake()
        {
            telecamera = GetComponent<TelecameraGiocatore>();
            aggancio = GetComponent<AggancioGiocatore>();
        }

        void Update()
        {
            PersonaggioInRete io = PersonaggioInRete.Locale;
            if (io == null) return;

            PersonaggioInRete agganciato = aggancio.Bersaglio;
            bool segue = agganciato != null && !telecamera.MouseInUso;
            io.Mira = segue ? agganciato.transform.position : PuntoAlCentro(io);

            // L'attacco base va verso chi è agganciato, o verso il più vicino davanti a sé.
            PersonaggioInRete vicino = agganciato != null ? agganciato : PiuVicinoDavanti(io);
            Vector3 verso = io.Mira - io.transform.position;
            float distanza = float.MaxValue;
            if (vicino != null)
            {
                Vector3 d = vicino.transform.position - io.transform.position;
                d.y = 0f;
                distanza = d.magnitude;
                if (segue || distanza < RaggioAutomatico) verso = d;
            }
            verso.y = 0f;
            if (verso.sqrMagnitude > 0.05f) io.AngoloAttacco = Mathf.Atan2(verso.x, verso.z) * Mathf.Rad2Deg;
            io.Avvicina = distanza > 1.5f && distanza < Numeri.PortataBase + 1.8f;
            io.PostiFuoriPortata = FuoriPortata(io, agganciato != null ? agganciato : PiuVicino(io));
        }

        // Solo per le spell che cercano da sole il bersaglio: le altre si mirano dove si vuole.
        static int FuoriPortata(PersonaggioInRete io, PersonaggioInRete altro)
        {
            int bit = 0;
            float distanza = altro != null ? Vector3.Distance(io.transform.position, altro.transform.position) : float.MaxValue;
            for (int posto = 1; posto <= SetSpell.Posti; posto++)
            {
                Spell s = Schede.Trova(io.Set[posto]);
                // Una castata da vicino si può cominciare qualche passo prima: conta dove si è quando parte.
                float margine = s != null && s.Castata && s.portata < 4f ? 3f : 0.4f;
                if (s != null && s.mira == ModoMira.Bersaglio && distanza > s.portata + margine) bit |= 1 << posto;
            }
            return bit;
        }

        static PersonaggioInRete PiuVicino(PersonaggioInRete io)
        {
            PersonaggioInRete migliore = null;
            foreach (PersonaggioInRete altro in PersonaggioInRete.Tutti)
                if (io.Contro(altro) && Vista.SiVede(altro) && altro.Combattente.vita > 0f && (migliore == null || Vector3.Distance(altro.transform.position, io.transform.position) < Vector3.Distance(migliore.transform.position, io.transform.position))) migliore = altro;
            return migliore;
        }

        static PersonaggioInRete PiuVicinoDavanti(PersonaggioInRete io)
        {
            PersonaggioInRete migliore = null;
            float minima = RaggioAutomatico;
            Vector3 sguardo = Quaternion.Euler(0f, io.AngoloVista, 0f) * Vector3.forward;
            foreach (PersonaggioInRete altro in PersonaggioInRete.Tutti)
            {
                if (!io.Contro(altro) || altro.Combattente.vita <= 0f || !Vista.SiVede(altro)) continue;
                Vector3 d = altro.transform.position - io.transform.position;
                d.y = 0f;
                if (d.magnitude >= minima || Vector3.Angle(sguardo, d) > 80f) continue;
                minima = d.magnitude;
                migliore = altro;
            }
            return migliore;
        }

        Vector3 PuntoAlCentro(PersonaggioInRete io)
        {
            Camera camera = Camera.main;
            Ray raggio = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            int quanti = Physics.RaycastNonAlloc(raggio, urti, Massima, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float migliore = Massima;
            // La mira è il punto a terra: i colpi volano un metro sopra. Ciò che non è pavimento va quindi riportato giù.
            Vector3 punto = raggio.GetPoint(Massima) + Vector3.down;
            for (int i = 0; i < quanti; i++)
            {
                // Si ignora se stessi e ciò che sta tra la telecamera e il personaggio.
                if (urti[i].distance >= migliore || urti[i].collider.transform == io.transform) continue;
                if (Vector3.Dot(urti[i].point - io.transform.position, raggio.direction) < 0f) continue;
                migliore = urti[i].distance;
                punto = urti[i].collider is CharacterController ? urti[i].collider.transform.position : urti[i].normal.y > 0.5f ? urti[i].point : urti[i].point + Vector3.down;
            }
            return punto;
        }
    }
}
