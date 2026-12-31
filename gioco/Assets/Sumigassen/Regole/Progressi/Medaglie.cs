using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Sumi.Regole
{
    public enum Livello { Bronzo, Argento, Oro, Leggendaria }
    public enum Gruppo { Match, Squadra, Arena, Torneo, Sconfitta, Segreta }

    public sealed class Medaglia
    {
        public readonly int id;
        public readonly string nome, come;
        public readonly Livello livello;
        public readonly Gruppo gruppo;
        /// <summary>Riguarda qualcosa che nel gioco ancora non c'è: spell ambientali, tracce, boss, tornei a squadre.</summary>
        public readonly bool piuAvanti;

        public Medaglia(int id, string nome, string come, Livello livello, Gruppo gruppo, bool piuAvanti = false)
        {
            this.id = id;
            this.nome = nome;
            this.come = come;
            this.livello = livello;
            this.gruppo = gruppo;
            this.piuAvanti = piuAvanti;
        }
    }

    /// <summary>Quello che un giocatore ha fatto in un match, detto in modo che si possano assegnare le medaglie.</summary>
    public sealed class Fatti
    {
        public bool vinto, pari, abbandono, abbandonoAltrui;
        /// <summary>Ha vinto senza quasi combattere, perché gli avversari si sono buttati giù da soli.</summary>
        public bool regalata;
        /// <summary>1 nel duello, 2 o 3 in squadra.</summary>
        public int taglia = 1;
        public float durata;
        /// <summary>Vita rimasta, da 0 a 1; quella dell'avversario più in salute alla fine.</summary>
        public float vita, vitaAltrui;
        public bool tempoScaduto;

        public float subiti, assorbiti, cure;
        public int ultimate, spellLanciate, spellDiverse, precisione, difese, colpiDiFila;
        /// <summary>L'elemento di un avversario battuto è forte contro il proprio; l'arena è del suo elemento.</summary>
        public bool controcorrente, ospite;

        // Le eliminazioni.
        public int eliminazioni, fattiCadere;
        public bool conUltimate, inMischia, daLontano, inAria, dallAlto, rimandato, allUltimo, conLeggendaria, conSoffice, doppietta, tripletta;

        public bool salvatoDalMargine, cadutoDaSolo, insieme, inchinoPrima, inchinoDopo;

        // In squadra.
        public int combo, comboDiverse, purificati;
        public bool salvatoCompagno, piuDanniDiTutti, rimastoSolo, compagnoPerso;
    }

    /// <summary>Com'è andato un torneo intero a un giocatore, e i migliori di ogni conto.</summary>
    public sealed class FattiTorneo
    {
        /// <summary>L'ultimo turno giocato, da 1 a 4.</summary>
        public int turno;
        public bool campione, primoTorneo, uscitoAgliOttaviLaVoltaPrima, rivincita;
        public bool sempreSopraMeta, senzaDanni, soloSpellDiBase, cambiatoOgniTurno;
        public bool piuEliminazioni, piuCadute, piuCombo, piuCure, piuAssorbiti, piuVeloce;
        public bool Finalista => turno >= 4;
    }

    /// <summary>Le 56 medaglie del documento di design e chi le merita. Le usano il server del gioco, il servizio account e l'album.</summary>
    [NoAutoStaticsCleanup]
    public static class Medaglie
    {
        public static readonly Medaglia[] Tutte =
        {
            new(1, "Lampo", "Vincere entro 60 secondi", Livello.Argento, Gruppo.Match),
            new(2, "Fulmine a ciel sereno", "Vincere entro 30 secondi", Livello.Oro, Gruppo.Match),
            new(3, "Intoccabile", "Vincere con almeno il 70% di vita", Livello.Bronzo, Gruppo.Match),
            new(4, "Incolume", "Vincere senza subire nessun danno", Livello.Oro, Gruppo.Match),
            new(5, "Rimonta", "Vincere con meno del 10% di vita", Livello.Argento, Gruppo.Match),
            new(6, "Ultimo respiro", "Eliminare l'avversario negli ultimi 5 secondi", Livello.Argento, Gruppo.Match),
            new(7, "Fuori dal foglio", "Far cadere un avversario dall'arena", Livello.Bronzo, Gruppo.Match),
            new(8, "Sul margine", "Salvarsi da una caduta e poi vincere", Livello.Argento, Gruppo.Match),
            new(9, "Riflessi pronti", "Schivare, parare o annullare cinque spell", Livello.Bronzo, Gruppo.Match),
            new(10, "Ritorno al mittente", "Eliminare l'avversario con la sua stessa spell", Livello.Oro, Gruppo.Match),
            new(11, "Gran finale", "Eliminare l'avversario con l'ultimate", Livello.Bronzo, Gruppo.Match),
            new(12, "Mano ferma", "Vincere senza usare l'ultimate", Livello.Argento, Gruppo.Match),
            new(13, "A mani nude", "Dare il colpo decisivo in mischia", Livello.Bronzo, Gruppo.Match),
            new(14, "Cecchino", "Dare il colpo decisivo da un lato all'altro dell'arena", Livello.Argento, Gruppo.Match),
            new(15, "Precisione", "Mandare a segno almeno l'80% delle spell", Livello.Argento, Gruppo.Match),
            new(16, "Minimalista", "Vincere usando solo due spell", Livello.Oro, Gruppo.Match),
            new(17, "Nessuna tregua", "Colpire dieci volte di fila senza subire colpi", Livello.Argento, Gruppo.Match),
            new(18, "Controcorrente", "Battere l'elemento che è forte contro il tuo", Livello.Argento, Gruppo.Match),
            new(19, "Sintonia", "Completare tre combo in un match", Livello.Bronzo, Gruppo.Squadra),
            new(20, "Una mente sola", "Completare sei combo in un match", Livello.Oro, Gruppo.Squadra),
            new(21, "Alchimisti", "Completare tre combo diverse in un match 3v3", Livello.Argento, Gruppo.Squadra),
            new(22, "Momento leggendario", "Eliminare un avversario con una combo leggendaria", Livello.Oro, Gruppo.Squadra),
            new(23, "Angelo custode", "Salvare un compagno con meno del 20% di vita", Livello.Argento, Gruppo.Squadra),
            new(24, "Scudo umano", "Subire più danni di tutti i compagni e vincere", Livello.Bronzo, Gruppo.Squadra),
            new(25, "Uno contro tutti", "Vincere dopo essere rimasto solo", Livello.Oro, Gruppo.Squadra),
            new(26, "Tutti in piedi", "Vincere senza perdere nessun compagno", Livello.Bronzo, Gruppo.Squadra),
            new(27, "Doppietta", "Eliminare due avversari in 5 secondi", Livello.Argento, Gruppo.Squadra),
            new(28, "Tripletta", "Eliminare tre avversari in 10 secondi", Livello.Oro, Gruppo.Squadra),
            new(29, "Pronto soccorso", "Togliere cinque effetti negativi ai compagni", Livello.Bronzo, Gruppo.Squadra),
            new(30, "Stessa famiglia", "Eliminare un avversario grazie a una soft combo", Livello.Bronzo, Gruppo.Squadra),
            new(31, "Padrone di casa", "Vincere un match usando la spell ambientale", Livello.Argento, Gruppo.Arena, piuAvanti: true),
            new(32, "Ospite sgradito", "Battere un avversario nell'arena del suo elemento", Livello.Argento, Gruppo.Arena),
            new(33, "Acrobata", "Eliminare un avversario mentre sei in aria", Livello.Argento, Gruppo.Arena),
            new(34, "Dall'alto in basso", "Eliminare un avversario da un punto più alto", Livello.Bronzo, Gruppo.Arena),
            new(35, "Cacciatore di schizzi", "Trovare una traccia del ragazzino", Livello.Argento, Gruppo.Arena, piuAvanti: true),
            new(36, "Campione", "Vincere il torneo", Livello.Oro, Gruppo.Torneo),
            new(37, "Finalista", "Arrivare in finale", Livello.Argento, Gruppo.Torneo),
            new(38, "Mietitore", "Fare più eliminazioni di tutti nel torneo", Livello.Oro, Gruppo.Torneo),
            new(39, "Inarrestabile", "Vincere il torneo chiudendo ogni match sopra il 50% di vita", Livello.Oro, Gruppo.Torneo),
            new(40, "Senza macchia", "Vincere il torneo senza subire nessun danno", Livello.Leggendaria, Gruppo.Torneo),
            new(41, "Fedele alla matita", "Vincere il torneo usando solo spell di base", Livello.Leggendaria, Gruppo.Torneo),
            new(42, "Velocista", "Avere il tempo totale più basso tra chi arriva in finale", Livello.Oro, Gruppo.Torneo),
            new(43, "Re del bordo", "Far cadere più avversari di tutti", Livello.Argento, Gruppo.Torneo),
            new(44, "Regista", "Completare più combo di tutti", Livello.Argento, Gruppo.Torneo),
            new(45, "Mani che curano", "Curare più di tutti", Livello.Argento, Gruppo.Torneo),
            new(46, "Muro", "Assorbire più danni di tutti", Livello.Argento, Gruppo.Torneo),
            new(47, "Trasformista", "Cambiare almeno una spell a ogni turno e arrivare in finale", Livello.Argento, Gruppo.Torneo),
            new(48, "A testa alta", "Perdere lasciando l'avversario con meno del 10% di vita", Livello.Bronzo, Gruppo.Sconfitta),
            new(49, "Fino alla fine", "Resistere fino allo scadere del tempo", Livello.Bronzo, Gruppo.Sconfitta),
            new(50, "Prima pagina", "Completare il primo torneo", Livello.Bronzo, Gruppo.Sconfitta),
            new(51, "Di nuovo in piedi", "Rientrare in un torneo dopo essere usciti agli ottavi", Livello.Bronzo, Gruppo.Sconfitta),
            new(52, "Rivincita", "Battere chi ti aveva eliminato nel torneo precedente", Livello.Argento, Gruppo.Sconfitta),
            new(53, "Sbavatura", "Cadere dall'arena da solo", Livello.Bronzo, Gruppo.Segreta),
            new(54, "Doppio addio", "Eliminarsi a vicenda nello stesso istante", Livello.Argento, Gruppo.Segreta),
            new(55, "Firma d'autore", "Inchinarsi all'avversario prima e dopo un match vinto", Livello.Bronzo, Gruppo.Segreta),
            new(56, "Il ragazzino nel foglio", "Sconfiggere il boss nell'evento speciale", Livello.Leggendaria, Gruppo.Segreta, piuAvanti: true),
        };

        public static Medaglia Trova(int id) => id >= 1 && id <= Tutte.Length ? Tutte[id - 1] : null;

        /// <summary>Le medaglie di un match. Chi vince perché l'altro se n'è andato non ne riceve, e una vittoria regalata non è un'impresa.</summary>
        public static List<int> DelMatch(Fatti f)
        {
            var m = new List<int>();
            if (f.abbandono || f.abbandonoAltrui) return m;
            void Se(bool si, int id) { if (si) m.Add(id); }
            bool v = f.vinto && !f.regalata, squadra = f.taglia > 1;

            Se(v && f.durata <= 60f, 1);
            Se(v && f.durata <= 30f, 2);
            Se(v && f.vita >= 0.7f, 3);
            Se(v && f.subiti <= 0.01f, 4);
            Se(v && f.vita < 0.1f && f.vita > 0f, 5);
            Se(f.allUltimo, 6);
            Se(f.fattiCadere > 0, 7);
            Se(v && f.salvatoDalMargine, 8);
            Se(f.difese >= 5, 9);
            Se(f.rimandato, 10);
            Se(f.conUltimate, 11);
            Se(v && f.ultimate == 0, 12);
            Se(f.inMischia, 13);
            Se(f.daLontano, 14);
            Se(f.spellLanciate >= 5 && f.precisione >= 80, 15);
            Se(v && f.spellDiverse is 1 or 2, 16);
            Se(f.colpiDiFila >= 10, 17);
            Se(v && f.controcorrente, 18);

            Se(squadra && f.combo >= 3, 19);
            Se(squadra && f.combo >= 6, 20);
            Se(f.taglia == 3 && f.comboDiverse >= 3, 21);
            Se(f.conLeggendaria, 22);
            Se(squadra && f.salvatoCompagno, 23);
            Se(squadra && v && f.piuDanniDiTutti, 24);
            Se(squadra && v && f.rimastoSolo, 25);
            Se(squadra && v && !f.compagnoPerso, 26);
            Se(f.doppietta, 27);
            Se(f.tripletta, 28);
            Se(squadra && f.purificati >= 5, 29);
            Se(f.conSoffice, 30);

            Se(v && f.ospite, 32);
            Se(f.inAria, 33);
            Se(f.dallAlto, 34);

            Se(!f.vinto && !f.pari && f.vitaAltrui is > 0f and < 0.1f, 48);
            Se(f.tempoScaduto, 49);
            Se(f.cadutoDaSolo, 53);
            Se(f.insieme, 54);
            Se(v && f.inchinoPrima && f.inchinoDopo, 55);
            return m;
        }

        public static List<int> DelTorneo(FattiTorneo t)
        {
            var m = new List<int>();
            void Se(bool si, int id) { if (si) m.Add(id); }
            Se(t.campione, 36);
            Se(t.Finalista, 37);
            Se(t.piuEliminazioni, 38);
            Se(t.campione && t.sempreSopraMeta, 39);
            Se(t.campione && t.senzaDanni, 40);
            Se(t.campione && t.soloSpellDiBase, 41);
            Se(t.Finalista && t.piuVeloce, 42);
            Se(t.piuCadute, 43);
            Se(t.piuCombo, 44);
            Se(t.piuCure, 45);
            Se(t.piuAssorbiti, 46);
            Se(t.Finalista && t.cambiatoOgniTurno, 47);
            Se(t.primoTorneo, 50);
            Se(t.uscitoAgliOttaviLaVoltaPrima, 51);
            Se(t.rivincita, 52);
            return m;
        }

        /// <summary>Vincere bene: una medaglia d'oro o due d'argento nello stesso match.</summary>
        public static bool VintoBene(IEnumerable<int> medaglie)
        {
            int argenti = 0;
            foreach (int id in medaglie)
            {
                Livello l = Trova(id).livello;
                if (l >= Livello.Oro) return true;
                if (l == Livello.Argento) argenti++;
            }
            return argenti >= 2;
        }
    }
}
