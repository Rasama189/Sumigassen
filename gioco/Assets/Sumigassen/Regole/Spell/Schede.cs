using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    /// <summary>L'elenco di tutte le spell. Ogni sottoclasse ha il suo file accanto a questo.</summary>
    [NoAutoStaticsCleanup]
    public static class Schede
    {
        static readonly Dictionary<int, Spell> perNumero = new();
        static readonly Dictionary<Sottoclasse, Spell[]> perSottoclasse = new();

        static Schede()
        {
            Aggiungi(Sottoclasse.Lava, 100, SchedeLava.Tutte());
            Aggiungi(Sottoclasse.Ghiaccio, 200, SchedeGhiaccio.Tutte());
        }

        static void Aggiungi(Sottoclasse sottoclasse, int primo, Spell[] spell)
        {
            for (int i = 0; i < spell.Length; i++)
            {
                spell[i].id = primo + i + 1;
                spell[i].sottoclasse = sottoclasse;
                perNumero[spell[i].id] = spell[i];
            }
            perSottoclasse[sottoclasse] = spell;
        }

        public static Spell Trova(int id) => perNumero.TryGetValue(id, out Spell s) ? s : null;
        public static bool Esiste(Sottoclasse sottoclasse) => perSottoclasse.ContainsKey(sottoclasse);
        public static IReadOnlyList<Spell> Di(Sottoclasse sottoclasse) => perSottoclasse[sottoclasse];
        public static IEnumerable<Spell> TutteLeSpell => perNumero.Values;

        /// <summary>Il nome da mostrare: quello nel codice non può avere spazi.</summary>
        public static string NomeDi(Sottoclasse s) => s.ToString();

        /// <summary>Una riga che dice come si gioca.</summary>
        public static string RuoloDi(Sottoclasse sottoclasse) => sottoclasse == Sottoclasse.Lava ? "Resiste in mischia: muri, pozze e armature di roccia fusa" : "Congela e rallenta da lontano";

        public static Risorsa RisorsaDi(Sottoclasse sottoclasse) => sottoclasse == Sottoclasse.Lava ? Risorsa.Energia : Risorsa.Mana;
        public static Elemento ElementoDi(Sottoclasse sottoclasse) => sottoclasse == Sottoclasse.Lava ? Elemento.Fuoco : Elemento.Acqua;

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
