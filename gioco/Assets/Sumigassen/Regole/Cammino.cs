using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    /// <summary>L'ultimo potenziamento, prima della finale: se ne prende uno solo.</summary>
    public enum Potenziamento { Nessuno, UltimateSuperiore, SenzaDebolezza, Danno, Vita }

    /// <summary>Un punto da spendere: cosa apre e cosa dà.</summary>
    public sealed class Talento
    {
        public string nome, effetto;
        public Doti doti;
    }

    /// <summary>
    /// Come cresce un personaggio durante il torneo. Un talento prima dei quarti apre una strada e chiude le altre due,
    /// un secondo prima della semifinale continua su quella strada, il potenziamento finale arriva prima della finale.
    /// Chi anticipa l'ultimate superiore ai quarti rinuncia alla spell della semifinale e al potenziamento finale.
    /// </summary>
    [Serializable]
    public struct Cammino : IEquatable<Cammino>
    {
        /// <summary>Le strade: 1 attacco, 2 resistenza, 3 agilità. Zero se non si è ancora scelto.</summary>
        public int strada;
        /// <summary>Il secondo talento della strada, 1 o 2.</summary>
        public int passo;
        public int finale;
        public bool anticipo;

        public Potenziamento Finale => (Potenziamento)finale;

        public int Codice => strada | passo << 2 | finale << 4 | (anticipo ? 1 << 7 : 0);
        public static Cammino Da(int codice) => new() { strada = codice & 3, passo = Math.Min(2, codice >> 2 & 3), finale = Math.Min(4, codice >> 4 & 7), anticipo = (codice >> 7 & 1) != 0 };

        public bool Equals(Cammino o) => Codice == o.Codice;
        public override bool Equals(object o) => o is Cammino c && Equals(c);
        public override int GetHashCode() => Codice;
    }

    /// <summary>Cosa si può scegliere a ogni turno del torneo. Il server lo ricontrolla sempre.</summary>
    [NoAutoStaticsCleanup]
    public static class RegoleTorneo
    {
        public const float SecondiScelta = 60f;
        /// <summary>Quando finisce l'ultimo incontro parte una pausa di un minuto esatto.</summary>
        public const float SecondiPausa = 60f;

        /// <summary>
        /// Quanto è cresciuto un personaggio in quel turno, da 1 a 4. A squadre i turni sono tre: si parte dai quarti con le spell di base,
        /// in semifinale arriva il talento, in finale tutto il resto insieme.
        /// </summary>
        public static int Crescita(int turno, bool squadre) => !squadre ? turno : turno switch { <= 2 => 1, 3 => 2, _ => 4 };

        // (p) Tutti i talenti sono proposte: il documento dice solo che ogni punto apre una strada e ne chiude un'altra.
        public static readonly Talento[] Strade =
        {
            new() { nome = "Mano pesante", effetto = "Le tue spell e i tuoi colpi fanno il 6% di danno in più", doti = new Doti { danno = 0.06f } },
            new() { nome = "Carta doppia", effetto = "Hai il 7% di vita in più", doti = new Doti { vita = 0.07f } },
            new() { nome = "Passo leggero", effetto = "Corri il 10% più veloce", doti = new Doti { passo = 0.1f } }
        };

        public static readonly Talento[][] Passi =
        {
            new[]
            {
                new Talento { nome = "Polso fermo", effetto = "Gli attacchi base fanno il 30% di danno in più", doti = new Doti { base_ = 0.3f } },
                new Talento { nome = "Mente rapida", effetto = "Le spell si ricaricano l'8% più in fretta", doti = new Doti { ricarica = 0.08f } }
            },
            new[]
            {
                new Talento { nome = "Guardia salda", effetto = "Le tue parate lasciano passare il 40% di danno in meno", doti = new Doti { parata = 0.4f } },
                new Talento { nome = "Linfa", effetto = "Le cure che ricevi valgono il 25% in più e subisci il 2% di danno in meno", doti = new Doti { cura = 0.25f, difesa = 0.02f } }
            },
            new[]
            {
                new Talento { nome = "Spirito libero", effetto = "I controlli su di te durano il 20% in meno", doti = new Doti { controllo = 0.2f } },
                new Talento { nome = "Fonte", effetto = "Mana, energia e potere si caricano il 15% più in fretta", doti = new Doti { risorsa = 0.15f } }
            }
        };

        public static readonly Doti DannoFinale = new() { danno = 0.08f }, VitaFinale = new() { vita = 0.1f };

        /// <summary>Quante spell normali si usano: 3, 4, 5, 6. Chi ha anticipato l'ultimate salta quella della semifinale.</summary>
        public static int NormaliConcesse(int turno, Cammino c) => turno switch { <= 1 => 3, 2 => 4, 3 => c.anticipo ? 4 : 5, _ => 6 };

        /// <summary>Una spell si può scegliere se è di base o se il suo turno è arrivato. Chi ha vinto bene vede un turno più in là.</summary>
        public static bool Disponibile(Spell s, int turno, Cammino c, bool vintoBene)
        {
            if (!s.Ultimate) return s.turno <= turno + (vintoBene ? 1 : 0);
            if (!s.superiore) return true;
            return c.anticipo && turno >= 2 || turno >= Tabellone.Turni && c.Finale == Potenziamento.UltimateSuperiore;
        }

        /// <summary>Vero se nel set ci sono solo spell che si hanno già al primo turno.</summary>
        public static bool SoloDiBase(SetSpell set)
        {
            for (int posto = 1; posto <= SetSpell.Posti; posto++) if (Schede.Trova(set[posto]) is { } s && (s.turno > 1 || s.superiore)) return false;
            return true;
        }

        /// <summary>
        /// Vero se si è lasciata almeno una spell del turno prima. Aggiungere quella appena sbloccata, o spostarne una in un altro posto, non è un cambio.
        /// </summary>
        public static bool HaCambiato(SetSpell prima, SetSpell dopo)
        {
            for (int i = 1; i <= SetSpell.Posti; i++)
            {
                bool resta = prima[i] == 0;
                for (int k = 1; k <= SetSpell.Posti && !resta; k++) resta = dopo[k] == prima[i];
                if (!resta) return true;
            }
            return false;
        }

        /// <summary>
        /// Toglie da ciò che arriva da un giocatore quello che non può ancora avere o che vorrebbe cambiare dopo averlo scelto.
        /// Prima è il cammino confermato all'inizio del turno precedente.
        /// </summary>
        public static Cammino Ripulisci(Cammino chiesto, Cammino prima, int turno)
        {
            var c = Cammino.Da(chiesto.Codice);
            if (turno < 2) return default;
            c.anticipo = turno == 2 ? c.anticipo : prima.anticipo;
            if (prima.strada != 0) c.strada = prima.strada;
            if (turno < 3 || c.strada == 0) c.passo = 0;
            else if (prima.passo != 0) c.passo = prima.passo;
            if (turno < Tabellone.Turni || c.anticipo) c.finale = 0;
            return c;
        }

        /// <summary>Se il tempo scade, i punti rimasti si spendono secondo il modo di giocare della sottoclasse.</summary>
        public static Cammino Completa(Cammino c, Sottoclasse s, int turno)
        {
            bool mischia = Schede.DaMischia(s);
            if (turno >= 2 && c.strada == 0) c.strada = mischia ? 2 : 1;
            if (turno >= 3 && c.passo == 0) c.passo = c.strada == 1 ? mischia ? 1 : 2 : c.strada == 2 ? mischia ? 1 : 2 : 2;
            if (turno >= Tabellone.Turni && !c.anticipo && c.finale == 0) c.finale = (int)Potenziamento.Danno; // vale sempre, anche senza cambiare spell
            return c;
        }

        public static Doti DotiDi(Cammino c)
        {
            var d = new Doti();
            if (c.strada != 0)
            {
                Somma(ref d, Strade[c.strada - 1].doti);
                if (c.passo != 0) Somma(ref d, Passi[c.strada - 1][c.passo - 1].doti);
            }
            if (c.Finale == Potenziamento.Danno) Somma(ref d, DannoFinale);
            if (c.Finale == Potenziamento.Vita) Somma(ref d, VitaFinale);
            d.senzaDebolezza = c.Finale == Potenziamento.SenzaDebolezza;
            return d;
        }

        static void Somma(ref Doti a, Doti b)
        {
            a.danno += b.danno; a.vita += b.vita; a.difesa += b.difesa; a.ricarica += b.ricarica; a.passo += b.passo;
            a.risorsa += b.risorsa; a.controllo += b.controllo; a.cura += b.cura; a.base_ += b.base_; a.parata += b.parata;
        }

        /// <summary>
        /// Un set sempre valido per quel turno: tiene ciò che va bene, toglie il resto e riempie i posti con le prime spell disponibili.
        /// </summary>
        public static Scelta Riempi(Scelta chiesta, Sottoclasse chi, int turno, Cammino c, bool vintoBene)
        {
            var buona = new Scelta(chi, default);
            int concesse = NormaliConcesse(turno, c);
            if (chiesta.sottoclasse == chi)
                for (int posto = 1; posto <= Scelta.Normali; posto++)
                {
                    Spell s = Schede.Trova(chiesta.set[posto]);
                    if (s == null || s.sottoclasse != chi || s.Ultimate || buona.QuanteNormali >= concesse || !Disponibile(s, turno, c, vintoBene)) continue;
                    buona = buona.Metti(s.id, posto);
                }
            Spell u = chiesta.sottoclasse == chi ? Schede.Trova(chiesta.set.s7) : null;
            if (u != null && u.sottoclasse == chi && u.Ultimate && Disponibile(u, turno, c, vintoBene)) buona = buona.Commuta(u.id);

            foreach (Spell s in Schede.Di(chi))
                if (!s.Ultimate && buona.QuanteNormali < concesse && buona.PostoDi(s.id) == 0 && Disponibile(s, turno, c, vintoBene)) buona = buona.Commuta(s.id);
            // Senza una scelta si prende la più forte che si ha.
            if (buona.set.s7 == 0)
                foreach (Spell s in Schede.Di(chi)) if (s.Ultimate && Disponibile(s, turno, c, vintoBene)) buona = buona.PostoDi(s.id) == 0 ? buona.Commuta(s.id) : buona;
            return buona;
        }

        /// <summary>Le scelte del computer: a caso, ma sempre dentro le regole.</summary>
        public static (Scelta, Cammino) ACaso(Random caso, Sottoclasse chi, int turno, Cammino prima, bool vintoBene)
        {
            var c = prima;
            if (turno >= 2 && c.strada == 0) c.strada = caso.Next(3) + 1;
            if (turno == 2) c.anticipo = caso.Next(4) == 0;
            if (turno >= 3 && c.passo == 0) c.passo = caso.Next(2) + 1;
            if (turno >= Tabellone.Turni && !c.anticipo) c.finale = caso.Next(4) + 1;
            c = Completa(Ripulisci(c, prima, turno), chi, turno);

            var mazzo = new List<Spell>(Schede.Di(chi));
            var s = new Scelta(chi, default);
            while (mazzo.Count > 0 && s.QuanteNormali < NormaliConcesse(turno, c))
            {
                int quale = caso.Next(mazzo.Count);
                if (!mazzo[quale].Ultimate && Disponibile(mazzo[quale], turno, c, vintoBene)) s = s.Commuta(mazzo[quale].id);
                mazzo.RemoveAt(quale);
            }
            return (Riempi(s, chi, turno, c, vintoBene), c);
        }


        /// <summary>In squadra il computer porta le sue spell da combo, se in quel turno le può già avere.</summary>
        public static Scelta ConLeCombo(Scelta s, int turno, Cammino c, bool vintoBene)
        {
            foreach (Spell x in new[] { TutteLeCombo.Reazione(s.sottoclasse), TutteLeCombo.Infusione(s.sottoclasse) })
            {
                if (x == null || x.Ultimate || s.PostoDi(x.id) != 0 || !Disponibile(x, turno, c, vintoBene)) continue;
                for (int posto = Scelta.Normali; posto >= 1; posto--)
                    if (s.set[posto] != 0 && !TutteLeCombo.DaCombo(Schede.Trova(s.set[posto]))) { s = new Scelta(s.sottoclasse, s.set.Con(posto, x.id)); break; }
            }
            return s;
        }

        /// <summary>Il talento che annulla la debolezza: ogni sottoclasse ha il suo nome e la sua immagine.</summary>
        public static (string nome, string effetto) SenzaDebolezza(Sottoclasse s) => s switch
        {
            Sottoclasse.Lava => ("Crosta di roccia", "L'acqua solidifica muri e pozze invece di spegnerli"),
            Sottoclasse.Plasma => ("Calore estremo", "L'acqua evapora prima di toccarti"),
            Sottoclasse.Cenere => ("Fumo pesante", "La cenere bagnata diventa una nebbia che non si dirada"),
            Sottoclasse.Ghiaccio => ("Ghiaccio antico", "Il vento lo leviga e lo rende più affilato"),
            Sottoclasse.ProfonditaMarine => ("Acque profonde", "Il vento increspa solo la superficie"),
            Sottoclasse.BestieMarine => ("Pelle di squalo", "Le creature fendono il vento senza rallentare"),
            Sottoclasse.Fulmine => ("Corrente profonda", "La roccia non assorbe più la scarica, la conduce"),
            Sottoclasse.LamaDelVento => ("Vento che scava", "Ogni taglio consuma la pietra che incontra"),
            Sottoclasse.Vuoto => ("Crepa d'aria", "Risucchi l'aria nascosta nella roccia e la spacchi"),
            Sottoclasse.Fango => ("Fango vivo", "Il calore lo indurisce in un'armatura invece di seccarlo"),
            Sottoclasse.Modellatore => ("Pietra refrattaria", "Le rocce si arroventano, ma non cedono"),
            Sottoclasse.Ossidiana => ("Nata dal fuoco", "Il calore ripara le crepe del vetro"),
            Sottoclasse.Warlock => ("Morti senza occhi", "I non morti non temono più la luce"),
            Sottoclasse.Maledizioni => ("Colpa antica", "La luce illumina la maledizione, ma non la indebolisce"),
            Sottoclasse.Ombra => ("Ombra lunga", "Più forte è la luce, più nitida è la tua ombra"),
            Sottoclasse.Sacerdote => ("Fede salda", "Attorno a te il buio non attecchisce"),
            Sottoclasse.Prisma => ("Scintilla nascosta", "Ti basta un filo di luce per creare un raggio"),
            _ => ("Stelle nella notte", "Nel buio le tue stelle brillano di più")
        };
    }
}
