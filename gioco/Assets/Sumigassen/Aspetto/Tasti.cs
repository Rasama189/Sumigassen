using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sumi.Aspetto
{
    /// <summary>
    /// I tasti di chi gioca su questo PC: come si chiamano, come si cambiano, dove restano salvati.
    /// Ogni azione ha sempre un tasto: se se ne sceglie uno già preso, le due azioni se lo scambiano.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class Tasti
    {
        /// <summary>Una riga dell'elenco. Parte serve solo al movimento, che è una sola azione con quattro tasti.</summary>
        public sealed class Voce
        {
            public readonly string gruppo, azione, nome, parte;
            public Voce(string gruppo, string azione, string nome, string parte = null) { this.gruppo = gruppo; this.azione = azione; this.nome = nome; this.parte = parte; }
        }

        const string Chiave = "sumi.tasti";

        public static readonly Voce[] Elenco =
        {
            new("Movimento", "Move", "Avanti", "up"), new("Movimento", "Move", "Indietro", "down"), new("Movimento", "Move", "Sinistra", "left"), new("Movimento", "Move", "Destra", "right"),
            new("Movimento", "DiagonaleSinistra", "Diagonale a sinistra"), new("Movimento", "DiagonaleDestra", "Diagonale a destra"),
            new("Movimento", "Jump", "Salta e arrampica"), new("Movimento", "Sprint", "Scatto"),
            new("Combattimento", "Attack", "Attacco base"), new("Combattimento", "Para", "Parata"), new("Combattimento", "Schiva", "Schivata"),
            new("Combattimento", "Annulla", "Annulla lancio"), new("Combattimento", "Aggancia", "Aggancia avversario"),
            new("Combattimento", "Cambia", "Cambia personaggio"), new("Combattimento", "Computer", "Avversario al computer"), new("Combattimento", "Aiuto", "Mostra l'aiuto"),
            new("Combattimento", "Spiega", "Spiega le spell, cura te stesso"),
            new("Combattimento", "Compagno", "Scegli un compagno"), new("Combattimento", "Combo", "Chiama una combo"), new("Combattimento", "Inchino", "Inchinati"),
            new("Spell", "Spell1", "Spell 1"), new("Spell", "Spell2", "Spell 2"), new("Spell", "Spell3", "Spell 3"), new("Spell", "Spell4", "Spell 4"),
            new("Spell", "Spell5", "Spell 5"), new("Spell", "Spell6", "Spell 6"), new("Spell", "Ultimate", "Ultimate")
        };

        /// <summary>Le sette azioni delle spell, nell'ordine dei posti.</summary>
        public static readonly string[] Spell = { "Spell1", "Spell2", "Spell3", "Spell4", "Spell5", "Spell6", "Ultimate" };

        /// <summary>Cambia ogni volta che cambia un tasto: chi mostra i nomi li rilegge solo allora.</summary>
        public static int Versione { get; private set; } = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Carica()
        {
            InputSystem.actions.RemoveAllBindingOverrides();
            string salvati = PlayerPrefs.GetString(Chiave, "");
            if (salvati.Length > 0) InputSystem.actions.LoadBindingOverridesFromJson(salvati);
            Versione++;
        }

        static void Salva()
        {
            PlayerPrefs.SetString(Chiave, InputSystem.actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
            Versione++;
        }

        public static void Ripristina()
        {
            InputSystem.actions.RemoveAllBindingOverrides();
            Salva();
        }

        public static InputAction Azione(string nome) => InputSystem.actions.FindAction("Player/" + nome, true);

        static bool DaTastieraOMouse(InputBinding b) => !b.isComposite && b.path != null && (b.path.StartsWith("<Keyboard>") || b.path.StartsWith("<Mouse>"));

        static int Posto(Voce v)
        {
            var legami = Azione(v.azione).bindings;
            for (int i = 0; i < legami.Count; i++)
                if (DaTastieraOMouse(legami[i]) && (v.parte == null || legami[i].name == v.parte)) return i;
            return -1;
        }

        static string Percorso(Voce v) => Azione(v.azione).bindings[Posto(v)].effectivePath ?? "";

        // Ctrl, Maiusc e Alt valgono sia a sinistra sia a destra: per i doppioni contano come lo stesso tasto.
        static string Uguale(string percorso) => percorso.Replace("leftCtrl", "ctrl").Replace("rightCtrl", "ctrl").Replace("leftShift", "shift").Replace("rightShift", "shift").Replace("leftAlt", "alt").Replace("rightAlt", "alt");

        /// <summary>Dà un tasto a un'azione. Se era di un'altra, quella riceve il tasto lasciato libero: ne restituisce il nome.</summary>
        public static string Assegna(Voce v, string percorso)
        {
            string prima = Percorso(v), scambiata = null;
            foreach (Voce altra in Elenco)
            {
                if (altra == v || Uguale(Percorso(altra)) != Uguale(percorso)) continue;
                Azione(altra.azione).ApplyBindingOverride(Posto(altra), prima);
                scambiata = altra.nome;
            }
            Azione(v.azione).ApplyBindingOverride(Posto(v), percorso);
            // Le frecce muovono anche loro: se una viene data ad altro, smette di muovere.
            foreach (InputAction a in InputSystem.actions.FindActionMap("Player", true).actions)
                for (int i = 0; i < a.bindings.Count; i++)
                    if (DaTastieraOMouse(a.bindings[i]) && Uguale(a.bindings[i].effectivePath ?? "") == Uguale(percorso) && !(a.name == v.azione && i == Posto(v)))
                        a.ApplyBindingOverride(i, "");
            Salva();
            return scambiata;
        }

        static readonly Dictionary<string, string> nomi = new()
        {
            ["space"] = "Spazio", ["leftShift"] = "Maiusc", ["rightShift"] = "Maiusc des", ["ctrl"] = "Ctrl", ["leftCtrl"] = "Ctrl", ["rightCtrl"] = "Ctrl des", ["leftAlt"] = "Alt", ["rightAlt"] = "Alt Gr",
            ["tab"] = "Tab", ["capsLock"] = "Bloc Maiusc", ["enter"] = "Invio", ["backspace"] = "Canc ind", ["delete"] = "Canc", ["upArrow"] = "Su", ["downArrow"] = "Giù", ["leftArrow"] = "Sin", ["rightArrow"] = "Des",
            ["leftButton"] = "Clic sin", ["rightButton"] = "Clic des", ["middleButton"] = "Rotella", ["forwardButton"] = "Mouse 5", ["backButton"] = "Mouse 4"
        };

        /// <summary>Il nome breve di un tasto, come è scritto sulla tastiera di chi gioca.</summary>
        public static string Nome(Voce v)
        {
            string percorso = Percorso(v);
            string fine = percorso.Substring(percorso.LastIndexOf('/') + 1);
            if (nomi.TryGetValue(fine, out string bello)) return bello;
            if (fine.StartsWith("numpad")) return "Tn " + fine.Substring(6);
            InputControl tasto = InputSystem.FindControl(percorso);
            return tasto != null && !string.IsNullOrEmpty(tasto.displayName) ? tasto.displayName.ToUpperInvariant() : fine.ToUpperInvariant();
        }

        public static string Nome(string azione)
        {
            foreach (Voce v in Elenco) if (v.azione == azione) return Nome(v);
            return "";
        }
    }
}
