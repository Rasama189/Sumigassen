using System;

namespace Sumi.Regole
{
    // Il guardaroba per chi conosce le sottoclassi per nome. Sta fuori da Progressi perché il servizio degli account non le conosce.
    public static partial class Guardaroba
    {
        public static Abito DiPartenza(Sottoclasse s) => DiPartenza((int)s);
        public static string NomeArma(Sottoclasse s, int quale) => NomeArma((int)s, quale);

        /// <summary>L'aspetto da mostrare: quello scelto, oppure quello di partenza.</summary>
        public static Abito Vero(Abito scelto, Sottoclasse s) => scelto.Fatto ? scelto : DiPartenza(s);

        /// <summary>Un computer tiene i vestiti della sua sottoclasse, ma ha una faccia, un corpo, dei capelli e un'arma tutti suoi.</summary>
        public static Abito DiComputer(Sottoclasse s, Random caso)
        {
            Abito r = DiPartenza(s);
            foreach (Capo c in new[] { Capo.Corporatura, Capo.Pelle, Capo.Espressione, Capo.Capelli, Capo.Arma }) r = r.Con(c, caso.Next(Quanti(c)));
            return caso.Next(3) == 0 ? r.Con(Capo.TintaCapelli, caso.Next(TinteCapelli)) : r;
        }
    }
}
