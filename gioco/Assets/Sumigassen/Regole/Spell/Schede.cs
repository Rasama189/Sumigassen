using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    /// <summary>L'elenco di tutte le spell e di chi le usa. Le schede stanno nei file accanto, uno per elemento.</summary>
    [NoAutoStaticsCleanup]
    public static class Schede
    {
        sealed class Chi
        {
            public string nome, ruolo;
            public Elemento elemento;
            public Risorsa risorsa;
            public bool mischia;
            /// <summary>Correzione di tutti i danni che fa, trovata facendo giocare i bot. 1 vuol dire nessuna.</summary>
            public float taratura = 1f;
            public Spell[] spell;
        }

        static readonly Dictionary<int, Spell> perNumero = new();
        static readonly Chi[] tutti = new Chi[Enum.GetValues(typeof(Sottoclasse)).Length];

        static Schede()
        {
            void Metti(Sottoclasse s, string nome, Elemento e, Risorsa r, bool mischia, float taratura, string ruolo, Spell[] spell)
            {
                int primo = ((int)s + 1) * 100;
                for (int i = 0; i < spell.Length; i++)
                {
                    spell[i].id = primo + i + 1;
                    spell[i].sottoclasse = s;
                    perNumero[spell[i].id] = spell[i];
                }
                if (s is not (Sottoclasse.Lava or Sottoclasse.Ghiaccio)) Converti(spell);
                tutti[(int)s] = new Chi { nome = nome, elemento = e, risorsa = r, mischia = mischia, taratura = taratura, ruolo = ruolo, spell = spell };
            }

            Metti(Sottoclasse.Lava, "Lava", Elemento.Fuoco, Risorsa.Energia, true, 1.04f, "Resiste in mischia: muri, pozze e armature di roccia fusa", SchedeLava.Tutte());
            Metti(Sottoclasse.Plasma, "Plasma", Elemento.Fuoco, Risorsa.Mana, false, 0.72f, "Danno puro: una massa incandescente che cambia forma", SchedePlasma.Tutte());
            Metti(Sottoclasse.Cenere, "Cenere", Elemento.Fuoco, Risorsa.Mana, false, 0.64f, "Nasconde nel fumo e consuma poco alla volta", SchedeCenere.Tutte());
            Metti(Sottoclasse.Ghiaccio, "Ghiaccio", Elemento.Acqua, Risorsa.Mana, false, 1.05f, "Congela e rallenta da lontano", SchedeGhiaccio.Tutte());
            Metti(Sottoclasse.ProfonditaMarine, "Profondità marine", Elemento.Acqua, Risorsa.Mana, false, 0.67f, "Pressione, correnti e annegamento", SchedeProfonditaMarine.Tutte());
            Metti(Sottoclasse.BestieMarine, "Bestie marine", Elemento.Acqua, Risorsa.Mana, false, 0.64f, "Evoca creature del mare, una sola grande alla volta", SchedeBestieMarine.Tutte());
            Metti(Sottoclasse.Fulmine, "Fulmine", Elemento.Aria, Risorsa.Mana, false, 0.69f, "Danno istantaneo a distanza", SchedeFulmine.Tutte());
            Metti(Sottoclasse.LamaDelVento, "Lama del vento", Elemento.Aria, Risorsa.Energia, true, 0.88f, "Mischia velocissima, tagli e contrattacchi", SchedeLamaDelVento.Tutte());
            Metti(Sottoclasse.Vuoto, "Vuoto", Elemento.Aria, Risorsa.Mana, false, 0.62f, "Soffoca e silenzia chi lancia spell", SchedeVuoto.Tutte());
            Metti(Sottoclasse.Fango, "Fango", Elemento.Terra, Risorsa.Energia, true, 0.81f, "Impantana e trattiene, poi colpisce da vicino", SchedeFango.Tutte());
            Metti(Sottoclasse.Modellatore, "Geomante", Elemento.Terra, Risorsa.Mana, false, 0.55f, "Trasforma il campo di gioco con la roccia", SchedeModellatore.Tutte());
            Metti(Sottoclasse.Ossidiana, "Ossidiana", Elemento.Terra, Risorsa.Energia, true, 0.91f, "Guerriero pesante: conficca schegge e le fa esplodere", SchedeOssidiana.Tutte());
            Metti(Sottoclasse.Warlock, "Warlock", Elemento.Oscurita, Risorsa.Potere, false, 0.54f, "Evoca non morti e demoni che caricano il suo potere", SchedeWarlock.Tutte());
            Metti(Sottoclasse.Maledizioni, "Maledizioni", Elemento.Oscurita, Risorsa.Potere, false, 0.37f, "Attacca la mente: paura, incubi, comandi invertiti", SchedeMaledizioni.Tutte());
            Metti(Sottoclasse.Ombra, "Ombra", Elemento.Oscurita, Risorsa.Energia, true, 1.12f, "Assassino che sparisce e colpisce alle spalle", SchedeOmbra.Tutte());
            Metti(Sottoclasse.Sacerdote, "Sacerdote", Elemento.Luce, Risorsa.Potere, false, 0.55f, "Si cura e si protegge, poi punisce", SchedeSacerdote.Tutte());
            Metti(Sottoclasse.Prisma, "Prisma", Elemento.Luce, Risorsa.Potere, false, 0.64f, "Ingannatore: raggi che rimbalzano, riflessi e copie", SchedePrisma.Tutte());
            Metti(Sottoclasse.PaladinoDelSole, "Paladino del sole", Elemento.Luce, Risorsa.Energia, true, 1.12f, "Mischia, stelle e costellazioni che esplodono", SchedePaladinoDelSole.Tutte());
        }

        /// <summary>
        /// Provvisorio: finché i tempi di una sottoclasse non sono scelti a mano, li si ricava dalla potenza.
        /// Un colpo diretto che prima si annunciava si casta; ciò che si ricarica in fretta resta istantaneo.
        /// </summary>
        static void Converti(Spell[] tutte)
        {
            foreach (Spell s in tutte) if (s.Ultimate) s.cast = s.superiore ? 2.5f : 2f;
            // Al massimo sei normali castate: chi avesse solo barre da riempire non potrebbe mai rispondere al volo.
            int posti = 6 - tutte.Count(s => s.cast > 0f && !s.Ultimate);
            foreach (Spell s in tutte.Where(s => s.cast <= 0f && s.Offensiva && s.preparazione >= 0.4f && s.ricarica >= 9f).OrderByDescending(s => s.ricarica).Take(posti))
                s.cast = (float)Math.Round(1f + 0.5f * Math.Clamp((s.ricarica - 9f) / 5f, 0f, 1f), 1);
        }

        public static Spell Trova(int id) => perNumero.TryGetValue(id, out Spell s) ? s : null;
        public static bool Esiste(Sottoclasse s) => (int)s >= 0 && (int)s < tutti.Length;
        public static IReadOnlyList<Spell> Di(Sottoclasse s) => tutti[(int)s].spell;
        public static IEnumerable<Spell> TutteLeSpell => perNumero.Values;

        /// <summary>Il nome da mostrare: quello nel codice non può avere spazi né accenti.</summary>
        public static string NomeDi(Sottoclasse s) => tutti[(int)s].nome;
        /// <summary>Una riga che dice come si gioca.</summary>
        public static string RuoloDi(Sottoclasse s) => tutti[(int)s].ruolo;
        public static Risorsa RisorsaDi(Sottoclasse s) => tutti[(int)s].risorsa;
        public static Elemento ElementoDi(Sottoclasse s) => tutti[(int)s].elemento;
        /// <summary>Combatte addosso all'avversario.</summary>
        public static bool DaMischia(Sottoclasse s) => tutti[(int)s].mischia;
        public static float TaraturaDi(Sottoclasse s) => tutti[(int)s].taratura;
        /// <summary>Solo per il simulatore, che cerca i valori giusti.</summary>
        internal static void Tara(Sottoclasse s, float quanto) => tutti[(int)s].taratura = quanto;

        public static string NomeDi(Elemento e) => e == Elemento.Oscurita ? "Oscurità" : e.ToString();
        public static string NomeDi(Risorsa r, Elemento e) => r != Risorsa.Potere ? r.ToString() : e == Elemento.Luce ? "Potere di luce" : "Potere oscuro";
        public static string RisorsaDaMostrare(Sottoclasse s) => NomeDi(RisorsaDi(s), ElementoDi(s));

        /// <summary>Acqua batte Fuoco, Fuoco batte Terra, Terra batte Aria, Aria batte Acqua. Luce e Oscurità si fanno male a vicenda.</summary>
        public static bool Batte(Elemento chi, Elemento contro) => (chi, contro) switch
        {
            (Elemento.Acqua, Elemento.Fuoco) => true,
            (Elemento.Fuoco, Elemento.Terra) => true,
            (Elemento.Terra, Elemento.Aria) => true,
            (Elemento.Aria, Elemento.Acqua) => true,
            (Elemento.Luce, Elemento.Oscurita) => true,
            (Elemento.Oscurita, Elemento.Luce) => true,
            _ => false
        };

        /// <summary>Un set pronto: cinque normali di base, la prima avanzata e l'ultimate di base.</summary>
        public static SetSpell SetIniziale(Sottoclasse sottoclasse)
        {
            var normali = Di(sottoclasse).Where(s => !s.Ultimate).OrderBy(s => s.turno).Take(6).Select(s => s.id);
            int ultimate = Di(sottoclasse).First(s => s.Ultimate && !s.superiore).id;
            return SetSpell.Da(normali.Append(ultimate).ToArray());
        }

        /// <summary>Il secondo set: le sei normali rimaste fuori dal primo, completate da quelle di base, e l'ultimate superiore.</summary>
        public static SetSpell SetAvanzato(Sottoclasse sottoclasse)
        {
            var normali = Di(sottoclasse).Where(s => !s.Ultimate).OrderByDescending(s => s.turno).Take(6).Select(s => s.id);
            int ultimate = Di(sottoclasse).First(s => s.superiore).id;
            return SetSpell.Da(normali.Append(ultimate).ToArray());
        }

        /// <summary>Un set è valido se ha sei normali diverse e un'ultimate, tutte della sottoclasse giusta.</summary>
        public static bool Valido(SetSpell set, Sottoclasse sottoclasse)
        {
            var viste = new HashSet<int>();
            for (int posto = 1; posto <= SetSpell.Posti; posto++)
            {
                Spell s = Trova(set[posto]);
                if (s == null || s.sottoclasse != sottoclasse || !viste.Add(s.id)) return false;
                if (s.Ultimate != (posto == SetSpell.Posti)) return false;
            }
            return true;
        }
    }
}
