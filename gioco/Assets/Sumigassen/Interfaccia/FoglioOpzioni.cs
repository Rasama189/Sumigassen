using System;
using Sumi.Aspetto;
using Sumi.Rete;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>Cosa si vede durante il duello e come si comporta il mouse. Ogni scelta vale subito e resta salvata.</summary>
    public class FoglioOpzioni : VisualElement
    {
        readonly Button abbandona;
        readonly VisualElement server;

        public FoglioOpzioni(Action chiudi, Action esciDallaStanza, Action apriTasti)
        {
            AddToClassList("foglietto-pieno");
            var f = this.Dentro(new Foglietto(31) { pickingMode = PickingMode.Position }, "menu-finestra");
            f.Dentro(new Label("Opzioni"), "finestra-titolo");
            var colonne = f.Dentro(new VisualElement(), "opzioni-colonne");
            var a = colonne.Dentro(new VisualElement(), "opzioni-colonna");
            var b = colonne.Dentro(new VisualElement(), "opzioni-colonna");

            a.Dentro(new Label("Dell'avversario vedo"), "opzioni-sezione");
            Interruttore(a, "Vita", () => OpzioniGioco.VitaAvversario, v => OpzioniGioco.VitaAvversario = v);
            Interruttore(a, "Mana, energia o potere", () => OpzioniGioco.RisorsaAvversario, v => OpzioniGioco.RisorsaAvversario = v);
            Interruttore(a, "Effetti attivi", () => OpzioniGioco.EffettiAvversario, v => OpzioniGioco.EffettiAvversario = v);
            Interruttore(a, "Barra dello stagger", () => OpzioniGioco.Stagger, v => OpzioniGioco.Stagger = v);
            Interruttore(a, "Nome del colpo in arrivo", () => OpzioniGioco.NomiSpell, v => OpzioniGioco.NomiSpell = v);

            b.Dentro(new Label("Sullo schermo"), "opzioni-sezione");
            Interruttore(b, "Minimappa", () => OpzioniGioco.Minimappa, v => OpzioniGioco.Minimappa = v);
            Interruttore(b, "Barre dell'avversario anche in alto", () => OpzioniGioco.BarreFisse, v => OpzioniGioco.BarreFisse = v);
            Interruttore(b, "Numeri del danno", () => OpzioniGioco.NumeriDanno, v => OpzioniGioco.NumeriDanno = v);
            Interruttore(b, "Riduci lampi e deformazioni", () => OpzioniGioco.RiduciLampi, v => OpzioniGioco.RiduciLampi = v);
            Cursore(b, "Grandezza delle barre", 0.8f, 1.2f, OpzioniGioco.Grandezza, v => OpzioniGioco.Grandezza = v);
            Cursore(a, "Volume dei suoni", 0f, 1f, OpzioniGioco.Volume, v => OpzioniGioco.Volume = v);
            Cursore(b, "Velocità del mouse", 0.3f, 2.5f, OpzioniGioco.Mouse, v => OpzioniGioco.Mouse = v);

            server = f.Dentro(new VisualElement(), "opzioni-server");
            server.Dentro(new Label("Server delle stanze (vuoto: si ospita da questo PC)"), "opzioni-sezione");
            var campo = server.Dentro(new TextField { value = AvvioSessione.Server }, "menu-campo");
            campo.style.marginBottom = 0;
            campo.RegisterValueChangedCallback(e => AvvioSessione.Server = e.newValue);

            var piede = f.Dentro(new VisualElement(), "finestra-piede");
            abbandona = piede.Dentro(Pezzi.Bottone("Esci dalla stanza", esciDallaStanza), "menu-bottone");
            abbandona.AddToClassList("chiaro");
            piede.Dentro(Pezzi.Bottone("Tasti", apriTasti), "menu-bottone").AddToClassList("chiaro");
            piede.Dentro(Pezzi.Bottone("Chiudi", chiudi), "menu-bottone");
        }

        /// <summary>Dentro una stanza si può uscire, ma non cambiare server.</summary>
        public void Prepara(bool inStanza)
        {
            abbandona.Mostra(inStanza);
            server.Mostra(!inStanza);
        }

        static void Interruttore(VisualElement dove, string nome, Func<bool> leggi, Action<bool> scrivi)
        {
            Button b = null;
            b = dove.Dentro(Pezzi.Bottone("", () => { scrivi(!leggi()); b.EnableInClassList("accesa", leggi()); }), "opzione");
            b.Add(new Label(nome) { pickingMode = PickingMode.Ignore });
            b.Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "opzione-segno").Dentro(new VisualElement { pickingMode = PickingMode.Ignore }, "opzione-pallino");
            b.EnableInClassList("accesa", leggi());
        }

        static void Cursore(VisualElement dove, string nome, float minimo, float massimo, float ora, Action<float> scrivi)
        {
            dove.Dentro(new Label(nome), "opzioni-sezione");
            var s = dove.Dentro(new Slider(minimo, massimo) { value = ora }, "opzioni-cursore");
            s.RegisterValueChangedCallback(e => scrivi(e.newValue));
        }
    }
}
