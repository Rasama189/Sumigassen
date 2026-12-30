using System.Collections.Generic;
using Sumi.Aspetto;
using Sumi.Regole;
using Sumi.Rete;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Sumi.Interfaccia
{
    /// <summary>
    /// L'interfaccia di combattimento. Legge lo stato del match e non lo modifica mai.
    /// Le misure sono pensate per 1920 per 1080 e si adattano alla finestra.
    /// </summary>
    [NoAutoStaticsCleanup]
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        [SerializeField] StyleSheet stile;
        [SerializeField] AggancioGiocatore aggancio;

        VisualElement radice, hud, nemico, basso, effettiMiei, effettiNemico, rigaStagger, foglioMappa, numeri, mirino, aiuto;
        Label rete, tempo, nomeNemico, nomeStagger, grido, annuncio;
        Barra vita, risorsa, vitaNemico, risorsaNemico;
        VisualElement tacche;
        readonly Slot[] spell = new Slot[SetSpell.Posti];
        Slot parata, schivata, scatto, salto;
        BarraLancio lancioMio, lancioNemico;
        VisualElement targhe, mie, spiegazioni;
        Pennellata pennellata;
        readonly Dictionary<PersonaggioInRete, Targa> targaDi = new();
        readonly Dictionary<PersonaggioInRete, StatoCombattente> prima = new();
        readonly Dictionary<PersonaggioInRete, (float somma, float da)> cure = new();
        readonly Dictionary<PersonaggioInRete, uint> ultimateViste = new();
        readonly List<PersonaggioInRete> andati = new();
        int tastiLetti;
        SegnaleDifesa segnale;
        Veli veli;
        Mappa mappa;
        InputAction[] premute;

        bool aiutoAperto = true;
        float gridoFino;
        readonly Dictionary<PersonaggioInRete, uint> ultimiColpi = new(), ultimeInterruzioni = new();
        readonly List<(Label testo, Vector3 dove, float nato)> volanti = new();

        void OnEnable()
        {
            radice = GetComponent<UIDocument>().rootVisualElement;
            radice.Clear();
            radice.styleSheets.Add(stile);
            radice.pickingMode = PickingMode.Ignore;
            hud = Dentro(radice, new VisualElement { pickingMode = PickingMode.Ignore }, "hud");

            veli = Dentro(hud, new Veli(), "hud");
            numeri = Dentro(hud, new VisualElement { pickingMode = PickingMode.Ignore }, "hud");
            mirino = Dentro(hud, new VisualElement { pickingMode = PickingMode.Ignore }, "mirino");
            targhe = Dentro(hud, new VisualElement { pickingMode = PickingMode.Ignore }, "hud");
            targaDi.Clear();
            CostruisciAlto(hud);
            CostruisciBasso(hud);

            foglioMappa = Dentro(hud, new Foglietto(5), "mappa-foglio");
            mappa = Dentro(foglioMappa, new Mappa(), "mappa");
            segnale = Dentro(hud, new SegnaleDifesa(), "segnale");
            pennellata = Dentro(hud, new Pennellata(), "pennellata");
            grido = Dentro(hud, new Label(), "grido");
            annuncio = Dentro(hud, new Label(), "annuncio");
            rete = Dentro(hud, new Label(), "rete");
            CostruisciAiuto(hud);
            spiegazioni = Dentro(hud, new Foglietto(19), "spiegazioni");
            for (int i = 0; i < SetSpell.Posti; i++) spiegazioni.Add(new RigaSpell());
            tastiLetti = 0;
        }

        static T Dentro<T>(VisualElement padre, T figlio, string classe) where T : VisualElement
        {
            figlio.AddToClassList(classe);
            padre.Add(figlio);
            return figlio;
        }

        void CostruisciAlto(VisualElement hud)
        {
            var alto = Dentro(hud, new VisualElement { pickingMode = PickingMode.Ignore }, "alto");
            tempo = Dentro(Dentro(alto, new Foglietto(3), "tempo"), new Label("3:00"), "grassetto");
            nemico = Dentro(alto, new Foglietto(7), "nemico");
            var testa = Dentro(nemico, new VisualElement(), "riga");
            testa.AddToClassList("tra");
            nomeNemico = Dentro(testa, new Label(), "grassetto");
            effettiNemico = Dentro(testa, new VisualElement(), "effetti");
            vitaNemico = Dentro(nemico, new Barra("vita"), "vita");
            risorsaNemico = Dentro(nemico, new Barra("risorsa"), "risorsa");
            rigaStagger = Dentro(nemico, new VisualElement(), "stagger-riga");
            nomeStagger = Dentro(rigaStagger, new Label(), "stagger-nome");
            tacche = Dentro(rigaStagger, new VisualElement(), "riga");
            tacche.style.flexGrow = 1;
            for (int i = 0; i < Numeri.StaggerPieno; i++) Dentro(tacche, new VisualElement(), "stagger");
            lancioNemico = Dentro(alto, new BarraLancio("avversario"), "lancio");
        }

        void CostruisciBasso(VisualElement hud)
        {
            basso = Dentro(hud, new VisualElement { pickingMode = PickingMode.Ignore }, "basso");
            lancioMio = Dentro(basso, new BarraLancio("mio"), "lancio");
            effettiMiei = Dentro(basso, new VisualElement(), "effetti");
            mie = Dentro(basso, new Foglietto(11), "mie");
            vita = Dentro(mie, new Barra("vita"), "vita");
            risorsa = Dentro(mie, new Barra("risorsa"), "risorsa");
            var posti = Dentro(basso, new VisualElement(), "posti");
            parata = Dentro(posti, new Slot("", "piccolo", true), "piccolo");
            schivata = Dentro(posti, new Slot("", "piccolo", true), "piccolo");
            scatto = Dentro(posti, new Slot("", "piccolo", true), "piccolo");
            salto = Dentro(posti, new Slot("", "piccolo", true), "piccolo");
            Dentro(posti, new VisualElement(), "distacco");
            for (int i = 0; i < SetSpell.Posti; i++)
            {
                bool ultimate = i == SetSpell.Posti - 1;
                spell[i] = Dentro(posti, new Slot("", ultimate ? "grande" : "normale", ultimate), "slot");
            }
        }

        void CostruisciAiuto(VisualElement hud)
        {
            aiuto = Dentro(hud, new Foglietto(13), "aiuto");
            for (int i = 0; i < 7; i++) aiuto.Add(new Label());
        }

        // I nomi dei tasti si rileggono solo quando qualcuno li cambia nelle opzioni.
        void LeggiTasti()
        {
            if (tastiLetti == Tasti.Versione) return;
            tastiLetti = Tasti.Versione;
            for (int i = 0; i < spell.Length; i++) spell[i].ImpostaTasto(Tasti.Nome(Tasti.Spell[i]));
            parata.ImpostaTasto(Tasti.Nome("Para"));
            schivata.ImpostaTasto(Tasti.Nome("Schiva"));
            scatto.ImpostaTasto(Tasti.Nome("Sprint"));
            salto.ImpostaTasto(Tasti.Nome("Jump"));
            segnale.ImpostaTasti(Tasti.Nome("Para"), Tasti.Nome("Schiva"));
            string[] righe =
            {
                Tasti.Nome("Para") + "  para: ferma chi sta castando", Tasti.Nome("Annulla") + "  annulla il tuo lancio", Tasti.Nome("Spiega") + "  tieni premuto: cosa fanno le spell", Tasti.Nome("Cambia") + "  cambia personaggio e spell",
                Tasti.Nome("Computer") + "  avversario comandato dal computer", "Esc  opzioni, tasti e uscita", Tasti.Nome("Aiuto") + "  nascondi questo foglietto"
            };
            for (int i = 0; i < righe.Length; i++) ((Label)aiuto[aiuto.childCount - righe.Length + i]).text = righe[i];
        }

        // ---------- aggiornamento ----------

        void Update()
        {
            // Da spettatori si vede tutto con gli occhi di chi si segue.
            PersonaggioInRete io = Vista.Protagonista;
            bool spettatore = io != PersonaggioInRete.Locale;
            bool sceglie = spettatore ? TelecameraGiocatore.SchermataAperta : io != null && (io.ComandiSospesi || io.Incontro == 0);
            Mostra(hud, !sceglie);
            if (sceglie) return;
            LeggiTasti();
            Tastiera();
            bool pronto = io != null && io.Azione.risorsa + io.Combattente.vita > 0f;
            basso.style.display = foglioMappa.style.display = mirino.style.display = pronto ? DisplayStyle.Flex : DisplayStyle.None;
            if (!pronto) { nemico.style.display = segnale.style.display = lancioNemico.style.display = targhe.style.display = spiegazioni.style.display = DisplayStyle.None; return; }

            uint ora = AnimaFigura.OraDi(io);
            basso.style.scale = new Scale(Vector3.one * OpzioniGioco.Grandezza);
            veli.Aggiorna(io.Combattente, ora);
            AggiornaMie(io, ora);
            AggiornaTarghe(io);
            AggiornaNemico(io);
            AggiornaScritte(io);
            Spiega(io, spettatore);
            pennellata.Aggiorna();
            AggiornaDifesa(io, ora);
            AggiornaIncontro(io, ora);
            AggiornaRete(io, ora);
            AggiornaNumeri();
            if (!spettatore) AvvisaSeImpedito(io, ora);
            Mostra(mirino, !spettatore);
            Mostra(aiuto, aiutoAperto && !spettatore && TorneoInRete.Attuale == null);

            foglioMappa.style.display = OpzioniGioco.Minimappa ? DisplayStyle.Flex : DisplayStyle.None;
            if (OpzioniGioco.Minimappa) mappa.Aggiorna();
            grido.style.display = Time.unscaledTime < gridoFino && !pennellata.Visibile ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Tastiera()
        {
            if (Tasti.Azione("Aiuto").WasPressedThisFrame()) aiutoAperto = !aiutoAperto;
            if (PersonaggioInRete.Locale == null || IncontroInRete.Attuale == null) return;
            if (Tasti.Azione("Computer").WasPressedThisFrame() && IncontroInRete.Attuale.Fase == Fase.Attesa) AvvioSessione.Attuale.Ordina(Ordine.Computer);
            if (!Tasti.Azione("Cambia").WasPressedThisFrame()) return;
            // Togliere la conferma riapre la schermata di scelta.
            if (IncontroInRete.Attuale.Fase == Fase.Attesa) PersonaggioInRete.Locale.ProntoPer = 0;
            else Grida("Si cambia tra un duello e l'altro", 1.4f);
        }

        void Grida(string testo, float secondi = 1.1f)
        {
            grido.text = testo;
            gridoFino = Time.unscaledTime + secondi;
        }

        static float VitaMassima(PersonaggioInRete p) => Numeri.Vita * (1f + p.Doti.vita);
        static string Intero(float x) => Mathf.CeilToInt(x).ToString();
        static Color ColoreRisorsa(Sottoclasse s) => Tavolozza.RisorsaDi(s);
        static string NomeRisorsa(Sottoclasse s) => Schede.RisorsaDaMostrare(s);

        void AggiornaMie(PersonaggioInRete io, uint ora)
        {
            StatoCombattente s = io.Combattente;
            StatoAzione a = io.Azione;
            StatoMovimento m = io.Corsa;
            float quota = s.vita / VitaMassima(io);
            string testoVita = s.scudo > 0f ? $"{Intero(s.vita)} + {Intero(s.scudo)}" : $"{Intero(s.vita)} / {VitaMassima(io):0}";
            vita.Imposta(quota, quota < 0.3f ? Tavolozza.Sigillo : Tavolozza.China, testoVita, Intero(quota * 100f) + "%");
            risorsa.Imposta(a.risorsa / Numeri.RisorsaMassima, ColoreRisorsa(io.Sottoclasse), NomeRisorsa(io.Sottoclasse), Mathf.FloorToInt(a.risorsa).ToString());
            Mostra(mie, OpzioniGioco.BarreFisse);
            Mostra(effettiMiei, OpzioniGioco.BarreFisse);
            if (OpzioniGioco.BarreFisse) ScriviEffetti(effettiMiei, s, a, ora);

            Color colore = Tavolozza.Di(Schede.ElementoDi(io.Sottoclasse));
            for (int i = 0; i < SetSpell.Posti; i++)
            {
                Spell x = Schede.Trova(io.Set[i + 1]);
                // All'inizio del torneo si hanno solo tre spell: i posti vuoti non si mostrano.
                Mostra(spell[i], x != null);
                spell[i].ImpostaLancio(x);
                if (x == null) continue;
                float mancano = Tempo.Mancano(a.Pronta(i + 1), ora), ricarica = Azioni.RicaricaDi(x, io.Set, io.Doti);
                spell[i].Imposta(Icone.Di(x), colore, mancano / ricarica, mancano, x.costo > 0f ? Intero(Azioni.CostoOra(x, a)) : "", a.risorsa < Azioni.CostoOra(x, a) || s.SenzaSpell(ora) && !x.sempre || io.FuoriPortata(i + 1), a.azione == x.id);
            }

            ParametriMovimento p = ParametriMovimento.Base;
            lancioMio.Aggiorna(a, s, ora, false, true);
            Mossa(parata, Icone.Scudo, Tempo.Mancano(a.parataPronta, ora), Numeri.RicaricaParata);
            Mossa(schivata, Icone.Schivata, Tempo.Mancano(a.schivataPronta, ora), Numeri.RicaricaSchivata);
            Mossa(scatto, Icone.Scatto, Tempo.Mancano(m.scattoPronto, ora), p.ricaricaScatto);
            Mossa(salto, Icone.Salto, Tempo.Mancano(m.saltoPronto, ora), p.ricaricaSalto);
        }

        static void Mossa(Slot slot, string icona, float mancano, float totale) => slot.Imposta(icona, Tavolozza.China, mancano / totale, mancano, "", false, false);

        void AggiornaNemico(PersonaggioInRete io)
        {
            PersonaggioInRete n = io == PersonaggioInRete.Locale ? aggancio.Bersaglio : null;
            if (n == null)
                foreach (PersonaggioInRete x in PersonaggioInRete.Tutti)
                    if (io.Contro(x) && (n == null || Vector3.Distance(x.transform.position, io.transform.position) < Vector3.Distance(n.transform.position, io.transform.position))) n = x;
            nemico.style.display = n != null ? DisplayStyle.Flex : DisplayStyle.None;
            // Se la sua targa non si vede, perché è fuori dallo schermo o nascosto, le stesse notizie tornano in alto.
            bool inAlto = n != null && (OpzioniGioco.BarreFisse || !(targaDi.TryGetValue(n, out Targa sua) && sua.style.display == DisplayStyle.Flex));
            nemico.style.display = inAlto ? DisplayStyle.Flex : DisplayStyle.None;
            if (!inAlto) { lancioNemico.style.display = DisplayStyle.None; return; }

            uint ora = AnimaFigura.OraDi(n);
            StatoCombattente s = n.Combattente;
            AggiornaLancioNemico(io, n, ora);
            nomeNemico.text = n.Nome + " · " + Schede.NomeDi(n.Sottoclasse);
            float quota = s.vita / VitaMassima(n);
            Mostra(vitaNemico, OpzioniGioco.VitaAvversario);
            vitaNemico.Imposta(quota, Tavolozza.Sigillo, s.scudo > 0f ? $"{Intero(s.vita)} + {Intero(s.scudo)}" : $"{Intero(s.vita)} / {VitaMassima(n):0}", Intero(quota * 100f) + "%");
            Mostra(risorsaNemico, OpzioniGioco.RisorsaAvversario);
            risorsaNemico.Imposta(n.Azione.risorsa / Numeri.RisorsaMassima, ColoreRisorsa(n.Sottoclasse), NomeRisorsa(n.Sottoclasse));
            Mostra(effettiNemico, OpzioniGioco.EffettiAvversario);
            ScriviEffetti(effettiNemico, s, n.Azione, ora);

            // La barra dello stagger compare solo quando si sta riempiendo.
            Mostra(rigaStagger, OpzioniGioco.Stagger);
            rigaStagger.style.visibility = s.stagger > 0 ? Visibility.Visible : Visibility.Hidden;
            bool pieno = s.stagger >= Numeri.StaggerPieno;
            nomeStagger.text = pieno ? "Pronto! " + Tempo.Mancano(s.staggerProntoFino, ora).ToString("0") : $"Stagger {s.stagger}/{Numeri.StaggerPieno}";
            for (int i = 0; i < tacche.childCount; i++)
                tacche[i].style.backgroundColor = i >= s.stagger ? Tavolozza.Grigio : pieno ? Tavolozza.Sigillo : Tavolozza.China;
        }

        static bool SiPuoFermare(PersonaggioInRete io)
        {
            uint ora = AnimaFigura.OraDi(io);
            return io.Combattente.castIstanza != 0 && ora >= io.Azione.parataPronta && io.Combattente.PuoAgire(ora);
        }

        // Chi è nascosto non mostra la barra di lancio, e non si può fermare.
        void AggiornaLancioNemico(PersonaggioInRete io, PersonaggioInRete n, uint ora)
        {
            bool casta = lancioNemico.Aggiorna(n.Azione, n.Combattente, ora, SiPuoFermare(io), OpzioniGioco.NomiSpell);
            Mostra(lancioNemico, casta && Vista.SiVede(n));
        }

        // ---------- targhe sopra la testa ----------

        void AggiornaTarghe(PersonaggioInRete io)
        {
            targhe.style.display = DisplayStyle.Flex;
            Camera camera = Camera.main;
            bool siFerma = SiPuoFermare(io);
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                if (p != io && !io.Contro(p)) continue;
                if (!targaDi.TryGetValue(p, out Targa t)) { t = targaDi[p] = new Targa(); targhe.Add(t); t.EnableInClassList("mia", p == PersonaggioInRete.Locale); }
                AnimaFigura figura = AnimaFigura.Di(p);
                StatoCombattente s = p.Combattente;
                bool si = camera != null && figura != null && s.vita > 0f && Vista.SiVede(p);
                Vector3 testa = si ? figura.SopraLaTesta : default;
                if (si) { Vector3 v = camera.WorldToViewportPoint(testa); si = v.z > 0f && v.x is > 0.03f and < 0.97f && v.y is > 0.02f and < 1.06f; }
                Mostra(t, si);
                if (!si) continue;

                uint ora = AnimaFigura.OraDi(p);
                bool mio = p == io, vita = mio || OpzioniGioco.VitaAvversario, risorsa = mio || OpzioniGioco.RisorsaAvversario;
                float quota = s.vita / VitaMassima(p);
                t.nome.Scrivi(mio ? "" : p.Nome);
                Mostra(t.nome, !mio);
                Mostra(t.vita, vita);
                if (vita) t.vita.Imposta(quota, mio && quota >= 0.3f ? Tavolozza.China : Tavolozza.Sigillo, s.scudo > 0f ? $"{Intero(s.vita)} + {Intero(s.scudo)}" : Intero(s.vita));
                Mostra(t.risorsa, risorsa);
                if (risorsa) t.risorsa.Imposta(p.Azione.risorsa / Numeri.RisorsaMassima, ColoreRisorsa(p.Sottoclasse));
                bool effetti = mio || OpzioniGioco.EffettiAvversario;
                Mostra(t.effetti, effetti);
                if (effetti) ScriviEffetti(t.effetti, s, p.Azione, ora);
                Mostra(t.tacche, !mio && OpzioniGioco.Stagger && s.stagger > 0);
                for (int i = 0; i < t.tacche.childCount; i++)
                    t.tacche[i].style.backgroundColor = i >= s.stagger ? Tavolozza.Grigio : s.stagger >= Numeri.StaggerPieno ? Tavolozza.Sigillo : Tavolozza.China;
                // Il proprio lancio sta già grande in basso, vicino alle spell.
                if (mio) Mostra(t.lancio, false); else t.lancio.Aggiorna(p.Azione, s, ora, siFerma, OpzioniGioco.NomiSpell);

                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(radice.panel, testa, camera);
                punto.y = Mathf.Max(punto.y, mio ? 150f : 190f);
                t.Posa(punto, Vector3.Distance(camera.transform.position, testa), OpzioniGioco.Grandezza * (mio ? 0.82f : 1f));
            }
            andati.Clear();
            foreach (PersonaggioInRete p in targaDi.Keys) if (p == null || p != io && !io.Contro(p)) andati.Add(p);
            foreach (PersonaggioInRete p in andati) { targaDi[p].RemoveFromHierarchy(); targaDi.Remove(p); prima.Remove(p); cure.Remove(p); }
        }

        // ---------- cosa è successo ----------

        static readonly Color Viola = new(0.42f, 0.2f, 0.66f);

        // Ogni blocco che comincia si annuncia con il suo nome e quanto dura; le cure si sommano prima di comparire.
        void AggiornaScritte(PersonaggioInRete io)
        {
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                if (p != io && !io.Contro(p)) continue;
                StatoCombattente s = p.Combattente;
                StatoAzione a = p.Azione;
                uint ora = AnimaFigura.OraDi(p);
                bool vede = Vista.SiVede(p);
                if (prima.TryGetValue(p, out StatoCombattente v) && vede)
                {
                    void Nuovo(string nome, uint era, uint fino, Color colore)
                    {
                        float dura = Tempo.Mancano(fino, ora);
                        // Le zone rinnovano il loro effetto a ogni istante: lì il nome accanto alla barra basta.
                        if (era <= ora && dura >= 0.35f) Scrivi(p, $"{nome} {dura.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',')} s", colore, 34f, 0.75f);
                    }
                    Nuovo("Bloccato", v.radicatoFino, s.radicatoFino, Viola);
                    Nuovo("Congelato", v.congelatoFino, s.congelatoFino, Tavolozza.Acqua);
                    Nuovo("Stordito", v.storditoFino, s.storditoFino, Viola);
                    Nuovo("In aria", v.inAriaFino, s.inAriaFino, Viola);
                    for (int i = 1; i <= (int)Stati.UltimoSubito; i++) Nuovo(Stati.Nome((Stato)i), v.stati[(Stato)i], s.stati[(Stato)i], (Stato)i == Stato.Silenziato ? Tavolozza.Difesa : Viola);

                    cure.TryGetValue(p, out var cura);
                    float presa = s.vita - v.vita;
                    if (presa > 0.01f && v.vita > 0f && presa < 250f) { if (cura.somma <= 0f) cura.da = Time.time; cura.somma += presa; }
                    if (cura.somma > 0f && Time.time - cura.da > 0.5f) { if (cura.somma >= 3f) Scrivi(p, "+" + Intero(cura.somma), Tavolozza.Cura, Mathf.Lerp(28f, 48f, cura.somma / 100f)); cura.somma = 0f; }
                    cure[p] = cura;
                }
                prima[p] = s;

                Spell spell = a.StaCastando(ora) ? Schede.Trova(a.azione) : null;
                ultimateViste.TryGetValue(p, out uint vista);
                if (spell is not { Ultimate: true } || a.inizio == vista || !vede) continue;
                ultimateViste[p] = a.inizio;
                pennellata.Scrivi(spell.nome, p == PersonaggioInRete.Locale ? "" : p.Nome, Tavolozza.Di(Schede.ElementoDi(spell.sottoclasse)));
            }
        }

        void Spiega(PersonaggioInRete io, bool spettatore)
        {
            bool si = !spettatore && Tasti.Azione("Spiega").IsPressed();
            Mostra(spiegazioni, si);
            if (!si) return;
            for (int i = 0; i < SetSpell.Posti; i++)
                ((RigaSpell)spiegazioni[spiegazioni.childCount - SetSpell.Posti + i]).Imposta(Schede.Trova(io.Set[i + 1]), Tasti.Nome(Tasti.Spell[i]), io.Set, io.Doti);
        }

        static void Mostra(VisualElement e, bool si) => e.style.display = si ? DisplayStyle.Flex : DisplayStyle.None;

        static readonly List<(string, bool)> vociEffetti = new();

        static void ScriviEffetti(VisualElement dove, in StatoCombattente s, in StatoAzione a, uint ora)
        {
            vociEffetti.Clear();
            void Voce(string nome, uint fino, bool male) { if (ora < fino) vociEffetti.Add(($"{nome} {Mathf.CeilToInt(Tempo.Mancano(fino, ora))}", male)); }
            if (s.scudo > 0f) Voce("Scudo", s.scudoFino, false);
            Voce("Bozzolo", s.bozzoloFino, false);
            Voce("Basalto", s.basaltoFino, false);
            Voce("Cuore di magma", s.cuoreDiMagmaFino, false);
            Voce("Cuore gelido", s.cuoreGelidoFino, false);
            if (ora < s.veloceFino) vociEffetti.Add(("Veloce", false));
            for (int i = (int)Stati.UltimoSubito + 1; i <= Stati.Quanti; i++) Voce(Stati.Nome((Stato)i), s.stati[(Stato)i], false);
            if (a.mutata) vociEffetti.Add(("Prossima forma", false));
            if (a.sovraccarichi > 0) vociEffetti.Add(($"Sovraccarico x{a.sovraccarichi}", false));
            if (s.stelle > 0) vociEffetti.Add(($"Stelle {s.stelle}", false));
            Voce("Stordito", s.storditoFino, true);
            Voce("Congelato", s.congelatoFino, true);
            Voce("In aria", s.inAriaFino, true);
            Voce("Bloccato", s.radicatoFino, true);
            Voce("Brucia", s.bruciaFino, true);
            for (int i = 1; i <= (int)Stati.UltimoSubito; i++) Voce(Stati.Nome((Stato)i), s.stati[(Stato)i], true);
            if (ora < s.fangoFino && s.fango > 0) vociEffetti.Add(($"Fango x{s.fango}", true));
            if (s.schegge > 0) vociEffetti.Add(($"Schegge x{s.schegge}", true));
            if (ora < s.scivolaFino) vociEffetti.Add(("Scivola", true));
            if (ora < s.rallentatoFino) vociEffetti.Add(($"Lento {Mathf.RoundToInt(s.rallentamento * 100f)}%", true));

            while (dove.childCount < vociEffetti.Count) Dentro(dove, new Label(), "effetto");
            for (int i = 0; i < dove.childCount; i++)
            {
                var l = (Label)dove[i];
                bool c = i < vociEffetti.Count;
                Mostra(l, c);
                if (!c) continue;
                if (l.text != vociEffetti[i].Item1) l.text = vociEffetti[i].Item1;
                l.EnableInClassList("male", vociEffetti[i].Item2);
            }
        }

        void AggiornaDifesa(PersonaggioInRete io, uint ora)
        {
            StatoCombattente s = io.Combattente;
            StatoAzione a = io.Azione;
            bool aperta = s.minacciaIstanza != 0 && a.difesaIstanza != s.minacciaIstanza && ora >= s.minacciaApertura && ora <= s.minacciaImpatto && s.PuoAgire(ora);
            Mostra(segnale, aperta);
            if (!aperta) return;

            uint resta = s.minacciaImpatto - ora, totale = s.minacciaImpatto - s.minacciaApertura;
            Vector3 origine = -s.minacciaDa;
            float angolo = Mathf.Atan2(origine.x, origine.z) * Mathf.Rad2Deg - io.AngoloVista;
            string nome = !OpzioniGioco.NomiSpell ? "" : s.minacciaSpell == Azioni.AttaccoBase ? "Attacco base" : Schede.Trova(s.minacciaSpell)?.nome ?? "";
            segnale.Imposta(resta / (float)totale, resta <= Tempo.Istanti(Numeri.FinestraPerfetta), ora >= a.parataPronta && resta <= Tempo.Istanti(Numeri.FinestraParata), ora >= a.schivataPronta, angolo, nome);
        }

        void AggiornaIncontro(PersonaggioInRete io, uint ora)
        {
            IncontroInRete i = IncontroInRete.Attuale;
            if (i == null) return;
            float mancano = Tempo.Mancano(i.Stato.fine, ora);
            int secondi = Mathf.CeilToInt(i.Fase == Fase.InCorso ? mancano : i.Fase == Fase.Finito ? 0f : Numeri.DurataMatch);
            string t = $"{secondi / 60}:{secondi % 60:00}";
            if (tempo.text != t) tempo.text = t;

            string a = i.Fase switch
            {
                Fase.ContoAllaRovescia => Mathf.CeilToInt(mancano).ToString(),
                // Nel torneo non c'è una schermata di fine: basta la scritta, poi si torna al tabellone.
                Fase.Finito when TorneoInRete.Attuale != null => i.Stato.vincitore == io.Numero ? "Vittoria" : "Sconfitta",
                Fase.InCorso when mancano > Numeri.DurataMatch - 0.8f => "Via!",
                _ => ""
            };
            if (annuncio.text != a) annuncio.text = a;
            Mostra(annuncio, a.Length > 0);
        }

        // Chi gioca deve sapere se il problema è la rete: sua o dell'altro.
        void AggiornaRete(PersonaggioInRete io, uint ora)
        {
            string t = "";
            PersonaggioInRete assente = null;
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti) if (io.Contro(p) && p.Assente != 0) assente = p;
            if (assente != null && IncontroInRete.Attuale.Fase == Fase.InCorso && ora < assente.Assente) t = $"{assente.Nome} ha perso la connessione: può rientrare entro {Mathf.CeilToInt(Tempo.Mancano(assente.Assente, ora))} s";
            else if (Netcode.IsClientRole && !Netcode.IsServerRole && Netcode.LocalConnection.RTT > 150f) t = $"Connessione lenta: {Netcode.LocalConnection.RTT:0} millisecondi";
            rete.Scrivi(t);
            rete.Mostra(t.Length > 0);
        }

        // ---------- messaggi e numeri ----------

        void AvvisaSeImpedito(PersonaggioInRete io, uint ora)
        {
            premute ??= System.Array.ConvertAll(Tasti.Spell, Tasti.Azione);
            for (int i = 0; i < premute.Length; i++)
            {
                if (!premute[i].WasPressedThisFrame()) continue;
                string motivo = Azioni.Impedimento(io.Azione, io.Combattente, io.Set, i + 1, ora) ?? (io.FuoriPortata(i + 1) ? "Troppo lontano" : null);
                if (motivo != null && io.Azione.azione != io.Set[i + 1]) Grida(motivo, 0.9f);
                else if (motivo == null) Grida(Schede.Trova(io.Set[i + 1]).nome);
            }
        }

        // Una scritta che sale dalla testa di un personaggio e svanisce.
        // Un effetto parte più in alto del danno, così i due non si coprono.
        void Scrivi(PersonaggioInRete p, string testo, Color colore, float grande, float su = 0f)
        {
            var l = Dentro(numeri, new Label(testo) { pickingMode = PickingMode.Ignore }, "numero");
            l.style.color = colore;
            l.style.fontSize = grande;
            volanti.Add((l, p.transform.position + Vector3.up * (1.9f + su) + Random.insideUnitSphere * 0.3f, Time.time));
        }

        void AggiornaNumeri()
        {
            foreach (PersonaggioInRete p in PersonaggioInRete.Tutti)
            {
                if (p.Incontro != IncontroInRete.Attuale?.Stato.numero) continue;
                StatoCombattente s = p.Combattente;
                if (ultimeInterruzioni.TryGetValue(p, out uint fermato) && s.interrottoIstante > fermato) Scrivi(p, "Interrotto!", Tavolozza.Difesa, 44f, 0.75f);
                ultimeInterruzioni[p] = s.interrottoIstante;
                if (!ultimiColpi.TryGetValue(p, out uint ultimo)) { ultimiColpi[p] = s.colpitoIstante; continue; }
                if (ultimo == s.colpitoIstante) continue;
                ultimiColpi[p] = s.colpitoIstante;
                if (!OpzioniGioco.NumeriDanno || s.colpitoIstante == 0) continue;

                var reazione = (Reazione)s.colpitoReazione;
                string testo = reazione == Reazione.Schivata ? "Schivato" : reazione == Reazione.Parata ? "Parato " + Intero(s.colpitoDanno) : Intero(s.colpitoDanno);
                Scrivi(p, testo, reazione is Reazione.Schivata or Reazione.Parata ? Tavolozza.Difesa : p == PersonaggioInRete.Locale ? Tavolozza.Sigillo : Tavolozza.China, Mathf.Lerp(28f, 62f, Mathf.InverseLerp(5f, 150f, s.colpitoDanno)));
            }

            Camera camera = Camera.main;
            for (int i = volanti.Count - 1; i >= 0; i--)
            {
                (Label l, Vector3 dove, float nato) = volanti[i];
                float eta = Time.time - nato;
                if (eta > 0.95f || camera == null) { l.RemoveFromHierarchy(); volanti.RemoveAt(i); continue; }
                Vector3 mondo = dove + Vector3.up * (eta * 1.3f);
                bool davanti = camera.WorldToViewportPoint(mondo).z > 0f;
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(radice.panel, mondo, camera);
                l.style.left = punto.x - 24f;
                l.style.top = punto.y;
                l.style.opacity = davanti ? Mathf.Clamp01((0.95f - eta) * 3f) : 0f;
            }
        }
    }
}
