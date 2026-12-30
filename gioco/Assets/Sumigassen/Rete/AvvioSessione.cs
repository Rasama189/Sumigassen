using Unity.Netcode;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sumi.Rete
{
    /// <summary>
    /// Fa partire la sessione. Nell'editor è automatico: la finestra principale ospita, le altre entrano.
    /// Nel gioco compilato mostra un menu provvisorio, che la fase 3 sostituirà con le stanze a codice.
    /// </summary>
    public class AvvioSessione : MonoBehaviour
    {
        const ushort Porta = 7979;
        const float BravuraComputer = 0.45f;

        [SerializeField] GeneratoreGiocatori generatore;

        string indirizzo = "127.0.0.1";
        string avviso = "";

        void Start()
        {
#if UNITY_EDITOR
            if (Unity.Multiplayer.PlayMode.CurrentPlayer.IsMainEditor) Ospita();
            else Entra(indirizzo);
#endif
        }

        void OnDestroy() => Netcode.Shutdown();

        /// <summary>Solo chi ospita può chiamare o mandare via l'avversario comandato dal computer.</summary>
        public void CambiaComputer()
        {
            if (Netcode.IsHostRole) generatore.CambiaComputer(BravuraComputer);
        }

        // Provvisorio: la scorciatoia B fa la stessa cosa anche fuori dalla schermata di scelta.
        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame) CambiaComputer();
        }

        /// <summary>Questo PC fa da server e gioca anche lui.</summary>
        public void Ospita()
        {
            Connection mia = Netcode.StartAsHost(NetworkEndpoint.AnyIpv4.WithPort(Porta));
            if (Netcode.IsHostRole) generatore.Crea(mia);
            else avviso = "Non riesco a ospitare: la porta 7979 è già in uso?";
        }

        /// <summary>Entra nella partita ospitata a questo indirizzo.</summary>
        public void Entra(string ip)
        {
            if (NetworkEndpoint.TryParse(ip.Trim(), Porta, out NetworkEndpoint destinazione)) Netcode.Connect(destinazione);
            else avviso = "Indirizzo non valido";
        }

        void OnGUI()
        {
            if (Netcode.IsActive) return;
            GUILayout.BeginArea(new Rect(20, 20, 260, 160), GUI.skin.box);
            GUILayout.Label("Sumigassen, menu provvisorio");
            if (GUILayout.Button("Ospita una partita")) Ospita();
            GUILayout.BeginHorizontal();
            indirizzo = GUILayout.TextField(indirizzo, 15);
            if (GUILayout.Button("Entra", GUILayout.Width(80))) Entra(indirizzo);
            GUILayout.EndHorizontal();
            GUILayout.Label(avviso);
            GUILayout.EndArea();
        }
    }
}
