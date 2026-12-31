using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>Medaglie, leghe, crediti, penalità e negozio, e la cronaca che riconosce le imprese.</summary>
    public class ProgressiTest
    {
        // ---------- medaglie ----------

        [Test] public void LeMedaglieSonoCinquantaseiComeNelDocumento()
        {
            Assert.That(Medaglie.Tutte.Length, Is.EqualTo(56));
            for (int i = 0; i < 56; i++) Assert.That(Medaglie.Tutte[i].id, Is.EqualTo(i + 1));
            Assert.That(Medaglie.Tutte.Select(m => m.nome).Distinct().Count(), Is.EqualTo(56));
            Assert.That(Medaglie.Tutte.Count(m => m.gruppo == Gruppo.Match), Is.EqualTo(18));
            Assert.That(Medaglie.Tutte.Count(m => m.gruppo == Gruppo.Squadra), Is.EqualTo(12));
            Assert.That(Medaglie.Tutte.Count(m => m.gruppo == Gruppo.Torneo), Is.EqualTo(12));
            Assert.That(Medaglie.Tutte.Count(m => m.livello == Livello.Leggendaria), Is.EqualTo(3));
        }

        [Test] public void OgniMedagliaSiPuoOttenereTranneQuelleDiCioCheNonCE()
        {
            var viste = new HashSet<int>();
            void F(Fatti f) => viste.UnionWith(Medaglie.DelMatch(f));
            F(new Fatti { vinto = true, durata = 20f, vita = 1f, allUltimo = true, fattiCadere = 1, salvatoDalMargine = true, difese = 5, rimandato = true, conUltimate = true, inMischia = true, daLontano = true, spellLanciate = 9, precisione = 90, spellDiverse = 2, colpiDiFila = 10, controcorrente = true });
            F(new Fatti { vinto = true, durata = 100f, vita = 0.05f, subiti = 9f, inchinoPrima = true, inchinoDopo = true, ospite = true, inAria = true, dallAlto = true });
            F(new Fatti { vinto = true, taglia = 3, durata = 100f, vita = 0.5f, subiti = 9f, combo = 6, comboDiverse = 3, conLeggendaria = true, conSoffice = true, salvatoCompagno = true, piuDanniDiTutti = true, rimastoSolo = true, doppietta = true, tripletta = true, purificati = 5 });
            F(new Fatti { vitaAltrui = 0.05f, tempoScaduto = true, durata = 180f });
            F(new Fatti { cadutoDaSolo = true, insieme = true, pari = true });
            viste.UnionWith(Medaglie.DelTorneo(new FattiTorneo { turno = 4, campione = true, primoTorneo = true, uscitoAgliOttaviLaVoltaPrima = true, rivincita = true, sempreSopraMeta = true, senzaDanni = true, soloSpellDiBase = true, cambiatoOgniTurno = true, piuEliminazioni = true, piuCadute = true, piuCombo = true, piuCure = true, piuAssorbiti = true, piuVeloce = true }));
            foreach (Medaglia m in Medaglie.Tutte) Assert.That(viste.Contains(m.id), Is.EqualTo(!m.piuAvanti), m.nome);
        }

        [Test] public void PerUnAbbandonoNienteMedaglie()
        {
            Assert.That(Medaglie.DelMatch(new Fatti { vinto = true, durata = 5f, vita = 1f, abbandonoAltrui = true }), Is.Empty);
            Assert.That(Medaglie.DelMatch(new Fatti { abbandono = true, difese = 9 }), Is.Empty);
        }

        [Test] public void ChiPerdeNonPrendeLeMedaglieDiChiVince()
        {
            var m = Medaglie.DelMatch(new Fatti { durata = 20f, vita = 0f, subiti = 0f, spellDiverse = 1, vitaAltrui = 1f });
            Assert.That(m, Is.Empty);
        }

        // ---------- cronaca ----------

        static Dictionary<Combattente, Fatti> Racconta(DuelloFinto d, Cronaca c, Combattente vince, Motivo motivo = Motivo.Vita) => c.Chiudi(x => x == vince, vince == null, motivo, _ => false);

        static (DuelloFinto, Cronaca) Match(Sottoclasse a = Sottoclasse.Lava, Sottoclasse b = Sottoclasse.Lava, float distanza = 1.6f, Elemento arena = Elemento.Luce)
        {
            var d = new DuelloFinto(a, b, distanza);
            var c = new Cronaca(d.arena, 1, arena);
            c.Comincia(d.ora);
            return (d, c);
        }

        static void Avanti(DuelloFinto d, Cronaca c, float secondi) { for (uint i = Tempo.Istanti(secondi); i > 0; i--) { d.Passo(); c.Istante(d.ora); } }

        [Test] public void IlColpoDecisivoInMischiaELUltimate()
        {
            var (d, c) = Match();
            d.b.s.vita = 5f;
            var x = d.Verso(d.a, d.b); x.attacca = true;
            d.Passo(x);
            Avanti(d, c, 1f);
            Fatti f = Racconta(d, c, d.a)[d.a];
            Assert.That(f.eliminazioni == 1 && f.inMischia && !f.conUltimate && !f.daLontano);
            Assert.That(Medaglie.DelMatch(f), Is.EqualTo(new[] { 1, 2, 3, 4, 12, 13 }));

            (d, c) = Match(distanza: 8f);
            d.b.s.vita = 5f;
            d.Lancia(106);
            Avanti(d, c, 2.5f);
            f = Racconta(d, c, d.a)[d.a];
            Assert.That(f.conUltimate && !f.inMischia);
        }

        [Test] public void DaLontanoDallAltoEControcorrente()
        {
            var (d, c) = Match(Sottoclasse.Fulmine, Sottoclasse.Fango, 22f, Elemento.Terra);
            d.b.s.vita = 5f;
            d.a.posizione += Vector3.up * 3f;
            d.Lancia(711);
            Avanti(d, c, 2.5f);
            Fatti f = Racconta(d, c, d.a)[d.a];
            Assert.That(f.daLontano && f.dallAlto && f.inAria, "dalla lancia del tuono");
            Assert.That(f.controcorrente, "la Terra batte l'Aria");
            Assert.That(f.ospite, "l'arena era del suo elemento");
        }

        [Test] public void CadereDaSoliOPerUnaSpinta()
        {
            var (d, c) = Match(distanza: 4f);
            d.b.posizione = new Vector3(18f, -5f, 0f);
            c.Istante(++d.ora);
            var f = Racconta(d, c, d.a);
            Assert.That(f[d.b].cadutoDaSolo && f[d.a].fattiCadere == 0);

            (d, c) = Match(distanza: 4f);
            d.arena.Infliggi(d.a, d.b, 10f, true, 101);
            Avanti(d, c, 1f);
            d.b.posizione = new Vector3(18f, -5f, 0f);
            c.Istante(++d.ora);
            f = Racconta(d, c, d.a);
            Assert.That(!f[d.b].cadutoDaSolo && f[d.a].fattiCadere == 1);
        }

        [Test] public void UnaVittoriaRegalataNonDaMedaglie()
        {
            var (d, c) = Match(distanza: 4f);
            d.b.posizione = new Vector3(18f, -5f, 0f);
            c.Istante(++d.ora);
            var f = Racconta(d, c, d.a);
            Assert.That(f[d.a].vinto && f[d.a].regalata && Medaglie.DelMatch(f[d.a]).Count == 0);
            Assert.That(Medaglie.DelMatch(f[d.b]), Is.EqualTo(new[] { 53 }));

            // Se prima lo si era ridotto male, la vittoria è meritata.
            (d, c) = Match(distanza: 4f);
            d.arena.Infliggi(d.a, d.b, 260f, true, 101);
            Avanti(d, c, 5f);
            d.b.posizione = new Vector3(18f, -5f, 0f);
            c.Istante(++d.ora);
            f = Racconta(d, c, d.a);
            Assert.That(f[d.b].cadutoDaSolo && !f[d.a].regalata && Medaglie.DelMatch(f[d.a]).Contains(1));
        }

        [Test] public void SalvarsiDalMargine()
        {
            var (d, c) = Match(distanza: 4f);
            d.a.posizione = new Vector3(15.5f, -1f, 0f);
            c.Istante(++d.ora);
            d.a.posizione = new Vector3(12f, 0f, 0f);
            c.Istante(++d.ora);
            Assert.That(Racconta(d, c, d.a)[d.a].salvatoDalMargine);
        }

        [Test] public void LoSpecchioFaIlRitornoAlMittente()
        {
            var (d, c) = Match(Sottoclasse.Prisma, Sottoclasse.Ghiaccio, 6f);
            d.a.s.stati[Stato.Specchio] = d.ora + 600;
            d.b.s.vita = 5f;
            d.b.set.s1 = 203;
            var x = d.Verso(d.b, d.a); x.spell = 1;
            d.Passo(cb: x);
            Avanti(d, c, 3f);
            Assert.That(Racconta(d, c, d.a)[d.a].rimandato);
        }

        [Test] public void InSquadraSiContanoComboECompagni()
        {
            var g = new SquadraFinta(Sottoclasse.Lava, Sottoclasse.Ghiaccio);
            var c = new Cronaca(g.arena, 2, Elemento.Luce);
            c.Comincia(g.ora);
            g.c.s.vita = 30f;
            g.Lancia(g.a, TutteLeCombo.Reazione(Sottoclasse.Lava));
            g.c.s.vita = 90f;
            while (g.b.s.comboTipo == 0) { g.Passo(); c.Istante(g.ora); }
            g.Premi(g.b, g.b.s.comboPosto);
            for (int i = 0; i < 200; i++) { g.Passo(); c.Istante(g.ora); }
            var f = c.Chiudi(x => x.squadra == 1, false, Motivo.Vita, _ => false);
            Assert.That(f[g.a].combo == 1 && f[g.b].combo == 1 && f[g.a].comboDiverse == 1);
            Assert.That(f[g.b].conLeggendaria || f[g.a].conLeggendaria || f[g.b].eliminazioni + f[g.a].eliminazioni > 0, "lo shock termico elimina");
            Assert.That(!f[g.a].compagnoPerso && f[g.d].compagnoPerso);
        }

        [Test] public void GliScudiContanoQuantoHannoPreso()
        {
            var (d, c) = Match(distanza: 4f);
            d.b.s.scudo = 30f;
            d.b.s.scudoFino = d.ora + 6000;
            d.arena.Infliggi(d.a, d.b, 20f, true, 101);
            Avanti(d, c, 0.2f);
            Fatti f = Racconta(d, c, d.a)[d.b];
            Assert.That(f.assorbiti, Is.GreaterThan(10f));
            d.b.Ricomincia();
            Assert.That(Racconta(d, c, d.a)[d.b].assorbiti, Is.Zero);
        }

        [Test] public void SoloDiBaseVuolDireDelPrimoTurno()
        {
            foreach (Sottoclasse s in System.Enum.GetValues(typeof(Sottoclasse)))
            {
                Assert.That(RegoleTorneo.SoloDiBase(RegoleTorneo.Riempi(default, s, 1, default, false).set), s.ToString());
                Assert.That(!RegoleTorneo.SoloDiBase(RegoleTorneo.Riempi(new Scelta(s, Schede.SetIniziale(s)), s, 4, default, false).set), s.ToString());
            }
        }

        [Test] public void AggiungereUnaSpellNonECambiarla()
        {
            SetSpell uno = RegoleTorneo.Riempi(default, Sottoclasse.Lava, 1, default, false).set, due = RegoleTorneo.Riempi(new Scelta(Sottoclasse.Lava, uno), Sottoclasse.Lava, 2, default, false).set;
            Assert.That(!RegoleTorneo.HaCambiato(uno, due), "ha solo aggiunto la quarta");
            Assert.That(!RegoleTorneo.HaCambiato(due, due.Con(1, due[2]).Con(2, due[1])), "le ha solo spostate");
            Assert.That(RegoleTorneo.HaCambiato(due, due.Con(1, 0)));
        }

        [Test] public void LInchinoSiFaAncheAspettandoIlVia()
        {
            var d = new DuelloFinto(distanza: 6f);
            d.a.s.scopertoFino = d.ora + 100;
            var x = d.Verso(d.a, d.b); x.inchina = true;
            d.Passo(x);
            Assert.That(Tempo.Mancano(d.a.a.inchinoFino, d.ora), Is.InRange(1.2f, 1.31f));
        }

        // ---------- leghe ----------

        [Test] public void LeLegheHannoTreDivisioniTranneLUltima()
        {
            Assert.That(Leghe.Nome(0), Is.EqualTo("Scarabocchio III"));
            Assert.That(Leghe.Nome(299), Is.EqualTo("Scarabocchio I"));
            Assert.That(Leghe.Nome(300), Is.EqualTo("Schizzo III"));
            Assert.That(Leghe.Nome(1799), Is.EqualTo("Colore I"));
            Assert.That(Leghe.Nome(1845), Is.EqualTo("Capolavoro, 45 punti"));
            Assert.That(Enumerable.Range(0, Leghe.Quante).Select(Leghe.NomeLega).Distinct().Count(), Is.EqualTo(7));
        }

        [Test] public void IPuntiSonoQuelliDelDocumentoETraComputerValgonoMeno()
        {
            Assert.That(new[] { Leghe.Punti(1, false, 16), Leghe.Punti(2, false, 16), Leghe.Punti(3, false, 16), Leghe.Punti(4, false, 16), Leghe.Punti(4, true, 16) }, Is.EqualTo(new[] { -20, 5, 20, 35, 60 }));
            Assert.That(Leghe.Punti(4, true, 1), Is.EqualTo(15));
            Assert.That(Leghe.Punti(1, false, 1), Is.EqualTo(-20), "perdere costa uguale");
        }

        [Test] public void ChiEAppenaSalitoNonScendeSubito()
        {
            var (punti, cuscino) = Leghe.Applica(290, 0, 20);
            Assert.That(punti == 310 && cuscino == Leghe.Cuscinetto);
            (punti, cuscino) = Leghe.Applica(punti, cuscino, -20);
            Assert.That(punti == 300 && cuscino == 2, "resta sul gradino");
            (punti, cuscino) = Leghe.Applica(punti, cuscino, -20);
            (punti, cuscino) = Leghe.Applica(punti, cuscino, -20);
            Assert.That(punti == 300 && cuscino == 0);
            (punti, cuscino) = Leghe.Applica(punti, cuscino, -20);
            Assert.That(punti, Is.EqualTo(280));
            Assert.That(Leghe.Applica(5, 0, -20).punti, Is.EqualTo(0));
        }

        [Test] public void IPiazzamentiNonFannoPartireTuttiDalFondo()
        {
            Assert.That(Leghe.Partenza(-100), Is.EqualTo(0));
            Assert.That(Leghe.Partenza(300), Is.EqualTo(900));
            Assert.That(Leghe.Partenza(100), Is.InRange(300, 600));
        }

        [Test] public void LaCodaNonMescolaLegheLontane()
        {
            Assert.That(Leghe.Insieme(2, 2, 0) && !Leghe.Insieme(2, 3, 10) && Leghe.Insieme(2, 3, 40) && !Leghe.Insieme(2, 4, 9999));
            Assert.That(Leghe.Bravura(1000, 1000, 4, true), Is.GreaterThan(1000));
            Assert.That(Leghe.Bravura(1000, 1000, 1, false), Is.LessThan(1000));
            Assert.That(Leghe.Bravura(1000, 1400, 4, true) - 1000, Is.GreaterThan(Leghe.Bravura(1400, 1000, 4, true) - 1400), "battere i più forti vale di più");
        }

        [Test] public void LaPenalitaCresce()
        {
            var t = Enumerable.Range(0, 7).Select(Penalita.Attesa).ToList();
            Assert.That(t[0] == TimeSpan.Zero && t[1].TotalMinutes == 10 && t[2].TotalMinutes == 30 && t[3].TotalDays == 1 && t[4].TotalDays == 2 && t[6].TotalDays == 2);
        }

        // ---------- crediti e negozio ----------

        [Test] public void ICreditiNonDipendonoTroppoDalPiazzamento()
        {
            Assert.That(Premi.Torneo(1, false), Is.GreaterThan(0));
            Assert.That(Premi.Torneo(4, true) / (float)Premi.Torneo(1, false), Is.LessThan(5f));
            Assert.That(Premi.Medaglie(new[] { 1, 2, 3 }), Is.EqualTo(15 + 40 + 5));
            Assert.That(Premi.Amichevole(100, 0) == 50 && Premi.Amichevole(100, 180) == 20 && Premi.Amichevole(100, 500) == 0);
        }

        [Test] public void IlNegozioHaTuttoInOrdine()
        {
            foreach (Posto p in Enum.GetValues(typeof(Posto)))
            {
                Assert.That(Negozio.DiBase(p), Is.Not.Null, $"{p}: serve qualcosa di gratis per cominciare");
                Assert.That(Negozio.Tutti.Count(a => a.posto == p), Is.GreaterThan(3));
            }
            Assert.That(Negozio.Tutti.Select(a => a.nome).Distinct().Count(), Is.EqualTo(Negozio.Tutti.Length));
            Assert.That(Negozio.Suo(100, null) && !Negozio.Suo(101, null) && Negozio.Suo(101, new[] { 101 }) && !Negozio.Suo(9999, new[] { 9999 }));
        }
    }
}
