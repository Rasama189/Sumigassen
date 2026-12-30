using System;
using System.Collections.Generic;
using Sumi.Aspetto;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>L'elenco dei tasti. Si clicca una riga, si preme il nuovo tasto: vale subito e resta salvato.</summary>
    public class FoglioTasti : VisualElement
    {
        readonly List<(Tasti.Voce voce, Button bottone)> righe = new();
        readonly Label nota;
        Tasti.Voce inAscolto;
        int daFotogramma;

        /// <summary>Vero mentre si aspetta un tasto: Esc allora annulla la scelta invece di chiudere le opzioni.</summary>
        public bool Ascolta => inAscolto != null;

        public FoglioTasti(Action chiudi)
        {
            AddToClassList("foglietto-pieno");
            var f = this.Dentro(new Foglietto(37) { pickingMode = PickingMode.Position }, "menu-finestra");
            f.AddToClassList("tasti-finestra");
            f.Dentro(new Label("Tasti"), "finestra-titolo");
            nota = f.Dentro(new Label(), "menu-nota");
            var colonne = f.Dentro(new VisualElement(), "opzioni-colonne");
            VisualElement colonna = null;
            string gruppo = "";
            foreach (Tasti.Voce v in Tasti.Elenco)
            {
                if (v.gruppo != gruppo)
                {
                    gruppo = v.gruppo;
                    colonna = colonne.Dentro(new VisualElement(), "opzioni-colonna");
                    colonna.Dentro(new Label(gruppo), "opzioni-sezione");
                }
                Tasti.Voce mia = v;
                Button b = colonna.Dentro(Pezzi.Bottone("", () => Aspetta(mia)), "opzione");
                // Altrimenti Spazio e Invio, premuti come nuovo tasto, cliccherebbero la riga.
                b.focusable = false;
                b.Add(new Label(v.nome) { pickingMode = PickingMode.Ignore });
                b.Dentro(new Label { pickingMode = PickingMode.Ignore }, "tasto-nome");
                righe.Add((v, b));
            }
            var piede = f.Dentro(new VisualElement(), "finestra-piede");
            Button base_ = piede.Dentro(Pezzi.Bottone("Tasti di base", () => { inAscolto = null; Tasti.Ripristina(); Scrivi("Sono tornati i tasti di base."); }), "menu-bottone");
            base_.AddToClassList("chiaro");
            base_.focusable = false;
            Button fine = piede.Dentro(Pezzi.Bottone("Fatto", () => { inAscolto = null; chiudi(); }), "menu-bottone");
            fine.focusable = false;
            Scrivi("");
        }

        void Aspetta(Tasti.Voce v)
        {
            inAscolto = inAscolto == v ? null : v;
            daFotogramma = Time.frameCount;
            Scrivi("");
        }

        void Scrivi(string messaggio)
        {
            nota.text = inAscolto != null ? $"Premi il nuovo tasto per \"{inAscolto.nome}\". Esc per lasciare quello di prima." : messaggio.Length > 0 ? messaggio : "Clicca una riga e premi il tasto che vuoi, anche del mouse.";
            foreach (var (voce, bottone) in righe)
            {
                bottone.EnableInClassList("in-ascolto", voce == inAscolto);
                ((Label)bottone[1]).text = voce == inAscolto ? "..." : Tasti.Nome(voce);
            }
        }

        /// <summary>Da chiamare a ogni fotogramma mentre il foglio è aperto.</summary>
        public void Aggiorna()
        {
            // Il clic che ha aperto l'ascolto non deve diventare il nuovo tasto.
            if (inAscolto == null || Time.frameCount <= daFotogramma + 1) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { inAscolto = null; Scrivi(""); return; }
            string percorso = Premuto();
            if (percorso == null) return;
            Tasti.Voce v = inAscolto;
            inAscolto = null;
            string scambiata = Tasti.Assegna(v, percorso);
            Scrivi(scambiata == null ? $"\"{v.nome}\" ora è su {Tasti.Nome(v)}." : $"\"{v.nome}\" ora è su {Tasti.Nome(v)}. Quel tasto era di \"{scambiata}\", che ha preso il tuo di prima.");
        }

        static string Premuto()
        {
            if (Keyboard.current != null)
                foreach (KeyControl k in Keyboard.current.allKeys)
                    if (k != null && k.wasPressedThisFrame && k.keyCode is not (Key.Escape or Key.LeftMeta or Key.RightMeta or Key.PrintScreen)) return "<Keyboard>/" + k.name;
            Mouse m = Mouse.current;
            if (m == null) return null;
            foreach (ButtonControl b in new[] { m.leftButton, m.rightButton, m.middleButton, m.forwardButton, m.backButton }) if (b.wasPressedThisFrame) return "<Mouse>/" + b.name;
            return null;
        }
    }
}
