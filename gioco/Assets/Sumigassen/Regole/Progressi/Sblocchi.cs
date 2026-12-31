using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    /// <summary>Come si ottiene un pezzo del guardaroba.</summary>
    public enum Origine { Libero, Livello, Medaglia, Gocce }

    /// <summary>
    /// Come si prende ogni pezzo: dal primo giorno, in regalo a un livello, con una medaglia o con le gocce.
    /// Corpo, pelle, viso, occhi e capelli sono liberi per tutti: chi si è non si compra.
    /// Chi possiede una sottoclasse possiede anche i vestiti con cui nasce, e può metterli addosso agli altri suoi personaggi.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class Sblocchi
    {
        /// <summary>Le tinte dei vestiti sono le stesse per tutti i posti: si prendono una volta sola.</summary>
        const Capo UnaTinta = Capo.TintaArmatura;
        const int TinteLibere = 12, PrezzoTinta = 60, PrezzoSegno = 60, PrezzoPezzo = 140;

        static readonly Dictionary<Capo, string[]> liberi = new()
        {
            [Capo.Segno] = new[] { "Due pennellate", "Cicatrice sull'occhio", "Stella", "Lentiggini", "Guance rosse", "Cerotto", "Baffi", "Barba corta", "Occhiali tondi" },
            [Capo.Cappello] = new[] { "Cappello di paglia", "Fascia da ninja", "Basco", "Berretto di lana", "Orecchie di gatto", "Cuffie" },
            [Capo.Armatura] = new[] { "Giacca del ronin", "Kimono", "Gi da allenamento", "Giubbotto", "Felpa", "Gilet aperto", "Bende" },
            [Capo.Spalle] = new[] { "Spallacci del ronin", "Spallaccio solo", "Spallacci di cuoio", "Bandoliera", "Foglie" },
            [Capo.Guanti] = new[] { "Bracciali del ronin", "Mezzi guanti", "Mani bendate", "Polsini borchiati", "Bracciale di perle", "Guanti da lavoro" },
            [Capo.Gambali] = new[] { "Pantaloni del ronin", "Hakama", "Calzamaglia", "Jeans", "Pantaloni corti", "Gonna a pieghe", "Da ginnastica" },
            [Capo.Stivali] = new[] { "Stivali del ronin", "Geta", "Sandali di paglia", "Scarponi", "Scarpe da ginnastica", "Piedi fasciati", "Stivali da pioggia" },
            [Capo.Mantello] = new[] { "Mantellina", "Sciarpa lunga", "Sciarpa di lana", "Poncho", "Rotolo", "Faretra" }
        };

        // Un regalo a ogni livello, dal secondo al trentesimo.
        static readonly (Capo capo, string nome)[] regali =
        {
            (Capo.Gambali, "Pantaloni con le tasche"), (Capo.Cappello, "Occhialoni"), (Capo.Stivali, "Scarpe da ginnastica alte"), (Capo.Guanti, "Bracciali di cuoio"), (Capo.Mantello, "Mantello da viandante"),
            (Capo.Armatura, "Haori"), (Capo.Spalle, "Piume"), (Capo.Gambali, "Sirwal"), (Capo.Cappello, "Cappuccio"), (Capo.Segno, "Occhiali da maestro"),
            (Capo.Armatura, "Cotta di maglia"), (Capo.Stivali, "Stivali alti"), (Capo.Guanti, "Nastri"), (Capo.Mantello, "Mantello strappato"), (Capo.Cappello, "Corona di fiori"),
            (Capo.Armatura, "Uniforme"), (Capo.Spalle, "Pelliccia"), (Capo.Gambali, "Haidate"), (Capo.Cappello, "Maschera di volpe di lato"), (Capo.Mantello, "Corda sacra"),
            (Capo.Armatura, "Tenuta da ninja"), (Capo.Stivali, "Stivali da pirata"), (Capo.Spalle, "Sode"), (Capo.Guanti, "Kote"), (Capo.Mantello, "Coda di rondine"),
            (Capo.Cappello, "Elmo da samurai"), (Capo.Armatura, "Corazza da samurai"), (Capo.Spalle, "Cristalli"), (Capo.Cappello, "Alloro d'oro")
        };

        // Il pezzo ricorda l'impresa: chi lo porta l'ha fatta davvero.
        static readonly (Capo capo, string nome, int medaglia)[] trofei =
        {
            (Capo.Cappello, "Corona", 36), (Capo.Cappello, "Aureola", 45), (Capo.Cappello, "Corna", 38), (Capo.Cappello, "Tricorno", 7), (Capo.Cappello, "Testa di lupo", 17), (Capo.Cappello, "Elmo con visiera", 9),
            (Capo.Armatura, "Veste del monaco", 16), (Capo.Armatura, "Corazza da gladiatore", 27), (Capo.Armatura, "Corazza di ossa", 28), (Capo.Spalle, "Ali", 33), (Capo.Spalle, "Fiamme", 11), (Capo.Spalle, "Scudi tondi", 46), (Capo.Spalle, "Teschi cornuti", 39),
            (Capo.Guanti, "Guantoni", 13), (Capo.Guanti, "Catene", 25), (Capo.Guanti, "Guanti luminosi", 15), (Capo.Gambali, "Panni cerimoniali", 55), (Capo.Gambali, "Scaglie", 43), (Capo.Stivali, "Scarpe alate", 1), (Capo.Stivali, "Zampe di drago", 42),
            (Capo.Mantello, "Ali bianche", 23), (Capo.Mantello, "Ali di corvo", 5), (Capo.Mantello, "Stendardo", 37), (Capo.Mantello, "Mantello reale", 47), (Capo.Mantello, "Velo celeste", 4),
            (Capo.Segno, "Terzo occhio", 18), (Capo.Segno, "Crepe", 48), (Capo.Segno, "Fulmine", 2)
        };

        // I pezzi più vistosi costano di più.
        static readonly Dictionary<string, int> cari = new()
        {
            ["Corazza a piastre"] = 320, ["Corazza di cristalli"] = 380, ["Tuta corazzata"] = 380, ["Marsina"] = 280, ["Veste del sacerdote"] = 260, ["Tunica da mago"] = 260, ["Cappotto lungo"] = 220,
            ["Elmo da soldato"] = 220, ["Cappello da mago"] = 200, ["Maschera da oni"] = 260, ["Maschera di volpe"] = 220, ["Cilindro"] = 200, ["Spallacci da cavaliere"] = 260, ["Scaglie di drago"] = 280, ["Conchiglie"] = 200,
            ["Manopole di ferro"] = 240, ["Bracciali di cristallo"] = 260, ["Artigli"] = 260, ["Mani d'osso"] = 240, ["Cosciali di ferro"] = 240, ["Schinieri"] = 260, ["Stivali di roccia"] = 240, ["Ali di farfalla"] = 450, ["Mantello con le catene"] = 260, ["Mantello di foglie"] = 260, ["Pelle d'orso"] = 260
        };

        static readonly Dictionary<int, (Origine, int)> tavola = Prepara();

        static Dictionary<int, (Origine, int)> Prepara()
        {
            var t = new Dictionary<int, (Origine, int)>();
            void Segna(Capo c, string nome, Origine o, int quanto) => t.Add(Codice(c, Guardaroba.Trova(c, nome)), (o, quanto));
            foreach (var (capo, nomi) in liberi) foreach (string n in nomi) Segna(capo, n, Origine.Libero, 0);
            for (int i = 0; i < regali.Length; i++) Segna(regali[i].capo, regali[i].nome, Origine.Livello, i + 2);
            foreach (var (capo, nome, medaglia) in trofei) Segna(capo, nome, Origine.Medaglia, medaglia);
            return t;
        }

        /// <summary>Le voci che si devono sbloccare: i sette posti dei vestiti, i segni, le tinte dei vestiti e gli aspetti dell'arma.</summary>
        public static bool SiSblocca(Capo c) => c is Capo.Segno or Capo.Arma || Array.IndexOf(Guardaroba.Vestiti, c) >= 0 || TintaDiVestito(c);
        static bool TintaDiVestito(Capo c) => Guardaroba.ETinta(c) && c is not (Capo.TintaCapelli or Capo.TintaSegno);

        /// <summary>Il numero con cui un pezzo si salva nel conto. Per le armi serve anche la sottoclasse.</summary>
        public static int Codice(Capo c, int quale, int sottoclasse = 0) => c == Capo.Arma ? (int)c * 1000 + sottoclasse * 10 + quale : (int)(TintaDiVestito(c) ? UnaTinta : c) * 1000 + quale;

        /// <summary>Come si prende un pezzo, e quanto serve: il livello, il numero della medaglia o le gocce.</summary>
        public static (Origine come, int quanto) Di(Capo c, int quale, int sottoclasse = 0)
        {
            if (quale == 0 || !SiSblocca(c)) return (Origine.Libero, 0);
            if (c == Capo.Arma) return (Origine.Gocce, quale == 1 ? 200 : 450);
            if (TintaDiVestito(c)) return quale < TinteLibere && quale != TintaDOro ? (Origine.Libero, 0) : (Origine.Gocce, quale == TintaDOro ? 500 : PrezzoTinta);
            if (tavola.TryGetValue(Codice(c, quale), out var come)) return come;
            return (Origine.Gocce, cari.TryGetValue(Guardaroba.Nome(c, quale), out int prezzo) ? prezzo : c == Capo.Segno ? PrezzoSegno : PrezzoPezzo);
        }

        const int TintaDOro = 6;

        /// <summary>Vero se è una cosa che esiste davvero: quello che arriva da fuori va controllato.</summary>
        public static bool Esiste(Capo c, int quale, int sottoclasse) => c >= 0 && c <= Guardaroba.Ultimo && quale >= 0 && quale < Guardaroba.Quanti(c) && Artista.Esiste(sottoclasse);

        /// <summary>I regali che si ricevono salendo da un livello a un altro.</summary>
        public static IEnumerable<(Capo capo, int quale)> RegalatiTra(int prima, int dopo)
        {
            for (int l = Math.Max(2, prima + 1); l <= dopo && l - 2 < regali.Length; l++) yield return (regali[l - 2].capo, Guardaroba.Trova(regali[l - 2].capo, regali[l - 2].nome));
        }

        /// <summary>
        /// L'abito che si può davvero portare: ogni pezzo che non si possiede lascia il posto a quello con cui nasce la sottoclasse.
        /// È il controllo che fa il server della partita su ciò che chiede un giocatore.
        /// </summary>
        public static Abito Lecito(Abito a, int sottoclasse, Possesso p)
        {
            a = a.Pulito();
            if (!a.Fatto) return a;
            Abito base_ = Guardaroba.DiPartenza(sottoclasse);
            for (Capo c = 0; c <= Guardaroba.Ultimo; c++) if (!p.Ha(c, a[c], sottoclasse)) a = a.Con(c, base_[c]);
            return a;
        }
    }

    /// <summary>Che cosa possiede qualcuno, per sapere cosa può indossare.</summary>
    public sealed class Possesso
    {
        /// <summary>Da soli contro il computer si prova tutto.</summary>
        public static readonly Possesso Tutto = new() { tutto = true };
        /// <summary>Chi gioca senza account, con altre persone, ha i pezzi liberi e quelli di Lava e Ghiaccio.</summary>
        public static readonly Possesso SenzaConto = new() { livello = 1, possedute = Artista.SenzaConto };

        public int livello = 1, possedute;
        /// <summary>I codici dei pezzi comprati e i numeri delle medaglie prese.</summary>
        public ICollection<int> pezzi = Array.Empty<int>(), medaglie = Array.Empty<int>();
        bool tutto;

        public bool Ha(Capo c, int quale, int sottoclasse)
        {
            if (tutto) return true;
            (Origine come, int quanto) = Sblocchi.Di(c, quale, sottoclasse);
            if (come == Origine.Libero || come == Origine.Livello && livello >= quanto || come == Origine.Medaglia && medaglie.Contains(quanto) || pezzi.Contains(Sblocchi.Codice(c, quale, sottoclasse))) return true;
            // I vestiti con cui nasce una sottoclasse sono suoi, e di chi la possiede. Chi la gioca li ha comunque.
            if (Guardaroba.DiPartenza(sottoclasse)[c] == quale) return true;
            for (int s = 0; s < Artista.Quante; s++) if (Artista.Ha(possedute, s) && Guardaroba.DiPartenza(s)[c] == quale && c != Capo.Arma) return true;
            return false;
        }

        /// <summary>Vero se tutto l'abito si può portare anche con altre persone.</summary>
        public bool Tutto_(Abito a, int sottoclasse) => Sblocchi.Lecito(a, sottoclasse, this).Equals(a.Pulito());
    }
}
