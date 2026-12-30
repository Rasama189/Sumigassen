using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>Due contro due, con i comandi decisi dalla prova: a e b sono compagni, c e d gli avversari.</summary>
    public sealed class SquadraFinta
    {
        public readonly Combattimento arena = new(new MondoPiatto()) { tarato = false };
        public readonly Combattente a, b, c, d;
        public uint ora = 1000;
        public readonly List<(Combo combo, bool infusa)> combo = new();
        public readonly Dictionary<Combattente, ComandoCombattimento> comandi = new();

        public SquadraFinta(Sottoclasse sa = Sottoclasse.Lava, Sottoclasse sb = Sottoclasse.Ghiaccio, Sottoclasse sc = Sottoclasse.Fango, Sottoclasse sd = Sottoclasse.Fango, float distanza = 6f)
        {
            a = Nuovo(1, sa, 1, new Vector3(-0.8f, 0f, 0f));
            b = Nuovo(2, sb, 1, new Vector3(0.8f, 0f, 0f));
            c = Nuovo(3, sc, 2, new Vector3(0f, 0f, distanza));
            d = Nuovo(4, sd, 2, new Vector3(9f, 0f, distanza + 4f));
            a.bersaglio = b.bersaglio = 3;
            c.bersaglio = d.bersaglio = 1;
            foreach (var x in new[] { a, b }) { x.fronte = Vector3.forward; }
            arena.ComboFatta += (k, _, _, _, infusa) => combo.Add((k, infusa));
            arena.Avanza(ora);
        }

        Combattente Nuovo(int id, Sottoclasse s, int squadra, Vector3 dove)
        {
            var x = new Combattente(id, s, SetDaCombo(s)) { posizione = dove, squadra = squadra };
            arena.Aggiungi(x);
            return x;
        }

        /// <summary>Il set iniziale, con dentro di sicuro le due spell da combo.</summary>
        public static SetSpell SetDaCombo(Sottoclasse s) => TutteLeCombo.ConLeSue(Schede.SetIniziale(s), s);

        public ComandoCombattimento Verso(Combattente io, Combattente altro)
        {
            Vector3 v = altro.posizione - io.posizione;
            return new ComandoCombattimento { mira = altro.posizione, angolo = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg };
        }

        public void Passo()
        {
            ora++;
            foreach (Combattente x in arena.Combattenti)
            {
                if (ora < x.s.spintaFino && x.squadra == 1) x.posizione += new Vector3(x.s.spinta.x, 0f, x.s.spinta.z) * Tempo.Istante;
                if (!comandi.Remove(x, out ComandoCombattimento comando)) comando = Verso(x, x.squadra == 1 ? c : a);
                Azioni.Avanza(ref x.a, x.s, comando, x.sottoclasse, x.set, ora, x.doti);
            }
            arena.Avanza(ora);
        }

        public void Aspetta(float secondi) { for (uint i = Tempo.Istanti(secondi); i > 0; i--) Passo(); }

        public void Premi(Combattente chi, int posto) { var x = Verso(chi, chi.squadra == 1 ? c : a); x.spell = posto; comandi[chi] = x; }

        public void Lancia(Combattente chi, Spell s)
        {
            chi.a.risorsa = 100f;
            Premi(chi, TutteLeCombo.Posto(chi.set, s.id));
            Passo();
        }

        public void Lava(Vector3 dove) => arena.Cola(a, 103, 7, FormaMateria.Pozza, dove, Vector3.forward, null, 2.5f, 0f, 0f, 0.4f, 0f, 20f, 0f);
    }

    public class SquadreTest
    {
        static readonly Sottoclasse[] Tutte = (Sottoclasse[])System.Enum.GetValues(typeof(Sottoclasse));

        // ---------- squadre ----------

        [Test] public void ICompagniNonSiFannoMale()
        {
            var g = new SquadraFinta();
            Assert.That(g.arena.Nemico(g.a, g.b), Is.False);
            Assert.That(g.arena.Alleato(g.a, g.b));
            Assert.That(g.arena.Nemico(g.a, g.c));
            g.Lava(g.b.posizione);
            g.Aspetta(6f);
            Assert.That(g.b.s.vita, Is.EqualTo(Numeri.Vita), "la lava di un compagno non scotta");
            Assert.That(g.b.s.saldatoFino, Is.EqualTo(0u));
        }

        [Test] public void SenzaSquadreSonoTuttiAvversari()
        {
            var d = new DuelloFinto();
            Assert.That(d.arena.Nemico(d.a, d.b) && !d.arena.Alleato(d.a, d.b) && !d.arena.ASquadre);
        }

        static FineMatch.Posizione P(int id, int squadra, float vita, float danni = 0f, bool caduto = false, bool assente = false) => new() { id = id, squadra = squadra, vita = vita, danni = danni, caduto = caduto, assente = assente };

        [Test] public void SiVinceQuandoLAltraSquadraEFuori()
        {
            Assert.That(FineMatch.DecidiSquadre(new[] { P(1, 1, 0f), P(2, 1, 0.2f), P(3, 2, 0.5f), P(4, 2, 0f) }, false, out _), Is.False, "ne resta uno per parte");
            Assert.That(FineMatch.DecidiSquadre(new[] { P(1, 1, 0f), P(2, 1, 0.2f), P(3, 2, 0f), P(4, 2, 0f) }, false, out var e));
            Assert.That(e.squadra, Is.EqualTo(1));
            Assert.That(e.motivo == Motivo.Vita);
        }

        [Test] public void ATempoScadutoContaLaSommaDellaVita()
        {
            FineMatch.DecidiSquadre(new[] { P(1, 1, 0.9f), P(2, 1, 0f), P(3, 2, 0.5f), P(4, 2, 0.5f) }, true, out var e);
            Assert.That(e.squadra, Is.EqualTo(2));
            Assert.That(e.motivo == Motivo.Tempo);
            FineMatch.DecidiSquadre(new[] { P(1, 1, 0.5f, 100f), P(2, 1, 0.5f, 100f), P(3, 2, 1f, 150f), P(4, 2, 0f, 20f) }, true, out e);
            Assert.That(e.squadra, Is.EqualTo(1), "a pari vita vince chi ha fatto più danni");
        }

        [Test] public void ChiCadeEFuoriMaLaSquadraContinua()
        {
            Assert.That(FineMatch.DecidiSquadre(new[] { P(1, 1, 1f, caduto: true), P(2, 1, 0.2f), P(3, 2, 0.5f) }, false, out _), Is.False);
            Assert.That(FineMatch.DecidiSquadre(new[] { P(1, 1, 1f, caduto: true), P(2, 1, 0f), P(3, 2, 0.5f) }, false, out var e));
            Assert.That(e.squadra == 2 && e.motivo == Motivo.Caduta);
        }

        // ---------- compagni ----------

        [Test] public void LaCuraVaAChiNeHaPiuBisogno()
        {
            var g = new SquadraFinta(Sottoclasse.Sacerdote, Sottoclasse.Lava);
            g.b.s.vita = 300f;
            g.arena.Avanza(++g.ora);
            Spell preghiera = Schede.Di(Sottoclasse.Sacerdote)[2];
            g.a.set.s1 = preghiera.id;
            g.Premi(g.a, 1);
            g.Aspetta(6.5f);
            Assert.That(g.b.s.vita, Is.InRange(335f, 345f));
            Assert.That(g.a.curaCompagni, Is.InRange(35f, 45f));
        }

        [Test] public void ConAltLaCuraRestaASe()
        {
            var g = new SquadraFinta(Sottoclasse.Sacerdote, Sottoclasse.Lava);
            g.a.s.vita = 600f;
            g.b.s.vita = 300f;
            g.a.compagno = -1;
            g.a.set.s1 = Schede.Di(Sottoclasse.Sacerdote)[2].id;
            g.Premi(g.a, 1);
            g.Aspetta(6.5f);
            Assert.That(g.b.s.vita, Is.EqualTo(300f));
            Assert.That(g.a.s.vita, Is.GreaterThan(630f));
        }

        [Test] public void IlCompagnoSceltoPassaAvanti()
        {
            var g = new SquadraFinta(Sottoclasse.ProfonditaMarine, Sottoclasse.Lava);
            g.a.s.vita = 100f;
            g.a.compagno = g.b.id;
            g.a.set.s1 = Schede.Di(Sottoclasse.ProfonditaMarine)[2].id;
            g.Premi(g.a, 1);
            g.Aspetta(0.5f);
            Assert.That(g.b.s.scudo, Is.EqualTo(110f));
            Assert.That(g.a.s.scudo, Is.EqualTo(0f));
        }

        [Test] public void IlLegameDiVitaDivideIDanniConIlCompagno()
        {
            var g = new SquadraFinta(Sottoclasse.Sacerdote, Sottoclasse.Lava);
            g.a.set.s1 = Schede.Di(Sottoclasse.Sacerdote)[8].id;
            g.Premi(g.a, 1);
            g.Aspetta(1.5f);
            Assert.That(g.b.s.Ha(Stato.LegameDiVita, g.ora));
            g.arena.Infliggi(g.c, g.b, 100f, false, 0);
            Assert.That(Numeri.Vita - g.b.s.vita, Is.InRange(55f, 75f));
            Assert.That(Numeri.Vita - g.a.s.vita, Is.InRange(25f, 38f));
        }

        // ---------- stagger ----------

        [Test] public void LoStaggerDiSquadraVuoleSeiPuntiESiSvuota()
        {
            var g = new SquadraFinta();
            for (int i = 0; i < 5; i++) g.arena.ApplicaEffetti(i % 2 == 0 ? g.a : g.b, g.c, new Effetti { danno = 1f }, 101 + i % 2 * 100, (uint)(50 + i), Vector3.forward, false);
            Assert.That(g.c.s.stagger, Is.EqualTo(5));
            g.arena.Infliggi(g.c, g.a, 20f, true, 101);
            Assert.That(g.c.s.stagger, Is.EqualTo(5), "subire un colpo non azzera quello della squadra");
            g.Aspetta(5.1f);
            Assert.That(g.c.s.stagger, Is.InRange(2, 3), "dopo tre secondi cala di uno al secondo");
        }

        // ---------- elenco delle combo ----------

        [Test] public void LeComboSonoCentotrentacinquePiuQuelleDolci()
        {
            var tutte = TutteLeCombo.Elenco.ToList();
            Assert.That(tutte.Count(c => !c.soffice), Is.EqualTo(135));
            Assert.That(tutte.Count(c => c.soffice && c.a != c.b), Is.EqualTo(18));
            Assert.That(tutte.Count(c => c.leggendaria), Is.EqualTo(10));
            Assert.That(tutte.Select(c => c.nome).Distinct().Count(), Is.EqualTo(tutte.Count), "nomi tutti diversi");
            foreach (Combo c in tutte) Assert.That(TutteLeCombo.Di(c.b, c.a) == c && TutteLeCombo.Trova(c.id) == c, c.nome);
        }

        [Test] public void OgniSottoclasseHaLeSueDueSpellDaCombo()
        {
            foreach (Sottoclasse s in Tutte)
            {
                Assert.That(TutteLeCombo.Reazione(s).genere == Genere.Controllo, $"{s}: la reazione è una spell di controllo");
                Assert.That(TutteLeCombo.Reazione(s) != TutteLeCombo.Infusione(s));
                Assert.That(Schede.Valido(SquadraFinta.SetDaCombo(s), s), s.ToString());
            }
        }

        // ---------- reazione ----------

        [Test] public void OgniCoppiaFaLaSuaComboRispondendoAlSegnale([ValueSource(nameof(Tutte))] Sottoclasse prima)
        {
            foreach (Sottoclasse dopo in Tutte)
                foreach (float distanza in new[] { 2.2f, 6f })
                {
                    var g = new SquadraFinta(prima, dopo, distanza: distanza);
                    g.Lancia(g.a, TutteLeCombo.Reazione(prima));
                    for (int i = 0; i < 60 * 4 && g.b.s.comboTipo == 0; i++) { g.b.a.risorsa = 100f; g.Passo(); }
                    // Da lontano non tutte le spell arrivano: lì il segnale fa bene a non comparire.
                    if (g.b.s.comboTipo == 0) { Assert.That(distanza, Is.GreaterThan(3f), $"{prima} e {dopo}: nessun segnale da vicino"); continue; }
                    Assert.That((ComboTipo)g.b.s.comboTipo == ComboTipo.Reazione, $"{prima} e {dopo}");
                    g.Premi(g.b, g.b.s.comboPosto);
                    g.Aspetta(3f);
                    Assert.That(g.combo.Count, Is.EqualTo(1), $"{prima} e {dopo} a {distanza} metri: il segnale c'era ma la combo non è partita");
                    Assert.That(g.combo[0].combo == TutteLeCombo.Di(prima, dopo) && !g.combo[0].infusa);
                    Assert.That(g.a.r.combo == 1 && g.b.r.combo == 1);
                }
        }

        [Test] public void LIngredienteSvanisceDopoDueSecondi()
        {
            var g = new SquadraFinta();
            g.Lancia(g.a, TutteLeCombo.Reazione(Sottoclasse.Lava));
            while (g.c.ingredienti.Count == 0) g.Passo();
            g.Aspetta(2.3f);
            Assert.That(g.b.s.comboTipo, Is.EqualTo(0));
            g.Lancia(g.b, TutteLeCombo.Infusione(Sottoclasse.Ghiaccio));
            g.Aspetta(2.5f);
            Assert.That(g.combo.Count, Is.EqualTo(0));
        }

        [Test] public void LaStessaCoppiaAspettaDodiciSecondi()
        {
            var g = new SquadraFinta();
            void Giro()
            {
                g.a.a.ImpostaPronta(TutteLeCombo.Posto(g.a.set, TutteLeCombo.Reazione(Sottoclasse.Lava).id), 0);
                g.b.a.ImpostaPronta(TutteLeCombo.Posto(g.b.set, TutteLeCombo.Infusione(Sottoclasse.Ghiaccio).id), 0);
                g.c.s.vita = Numeri.Vita;
                g.Lancia(g.a, TutteLeCombo.Reazione(Sottoclasse.Lava));
                g.Aspetta(1.3f);
                g.Lancia(g.b, TutteLeCombo.Infusione(Sottoclasse.Ghiaccio));
                g.Aspetta(1.8f);
            }
            Giro();
            Assert.That(g.combo.Count, Is.EqualTo(1));
            Giro();
            Assert.That(g.combo.Count, Is.EqualTo(1), "troppo presto");
            g.Aspetta(8f);
            Giro();
            Assert.That(g.combo.Count, Is.EqualTo(2));
        }

        [Test] public void IlSegnaleCompareSoloSeSiPuoDavveroFare()
        {
            foreach (string manca in new[] { "nulla", "set", "ricarica", "risorsa", "silenzio", "lontano" })
            {
                var g = new SquadraFinta();
                if (manca == "set") { SetSpell s = Schede.SetAvanzato(Sottoclasse.Ghiaccio); foreach (int id in new[] { 202, 203 }) if (TutteLeCombo.Posto(s, id) is > 0 and int p) s = s.Con(p, 205); g.b.set = s; }
                if (manca == "lontano") g.b.posizione = new Vector3(0f, 0f, -14f);
                g.Lancia(g.a, TutteLeCombo.Reazione(Sottoclasse.Lava));
                while (g.c.ingredienti.Count == 0) g.Passo();
                for (int posto = 1; posto <= 7; posto++) if (manca == "ricarica") g.b.a.ImpostaPronta(posto, g.ora + 600);
                if (manca == "risorsa") g.b.a.risorsa = 3f;
                if (manca == "silenzio") g.b.s.stati[Stato.Silenziato] = g.ora + 600;
                g.Passo();
                // La Lancia di brina arriva a 26 metri: da lontano il segnale c'è ancora.
                bool atteso = manca is "nulla" or "lontano";
                Assert.That(g.b.s.comboTipo != 0, Is.EqualTo(atteso), manca);
                if (atteso) Assert.That(g.b.s.comboBersaglio, Is.EqualTo(g.c.id));
            }
        }

        // ---------- infusione ----------

        static SquadraFinta Infondi(Sottoclasse chi, Sottoclasse con, out bool segnale)
        {
            var g = new SquadraFinta(chi, con, distanza: 2.4f);
            // Chi ha una spell istantanea chiama prima la combo con V.
            g.a.a.risorsa = 100f;
            var v = g.Verso(g.a, g.c); v.chiama = true;
            g.comandi[g.a] = v;
            g.Passo();
            g.Lancia(g.a, TutteLeCombo.Infusione(chi));
            for (int i = 0; i < 40 && g.b.s.comboTipo == 0; i++) { g.b.a.risorsa = 100f; g.Passo(); }
            segnale = g.b.s.comboTipo == (int)ComboTipo.Infusione;
            return g;
        }

        [Test] public void OgniInfusioneFunziona([ValueSource(nameof(Tutte))] Sottoclasse chi)
        {
            foreach (Sottoclasse con in new[] { Sottoclasse.Fulmine, Sottoclasse.Lava, Sottoclasse.Sacerdote, Sottoclasse.Maledizioni })
            {
                var g = Infondi(chi, con, out bool segnale);
                Assert.That(segnale, $"{chi} con {con}: manca il segnale");
                g.Premi(g.b, g.b.s.comboPosto);
                g.Passo();
                Assert.That(g.b.a.infonde && g.b.a.StaCastando(g.ora), $"{chi} con {con}: il compagno deve restare esposto");
                g.Aspetta(3.5f);
                Assert.That(g.combo.Count(x => x.infusa), Is.EqualTo(1), $"{chi} con {con}");
            }
        }

        [Test] public void SeUnoDeiDueVieneFermatoLInfusioneSalta()
        {
            foreach (bool ilPrimo in new[] { true, false })
            {
                var g = Infondi(Sottoclasse.Ghiaccio, Sottoclasse.Lava, out _);
                g.Premi(g.b, g.b.s.comboPosto);
                g.Aspetta(0.2f);
                g.arena.Interrompi(ilPrimo ? g.a : g.b);
                g.Aspetta(3f);
                Assert.That(g.combo.Count, Is.EqualTo(0));
            }
        }

        [Test] public void ChiamandoLaComboAncheUnIstantaneaSiCarica()
        {
            var g = new SquadraFinta();
            var v = g.Verso(g.a, g.c); v.chiama = true;
            g.comandi[g.a] = v;
            g.Passo();
            g.Lancia(g.a, TutteLeCombo.Infusione(Sottoclasse.Lava));
            Assert.That(Tempo.Mancano(g.a.a.impatto, g.ora), Is.InRange(0.9f, 1.01f));
            Assert.That(g.a.a.StaCastando(g.ora));
            var s = new SquadraFinta();
            s.Lancia(s.a, TutteLeCombo.Infusione(Sottoclasse.Lava));
            Assert.That(Tempo.Mancano(s.a.a.impatto, s.ora), Is.LessThan(0.2f), "senza chiamata resta istantanea");
        }

        [Test] public void LInfusioneEPiuForteDellaReazione()
        {
            float Vita(bool infusa)
            {
                SquadraFinta g;
                if (infusa) { g = Infondi(Sottoclasse.Ghiaccio, Sottoclasse.Fulmine, out _); g.Premi(g.b, g.b.s.comboPosto); }
                else { g = new SquadraFinta(Sottoclasse.Ghiaccio, Sottoclasse.Fulmine, distanza: 2.4f); g.Lancia(g.a, TutteLeCombo.Reazione(Sottoclasse.Ghiaccio)); while (g.b.s.comboTipo == 0) g.Passo(); g.Premi(g.b, g.b.s.comboPosto); }
                float combo = 0f;
                g.arena.Danneggiato += (_, _, danno, azione) => { if (azione >= Combattimento.DaCombo) combo += danno; };
                g.Aspetta(3.5f);
                return combo;
            }
            Assert.That(Vita(true), Is.GreaterThan(Vita(false) * 1.2f));
        }
    }
}
