using Sumi.Regole;
using Sumi.Rete;
using Unity.Netcode;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Traduce lo stato di rete di un personaggio in ciò che si vede: pose, reazioni ai colpi, contorni, gelo e scudi.
    /// Legge e basta: niente di quello che succede qui cambia il combattimento.
    /// </summary>
    [RequireComponent(typeof(PersonaggioInRete))]
    public class AnimaFigura : MonoBehaviour
    {
        const float DurataReazione = 0.38f;
        const float ContornoNormale = 0.014f;

        [SerializeField] Shader inchiostro;
        [SerializeField] Shader velo;

        PersonaggioInRete io;
        Figura figura;
        Sottoclasse vestito;
        Stile stile;
        Bolla bolla;
        float alzata, scala = 1f;
        Posa attuale;
        float passo, fermoFino, reazioneInizio = -9f;
        uint ultimoColpo;
        Reazione reazione;
        float forzaReazione = 1f;
        Vector3 precedente;
        Vector3 velocita;

        Transform scudo, gelo, bozzolo, presa, aura;
        Material materialeScudo, materialeGelo, materialePresa, materialeAura;
        ParticleSystem fiamme;

        public static AnimaFigura Di(PersonaggioInRete p) => p != null ? p.GetComponent<AnimaFigura>() : null;

        /// <summary>L'istante di gioco che questo personaggio sta mostrando: il presente per il proprio, un attimo prima per gli altri.</summary>
        public static uint OraDi(PersonaggioInRete p)
        {
            NetworkTick t = p == PersonaggioInRete.Locale || Netcode.IsServerRole ? Netcode.Tick : Netcode.InterpolationTick;
            return t.IsValid ? t.TickIndexForValidTick : 0;
        }

        void Awake() => io = GetComponent<PersonaggioInRete>();

        void OnDestroy()
        {
            figura?.Distruggi();
            bolla?.Distruggi();
            foreach (Material m in new[] { materialeScudo, materialeGelo, materialePresa, materialeAura }) if (m != null) Destroy(m);
        }

        void LateUpdate()
        {
            // Si disegna solo chi sta sul foglio che si guarda: in un torneo gli altri quattordici non servono.
            IncontroInRete guardato = IncontroInRete.Attuale;
            if (guardato == null || io.Incontro != guardato.Stato.numero) { if (figura != null) { figura.Distruggi(); figura = null; } bolla?.Spegni(); return; }
            if (io.Combattente.vita <= 0f && io.Azione.risorsa <= 0f && figura == null) return;
            if (figura == null || vestito != io.Sottoclasse) Vesti();

            uint ora = OraDi(io);
            StatoCombattente s = io.Combattente;
            StatoAzione a = io.Azione;

            SeguiIColpi(s);
            bool siVede = Vista.SiVede(io);
            figura.Mostra(siVede);
            bolla ??= new Bolla(transform, inchiostro, velo);
            bolla.Aggiorna(s, ora, stile, siVede);
            MostraStati(s, ora, siVede);
            Contorna(a, s, ora);
            Ingrandisci(s, ora);

            // Il fermo immagine: per un attimo chi colpisce e chi è colpito restano congelati, e il colpo pesa.
            if (Time.unscaledTime < fermoFino) return;

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            velocita = Vector3.Lerp(velocita, (transform.position - precedente) / dt, 1f - Mathf.Exp(-14f * dt));
            precedente = transform.position;

            (Posa voluta, float rapidita) = Scegli(s, a, ora, guardato);
            attuale = Posa.Tra(attuale, voluta, 1f - Mathf.Exp(-rapidita * dt));
            attuale.Applica(figura);
        }

        void Vesti()
        {
            figura?.Distruggi();
            vestito = io.Sottoclasse;
            figura = new Figura(transform, inchiostro, vestito);
            stile = Stili.Di(vestito);
            attuale = Posa.Guardia(0f, stile.mosse != Mosse.Pugni);
            precedente = transform.position;
            ultimoColpo = io.Combattente.colpitoIstante;
        }

        // ---------- colpi ricevuti ----------

        void SeguiIColpi(in StatoCombattente s)
        {
            float da = Time.unscaledTime - reazioneInizio;
            figura.Lampeggia(OpzioniGioco.RiduciLampi ? 0f : Mathf.Clamp01(1f - da / 0.09f) * 0.85f * forzaReazione);

            if (s.colpitoIstante == ultimoColpo) return;
            ultimoColpo = s.colpitoIstante;
            if (s.colpitoIstante == 0) return;

            reazione = (Reazione)s.colpitoReazione;
            if (reazione == Reazione.Schivata) return;
            reazioneInizio = Time.unscaledTime;
            // Ogni colpo appare un po' diverso.
            forzaReazione = Random.Range(0.85f, 1.15f) * (reazione == Reazione.Parata ? 0.4f : 1f);

            float peso = Mathf.InverseLerp(5f, 120f, s.colpitoDanno);
            float fermo = Mathf.Lerp(0.035f, 0.11f, peso);
            fermoFino = Time.unscaledTime + fermo;
            foreach (PersonaggioInRete altro in PersonaggioInRete.Tutti)
                if (io.Contro(altro) && Vector3.Distance(altro.transform.position, transform.position) < 3.5f && Di(altro) is { } a) a.fermoFino = fermoFino;

            bool miRiguarda = io == PersonaggioInRete.Locale || PersonaggioInRete.Locale != null && Vector3.Distance(PersonaggioInRete.Locale.transform.position, transform.position) < 12f;
            if (miRiguarda) Scossa.Dai(Mathf.Lerp(0.05f, 0.32f, peso) * (io == PersonaggioInRete.Locale ? 1f : 0.55f));

            Scintille.Urto(transform.position + Vector3.up * (reazione == Reazione.Testa ? 1.65f : 1.15f) - s.colpitoDa * 0.3f, s.colpitoDa, reazione == Reazione.Parata ? Tavolozza.Difesa : Tavolozza.Carta, peso);
        }

        // ---------- scelta della posa ----------

        (Posa, float) Scegli(in StatoCombattente s, in StatoAzione a, uint ora, IncontroInRete guardato)
        {
            bool lancia = stile.mosse != Mosse.Pugni;
            if (s.vita <= 0f) return (Posa.ATerra, 9f);
            if (s.Ha(Stato.Sospeso, ora)) return (Posa.InAria(-1f), 6f);
            if (ora < s.congelatoFino) return (attuale, 0f);
            if (ora < s.storditoFino || ora < s.scopertoFino && guardato.Fase == Fase.InCorso) return (Posa.Stordito(Time.time), 12f);
            if (ora < s.bozzoloFino) return (Posa.DiSpell(Posa.Gesto.SuDiSe).carica, 14f);
            if (ora < s.inAriaFino) return (Posa.ColpitoForte, 14f);

            float daColpo = Time.unscaledTime - reazioneInizio;
            if (daColpo < DurataReazione && ora >= s.basaltoFino)
            {
                Posa colpo = reazione switch { Reazione.Testa => Posa.ColpitoTesta, Reazione.Pancia => Posa.ColpitoPancia, Reazione.Parata => Posa.Parata, _ => Posa.ColpitoForte };
                Posa ritorno = Posa.Guardia(Time.time, lancia);
                float t = daColpo / DurataReazione;
                return (Posa.Tra(ritorno, colpo, Mathf.Clamp01(1.4f - t * 1.4f) * forzaReazione), 38f);
            }

            if (ora < a.schivataFino + 6)
                return (Posa.Scivolata(Vector3.Dot(a.schivataVerso, transform.right) >= 0f ? 1f : -1f), 34f);

            if (a.difesa is (int)Difesa.Parata or (int)Difesa.Perfetta && a.difesaIstanza != 0 && a.difesaIstanza == s.minacciaIstanza) return (Posa.Parata, 34f);

            if (a.azione != 0) return InAzione(a, ora, stile.mosse);

            StatoMovimento m = io.Corsa;
            if (m.inArrampicata) return (Posa.Parete(Time.time), 22f);
            if (!m.aTerra && Mathf.Abs(velocita.y) > 1.2f) return (Posa.InAria(velocita.y), 14f);

            float orizzontale = new Vector2(velocita.x, velocita.z).magnitude;
            if (orizzontale < 0.4f) return (Posa.Guardia(Time.time, lancia), 12f);
            passo += orizzontale * Time.deltaTime * 2.1f;
            return (Posa.Corsa(passo, Mathf.Clamp01(orizzontale / 5f), lancia), 20f);
        }

        static (Posa, float) InAzione(in StatoAzione a, uint ora, Mosse mosse)
        {
            (Posa carica, Posa colpo) = a.azione == Azioni.AttaccoBase ? Posa.AttaccoBase(a.passo, mosse) : Posa.DiSpell(GestoDi(Schede.Trova(a.azione)));
            if (a.impatto == 0) return (carica, 14f);
            // Il colpo comincia un attimo prima dell'impatto, così arriva teso quando il danno conta.
            return ora + 5 < a.impatto ? (carica, 16f) : (colpo, 46f);
        }

        static Posa.Gesto GestoDi(Spell s)
        {
            if (s == null) return Posa.Gesto.Lancia;
            if (s.mira == ModoMira.SuDiSe) return s.Ultimate ? Posa.Gesto.ATerra : Posa.Gesto.SuDiSe;
            if (s.portata < 4f) return Posa.Gesto.Mischia;
            if (s.genere == Genere.Terreno) return Posa.Gesto.ATerra;
            return s.mira == ModoMira.Punto ? Posa.Gesto.Evoca : Posa.Gesto.Lancia;
        }

        // ---------- contorni ----------

        // Quando questo avversario sta per colpire chi guarda, il contorno diventa magenta come il segnale di difesa.
        void Contorna(in StatoAzione a, in StatoCombattente s, uint ora)
        {
            PersonaggioInRete locale = PersonaggioInRete.Locale;
            bool minaccia = false;
            if (locale != null && locale != io)
            {
                StatoCombattente mio = locale.Combattente;
                uint miaOra = OraDi(locale);
                minaccia = mio.minacciaIstanza != 0 && miaOra >= mio.minacciaApertura && miaOra <= mio.minacciaImpatto;
            }
            if (minaccia) figura.Contorna(Tavolozza.Difesa, ContornoNormale * 2.4f);
            else if (ora < s.cuoreGelidoFino) figura.Contorna(Tavolozza.Acqua, ContornoNormale * 1.8f);
            else if (ora < s.cuoreDiMagmaFino) figura.Contorna(Tavolozza.Fuoco, ContornoNormale * 1.8f);
            else if (s.Ha(Stato.Potenziato, ora) || s.Ha(Stato.CorpoDiFulmine, ora)) figura.Contorna(Tavolozza.Oro, ContornoNormale * 1.8f);
            else if (s.Ha(Stato.Inarrestabile, ora) || s.Ha(Stato.DoppiaForma, ora)) figura.Contorna(stile.effetto, ContornoNormale * 1.8f);
            else figura.Contorna(Tavolozza.China, ContornoNormale);
        }

        // ---------- stati ----------

        // I giganti sono grandi, chi vola è in alto: solo per l'occhio, gli urti restano gli stessi.
        void Ingrandisci(in StatoCombattente s, uint ora)
        {
            float voluta = s.Ha(Stato.Colosso, ora) ? 1.55f : s.Ha(Stato.Avatar, ora) ? 1.2f : 1f;
            float alta = s.Ha(Stato.InVolo, ora) ? 1.9f : s.Ha(Stato.Sospeso, ora) ? 0.7f : 0f;
            float t = 1f - Mathf.Exp(-9f * Time.deltaTime);
            scala = Mathf.Lerp(scala, voluta, t);
            alzata = Mathf.Lerp(alzata, alta, t);
            figura.Solleva(alzata, scala);
        }

        void Colora(in StatoCombattente s, uint ora, bool dentroGhiaccio)
        {
            (Color colore, float quanto) = (Tavolozza.Gelo, 0f);
            if (ora < s.basaltoFino) (colore, quanto) = (Tavolozza.Basalto, 0.75f);
            else if (s.Ha(Stato.Colosso, ora)) (colore, quanto) = (new Color(0.45f, 0.31f, 0.17f), 0.85f);
            else if (s.Ha(Stato.Avatar, ora)) (colore, quanto) = (new Color(0.1f, 0.08f, 0.13f), 0.85f);
            else if (s.Ha(Stato.QuartoStato, ora)) (colore, quanto) = (stile.effetto, 0.85f);
            else if (s.Ha(Stato.Invisibile, ora)) (colore, quanto) = (Color.white, 0.8f);
            else if (dentroGhiaccio) quanto = 0.6f;
            else if (s.Ha(Stato.Terrorizzato, ora) || s.Ha(Stato.Burattino, ora)) (colore, quanto) = (new Color(0.48f, 0.23f, 0.69f), 0.45f);
            else if (ora < s.fangoFino && s.fango > 0) (colore, quanto) = (new Color(0.48f, 0.33f, 0.19f), 0.2f * s.fango);
            else if (s.Ha(Stato.Indurito, ora)) (colore, quanto) = (new Color(0.45f, 0.43f, 0.5f), 0.4f);
            else if (ora < s.rallentatoFino) quanto = 0.25f;
            figura.Tingi(colore, quanto);
        }

        void MostraStati(in StatoCombattente s, uint ora, bool siVede)
        {
            bool inGelo = ora < s.congelatoFino, inBozzolo = ora < s.bozzoloFino, dentroGhiaccio = inGelo || inBozzolo;
            if (dentroGhiaccio && gelo == null)
            {
                materialeGelo = new Material(velo);
                materialeGelo.SetColor("_BaseColor", Tavolozza.Gelo.ConAlfa(0.55f));
                materialeGelo.SetFloat("_Bordo", 0.35f);
                gelo = new GameObject("Gelo").transform;
                gelo.SetParent(transform, false);
                Forme.Pezzo(gelo, "blocco", Forme.Cristallo, materialeGelo, new Vector3(0, 0.95f, 0), new Vector3(1.15f, 1.3f, 1.15f));
                Forme.Pezzo(gelo, "scheggia", Forme.Cristallo, materialeGelo, new Vector3(0.36f, 0.4f, 0.1f), new Vector3(0.55f, 0.6f, 0.55f), new Vector3(0, 0, -24));
                Forme.Pezzo(gelo, "scheggia", Forme.Cristallo, materialeGelo, new Vector3(-0.34f, 0.36f, -0.12f), new Vector3(0.55f, 0.55f, 0.55f), new Vector3(10, 0, 26));
            }
            if (gelo != null) gelo.gameObject.SetActive(dentroGhiaccio && siVede);

            if (s.scudo > 0f && scudo == null)
            {
                materialeScudo = new Material(velo);
                materialeScudo.SetFloat("_Bordo", 0.5f);
                scudo = Forme.Pezzo(transform, "Scudo", Forme.Uovo, materialeScudo, new Vector3(0, 0.95f, 0), new Vector3(0.75f, 1.12f, 0.75f));
            }
            if (scudo != null)
            {
                scudo.gameObject.SetActive(s.scudo > 0f && siVede);
                scudo.localPosition = new Vector3(0, 0.95f * scala + alzata, 0);
                Color c = stile.chiaro;
                materialeScudo.SetColor("_BaseColor", c.ConAlfa(Mathf.Lerp(0.08f, 0.3f, s.scudo / 150f)));
            }

            bool preso = ora < s.radicatoFino;
            if (preso && presa == null)
            {
                materialePresa = new Material(inchiostro);
                materialePresa.SetColor("_BaseColor", Tavolozza.Basalto);
                presa = new GameObject("Presa").transform;
                presa.SetParent(transform, false);
                for (int i = 0; i < 6; i++)
                    Forme.Pezzo(presa, "sasso", Forme.Roccia, materialePresa, Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 0.28f + Vector3.up * 0.12f, new Vector3(0.17f, 0.24f, 0.17f), new Vector3(12, i * 47, 0));
            }
            if (presa != null) presa.gameObject.SetActive(preso && siVede);

            Colora(s, ora, dentroGhiaccio);

            bool brucia = ora < s.bruciaFino;
            if (brucia && fiamme == null) fiamme = Scintille.Fiamme(transform);
            if (fiamme != null)
            {
                var emissione = fiamme.emission;
                emissione.enabled = brucia && siVede;
            }
        }
    }
}
