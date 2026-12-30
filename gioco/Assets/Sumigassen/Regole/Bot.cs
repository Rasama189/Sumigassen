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
        bool difendeConSchivata;
        float giro = 1f;
        uint cambiaGiro, prendeFiatoFino;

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
            Vector3 d = altro.posizione - io.posizione;
            d.y = 0f;
            float distanza = d.magnitude;
            Vector3 verso = distanza > 0.01f ? d / distanza : Vector3.forward;
            float errore = (1f - bravura) * 10f;

            var c = new ComandoCombattimento
            {
                mira = altro.posizione,
                angolo = Mathf.Atan2(verso.x, verso.z) * Mathf.Rad2Deg + Tra(-errore, errore),
                tenuta = io.a.azione > 0 && io.a.impatto == 0 ? io.a.posto : 0
            };

            direzione = Muoviti(io, verso, distanza, ora);
            // Fuori dal foglio o quasi: scatta verso il centro, se ci arriva in tempo.
            scatta = Mathf.Max(Mathf.Abs(io.posizione.x - io.centro.x), Mathf.Abs(io.posizione.z - io.centro.z)) > 14.8f;
            c.direzione = direzione;
            Difenditi(ref c, io, ora);
            if (c.para || c.schiva || !altro.Vivo || ora < prossimaScelta || io.a.azione != 0) return c;

            Attacca(ref c, io, altro, distanza, ora);
            return c;
        }

        Vector3 Muoviti(Combattente io, Vector3 verso, float distanza, uint ora)
        {
            // Vicino al bordo si torna verso il centro.
            if (Mathf.Max(Mathf.Abs(io.posizione.x - io.centro.x), Mathf.Abs(io.posizione.z - io.centro.z)) > 10.5f) return new Vector3(io.centro.x - io.posizione.x, 0f, io.centro.z - io.posizione.z).normalized;
            if (ora >= cambiaGiro) { giro = Capita(0.5f) ? 1f : -1f; cambiaGiro = ora + Tempo.Istanti(Tra(0.8f, 2.2f)); }
            Vector3 lato = Vector3.Cross(Vector3.up, verso) * giro;
            // Dopo uno scambio ci si stacca un momento, come farebbe una persona.
            if (ora < prendeFiatoFino) return (-verso * 0.7f + lato).normalized;

            bool mischia = Schede.DaMischia(io.sottoclasse);
            float ideale = mischia ? 1.8f : 7f;
            // Il mago con poco mana si avvicina: gli attacchi base sono gratis.
            if (!mischia && io.Risorsa == Risorsa.Mana && io.a.risorsa < 20f || io.s.SenzaSpell(ora)) ideale = 1.8f;

            if (distanza > ideale + 0.6f) return (verso + lato * 0.25f).normalized;
            if (distanza < ideale - 1f) return (-verso + lato * 0.5f).normalized;
            return lato * 0.6f;
        }

        void Difenditi(ref ComandoCombattimento c, Combattente io, uint ora)
        {
            if (io.s.minacciaIstanza == 0) return;
            if (io.s.minacciaIstanza != minacciaVista)
            {
                minacciaVista = io.s.minacciaIstanza;
                bool reagisce = Capita(Mathf.Lerp(0.2f, 0.75f, bravura));
                difendeConSchivata = ora >= io.a.schivataPronta && Capita(0.45f);
                uint riflessi = Tempo.Istanti(Tra(0.2f, 0.36f));
                premiDifesaA = reagisce ? Math.Max(ora, io.s.minacciaApertura) + riflessi : uint.MaxValue;
            }
            if (ora < premiDifesaA) return;
            premiDifesaA = uint.MaxValue;
            c.schiva = difendeConSchivata;
            c.para = !difendeConSchivata;
        }

        void Attacca(ref ComandoCombattimento c, Combattente io, Combattente altro, float distanza, uint ora)
        {
            int partenza = caso.Next(SetSpell.Posti);
            for (int i = 0; i < SetSpell.Posti; i++)
            {
                int posto = (partenza + i) % SetSpell.Posti + 1;
                if (Azioni.Impedimento(io.a, io.set, posto, ora) != null) continue;
                if (!HaSenso(Schede.Trova(io.set[posto]), io, altro, distanza, ora)) continue;
                if (!Capita(0.5f)) continue;
                c.spell = posto;
                c.tenuta = posto;
                prossimaScelta = ora + Tempo.Istanti(Tra(0.8f, 1.8f) * Mathf.Lerp(1.4f, 0.9f, bravura));
                return;
            }

            if (distanza < Numeri.PortataBase + 0.6f)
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
            switch (s.genere)
            {
                case Genere.Difesa: return s.portata > 0f ? distanza > 4f : io.s.vita < Numeri.Vita * 0.8f;
                case Genere.Potenziamento: return distanza < 8f;
            }
            if (s.mira == ModoMira.SuDiSe) return s.raggioMinaccia <= 0f || distanza < s.raggioMinaccia - 0.5f;
            return distanza < s.portata * 0.8f + 0.3f;
        }
    }
}
