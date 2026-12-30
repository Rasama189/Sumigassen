using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>Un'arena piatta e vuota, per provare le regole senza aprire una scena.</summary>
    public sealed class MondoPiatto : IMondo
    {
        public bool Libero(Vector3 da, Vector3 a) => true;
        public Vector3 Suolo(Vector3 punto) => new Vector3(punto.x, 0f, punto.z);
        public bool Urta(Vector3 da, Vector3 a, out Vector3 punto, out Vector3 normale) { punto = a; normale = default; return false; }
    }

    /// <summary>Due combattenti fermi uno di fronte all'altro, con i comandi decisi dalla prova.</summary>
    public sealed class DuelloFinto
    {
        public readonly Combattimento arena = new(new MondoPiatto()) { tarato = false };
        public readonly Combattente a, b;
        public uint ora = 1000;
        public float dannoAB, dannoBA;

        public DuelloFinto(Sottoclasse sa = Sottoclasse.Lava, Sottoclasse sb = Sottoclasse.Lava, float distanza = 1.6f)
        {
            a = new Combattente(1, sa, Schede.SetIniziale(sa)) { posizione = Vector3.zero, fronte = Vector3.forward, bersaglio = 2 };
            b = new Combattente(2, sb, Schede.SetIniziale(sb)) { posizione = Vector3.forward * distanza, fronte = Vector3.back, bersaglio = 1 };
            arena.Aggiungi(a);
            arena.Aggiungi(b);
            arena.Avanza(ora);
            arena.Danneggiato += (chi, vittima, danno, azione) => { if (vittima == b) dannoAB += danno; else dannoBA += danno; };
        }

        public ComandoCombattimento Verso(Combattente io, Combattente altro)
        {
            Vector3 d = altro.posizione - io.posizione;
            return new ComandoCombattimento { mira = altro.posizione, angolo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg };
        }

        public void Passo(ComandoCombattimento? ca = null, ComandoCombattimento? cb = null)
        {
            // Le corse in avanti spostano davvero chi le fa, altrimenti non arriverebbero mai.
            if (ora < a.s.spintaFino) a.posizione += new Vector3(a.s.spinta.x, 0f, a.s.spinta.z) * Tempo.Istante;
            ora++;
            Azioni.Avanza(ref a.a, a.s, ca ?? Verso(a, b), a.sottoclasse, a.set, ora, a.doti);
            Azioni.Avanza(ref b.a, b.s, cb ?? Verso(b, a), b.sottoclasse, b.set, ora, b.doti);
            arena.Avanza(ora);
        }

        /// <summary>A continua a mirare a B, come chi tiene premuta una spell che si orienta.</summary>
        public ComandoCombattimento TieniMira() => Verso(a, b);

        public void Aspetta(float secondi) { for (uint i = Tempo.Istanti(secondi); i > 0; i--) Passo(); }

        /// <summary>A lancia la spell con questo numero, mettendola al primo posto (o all'ultimo se è un'ultimate).</summary>
        public void Lancia(int id, bool tieni = false)
        {
            Spell spell = Schede.Trova(id);
            int posto = spell.Ultimate ? 7 : 1;
            if (spell.Ultimate) a.set.s7 = id; else a.set.s1 = id;
            a.a.risorsa = 100f;
            a.a.ImpostaPronta(posto, 0);
            var c = Verso(a, b);
            c.spell = posto;
            c.tenuta = posto;
            Passo(c);
            if (!tieni) return;
            c.spell = 0;
            for (uint i = Tempo.Istanti(Spell.CaricaMassima) + 1; i > 0; i--) Passo(c);
        }
    }
}
