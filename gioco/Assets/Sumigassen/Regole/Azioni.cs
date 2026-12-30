using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// Cosa può fare un combattente e quando: attacco base, spell, parata e schivata.
    /// Gira uguale sul client del giocatore, che così vede subito partire la mossa, e sul server.
    /// Non decide mai chi viene colpito: quello spetta a <see cref="Combattimento"/>.
    /// </summary>
    public static class Azioni
    {
        public const int AttaccoBase = -1;

        public static StatoAzione Iniziale(Sottoclasse sottoclasse) => new StatoAzione
        {
            risorsa = Schede.RisorsaDi(sottoclasse) switch { Risorsa.Mana => Numeri.RisorsaMassima, Risorsa.Energia => Numeri.EnergiaIniziale, _ => 0f }
        };

        public static void Avanza(ref StatoAzione a, in StatoCombattente s, ComandoCombattimento c, Sottoclasse sottoclasse, SetSpell set, uint ora) =>
            Avanza(ref a, s, c, sottoclasse, set, ora, default);

        public static void Avanza(ref StatoAzione a, in StatoCombattente s, ComandoCombattimento c, Sottoclasse sottoclasse, SetSpell set, uint ora, in Doti doti)
        {
            Risorsa risorsa = Schede.RisorsaDi(sottoclasse);
            if (risorsa == Risorsa.Mana)
                a.risorsa = Mathf.Min(Numeri.RisorsaMassima, a.risorsa + Numeri.ManaAlSecondo * (1f + doti.risorsa) * Tempo.Istante);

            if (!s.PuoAgire(ora))
            {
                a.azione = 0;
                a.prenotato = false;
                return;
            }

            Difendi(ref a, s, c, ora, risorsa);

            if (a.azione > 0 && a.impatto == 0) Trattieni(ref a, c, ora);
            if (a.azione > 0 && a.impatto != 0 && ora >= a.impatto) Orienta(ref a, c);
            if (a.azione != 0 && a.impatto != 0 && ora >= a.fine) a.azione = 0;

            if (c.attacca && a.azione != 0) a.prenotato = true;
            if (a.azione != 0) return;

            if (c.spell > 0 && ProvaSpell(ref a, s, c, set, ora, doti)) return;
            if ((c.attacca || a.prenotato) && !s.Ha(Stato.Esausto, ora)) ColpoBase(ref a, c, ora);
        }

        static void ColpoBase(ref StatoAzione a, ComandoCombattimento c, uint ora)
        {
            a.prenotato = false;
            a.passo = ora <= a.catenaFino ? (a.passo + 1) % Numeri.DannoBase.Length : 0;
            Comincia(ref a, c, AttaccoBase, ora);
            a.impatto = ora + Tempo.Istanti(Numeri.PreparazioneBase[a.passo]);
            bool ultimo = a.passo == Numeri.DannoBase.Length - 1;
            a.fine = a.impatto + Tempo.Istanti(ultimo ? Numeri.RecuperoQuintoColpo : Numeri.RecuperoBase);
            a.catenaFino = ultimo ? 0 : a.fine + Tempo.Istanti(Numeri.AttesaCatena);
        }

        public static float CostoOra(Spell spell, in StatoAzione a) => a.sovraccarichi > 0 && !spell.Ultimate ? spell.costo * Numeri.SovraccaricoCosto : spell.costo;

        /// <summary>
        /// I secondi di ricarica veri. Chi usa il potere non paga le spell: in cambio il potere si divide tra quelle che porta,
        /// quindi più ne ha e più ognuna ci mette a tornare.
        /// </summary>
        public static float RicaricaDi(Spell spell, SetSpell set, in Doti doti)
        {
            float r = spell.ricarica * (1f - doti.ricarica);
            if (spell.Ultimate || Schede.RisorsaDi(spell.sottoclasse) != Risorsa.Potere) return r;
            int quante = 0;
            for (int posto = 1; posto < SetSpell.Posti; posto++) if (set[posto] != 0) quante++;
            return r * Numeri.RicaricaPotere * Mathf.Max(3, quante) / 6f;
        }

        /// <summary>Perché una spell non parte, o null se può partire. Lo usa anche l'interfaccia.</summary>
        public static string Impedimento(in StatoAzione a, in StatoCombattente s, SetSpell set, int posto, uint ora)
        {
            Spell spell = Schede.Trova(set[posto]);
            if (spell == null) return "Nessuna spell";
            if (s.Ha(Stato.Esausto, ora)) return "Senza forze";
            if (s.Ha(Stato.Silenziato, ora) && !spell.sempre) return "Silenziato";
            if (ora < a.Pronta(posto)) return "In ricarica";
            if (a.risorsa < CostoOra(spell, a)) return Schede.RisorsaDi(spell.sottoclasse) == Risorsa.Potere ? "Potere non ancora pieno" : "Risorsa insufficiente";
            return null;
        }

        public static string Impedimento(in StatoAzione a, SetSpell set, int posto, uint ora) => Impedimento(a, new StatoCombattente { vita = 1f }, set, posto, ora);

        static bool ProvaSpell(ref StatoAzione a, in StatoCombattente s, ComandoCombattimento c, SetSpell set, uint ora, in Doti doti)
        {
            if (Impedimento(a, s, set, c.spell, ora) != null) return false;
            Spell spell = Schede.Trova(set[c.spell]);

            Comincia(ref a, c, spell.id, ora);
            a.posto = c.spell;
            a.risorsa -= CostoOra(spell, a);
            a.ImpostaPronta(c.spell, ora + Tempo.Istanti(RicaricaDi(spell, set, doti)));
            a.catenaFino = 0;
            a.passo = 0;
            a.prenotato = false;

            float preparazione = spell.preparazione;
            bool trattiene = spell.conCarica;
            if (a.sovraccarichi > 0 && !spell.Ultimate)
            {
                // Senza carica e con l'avviso più corto permesso.
                a.sovraccarichi--;
                trattiene = false;
                a.carica = 1f;
                preparazione = Mathf.Min(preparazione, Numeri.FinestraNormale);
            }
            a.forma = 0;
            if (spell.cambiaForma)
            {
                if (s.Ha(Stato.DoppiaForma, ora)) a.forma = 2;
                else if (a.mutata) a.forma = 1;
                a.mutata = false;
            }
            a.impatto = trattiene ? 0 : ora + Tempo.Istanti(preparazione);
            a.fine = a.impatto + Tempo.Istanti(spell.recupero + spell.canale);
            return true;
        }

        static void Comincia(ref StatoAzione a, ComandoCombattimento c, int azione, uint ora)
        {
            a.azione = azione;
            a.inizio = ora;
            a.mira = c.mira;
            a.angolo = c.angolo;
            a.carica = 0f;
        }

        // Una spell con carica parte quando si lascia il tasto o quando è al massimo. L'avviso resta comunque intero.
        static void Trattieni(ref StatoAzione a, ComandoCombattimento c, uint ora)
        {
            Spell spell = Schede.Trova(a.azione);
            a.mira = c.mira;
            a.angolo = c.angolo;
            a.carica = Mathf.Clamp01((ora - a.inizio) / (float)Tempo.Istanti(Spell.CaricaMassima));
            if (c.tenuta == a.posto && a.carica < 1f) return;
            a.impatto = ora + Tempo.Istanti(spell.preparazione);
            a.fine = a.impatto + Tempo.Istanti(spell.recupero + spell.canale);
        }

        // Una spell che resta attiva si può girare, ma lentamente: chi la subisce può uscirne.
        static void Orienta(ref StatoAzione a, ComandoCombattimento c)
        {
            Spell spell = Schede.Trova(a.azione);
            if (spell.canale <= 0f) return;
            a.angolo = Mathf.MoveTowardsAngle(a.angolo, c.angolo, spell.gira * Tempo.Istante);
            a.mira = c.mira;
        }

        static void Difendi(ref StatoAzione a, in StatoCombattente s, ComandoCombattimento c, uint ora, Risorsa risorsa)
        {
            if (!c.para && !c.schiva) return;
            if (s.minacciaIstanza == 0 || a.difesaIstanza == s.minacciaIstanza || ora > s.minacciaImpatto) return;

            if (ora < s.minacciaApertura)
            {
                a.difesaIstanza = s.minacciaIstanza;
                a.difesa = (int)Difesa.Persa;
                return;
            }

            if (c.schiva && ora >= a.schivataPronta)
            {
                a.difesa = (int)Difesa.Schivata;
                a.schivataPronta = ora + Tempo.Istanti(Numeri.RicaricaSchivata);
                a.schivataFino = ora + Tempo.Istanti(Numeri.DurataSchivata);
                // Senza una direzione ci si sposta di lato rispetto al colpo, non incontro né indietro verso il bordo.
                Vector3 lato = Vector3.Cross(Vector3.up, s.minacciaDa);
                a.schivataVerso = c.direzione.sqrMagnitude > 0.01f ? c.direzione.normalized : lato.normalized;
            }
            else if (c.para)
            {
                bool perfetta = s.minacciaImpatto - ora <= Tempo.Istanti(Numeri.FinestraPerfetta);
                a.difesa = (int)(perfetta ? Difesa.Perfetta : Difesa.Parata);
                if (!perfetta) Paga(ref a, CostoParata(s.minacciaSpell), risorsa);
            }
            else return;

            a.difesaIstanza = s.minacciaIstanza;
        }

        public static float CostoParata(int spell)
        {
            if (spell == AttaccoBase) return Numeri.CostoParataBase;
            return Schede.Trova(spell)?.Ultimate == true ? Numeri.CostoParataUltimate : Numeri.CostoParataSpell;
        }

        // Chi usa la barra di potere non può spenderla per parare: paga sempre in vita.
        static void Paga(ref StatoAzione a, float costo, Risorsa risorsa)
        {
            float disponibile = risorsa == Risorsa.Potere ? 0f : Mathf.Min(costo, a.risorsa);
            a.risorsa -= disponibile;
            a.debito += costo - disponibile;
        }

        /// <summary>Come azioni ed effetti cambiano il movimento in questo istante.</summary>
        public static void Vincola(ref RichiestaMovimento r, in StatoAzione a, in StatoCombattente s, uint ora) => Vincola(ref r, a, s, ora, default);

        public static void Vincola(ref RichiestaMovimento r, in StatoAzione a, in StatoCombattente s, uint ora, in Doti doti)
        {
            if (ora < s.spintaFino) { r.spinta = s.spinta; r.spinto = true; }
            else if (ora < a.schivataFino)
            {
                r.spinta = a.schivataVerso * (Numeri.DistanzaSchivata / Numeri.DurataSchivata);
                r.spinto = true;
            }
            if (ora < s.correnteFino) r.corrente = s.corrente;

            if (s.Ha(Stato.Invertito, ora)) r.direzione = -r.direzione;
            if (s.Ha(Stato.Appesantito, ora)) r.scatta = r.salta = r.siAggrappa = false;
            bool trascinato = s.Ha(Stato.Terrorizzato, ora) || s.Ha(Stato.Burattino, ora);
            if (trascinato)
            {
                r.direzione = s.trascinato;
                r.scatta = r.salta = r.siAggrappa = false;
            }

            bool fermo = s.Bloccato(ora) || ora < s.scopertoFino || s.vita <= 0f;
            if (fermo || ora < s.radicatoFino)
            {
                r.direzione = Vector3.zero;
                r.corrente = Vector3.zero;
                r.scatta = r.salta = r.siAggrappa = false;
            }

            r.rallentamento = 0f;
            if (ora < s.rallentatoFino) r.rallentamento = s.rallentamento;
            if (ora < s.fangoFino) r.rallentamento = Mathf.Max(r.rallentamento, 0.12f * s.fango);
            if (ora < s.basaltoFino || s.Ha(Stato.Colosso, ora)) r.rallentamento = Mathf.Max(r.rallentamento, 0.25f);
            if (ora < s.veloceFino) r.rallentamento -= 0.5f;
            r.rallentamento -= doti.passo;
            r.scivola = ora < s.scivolaFino;

            if (a.azione == 0) return;
            r.salta = r.siAggrappa = false;
            bool affonda = a.azione == AttaccoBase && ora < a.impatto && r.avvicina;
            if (affonda) r.direzione = trascinato || fermo || ora < s.radicatoFino ? r.direzione : Quaternion.Euler(0f, a.angolo, 0f) * Vector3.forward;
            else r.rallentamento = Mathf.Max(r.rallentamento, 0.6f);
        }
    }
}
