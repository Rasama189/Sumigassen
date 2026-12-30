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
            // L'inchino si può fare anche mentre si aspetta il Via o dopo la fine.
            if (c.inchina && a.azione == 0 && s.vita > 0f && ora >= a.inchinoFino && !s.Bloccato(ora)) a.inchinoFino = ora + Tempo.Istanti(Numeri.DurataInchino);
            Risorsa risorsa = Schede.RisorsaDi(sottoclasse);
            if (risorsa == Risorsa.Mana)
                a.risorsa = Mathf.Min(Numeri.RisorsaMassima, a.risorsa + Numeri.ManaAlSecondo * (1f + doti.risorsa) * Tempo.Istante);

            if (!s.PuoAgire(ora))
            {
                a.azione = 0;
                a.prenotato = false;
                return;
            }

            Difendi(ref a, s, c, ora);
            if (c.chiama && ora >= a.chiamaFino) a.chiamaFino = ora + Tempo.Istanti(Numeri.ChiamataDura);

            if (a.StaCastando(ora)) Casta(ref a, ref c, ora);
            else if (a.azione > 0 && ora >= a.impatto) Orienta(ref a, c);
            if (a.azione != 0 && ora >= a.fine) a.azione = 0;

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
            a.pagato = CostoOra(spell, a);
            a.risorsa -= a.pagato;
            a.ImpostaPronta(c.spell, ora + Tempo.Istanti(RicaricaDi(spell, set, doti)));
            a.catenaFino = 0;
            a.passo = 0;
            a.prenotato = false;

            if (Infonde(ref a, s, c.spell, ora)) return true;
            float preparazione = spell.Preparazione;
            // Chi ha chiamato la combo carica la sua spell da infondere, per dare al compagno il tempo di rispondere.
            a.carica = !spell.Castata && ora < a.chiamaFino && spell == TutteLeCombo.Infusione(spell.sottoclasse);
            if (a.carica) preparazione = Numeri.CaricaInfusione;
            a.conSovraccarico = a.sovraccarichi > 0 && !spell.Ultimate;
            if (a.conSovraccarico)
            {
                a.sovraccarichi--;
                preparazione = Mathf.Min(preparazione, Numeri.CastSovraccarico);
            }
            a.forma = 0;
            if (spell.cambiaForma)
            {
                if (s.Ha(Stato.DoppiaForma, ora)) a.forma = 2;
                else if (a.mutata) a.forma = 1;
                a.mutata = false;
            }
            a.impatto = ora + Tempo.Istanti(preparazione);
            // Il server fa partire una castata dopo aver aspettato la rete: il recupero deve coprire quell'attesa.
            a.fine = a.impatto + Tempo.Istanti(Mathf.Max(spell.recupero, spell.Castata || a.carica ? 0.2f : 0f) + spell.canale);
            return true;
        }

        // Il segnale dice che un compagno sta castando: la spell non parte, si unisce alla sua nello stesso istante.
        static bool Infonde(ref StatoAzione a, in StatoCombattente s, int posto, uint ora)
        {
            if (s.comboTipo != (int)ComboTipo.Infusione || s.comboPosto != posto || ora >= s.comboFino) return false;
            a.infonde = true;
            a.carica = a.conSovraccarico = false;
            a.forma = 0;
            a.impatto = s.comboFino;
            a.fine = a.impatto + Tempo.Istanti(0.25f);
            return true;
        }

        static void Comincia(ref StatoAzione a, ComandoCombattimento c, int azione, uint ora)
        {
            a.azione = azione;
            a.inizio = ora;
            a.inchinoFino = 0;
            a.infonde = a.carica = false;
            a.mira = c.mira;
            a.angolo = c.angolo;
        }

        // Mentre si casta si continua a puntare, e si può rinunciare per far sprecare la parata all'altro.
        static void Casta(ref StatoAzione a, ref ComandoCombattimento c, uint ora)
        {
            bool stessoTasto = c.spell == a.posto && ora >= a.inizio + Tempo.Istanti(Numeri.PrimaDiAnnullare);
            if (!c.annulla && !stessoTasto)
            {
                a.mira = c.mira;
                a.angolo = c.angolo;
                return;
            }
            c.spell = 0;
            a.azione = 0;
            a.risorsa = Mathf.Min(Numeri.RisorsaMassima, a.risorsa + a.pagato);
            a.ImpostaPronta(a.posto, ora + Tempo.Istanti(Numeri.RitornoAnnullata));
            if (a.conSovraccarico) a.sovraccarichi++;
            if (a.forma == 1) a.mutata = true;
        }

        // Una spell che resta attiva si può girare, ma lentamente: chi la subisce può uscirne.
        static void Orienta(ref StatoAzione a, ComandoCombattimento c)
        {
            Spell spell = Schede.Trova(a.azione);
            if (spell.canale <= 0f) return;
            a.angolo = Mathf.MoveTowardsAngle(a.angolo, c.angolo, spell.gira * Tempo.Istante);
            a.mira = c.mira;
        }

        static void Difendi(ref StatoAzione a, in StatoCombattente s, ComandoCombattimento c, uint ora)
        {
            if (c.para && ora >= a.parataPronta) { Para(ref a, s, ora); return; }
            if (!c.schiva || s.minacciaIstanza == 0 || a.difesaIstanza == s.minacciaIstanza || ora > s.minacciaImpatto) return;

            if (ora < s.minacciaApertura)
            {
                a.difesaIstanza = s.minacciaIstanza;
                a.difesa = (int)Difesa.Persa;
                return;
            }
            if (ora < a.schivataPronta) return;
            a.difesa = (int)Difesa.Schivata;
            a.difesaIstanza = s.minacciaIstanza;
            a.schivataPronta = ora + Tempo.Istanti(Numeri.RicaricaSchivata);
            a.schivataFino = ora + Tempo.Istanti(Numeri.DurataSchivata);
            // Senza una direzione ci si sposta di lato rispetto al colpo, non incontro né indietro verso il bordo.
            Vector3 lato = Vector3.Cross(Vector3.up, s.minacciaDa);
            a.schivataVerso = c.direzione.sqrMagnitude > 0.01f ? c.direzione.normalized : lato.normalized;
        }

        // Premuta a vuoto è sprecata: la ricarica parte comunque.
        static void Para(ref StatoAzione a, in StatoCombattente s, uint ora)
        {
            a.parataPronta = ora + Tempo.Istanti(Numeri.RicaricaParata);
            if (s.castIstanza != 0 && ora <= s.castImpatto)
            {
                a.difesa = (int)Difesa.Interrompe;
                a.difesaIstanza = s.castIstanza;
                return;
            }
            if (s.minacciaIstanza == 0 || a.difesaIstanza == s.minacciaIstanza || ora > s.minacciaImpatto) return;
            uint resta = s.minacciaImpatto - ora;
            if (resta > Tempo.Istanti(Numeri.FinestraParata)) return;
            a.difesa = (int)(resta <= Tempo.Istanti(Numeri.FinestraPerfetta) ? Difesa.Perfetta : Difesa.Parata);
            a.difesaIstanza = s.minacciaIstanza;
        }

        /// <summary>Vero per un attimo dopo aver premuto parata: serve a mostrare il gesto.</summary>
        public static bool StaParando(in StatoAzione a, uint ora) => a.parataPronta > ora && a.parataPronta - ora > Tempo.Istanti(Numeri.RicaricaParata - 0.35f);

        /// <summary>Come azioni ed effetti cambiano il movimento in questo istante.</summary>
        public static void Vincola(ref RichiestaMovimento r, in StatoAzione a, in StatoCombattente s, uint ora) => Vincola(ref r, a, s, ora, default);

        public static void Vincola(ref RichiestaMovimento r, in StatoAzione a, in StatoCombattente s, uint ora, in Doti doti)
        {
            if (ora < s.spintaFino && ora >= s.saldatoFino) { r.spinta = s.spinta; r.spinto = true; }
            else if (ora < a.schivataFino && ora >= s.saldatoFino)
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
            if (fermo || s.Inchiodato(ora))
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

            if (ora < a.inchinoFino) r.direzione = Vector3.zero;
            if (a.azione == 0) return;
            r.salta = r.siAggrappa = false;
            bool affonda = a.azione == AttaccoBase && ora < a.impatto && r.avvicina;
            if (affonda) r.direzione = trascinato || fermo || s.Inchiodato(ora) ? r.direzione : Quaternion.Euler(0f, a.angolo, 0f) * Vector3.forward;
            else
            {
                // Chi casta da vicino deve poter restare addosso all'avversario, altrimenti basterebbe camminare via.
                Spell spell = a.StaCastando(ora) ? Schede.Trova(a.azione) : null;
                r.rallentamento = Mathf.Max(r.rallentamento, spell == null ? 0.6f : spell.portata is > 0f and < 4f ? 0.2f : 0.5f);
            }
        }
    }
}
