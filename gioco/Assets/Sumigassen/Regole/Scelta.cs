using System;
using System.Collections.Generic;

namespace Sumi.Regole
{
    /// <summary>
    /// Chi si gioca e con quali spell. Mentre si sceglie può avere posti vuoti; per combattere deve essere completa.
    /// Ogni operazione restituisce una scelta nuova e lascia intatta la precedente.
    /// </summary>
    public readonly struct Scelta : IEquatable<Scelta>
    {
        /// <summary>Posti per le spell normali; quello dopo è dell'ultimate.</summary>
        public const int Normali = SetSpell.Posti - 1;
        const int BitPerPosto = 4;

        public readonly Sottoclasse sottoclasse;
        public readonly SetSpell set;

        public Scelta(Sottoclasse sottoclasse, SetSpell set)
        {
            this.sottoclasse = sottoclasse;
            this.set = set;
        }

        public bool Completa => Schede.Valido(set, sottoclasse);

        /// <summary>Quante spell normali sono state scelte.</summary>
        public int QuanteNormali
        {
            get
            {
                int n = 0;
                for (int posto = 1; posto <= Normali; posto++) if (set[posto] != 0) n++;
                return n;
            }
        }

        /// <summary>In che posto sta una spell, da 1 a 7. Zero se non è stata scelta.</summary>
        public int PostoDi(int id)
        {
            for (int posto = 1; id != 0 && posto <= SetSpell.Posti; posto++) if (set[posto] == id) return posto;
            return 0;
        }

        Scelta Con(int posto, int id) => new(sottoclasse, set.Con(posto, id));

        public Scelta Togli(int id)
        {
            int posto = PostoDi(id);
            return posto == 0 ? this : Con(posto, 0);
        }

        /// <summary>
        /// Prende una spell o la rimette giù. Le normali vanno nel primo posto libero: se non ce n'è, non cambia nulla.
        /// Un'ultimate prende il posto dell'altra.
        /// </summary>
        public Scelta Commuta(int id)
        {
            Spell s = Mia(id);
            if (s == null) return this;
            if (PostoDi(id) != 0) return Togli(id);
            if (s.Ultimate) return Con(SetSpell.Posti, id);
            for (int posto = 1; posto <= Normali; posto++) if (set[posto] == 0) return Con(posto, id);
            return this;
        }

        /// <summary>Mette una spell normale in un posto preciso. Se era già altrove, le due si scambiano.</summary>
        public Scelta Metti(int id, int posto)
        {
            Spell s = Mia(id);
            if (s == null || s.Ultimate || posto < 1 || posto > Normali) return this;
            int prima = PostoDi(id);
            Scelta nuova = prima != 0 ? Con(prima, set[posto]) : this;
            return nuova.Con(posto, id);
        }

        /// <summary>Scambia due posti normali, anche se uno è vuoto.</summary>
        public Scelta Scambia(int a, int b)
        {
            if (a < 1 || a > Normali || b < 1 || b > Normali) return this;
            return Con(a, set[b]).Con(b, set[a]);
        }

        /// <summary>
        /// Una scelta sempre valida: tiene ciò che va bene, butta il resto e riempie i vuoti con il set iniziale.
        /// Serve quando il tempo scade, e protegge il server da ciò che gli arriva.
        /// </summary>
        public Scelta Riempita()
        {
            Sottoclasse chi = Schede.Esiste(sottoclasse) ? sottoclasse : default;
            var buona = new Scelta(chi, default);
            for (int posto = 1; posto <= SetSpell.Posti; posto++)
            {
                Spell s = buona.Mia(set[posto]);
                if (s != null && s.Ultimate == (posto == SetSpell.Posti) && buona.PostoDi(s.id) == 0) buona = buona.Con(posto, s.id);
            }

            SetSpell iniziale = Schede.SetIniziale(chi);
            for (int i = 1; i <= SetSpell.Posti; i++)
                if (buona.PostoDi(iniziale[i]) == 0 && (i < SetSpell.Posti || buona.set.s7 == 0)) buona = buona.Commuta(iniziale[i]);
            return buona;
        }

        /// <summary>Una scelta completa tirata a sorte, per il computer.</summary>
        public static Scelta ACaso(Random caso)
        {
            Array tutte = Enum.GetValues(typeof(Sottoclasse));
            return ACaso(caso, (Sottoclasse)tutte.GetValue(caso.Next(tutte.Length)));
        }

        public static Scelta ACaso(Random caso, Sottoclasse chi)
        {
            var mazzo = new List<Spell>(Schede.Di(chi));
            var s = new Scelta(chi, default);
            while (!s.Completa)
            {
                int quale = caso.Next(mazzo.Count);
                if (!mazzo[quale].Ultimate || s.set.s7 == 0) s = s.Commuta(mazzo[quale].id);
                mazzo.RemoveAt(quale);
            }
            return s;
        }

        Spell Mia(int id)
        {
            Spell s = Schede.Trova(id);
            return s != null && s.sottoclasse == sottoclasse ? s : null;
        }

        // ---------- per la rete e per il salvataggio ----------

        /// <summary>Le sette spell in un solo numero: per ogni posto, quale delle dodici. Zero vuol dire vuoto.</summary>
        public int Codice
        {
            get
            {
                int codice = 0;
                IReadOnlyList<Spell> dodici = Schede.Di(sottoclasse);
                for (int posto = 1; posto <= SetSpell.Posti; posto++)
                    for (int i = 0; i < dodici.Count; i++)
                        if (dodici[i].id == set[posto]) codice |= (i + 1) << (posto - 1) * BitPerPosto;
                return codice;
            }
        }

        /// <summary>Rilegge un codice. Accetta qualsiasi numero: ciò che non esiste diventa un posto vuoto.</summary>
        public static Scelta Da(int sottoclasse, int codice)
        {
            var chi = (Sottoclasse)sottoclasse;
            if (!Schede.Esiste(chi)) return default;
            var s = new Scelta(chi, default);
            IReadOnlyList<Spell> dodici = Schede.Di(chi);
            for (int posto = 1; posto <= SetSpell.Posti; posto++)
            {
                int i = codice >> (posto - 1) * BitPerPosto & (1 << BitPerPosto) - 1;
                if (i >= 1 && i <= dodici.Count) s = s.Con(posto, dodici[i - 1].id);
            }
            return s;
        }

        public bool Equals(Scelta altra)
        {
            if (sottoclasse != altra.sottoclasse) return false;
            for (int posto = 1; posto <= SetSpell.Posti; posto++) if (set[posto] != altra.set[posto]) return false;
            return true;
        }

        public override bool Equals(object altro) => altro is Scelta s && Equals(s);
        public override int GetHashCode() => (int)sottoclasse * 397 ^ Codice;
    }
}
