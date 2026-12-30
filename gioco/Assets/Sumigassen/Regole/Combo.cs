using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    /// <summary>Ciò che nasce quando le spell di due compagni si uniscono.</summary>
    public sealed class Combo
    {
        /// <summary>Un numero che la riconosce in rete: vale per la coppia, senza badare all'ordine.</summary>
        public int id;
        public string nome;
        public Sottoclasse a, b;
        /// <summary>Tra due sottoclassi dello stesso elemento: più debole, ma sempre possibile.</summary>
        public bool soffice;
        /// <summary>Ha un'animazione sua ed è un po' più forte.</summary>
        public bool leggendaria;

        public Combo(int id, Sottoclasse a, Sottoclasse b, string nome, bool soffice, bool leggendaria)
        {
            this.id = id;
            this.a = a;
            this.b = b;
            this.nome = nome;
            this.soffice = soffice;
            this.leggendaria = leggendaria;
        }
    }

    /// <summary>
    /// Tutte le combo. Ogni sottoclasse porta un ingrediente: la spell che lo lascia addosso all'avversario (reazione)
    /// e quella che si può passare a un compagno (infusione). Gli effetti stanno in Combattimento.Combo.cs.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class TutteLeCombo
    {
        const int Quante = 18;

        static readonly HashSet<string> leggendarie = new()
        {
            "Shock termico", "Tempesta vulcanica", "Supernova", "Elettro-ghiaccio", "Zero assoluto", "Gli annegati", "Cuore della montagna", "Angelo caduto", "Eclissi totale", "Voragine"
        };

        // Nell'ordine delle sottoclassi: numero della spell per la reazione e di quella da infondere, da 1 a 12.
        static readonly (int reazione, int infusione)[] ingredienti =
        {
            (2, 4), (2, 3), (2, 4), (4, 2), (2, 1), (2, 4), (2, 3), (2, 1), (2, 4),
            (2, 4), (2, 3), (2, 3), (2, 4), (2, 1), (2, 3), (2, 1), (2, 1), (2, 3)
        };

        static int Coppia(Sottoclasse a, Sottoclasse b) => a < b ? (int)a * Quante + (int)b : (int)b * Quante + (int)a;

        static readonly Dictionary<int, string> nomi = new()
        {
            [Coppia(Sottoclasse.Lava, Sottoclasse.Ghiaccio)] = "Shock termico",
            [Coppia(Sottoclasse.Lava, Sottoclasse.ProfonditaMarine)] = "Fumarola abissale",
            [Coppia(Sottoclasse.Lava, Sottoclasse.BestieMarine)] = "Drago sommerso",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Ghiaccio)] = "Aurora spezzata",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.ProfonditaMarine)] = "Geyser rovente",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.BestieMarine)] = "Meduse di plasma",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Ghiaccio)] = "Neve nera",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.ProfonditaMarine)] = "Marea grigia",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.BestieMarine)] = "Relitto in fumo",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Fulmine)] = "Tempesta vulcanica",
            [Coppia(Sottoclasse.Lava, Sottoclasse.LamaDelVento)] = "Lame fuse",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Vuoto)] = "Cratere spento",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Fulmine)] = "Sole elettrico",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.LamaDelVento)] = "Falce ardente",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Vuoto)] = "Stella morente",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Fulmine)] = "Nube di scintille",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.LamaDelVento)] = "Turbine di braci",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Vuoto)] = "Aria bruciata",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Fango)] = "Terracotta viva",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Modellatore)] = "Cuore della montagna",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Ossidiana)] = "Fucina nera",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Fango)] = "Argilla incandescente",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Modellatore)] = "Meteora",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Ossidiana)] = "Vetro soffiato",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Fango)] = "Palude di cenere",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Modellatore)] = "Frana grigia",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Ossidiana)] = "Schegge di fumo",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Warlock)] = "Ossa ardenti",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Maledizioni)] = "Rancore fuso",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Ombra)] = "Ombra rovente",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Warlock)] = "Anima in fiamme",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Maledizioni)] = "Febbre",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Ombra)] = "Eclissi di fuoco",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Warlock)] = "Urna rovesciata",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Maledizioni)] = "Incubo di fumo",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Ombra)] = "Notte di cenere",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Sacerdote)] = "Braciere sacro",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Prisma)] = "Vetrata fusa",
            [Coppia(Sottoclasse.Lava, Sottoclasse.PaladinoDelSole)] = "Alba di magma",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Sacerdote)] = "Fiamma votiva",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Prisma)] = "Arcobaleno ardente",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.PaladinoDelSole)] = "Supernova",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Sacerdote)] = "Incenso",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.Prisma)] = "Luce velata",
            [Coppia(Sottoclasse.Cenere, Sottoclasse.PaladinoDelSole)] = "Fenice",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Fulmine)] = "Elettro-ghiaccio",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.LamaDelVento)] = "Bufera di lame",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Vuoto)] = "Zero assoluto",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Fulmine)] = "Mare elettrico",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.LamaDelVento)] = "Tromba marina",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Vuoto)] = "Bolla che implode",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Fulmine)] = "Anguilla del tuono",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.LamaDelVento)] = "Squalo volante",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Vuoto)] = "Bocca del vuoto",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Fango)] = "Permafrost",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Modellatore)] = "Ghiacciaio",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Ossidiana)] = "Specchio nero",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Fango)] = "Alluvione",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Modellatore)] = "Scogliera",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Ossidiana)] = "Fossa di vetro",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Fango)] = "Coccodrillo di palude",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Modellatore)] = "Barriera corallina",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Ossidiana)] = "Ricci neri",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Warlock)] = "Scheletri di ghiaccio",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Maledizioni)] = "Paura gelida",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Ombra)] = "Notte polare",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Warlock)] = "Gli annegati",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Maledizioni)] = "Canto delle sirene",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Ombra)] = "Abisso senza luce",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Warlock)] = "Nave fantasma",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Maledizioni)] = "Mostro sotto il letto",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Ombra)] = "Pinna nel buio",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Sacerdote)] = "Grazia d'inverno",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.Prisma)] = "Aurora boreale",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.PaladinoDelSole)] = "Sole di mezzanotte",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Sacerdote)] = "Acqua santa",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.Prisma)] = "Riflessi sommersi",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.PaladinoDelSole)] = "Alba sul mare",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Sacerdote)] = "Balena guardiana",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.Prisma)] = "Banco iridato",
            [Coppia(Sottoclasse.BestieMarine, Sottoclasse.PaladinoDelSole)] = "Stella marina",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Fango)] = "Fango elettrico",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Modellatore)] = "Parafulmine",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Ossidiana)] = "Folgorite",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Fango)] = "Pioggia di fango",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Modellatore)] = "Erosione",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Ossidiana)] = "Tempesta di vetro",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.Fango)] = "Sepolti vivi",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.Modellatore)] = "Voragine",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.Ossidiana)] = "Gravità nera",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Warlock)] = "Risveglio dei morti",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Maledizioni)] = "Elettrochoc",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Ombra)] = "Lampo nel buio",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Warlock)] = "Falce del mietitore",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Maledizioni)] = "Sussurri nel vento",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Ombra)] = "Mille tagli",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.Warlock)] = "Tomba senz'aria",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.Maledizioni)] = "Urlo muto",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.Ombra)] = "Nero assoluto",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Sacerdote)] = "Ira del cielo",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Prisma)] = "Rete di luce",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.PaladinoDelSole)] = "Martello del tuono",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Sacerdote)] = "Piume d'angelo",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Prisma)] = "Vento iridato",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.PaladinoDelSole)] = "Vento solare",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.Sacerdote)] = "Silenzio sacro",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.Prisma)] = "Luce curva",
            [Coppia(Sottoclasse.Vuoto, Sottoclasse.PaladinoDelSole)] = "Buco nel sole",
            [Coppia(Sottoclasse.Fango, Sottoclasse.Warlock)] = "Mani nel fango",
            [Coppia(Sottoclasse.Fango, Sottoclasse.Maledizioni)] = "Incubo che affonda",
            [Coppia(Sottoclasse.Fango, Sottoclasse.Ombra)] = "Catrame",
            [Coppia(Sottoclasse.Modellatore, Sottoclasse.Warlock)] = "Cimitero che cammina",
            [Coppia(Sottoclasse.Modellatore, Sottoclasse.Maledizioni)] = "Statue di paura",
            [Coppia(Sottoclasse.Modellatore, Sottoclasse.Ombra)] = "Caverna viva",
            [Coppia(Sottoclasse.Ossidiana, Sottoclasse.Warlock)] = "Ossario di vetro",
            [Coppia(Sottoclasse.Ossidiana, Sottoclasse.Maledizioni)] = "Specchio infranto",
            [Coppia(Sottoclasse.Ossidiana, Sottoclasse.Ombra)] = "Lama senza riflesso",
            [Coppia(Sottoclasse.Fango, Sottoclasse.Sacerdote)] = "Golem benedetto",
            [Coppia(Sottoclasse.Fango, Sottoclasse.Prisma)] = "Argilla dipinta",
            [Coppia(Sottoclasse.Fango, Sottoclasse.PaladinoDelSole)] = "Terra promessa",
            [Coppia(Sottoclasse.Modellatore, Sottoclasse.Sacerdote)] = "Cattedrale",
            [Coppia(Sottoclasse.Modellatore, Sottoclasse.Prisma)] = "Geode",
            [Coppia(Sottoclasse.Modellatore, Sottoclasse.PaladinoDelSole)] = "Colosso d'oro",
            [Coppia(Sottoclasse.Ossidiana, Sottoclasse.Sacerdote)] = "Reliquia nera",
            [Coppia(Sottoclasse.Ossidiana, Sottoclasse.Prisma)] = "Caleidoscopio nero",
            [Coppia(Sottoclasse.Ossidiana, Sottoclasse.PaladinoDelSole)] = "Eclissi di vetro",
            [Coppia(Sottoclasse.Warlock, Sottoclasse.Sacerdote)] = "Angelo caduto",
            [Coppia(Sottoclasse.Warlock, Sottoclasse.Prisma)] = "Lanterna dei morti",
            [Coppia(Sottoclasse.Warlock, Sottoclasse.PaladinoDelSole)] = "Cavaliere d'ossa",
            [Coppia(Sottoclasse.Maledizioni, Sottoclasse.Sacerdote)] = "Confessione",
            [Coppia(Sottoclasse.Maledizioni, Sottoclasse.Prisma)] = "Labirinto di specchi",
            [Coppia(Sottoclasse.Maledizioni, Sottoclasse.PaladinoDelSole)] = "Miraggio",
            [Coppia(Sottoclasse.Ombra, Sottoclasse.Sacerdote)] = "Chiaroscuro",
            [Coppia(Sottoclasse.Ombra, Sottoclasse.Prisma)] = "Teatro d'ombre",
            [Coppia(Sottoclasse.Ombra, Sottoclasse.PaladinoDelSole)] = "Eclissi totale",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Plasma)] = "Fuoco doppio",
            [Coppia(Sottoclasse.Lava, Sottoclasse.Cenere)] = "Cenere viva",
            [Coppia(Sottoclasse.Plasma, Sottoclasse.Cenere)] = "Fuoco fatuo",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.ProfonditaMarine)] = "Banchisa",
            [Coppia(Sottoclasse.Ghiaccio, Sottoclasse.BestieMarine)] = "Morso gelido",
            [Coppia(Sottoclasse.ProfonditaMarine, Sottoclasse.BestieMarine)] = "Corrente del branco",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.LamaDelVento)] = "Vento carico",
            [Coppia(Sottoclasse.Fulmine, Sottoclasse.Vuoto)] = "Scintilla muta",
            [Coppia(Sottoclasse.LamaDelVento, Sottoclasse.Vuoto)] = "Taglio cavo",
            [Coppia(Sottoclasse.Fango, Sottoclasse.Modellatore)] = "Smottamento",
            [Coppia(Sottoclasse.Fango, Sottoclasse.Ossidiana)] = "Lame sporche",
            [Coppia(Sottoclasse.Modellatore, Sottoclasse.Ossidiana)] = "Filone nero",
            [Coppia(Sottoclasse.Warlock, Sottoclasse.Maledizioni)] = "Voci dei morti",
            [Coppia(Sottoclasse.Warlock, Sottoclasse.Ombra)] = "Scheletri nell'ombra",
            [Coppia(Sottoclasse.Maledizioni, Sottoclasse.Ombra)] = "Ombra che ride",
            [Coppia(Sottoclasse.Sacerdote, Sottoclasse.Prisma)] = "Luce spezzata",
            [Coppia(Sottoclasse.Sacerdote, Sottoclasse.PaladinoDelSole)] = "Giuramento",
            [Coppia(Sottoclasse.Prisma, Sottoclasse.PaladinoDelSole)] = "Riverbero",
        };

        static readonly Dictionary<int, Combo> perNumero = new();

        static TutteLeCombo()
        {
            for (int i = 0; i < Quante; i++)
                for (int j = i; j < Quante; j++)
                {
                    Sottoclasse a = (Sottoclasse)i, b = (Sottoclasse)j;
                    int id = Coppia(a, b);
                    // Due compagni con la stessa sottoclasse fanno risuonare la stessa materia.
                    string nome = nomi.TryGetValue(id, out string n) ? n : "Eco di " + Schede.NomeDi(a);
                    perNumero[id] = new Combo(id, a, b, nome, Schede.ElementoDi(a) == Schede.ElementoDi(b), leggendarie.Contains(nome));
                }
        }

        public static IEnumerable<Combo> Elenco => perNumero.Values;
        public static Combo Di(Sottoclasse a, Sottoclasse b) => perNumero[Coppia(a, b)];
        public static Combo Trova(int id) => perNumero.TryGetValue(id, out Combo c) ? c : null;

        /// <summary>La spell di controllo che lascia l'ingrediente sul bersaglio.</summary>
        public static Spell Reazione(Sottoclasse s) => Schede.Di(s)[ingredienti[(int)s].reazione - 1];
        /// <summary>La spell che un compagno può caricare con la propria energia.</summary>
        public static Spell Infusione(Sottoclasse s) => Schede.Di(s)[ingredienti[(int)s].infusione - 1];
        public static bool DaCombo(Spell s) => s != null && (s == Reazione(s.sottoclasse) || s == Infusione(s.sottoclasse));

        /// <summary>Un set che ha di sicuro le due spell da combo: lo usa il computer quando gioca in squadra.</summary>
        public static SetSpell ConLeSue(SetSpell set, Sottoclasse s)
        {
            int posto = SetSpell.Posti - 1;
            foreach (Spell x in new[] { Reazione(s), Infusione(s) })
            {
                if (Posto(set, x.id) != 0) continue;
                while (DaCombo(Schede.Trova(set[posto]))) posto--;
                set = set.Con(posto--, x.id);
            }
            return set;
        }

        /// <summary>Il posto di una spell nel set, zero se non c'è.</summary>
        public static int Posto(SetSpell set, int spell)
        {
            for (int i = 1; i <= SetSpell.Posti; i++) if (set[i] == spell) return i;
            return 0;
        }
    }
}
