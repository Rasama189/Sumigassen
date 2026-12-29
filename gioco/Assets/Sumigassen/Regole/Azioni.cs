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
            risorsa = Schede.RisorsaDi(sottoclasse) == Risorsa.Mana ? Numeri.RisorsaMassima : Numeri.EnergiaIniziale
        };

        public static void Avanza(ref StatoAzione a, in StatoCombattente s, ComandoCombattimento c, Sottoclasse sottoclasse, SetSpell set, uint ora)
        {
            if (Schede.RisorsaDi(sottoclasse) == Risorsa.Mana)
                a.risorsa = Mathf.Min(Numeri.RisorsaMassima, a.risorsa + Numeri.ManaAlSecondo * Tempo.Istante);

            if (!s.PuoAgire(ora))
            {
                a.azione = 0;
                a.prenotato = false;
                return;
            }

            Difendi(ref a, s, c, ora);

            if (a.azione > 0 && a.impatto == 0) Trattieni(ref a, c, ora);
            if (a.azione != 0 && a.impatto != 0 && ora >= a.fine) a.azione = 0;

            if (c.attacca && a.azione != 0) a.prenotato = true;
            if (a.azione != 0) return;

            if (c.spell > 0 && ProvaSpell(ref a, c, set, ora)) return;
            if (c.attacca || a.prenotato) ColpoBase(ref a, c, ora);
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

        /// <summary>Perché una spell non parte, o null se può partire. Lo usa anche l'interfaccia.</summary>
        public static string Impedimento(in StatoAzione a, SetSpell set, int posto, uint ora)
        {
            Spell spell = Schede.Trova(set[posto]);
            if (spell == null) return "Nessuna spell";
            if (ora < a.Pronta(posto)) return "In ricarica";
            if (a.risorsa < spell.costo) return "Risorsa insufficiente";
            return null;
        }

        static bool ProvaSpell(ref StatoAzione a, ComandoCombattimento c, SetSpell set, uint ora)
        {
            if (Impedimento(a, set, c.spell, ora) != null) return false;
            Spell spell = Schede.Trova(set[c.spell]);

            Comincia(ref a, c, spell.id, ora);
            a.posto = c.spell;
            a.risorsa -= spell.costo;
            a.ImpostaPronta(c.spell, ora + Tempo.Istanti(spell.ricarica));
            a.catenaFino = 0;
            a.passo = 0;
            a.prenotato = false;
            a.impatto = spell.conCarica ? 0 : ora + Tempo.Istanti(spell.preparazione);
            a.fine = a.impatto + Tempo.Istanti(spell.recupero);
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
            a.fine = a.impatto + Tempo.Istanti(spell.recupero);
        }

        static void Difendi(ref StatoAzione a, in StatoCombattente s, ComandoCombattimento c, uint ora)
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
                if (!perfetta) Paga(ref a, CostoParata(s.minacciaSpell));
            }
            else return;

            a.difesaIstanza = s.minacciaIstanza;
        }

        public static float CostoParata(int spell)
        {
            if (spell == AttaccoBase) return Numeri.CostoParataBase;
            return Schede.Trova(spell)?.Ultimate == true ? Numeri.CostoParataUltimate : Numeri.CostoParataSpell;
        }

        static void Paga(ref StatoAzione a, float costo)
        {
            float disponibile = Mathf.Min(costo, a.risorsa);
            a.risorsa -= disponibile;
            a.debito += costo - disponibile;
        }

        /// <summary>Come azioni ed effetti cambiano il movimento in questo istante.</summary>
        public static void Vincola(ref RichiestaMovimento r, in StatoAzione a, in StatoCombattente s, uint ora)
        {
            if (ora < s.spintaFino) { r.spinta = s.spinta; r.spinto = true; }
            else if (ora < a.schivataFino)
            {
                r.spinta = a.schivataVerso * (Numeri.DistanzaSchivata / Numeri.DurataSchivata);
                r.spinto = true;
            }

            bool fermo = s.Bloccato(ora) || ora < s.scopertoFino || s.vita <= 0f;
            if (fermo || ora < s.radicatoFino)
            {
                r.direzione = Vector3.zero;
                r.scatta = r.salta = r.siAggrappa = false;
            }

            r.rallentamento = 0f;
            if (ora < s.rallentatoFino) r.rallentamento = s.rallentamento;
            if (ora < s.basaltoFino) r.rallentamento = Mathf.Max(r.rallentamento, 0.3f);
            if (ora < s.veloceFino) r.rallentamento -= 0.5f;
            r.scivola = ora < s.scivolaFino;

            if (a.azione == 0) return;
            r.salta = r.siAggrappa = false;
            bool affonda = a.azione == AttaccoBase && ora < a.impatto && r.avvicina;
            if (affonda) r.direzione = Quaternion.Euler(0f, a.angolo, 0f) * Vector3.forward;
            else r.rallentamento = Mathf.Max(r.rallentamento, 0.6f);
        }
    }
}
