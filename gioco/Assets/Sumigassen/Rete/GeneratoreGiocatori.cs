using System.Collections.Generic;
using Sumi.Regole;
using Unity.Netcode;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>Sul server: crea un personaggio per ogni giocatore che entra e lo toglie quando esce.</summary>
    public class GeneratoreGiocatori : MonoBehaviour
    {
        [SerializeField] GameObject prefabGiocatore;
        [SerializeField] GameObject prefabIncontro;
        [Tooltip("Punti di partenza, uno per giocatore")]
        [SerializeField] Transform[] partenze;

        // Il computer occupa un posto con un numero che nessuna connessione può avere.
        public const int Computer = -1;

        readonly Dictionary<int, (GameObject personaggio, int posto)> giocatori = new();
        GameObject incontro;

        void OnEnable() => Netcode.OnConnectionEvent += QuandoCambiaUnaConnessione;
        void OnDisable() => Netcode.OnConnectionEvent -= QuandoCambiaUnaConnessione;

        void QuandoCambiaUnaConnessione(Connection connessione, NetcodeConnectionEvent evento)
        {
            if (evento.State == ConnectionState.State.Disconnected) Togli(evento.Id.Value);
            else if (evento.State == ConnectionState.State.Connected && connessione.World.IsServer()) Crea(connessione);
        }

        /// <summary>Crea il personaggio di una connessione. Richiamarlo due volte non crea doppioni.</summary>
        public void Crea(Connection connessione)
        {
            int id = connessione.NetworkId.Value;
            if (giocatori.ContainsKey(id)) return;
            Togli(Computer);
            Metti(id).GetComponent<GhostObject>().OwnerNetworkId = connessione.NetworkId;
        }

        GameObject Metti(int id)
        {
            if (incontro == null) incontro = Instantiate(prefabIncontro);

            int posto = PrimoPostoLibero();
            Transform partenza = partenze[posto % partenze.Length];
            GameObject personaggio = Instantiate(prefabGiocatore, partenza.position, partenza.rotation);
            var p = personaggio.GetComponent<PersonaggioInRete>();
            p.ImpostaPartenza(partenza.position);
            // Un punto di partenza valido: poi decide il giocatore nella schermata di scelta.
            p.Configura(default(Scelta).Riempita());
            giocatori[id] = (personaggio, posto);
            return personaggio;
        }

        /// <summary>
        /// Accende o spegne l'avversario di prova. Se c'è già un secondo giocatore, il computer prende il suo posto
        /// ai comandi; altrimenti ne crea uno.
        /// </summary>
        public void CambiaComputer(float bravura)
        {
            if (giocatori.TryGetValue(Computer, out _)) { Togli(Computer); return; }

            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                if (p == PersonaggioInRete.Locale) continue;
                p.Bot = p.Bot == null ? new Bot(bravura, System.Environment.TickCount) : null;
                return;
            }
            GameObject personaggio = Metti(Computer);
            personaggio.GetComponent<GhostObject>().OwnerNetworkId = new NetworkId { Value = Computer };
            personaggio.GetComponent<PersonaggioInRete>().Bot = new Bot(bravura, System.Environment.TickCount);
        }

        void Togli(int id)
        {
            if (!giocatori.Remove(id, out var giocatore)) return;
            if (giocatore.personaggio != null) Destroy(giocatore.personaggio);
        }

        int PrimoPostoLibero()
        {
            for (int posto = 0; ; posto++)
            {
                bool occupato = false;
                foreach (var g in giocatori.Values) occupato |= g.posto == posto;
                if (!occupato) return posto;
            }
        }
    }
}
