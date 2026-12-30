using System;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// Un avversario comandato dal computer. Vede solo quello che vede un giocatore e reagisce con un ritardo umano.
    /// Serve per allenarsi, per riempire i posti vuoti e per misurare l'equilibrio.
    /// </summary>
    public sealed class Bot
    {
        /// <summary>Quanto è bravo, da 0 a 1: decide quanto spesso si difende e quanto mira bene.</summary>
        public readonly float bravura;

        readonly System.Random caso;
        uint prossimaScelta, minacciaVista, premiDifesaA;
        uint castVisto, premiParataA, mioCast, annullaA;
        float giro = 1f;
        uint cambiaGiro, prendeFiatoFino, prossimoScatto;
        int pericolo;
        uint pericoloDa;
        Vector3 ultimaVista;
        int ingannatoDa;
        uint ingannoFino;

        public Bot(float bravura, int seme)
        {
            this.bravura = bravura;
            caso = new System.Random(seme);
        }

        float Tra(float a, float b) => a + (float)caso.NextDouble() * (b - a);
        bool Capita(float probabilita) => caso.NextDouble() < probabilita;

        /// <summary>Decide cosa fare in questo istante e verso dove muoversi.</summary>
        public ComandoCombattimento Decidi(Combattente io, Combattente altro, uint ora, out Vector3 direzione, out bool scatta)
        {
            bool vede = io.arena == null || io.arena.Vede(io, altro);
            Vector3 meta = DoveCrede(io, altro, vede, ora);
            Vector3 d = meta - io.posizione;
            d.y = 0f;
            float distanza = d.magnitude;
            Vector3 verso = distanza > 0.01f ? d / distanza : Vector3.forward;
            float errore = (1f - bravura) * (vede ? 10f : 28f);

            var c = new ComandoCombattimento
            {
                // Un po' d'anticipo su chi corre, come farebbe una persona.
                mira = meta + (vede ? altro.passo * (Tra(0.2f, 1f) * bravura * distanza * 2.2f) : default),
                angolo = Mathf.Atan2(verso.x, verso.z) * Mathf.Rad2Deg + Tra(-errore, errore)
            };

            direzione = Muoviti(io, verso, distanza, ora);
            scatta = VuoleScattare(io, ref direzione, verso, distanza, ora);
            c.direzione = direzione;
            Difenditi(ref c, io, ora);
            FermaIlCast(ref c, io, ora);
            Fingi(ref c, io, ora);
            if (c.para || c.schiva || !altro.Vivo || ora < prossimaScelta || io.a.azione != 0) return c;

            Attacca(ref c, io, altro, distanza, vede, ora);
            return c;
        }

        // Se l'avversario è nascosto si va dove lo si è visto l'ultima volta. Le copie ogni tanto ingannano.
        Vector3 DoveCrede(Combattente io, Combattente altro, bool vede, uint ora)
        {
            if (vede) ultimaVista = altro.posizione;
            if (io.arena == null) return ultimaVista;
            if (ora >= ingannoFino)
            {
                ingannoFino = ora + Tempo.Istanti(Tra(0.9f, 1.8f));
                ingannatoDa = 0;
                int copie = 0;
                foreach (Entita e in io.arena.Entita)
                    if (e.bestia?.finta == true && e.autore == altro && !e.finita && caso.Next(++copie) == 0) ingannatoDa = e.numero;
                if (copie > 0 && Capita(1f / (copie + 1) + bravura * 0.35f)) ingannatoDa = 0;
            }
            if (ingannatoDa != 0)
                foreach (Entita e in io.arena.Entita) if (e.numero == ingannatoDa && !e.finita) return e.posizione;
            return ultimaVista;
        }

        Vector3 Muoviti(Combattente io, Vector3 verso, float distanza, uint ora)
        {
            // Vicino al bordo si torna verso il centro.
            if (Mathf.Max(Mathf.Abs(io.posizione.x - io.centro.x), Mathf.Abs(io.posizione.z - io.centro.z)) > 11f) return new Vector3(io.centro.x - io.posizione.x, 0f, io.centro.z - io.posizione.z).normalized;
            if (Pericolo(io, ora, out Vector3 via)) return via;
            if (ora >= cambiaGiro) { giro = Capita(0.5f) ? 1f : -1f; cambiaGiro = ora + Tempo.Istanti(Tra(0.8f, 2.2f)); }
            Vector3 lato = Vector3.Cross(Vector3.up, verso) * giro;
            // Dopo uno scambio ci si stacca un momento, come farebbe una persona.
            if (ora < prendeFiatoFino) return (-verso * 0.7f + lato).normalized;

            bool mischia = Schede.DaMischia(io.sottoclasse);
            float ideale = mischia ? 1.8f : 7f;
            // Il mago con poco mana o silenziato si avvicina: gli attacchi base sono gratis.
            if (!mischia && (io.Risorsa == Risorsa.Mana && io.a.risorsa < 20f || io.s.SenzaSpell(ora))) ideale = 1.8f;

            if (distanza > ideale + 0.6f) return (verso + lato * 0.25f).normalized;
            if (distanza < ideale - 1f) return (-verso + lato * 0.5f).normalized;
            return lato * 0.6f;
        }

        // Esce dalle zone che fanno male e dai segni a terra, ma solo dopo il tempo che serve ad accorgersene.
        bool Pericolo(Combattente io, uint ora, out Vector3 via)
        {
            via = default;
            if (io.arena == null) return false;
            foreach (Entita e in io.arena.Entita)
            {
                if (e.autore == io || e.finita || e.Ovunque) continue;
                var genere = (GenereEntita)e.dati.genere;
                bool nuoce = genere == GenereEntita.Segno || genere is GenereEntita.Zona or GenereEntita.Striscia && e.suolo != null && (e.suolo.dannoAlSecondo > 0f || e.suolo.dopoTanto != null) && e.suolo.segue == null;
                if (!nuoce || !e.Contiene(io.posizione, ora, 0.4f)) continue;
                if (pericolo != e.numero) { pericolo = e.numero; pericoloDa = ora + Tempo.Istanti(Tra(0.22f, 0.5f) + (Capita(bravura) ? 0f : 0.7f)); }
                if (ora < pericoloDa) return false;
                via = genere == GenereEntita.Striscia ? Vector3.Cross(Vector3.up, e.verso) * Mathf.Sign(Vector3.Dot(io.posizione - e.posizione, Vector3.Cross(Vector3.up, e.verso))) : io.posizione - e.posizione;
                via.y = 0f;
                via = via.sqrMagnitude > 0.01f ? via.normalized : io.fronte;
                return true;
            }
            return false;
        }

        bool VuoleScattare(Combattente io, ref Vector3 direzione, Vector3 verso, float distanza, uint ora)
        {
            // Fuori dal foglio o quasi: scatta verso il centro, se ci arriva in tempo.
            if (Mathf.Max(Mathf.Abs(io.posizione.x - io.centro.x), Mathf.Abs(io.posizione.z - io.centro.z)) > 14.6f) return true;
            if (ora < prossimoScatto || io.a.azione != 0) return false;
            bool mischia = Schede.DaMischia(io.sottoclasse);
            if (mischia && distanza is > 5f and < 11f && ora >= prendeFiatoFino) direzione = verso;
            else if (!mischia && distanza < 2.6f && io.s.vita < io.VitaMassima * 0.7f)
            {
                direzione = -verso;
                Vector3 dopo = io.posizione + direzione * 5f - io.centro;
                if (Mathf.Max(Mathf.Abs(dopo.x), Mathf.Abs(dopo.z)) > 13f) return false;
            }
            else return false;
            prossimoScatto = ora + Tempo.Istanti(Tra(5f, 8f));
            return true;
        }

        void Difenditi(ref ComandoCombattimento c, Combattente io, uint ora)
        {
            if (io.s.minacciaIstanza == 0) return;
            if (io.s.minacciaIstanza != minacciaVista)
            {
                minacciaVista = io.s.minacciaIstanza;
                bool reagisce = Capita(Mathf.Lerp(0.2f, 0.75f, bravura));
                uint riflessi = Tempo.Istanti(Tra(0.2f, 0.36f));
                premiDifesaA = reagisce ? Math.Max(ora, io.s.minacciaApertura) + riflessi : uint.MaxValue;
            }
            if (ora < premiDifesaA) return;
            premiDifesaA = uint.MaxValue;
            c.schiva = true;
        }

        // La parata si ricarica piano: conviene tenerla per le spell che fanno più paura.
        void FermaIlCast(ref ComandoCombattimento c, Combattente io, uint ora)
        {
            StatoCombattente s = io.s;
            if (s.castIstanza != 0 && s.castIstanza != castVisto)
            {
                castVisto = s.castIstanza;
                premiParataA = 0;
                Spell spell = Schede.Trova(s.castSpell);
                float voglia = Mathf.Lerp(0.25f, 0.6f, bravura) * (spell.Ultimate ? 1.6f : Mathf.Lerp(0.6f, 1.1f, Mathf.InverseLerp(9f, 14f, spell.ricarica)));
                if (ora < io.a.parataPronta || !Capita(voglia)) return;
                float resta = Tempo.Mancano(s.castImpatto, ora), riflessi = Tra(0.25f, 0.45f);
                premiParataA = ora + Tempo.Istanti(resta > riflessi ? Tra(riflessi, resta) : riflessi);
            }
            if (premiParataA == 0 || ora < premiParataA) return;
            // Se l'altro ha appena annullato per finta, il dito è già partito.
            c.para = true;
            premiParataA = 0;
        }

        // Ogni tanto si casta solo per far uscire la parata dell'altro.
        void Fingi(ref ComandoCombattimento c, Combattente io, uint ora)
        {
            if (!io.a.StaCastando(ora)) { annullaA = 0; return; }
            if (io.a.inizio != mioCast)
            {
                mioCast = io.a.inizio;
                annullaA = Capita(0.1f * bravura) ? ora + Tempo.Istanti(Tra(0.35f, 0.8f)) : 0;
            }
            c.annulla = annullaA != 0 && ora >= annullaA;
        }

        void Attacca(ref ComandoCombattimento c, Combattente io, Combattente altro, float distanza, bool vede, uint ora)
        {
            int partenza = caso.Next(SetSpell.Posti);
            for (int i = 0; i < SetSpell.Posti; i++)
            {
                int posto = (partenza + i) % SetSpell.Posti + 1;
                if (Azioni.Impedimento(io.a, io.s, io.set, posto, ora) != null) continue;
                Spell spell = Schede.Trova(io.set[posto]);
                if (!vede && spell.mira == ModoMira.Bersaglio && spell.portata > 4f) continue;
                if (!HaSenso(spell, io, altro, distanza, ora)) continue;
                if (!Capita(0.5f)) continue;
                c.spell = posto;
                prossimaScelta = ora + Tempo.Istanti(Tra(0.8f, 1.8f) * Mathf.Lerp(1.4f, 0.9f, bravura));
                return;
            }

            if (distanza < Numeri.PortataBase + 0.6f && !io.s.Ha(Stato.Esausto, ora) && !io.s.Ha(Stato.Invisibile, ora))
            {
                c.attacca = true;
                if (!Capita(0.3f)) return;
                prendeFiatoFino = ora + Tempo.Istanti(Tra(0.8f, 2f));
                prossimaScelta = prendeFiatoFino;
            }
            else prossimaScelta = ora + Tempo.Istanti(Tra(0.1f, 0.4f));
        }

        static bool HaSenso(Spell s, Combattente io, Combattente altro, float distanza, uint ora)
        {
            if (s.quando != null) return s.quando(io, altro, distanza, ora);
            switch (s.genere)
            {
                case Genere.Difesa: return s.portata > 0f ? distanza > 4f : io.s.vita < io.VitaMassima * 0.8f;
                case Genere.Potenziamento: return distanza < 8f;
            }
            if (s.mira == ModoMira.SuDiSe) return s.raggioMinaccia <= 0f || distanza < s.raggioMinaccia - 0.5f;
            return distanza < s.portata * 0.8f + 0.3f;
        }
    }
}
