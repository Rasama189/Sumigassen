using System.Collections.Generic;
using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Che strada fa la materia per arrivare al bersaglio.</summary>
    public enum Via
    {
        Nessuna,
        /// <summary>Parte dalla mano e vola.</summary>
        Mano,
        /// <summary>Corre nel terreno e sbuca sotto il bersaglio.</summary>
        Terra,
        /// <summary>Viene strappata al bersaglio e torna a chi lancia.</summary>
        Ritorno
    }

    /// <summary>
    /// Come si muove ogni materia quando viene lanciata: il fango è lento e appiccicoso, l'acqua rapida e senza molla,
    /// il plasma nervoso e a filamenti. Per cambiare il carattere di una materia si cambiano questi numeri.
    /// </summary>
    public readonly struct Peso
    {
        /// <summary>Metri al secondo.</summary>
        public readonly float velocita;
        /// <summary>Quanto la coda resta attaccata alla mano, da 0 a 1.</summary>
        public readonly float molla;
        /// <summary>Quanto il volo si incurva: 1 è pesante, 0 va dritto.</summary>
        public readonly float curva;
        /// <summary>Raggio della massa raccolta, in metri.</summary>
        public readonly float massa;
        /// <summary>Quanto ondeggia di lato, e quanto in fretta.</summary>
        public readonly float trema, ritmo;
        /// <summary>Quanti fili sottili accompagnano il corpo.</summary>
        public readonly int fili;
        /// <summary>Quante gocce si staccano e cadono.</summary>
        public readonly int stille;

        Peso(float velocita, float molla, float curva, float massa, float trema, float ritmo, int fili, int stille)
        {
            this.velocita = velocita;
            this.molla = molla;
            this.curva = curva;
            this.massa = massa;
            this.trema = trema;
            this.ritmo = ritmo;
            this.fili = fili;
            this.stille = stille;
        }

        static readonly Peso Lava = new(22f, 0.55f, 1f, 0.42f, 0.2f, 19f, 0, 5);
        static readonly Peso Fango = new(15f, 0.72f, 1.35f, 0.46f, 0.1f, 5f, 0, 8);
        static readonly Peso Acqua = new(32f, 0.3f, 0.45f, 0.36f, 0.09f, 26f, 1, 8);
        static readonly Peso Plasma = new(36f, 0.78f, 0.12f, 0.24f, 0.42f, 38f, 3, 3);
        static readonly Peso Ombra = new(20f, 0.85f, 0.25f, 0.22f, 0.5f, 8f, 4, 0);
        static readonly Peso Fumo = new(14f, 0.6f, 0.35f, 0.42f, 0.25f, 4f, 0, 0);
        static readonly Peso Duro = new(30f, 0f, 0.22f, 0.3f, 0f, 0f, 0, 0);
        static readonly Peso Luce = new(60f, 1f, 0f, 0.2f, 0f, 0f, 0, 0);

        public static Peso Di(Sottoclasse chi) => chi == Sottoclasse.Lava ? Lava : Stili.Di(chi).materia switch
        {
            Materia.Fango => Fango,
            Materia.Acqua => Acqua,
            Materia.Fuoco => Plasma,
            Materia.Ombra => Ombra,
            Materia.Fumo => Fumo,
            Materia.Luce or Materia.Lampo => Luce,
            _ => Duro
        };

        /// <summary>Le materie che si fondono in una massa sola.</summary>
        public static bool Molle(Sottoclasse chi) => chi == Sottoclasse.Lava || Stili.Di(chi).materia is Materia.Fango or Materia.Acqua or Materia.Fuoco or Materia.Ombra;

        /// <summary>La pelle di una materia molle: le stesse bande dense della lava, con i colori di chi la lancia.</summary>
        public static Material Pelle(Shader materia, Sottoclasse chi)
        {
            var m = new Material(materia) { hideFlags = HideFlags.DontSave };
            if (chi == Sottoclasse.Lava) return m;
            Stile s = Stili.Di(chi);
            bool scura = s.materia == Materia.Ombra;
            m.SetColor("_BaseColor", s.effetto);
            m.SetColor("_Chiaro", scura ? Color.Lerp(s.effetto, s.chiaro, 0.55f) : s.chiaro);
            m.SetColor("_Scuro", Color.Lerp(s.effetto, Tavolozza.China, scura ? 0.55f : 0.35f));
            m.SetFloat("_Grana", s.materia == Materia.Acqua ? 1.8f : 1.3f);
            return m;
        }
    }

    /// <summary>La strada di ogni spell che manda qualcosa al bersaglio. I proiettili ne fanno a meno: volano già da soli.</summary>
    [NoAutoStaticsCleanup]
    public static class Vie
    {
        static readonly HashSet<string> terra = new()
        {
            "Prigione di ghiaccio", "Tentacolo", "Murena", "Kraken", "Fossa", "Sabbie mobili", "Spuntone", "Squarcio", "Morsa di pietra", "Colonna di roccia", "Montagna",
            "Morsa di vetro", "Cattedrale di vetro", "Giardino di lame", "Mani dalla tomba", "Squarcio dei morti", "Inchiodaombra", "Taglio d'ombra"
        };
        static readonly HashSet<string> ritorno = new() { "Strappo", "Furto del respiro", "Vuoto pneumatico", "Eco della colpa" };
        // Queste vengono dal cielo, da un'evocazione o sono già proiettili e fendenti.
        static readonly HashSet<string> nessuna = new()
        {
            "Pozza ardente", "Muro di lava", "Eruzione", "Stalattiti", "Sfera instabile", "Pioggia di cenere", "Saetta", "Tempesta", "Bomba di melma", "Ridisegna", "Succube", "Principe demone", "Porta dell'inferno",
            "Implosione", "Miracolo", "Caleidoscopio", "Lampo", "Fendente dell'alba", "Bagliore", "Stella cadente", "Volta celeste", "Eco spenta"
        };

        static readonly Dictionary<int, Via> viste = new();

        public static Via Di(Spell s)
        {
            if (viste.TryGetValue(s.id, out Via v)) return v;
            bool lontana = s.portata >= 5f && s.mira is ModoMira.Bersaglio or ModoMira.Punto && s.portata >= 5f;
            v = !lontana || nessuna.Contains(s.nome) ? Via.Nessuna : terra.Contains(s.nome) ? Via.Terra : ritorno.Contains(s.nome) ? Via.Ritorno : Via.Mano;
            return viste[s.id] = v;
        }
    }
}
