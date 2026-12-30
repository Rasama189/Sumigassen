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
        // Come si passa un ostacolo: girandoci attorno, saltandolo o rompendolo.
        float devia;
        uint guardaA, saltoPronto, presaFino, controllaA;
        Vector3 salita, postoPrima;
        bool incastrato;

        Combattente mirato;
        uint cambiaMira, segnaleVisto, rispondiA;

        /// <summary>
        /// Contro più avversari ne segue uno per qualche secondo: di solito il più vicino, o quello più malconcio.
        /// </summary>
        public Combattente Scegli(Combattente io, System.Collections.Generic.IReadOnlyList<Combattente> tutti, Func<Combattente, Combattente, bool> nemico, uint ora)
        {
            if (mirato != null && mirato.Vivo && nemico(io, mirato) && ora < cambiaMira) return mirato;
            Combattente migliore = null;
            float punti = float.MaxValue;
            foreach (Combattente v in tutti)
            {
                if (!nemico(io, v)) continue;
                float p = Vector3.Distance(v.posizione, io.posizione) + v.s.vita / v.VitaMassima * 5f + Tra(0f, 3f);
                if (p < punti) { punti = p; migliore = v; }
            }
            cambiaMira = ora + Tempo.Istanti(Tra(3f, 6f));
            return mirato = migliore;
        }

        // Il segnale oro si coglie quasi sempre se si è bravi, dopo il tempo di accorgersene.
        bool RispondiAlSegnale(ref ComandoCombattimento c, Combattente io, uint ora)
        {
            StatoCombattente s = io.s;
            if (s.comboTipo == 0 || io.arena == null) return false;
            uint chi = (uint)(s.comboBersaglio * 8 + s.comboTipo);
            if (segnaleVisto != chi || ora > rispondiA + 120)
            {
                segnaleVisto = chi;
                rispondiA = Capita(Mathf.Lerp(0.35f, 0.95f, bravura)) ? ora + Tempo.Istanti(Tra(0.2f, 0.5f)) : uint.MaxValue - 200;
            }
            if (ora < rispondiA) return false;
            segnaleVisto = 0;
            c.spell = s.comboPosto;
            foreach (Combattente v in io.arena.Combattenti) if (v.id == s.comboBersaglio) c.mira = v.posizione;
            return true;
        }

        /// <summary>In questo istante salta.</summary>
        public bool Salta { get; private set; }
        /// <summary>Si tiene alla parete per salire.</summary>
        public bool Aggrappato { get; private set; }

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

            direzione = Aggira(io, altro, Muoviti(io, verso, distanza, ora), ora);
            scatta = VuoleScattare(io, ref direzione, verso, distanza, ora);
            c.direzione = direzione;
            Difenditi(ref c, io, ora);
            FermaIlCast(ref c, io, ora);
            Fingi(ref c, io, ora);
            if (c.para || c.schiva || !altro.Vivo || io.a.azione != 0) return c;
            if (RispondiAlSegnale(ref c, io, ora)) return c;
            if (incastrato && RompiLaRoccia(ref c, io, direzione)) return c;
            if (ora < prossimaScelta) return c;

            Attacca(ref c, io, altro, distanza, vede, ora);
            return c;
        }

        // ---------- ostacoli ----------

        // Guarda dove mette i piedi: aggira la roccia e la lava calda, salta ciò che non può aggirare.
        Vector3 Aggira(Combattente io, Combattente altro, Vector3 dir, uint ora)
        {
            Salta = false;
            // Appeso si continua a salire, ma non oltre il margine.
            Aggrappato = ora < presaFino && !(Fuori(io, io.posizione + salita) > 12f && Fuori(io, io.posizione + salita) > Fuori(io, io.posizione));
            if (Aggrappato) return salita;
            if (io.arena == null || dir.sqrMagnitude < 0.01f) { postoPrima = io.posizione; incastrato = false; return dir; }

            if (ora >= controllaA)
            {
                // Vuole muoversi ma non ci riesce: qualcosa lo ferma.
                Vector3 fatto = io.posizione - postoPrima;
                fatto.y = 0f;
                bool legato = io.s.Inchiodato(ora) || !io.s.PuoAgire(ora) || io.a.azione != 0;
                // Contro l'avversario non conta: solo ciò che è fermo si scavalca.
                incastrato = !legato && fatto.magnitude < 0.35f && ora < controllaA + 30 && io.arena.Suolo(io.posizione + dir.normalized * 0.7f + Vector3.up * 4f).y > io.posizione.y + 0.25f;
                postoPrima = io.posizione;
                controllaA = ora + 30;
                if (incastrato) Arrampicati(dir, ora);
            }
            if (ora < guardaA) return Gira(dir, devia);
            guardaA = ora + 6;
            devia = 0f;
            if (Passa(io, dir, out float alto)) return dir;
            // Se l'altro sta in alto, o la via per girare attorno è lunga, si sale.
            bool inAlto = altro.posizione.y > io.posizione.y + 1.2f;
            foreach (float a in Angoli)
            {
                if (!Passa(io, Gira(dir, a * giro), out _)) continue;
                devia = a * giro;
                break;
            }
            if (alto is > 0.3f and < 3.6f && (inAlto || devia == 0f || Mathf.Abs(devia) > 100f && Capita(0.3f))) Arrampicati(dir, ora);
            return Gira(dir, devia);
        }

        static readonly float[] Angoli = { 40f, -40f, 75f, -75f, 115f, -115f, 160f };
        static Vector3 Gira(Vector3 d, float gradi) => gradi == 0f ? d : Quaternion.Euler(0f, gradi, 0f) * d;

        void Arrampicati(Vector3 dir, uint ora)
        {
            if (ora < saltoPronto) return;
            Salta = true;
            salita = dir;
            presaFino = ora + Tempo.Istanti(0.9f);
            saltoPronto = ora + Tempo.Istanti(3.1f);
        }

        static float Fuori(Combattente io, Vector3 p) => Mathf.Max(Mathf.Abs(p.x - io.centro.x), Mathf.Abs(p.z - io.centro.z));

        bool Passa(Combattente io, Vector3 dir, out float alto)
        {
            alto = 0f;
            bool giaDentro = io.arena.Scotta(io, io.posizione);
            for (int i = 1; i <= 2; i++)
            {
                float avanti = i * 0.75f;
                Vector3 p = io.posizione + dir.normalized * avanti;
                // Mai girare attorno a qualcosa finendo fuori dal foglio.
                if (Fuori(io, p) > 13.2f && Fuori(io, p) > Fuori(io, io.posizione)) return false;
                if (!giaDentro && io.arena.Scotta(io, p)) return false;
                alto = io.arena.Suolo(p + Vector3.up * 4f).y - io.posizione.y;
                // Le discese si salgono camminando; ciò che è più ripido è una parete.
                if (alto > 0.15f + avanti * 0.85f && alto < 4.9f) return false;
            }
            return true;
        }

        // Chi non riesce né a passare né a saltare picchia la roccia che ha davanti.
        bool RompiLaRoccia(ref ComandoCombattimento c, Combattente io, Vector3 dir)
        {
            if (io.arena == null || dir.sqrMagnitude < 0.01f || io.arena.RocciaInMezzo(io.Petto, io.Petto + dir.normalized * 1.8f) == null) return false;
            c.angolo = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            c.attacca = true;
            return true;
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
                bool colata = genere == GenereEntita.Colata;
                if (colata && (ora < e.dati.tocca || ora >= e.dati.calore.Roccia)) continue;
                bool nuoce = colata || genere == GenereEntita.Segno || genere is GenereEntita.Zona or GenereEntita.Striscia && e.suolo != null && (e.suolo.dannoAlSecondo > 0f || e.suolo.dopoTanto != null) && e.suolo.segue == null;
                if (!nuoce || !e.Contiene(io.posizione, ora, 0.4f)) continue;
                if (pericolo != e.numero) { pericolo = e.numero; pericoloDa = ora + Tempo.Istanti(Tra(0.22f, 0.5f) + (Capita(bravura) ? 0f : 0.7f)); }
                if (ora < pericoloDa) return false;
                bool lunga = genere == GenereEntita.Striscia || colata && e.dati.forma == (int)FormaMateria.Passerella;
                if (colata && e.dati.forma == (int)FormaMateria.Muro) via = e.verso * Mathf.Sign(Vector3.Dot(io.posizione - e.posizione, e.verso));
                else via = lunga ? Vector3.Cross(Vector3.up, e.verso) * Mathf.Sign(Vector3.Dot(io.posizione - e.posizione, Vector3.Cross(Vector3.up, e.verso))) : io.posizione - e.posizione;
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
            // In squadra si apre spesso con la spell che lascia l'ingrediente, o con quella che un compagno può caricare.
            bool insieme = io.squadra != 0 && io.arena?.ScegliCompagno(io, Numeri.PortataInfusione) != null;
            if (insieme && Capita(0.55f)) partenza = Mathf.Max(0, TutteLeCombo.Posto(io.set, (Capita(0.6f) ? TutteLeCombo.Reazione(io.sottoclasse) : TutteLeCombo.Infusione(io.sottoclasse)).id) - 1);
            for (int i = 0; i < SetSpell.Posti; i++)
            {
                int posto = (partenza + i) % SetSpell.Posti + 1;
                if (Azioni.Impedimento(io.a, io.s, io.set, posto, ora) != null) continue;
                Spell spell = Schede.Trova(io.set[posto]);
                if (!vede && spell.mira == ModoMira.Bersaglio && spell.portata > 4f) continue;
                if (!HaSenso(spell, io, altro, distanza, ora)) continue;
                if (!Capita(insieme && i == 0 ? 0.9f : 0.5f)) continue;
                c.spell = posto;
                // Ogni tanto si chiama la combo prima di lanciare la spell da infondere, se un compagno può rispondere.
                if (insieme && spell == TutteLeCombo.Infusione(io.sottoclasse) && Capita(0.6f)) c.chiama = true;
                // Un muro si alza davanti a sé, non addosso all'altro.
                if (spell.genere == Genere.Difesa && spell.portata > 0f && spell.mira == ModoMira.Punto) c.mira = io.posizione + (c.mira - io.posizione).normalized * Mathf.Min(3.5f, distanza * 0.6f);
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
            // In squadra una cura serve anche se sta male un compagno.
            if (s.aCompagno && io.squadra != 0 && io.arena?.ScegliBeneficiario(io, s) is { } chi && chi != io) return chi.s.vita < chi.VitaMassima * 0.75f;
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
