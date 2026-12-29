using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Sumi.Rete
{
    /// <summary>Sul server: crea un personaggio per ogni giocatore che entra e lo toglie quando esce.</summary>
    public class GeneratoreGiocatori : MonoBehaviour
    {
        [SerializeField] GameObject prefabGiocatore;
        [Tooltip("Punti di partenza, uno per giocatore")]
        [SerializeField] Transform[] partenze;

        readonly Dictionary<int, (GameObject personaggio, int posto)> giocatori = new();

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

            int posto = PrimoPostoLibero();
            Transform partenza = partenze[posto % partenze.Length];
            GameObject personaggio = Instantiate(prefabGiocatore, partenza.position, partenza.rotation);
            personaggio.GetComponent<GhostObject>().OwnerNetworkId = connessione.NetworkId;
            personaggio.GetComponent<MovimentoInRete>().ImpostaPartenza(partenza.position);
            giocatori[id] = (personaggio, posto);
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
