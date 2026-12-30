using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>Ciò che deve valere per tutte e 216 le spell, qualunque cosa facciano.</summary>
    public class TutteLeSpellTest
    {
        static IEnumerable<int> Tutte => Schede.TutteLeSpell.Select(s => s.id);
        static readonly Sottoclasse[] Sottoclassi = (Sottoclasse[])System.Enum.GetValues(typeof(Sottoclasse));

        [Test] public void CiSonoDiciottoSottoclassiConDodiciSpell()
        {
            Assert.That(Schede.TutteLeSpell.Count(), Is.EqualTo(216));
            foreach (Sottoclasse s in Sottoclassi)
            {
                var d = Schede.Di(s);
                Assert.That(d.Count(x => x.turno == 1), Is.EqualTo(6), $"{s}: sei di base");
                Assert.That(d.Count(x => x.Ultimate && x.turno == 1), Is.EqualTo(1), $"{s}: un'ultimate di base");
                Assert.That(d.Count(x => x.Ultimate && x.superiore && x.turno == 4), Is.EqualTo(1), $"{s}: un'ultimate superiore");
                Assert.That(d.Any(x => x.genere == Genere.Controllo && x.turno == 1), $"{s}: un controllo di base");
                Assert.That(d.Select(x => x.nome).Distinct().Count(), Is.EqualTo(12), $"{s}: nomi diversi");
                Assert.That(d.Count(x => x.turno == 2) == 2 && d.Count(x => x.turno == 3) == 2 && d.Count(x => x.turno == 4) == 2, $"{s}: due per turno");
            }
        }

        [Test] public void OgniSottoclasseMescolaIstantaneeECastate()
        {
            foreach (Sottoclasse s in Sottoclassi)
            {
                Assert.That(Schede.Di(s).Count(x => x.Castata && !x.Ultimate), Is.InRange(4, 6), $"{s}: spell normali castate");
                Assert.That(Schede.Di(s)[0].Castata, Is.False, $"{s}: l'attacco di base parte subito");
                foreach (Spell x in Schede.Di(s))
                {
                    if (x.Ultimate) Assert.That(x.cast, Is.InRange(x.superiore ? 2f : 1.8f, 2.5f), x.nome);
                    else if (x.Castata) Assert.That(x.cast, Is.InRange(1f, 1.6f), x.nome);
                    if (x.genere == Genere.Difesa && x.turno == 1) Assert.That(x.Castata, Is.False, $"{x.nome}: ciò che salva deve partire subito");
                }
            }
        }

        [Test] public void OgniClasseSaCurarsiOLiberarsi()
        {
            foreach (var classe in Sottoclassi.GroupBy(Schede.ElementoDi))
                Assert.That(classe.Any(s => Schede.Di(s).Any(x => x.sempre || x.descrizione.Contains("vita"))), classe.Key.ToString());
        }

        [Test] public void OgniSpellSiAnnunciaEHaNumeriSensati([ValueSource(nameof(Tutte))] int id)
        {
            Spell s = Schede.Trova(id);
            Assert.That(s.effetto != null && s.descrizione.Length > 10, s.nome);
            if (s.raggioMinaccia > 0f || s.minacciaInLinea > 0f) Assert.That(s.preparazione, Is.GreaterThanOrEqualTo(0.4f), $"{s.nome}: un colpo diretto si annuncia");
            Assert.That(s.ricarica, Is.InRange(5f, 46f), s.nome);
            bool potere = Schede.RisorsaDi(s.sottoclasse) == Risorsa.Potere;
            if (potere) Assert.That(s.costo, Is.EqualTo(s.Ultimate ? 100f : 0f), s.nome);
            else Assert.That(s.costo, Is.InRange(0f, 40f), s.nome);
            Assert.That(s.mira == ModoMira.SuDiSe || s.portata > 0f, $"{s.nome}: serve una portata");
        }

        static float Danno(int id, float distanza, out DuelloFinto d, bool terreno = true)
        {
            Spell s = Schede.Trova(id);
            d = new DuelloFinto(s.sottoclasse, Sottoclasse.Lava, distanza);
            d.b.s.vita = 700f;
            d.Lancia(id);
            // L'avversario sta fermo e non si difende: qui si misura solo la spell.
            for (int i = 0; i < 60 * 9; i++) d.Passo(d.TieniMira());
            return d.dannoAB;
        }

        [Test] public void OgniSpellFunzionaSenzaErrori([ValueSource(nameof(Tutte))] int id)
        {
            foreach (float distanza in new[] { 1.6f, 6f, 12f })
            {
                Danno(id, distanza, out DuelloFinto d);
                foreach (Combattente c in new[] { d.a, d.b })
                {
                    Assert.That(float.IsNaN(c.posizione.x) || float.IsNaN(c.s.vita) || float.IsNaN(c.a.risorsa), Is.False, Schede.Trova(id).nome);
                    Assert.That(c.a.risorsa, Is.InRange(0f, 100f));
                }
                Assert.That(d.arena.Entita.Count, Is.LessThan(40), Schede.Trova(id).nome + " lascia troppe cose in giro");
            }
        }

        [Test] public void LeSpellDaDannoFannoDanno([ValueSource(nameof(Tutte))] int id)
        {
            Spell s = Schede.Trova(id);
            // Queste hanno bisogno di altro per fare male: ghiaccio, stelle, altri colpi, maledizioni.
            if (!s.Offensiva || s.nome is "Costellazione" or "Eco spenta" or "Frammentazione" or "Carica statica" or "Contagio" or "Colosso di fango" or "Notte senza fine") return;
            float migliore = new[] { 1.6f, 3f, 6f, 10f }.Max(x => Danno(id, x, out _));
            float atteso = s.Ultimate ? 90f : s.genere == Genere.Controllo ? 18f : 28f;
            Assert.That(migliore, Is.GreaterThan(atteso), s.nome);
            Assert.That(migliore, Is.LessThan(s.superiore ? 560f : s.Ultimate ? 430f : 160f), s.nome + " fa troppo male a chi sta fermo");
        }

        [Test] public void NessunBloccoTotaleSuperaIlLimite([ValueSource(nameof(Tutte))] int id)
        {
            Spell s = Schede.Trova(id);
            float limite = s.nome == "Inchiodaombra" ? 2.9f : Numeri.BloccoMassimo + 0.1f;
            foreach (float distanza in new[] { 1.6f, 6f })
            {
                var d = new DuelloFinto(s.sottoclasse, Sottoclasse.Lava, distanza);
                d.Lancia(id);
                uint fermo = 0, massimo = 0;
                for (int i = 0; i < 60 * 8; i++)
                {
                    d.Passo(d.TieniMira());
                    fermo = d.b.s.PuoAgire(d.ora) ? 0 : fermo + 1;
                    if (fermo > massimo) massimo = fermo;
                    if (!d.b.Vivo) break;
                }
                Assert.That(Tempo.Secondi(massimo), Is.LessThan(limite), $"{s.nome} da {distanza} metri");
            }
        }

        [Test] public void ChiReagisceInTempoSiSalvaDaiColpiDiretti([ValueSource(nameof(Tutte))] int id)
        {
            Spell s = Schede.Trova(id);
            if (s.raggioMinaccia <= 0f && s.minacciaInLinea <= 0f || s.minacciaSulGhiaccio || !s.Offensiva || s.nome == "Esplosione di cadaveri") return;
            float distanza = Mathf.Min(s.minacciaNelPunto || s.portata > 0f && s.portata < 4f || s.mira == ModoMira.SuDiSe ? 1.6f : 5f, s.portata > 0f ? s.portata * 0.8f : 5f);
            var d = new DuelloFinto(s.sottoclasse, Sottoclasse.Lava, distanza);
            d.Lancia(id);
            for (int i = 0; i < 200 && !(d.b.s.minacciaIstanza != 0 && d.ora >= d.b.s.minacciaApertura); i++) d.Passo(d.TieniMira());
            Assert.That(d.b.s.minacciaIstanza, Is.Not.EqualTo(0u), $"{s.nome} non avvisa");
            uint istanza = d.b.s.minacciaIstanza;
            var c = d.Verso(d.b, d.a);
            c.schiva = true;
            d.Passo(d.TieniMira(), c);
            Assert.That(d.b.a.difesa, Is.EqualTo((int)Difesa.Schivata), s.nome);
            uint fino = d.b.s.minacciaImpatto;
            d.Aspetta(0.6f);
            Assert.That(d.dannoAB, Is.LessThan(26f), $"{s.nome} colpisce anche chi ha schivato");
        }

        [Test] public void DopoOgniSpellSiTornaNormali([ValueSource(nameof(Sottoclassi))] Sottoclasse chi)
        {
            // Dopo ogni match il personaggio deve tornare come nuovo.
            var d = new DuelloFinto(chi, Sottoclasse.Lava, 4f);
            foreach (Spell s in Schede.Di(chi)) { d.Lancia(s.id); d.Aspetta(0.7f); }
            d.arena.Ricomincia();
            Assert.That(d.arena.Entita.Count, Is.EqualTo(0));
            foreach (Combattente c in new[] { d.a, d.b })
            {
                Assert.That(c.s.vita, Is.EqualTo(Numeri.Vita));
                Assert.That(c.s.PuoAgire(d.ora));
                for (int i = 1; i <= Stati.Quanti; i++) Assert.That(c.s.Ha((Stato)i, d.ora), Is.False, $"{chi}: resta {(Stato)i}");
            }
        }
    }
}
