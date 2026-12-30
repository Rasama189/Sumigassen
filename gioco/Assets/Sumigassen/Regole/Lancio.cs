using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// I mattoni con cui sono fatte le spell. Una scheda li combina: per esempio un'area più tre pozze.
    /// Aggiungere un mattone qui lo rende disponibile a tutte le sottoclassi.
    /// </summary>
    public sealed class Lancio
    {
        readonly Combattimento c;
        readonly uint istanza;
        internal bool haColpito;

        public Combattente Autore { get; }
        public Spell Spell { get; }
        /// <summary>Dove si è mirato, entro la portata e a terra.</summary>
        public Vector3 Punto { get; }
        /// <summary>Verso dove si è mirato, in orizzontale.</summary>
        public Vector3 Verso { get; }
        /// <summary>Il centro dell'arena.</summary>
        public Vector3 Centro => c.centro;
        public Vector3 Qui => Autore.posizione;
        public uint Ora => c.Ora;

        internal Lancio(Combattimento c, Combattente autore, Spell spell)
        {
            this.c = c;
            Autore = autore;
            Spell = spell;
            istanza = autore.a.inizio;
            Verso = Quaternion.Euler(0f, autore.a.angolo, 0f) * Vector3.forward;
            Punto = spell.portata > 0f ? c.Limita(autore, autore.a.mira, spell.portata) : autore.posizione;
        }

        /// <summary>Un punto sulla circonferenza attorno a un centro. Giro va da 0 a 1.</summary>
        public Vector3 Attorno(Vector3 centro, float raggio, float giro) =>
            centro + Quaternion.Euler(0f, giro * 360f, 0f) * Verso * raggio;

        public Vector3 Gira(float gradi) => Quaternion.Euler(0f, gradi, 0f) * Verso;
        public Vector3 SulFoglio(Vector3 p) => c.SulFoglio(p);

        public void Interrompi(Combattente v) => c.Interrompi(v);

        // Se chi lancia nel frattempo è stato eliminato, il resto della spell non parte.
        public void Dopo(float secondi, Action cosa) => c.Programma(secondi, () => { if (Autore.Vivo) cosa(); });

        public void Ripeti(int volte, float ogni, Action<int> cosa)
        {
            for (int i = 0; i < volte; i++)
            {
                int quale = i;
                if (i == 0) cosa(0); else Dopo(i * ogni, () => cosa(quale));
            }
        }

        /// <summary>La spell può uscire nella forma normale, in quella mutata o in entrambe.</summary>
        public void Forme(Action normale, Action mutata)
        {
            if (Autore.a.forma != 1) normale();
            if (Autore.a.forma != 0) mutata();
        }

        /// <summary>L'avversario a cui è rivolta la spell, se lo si vede entro la portata.</summary>
        public Combattente Bersaglio => c.TrovaBersaglio(Autore, Spell.portata > 0f ? Spell.portata : 60f);
        /// <summary>L'avversario più vicino, ovunque sia e anche se non si vede.</summary>
        public Combattente Avversario
        {
            get
            {
                Combattente migliore = null;
                foreach (Combattente v in c.Combattenti)
                    if (c.Nemico(Autore, v) && (migliore == null || Combattimento.Distanza(v.posizione, Qui) < Combattimento.Distanza(migliore.posizione, Qui))) migliore = v;
                return migliore;
            }
        }

        public IEnumerable<Combattente> Avversari()
        {
            foreach (Combattente v in c.Combattenti) if (c.Nemico(Autore, v)) yield return v;
        }

        // ---------- compagni ----------

        Combattente beneficiario;
        /// <summary>A chi vanno cure e protezioni: chi lancia, oppure un compagno se la spell può andargli e si gioca in squadra.</summary>
        public Combattente Beneficiario => beneficiario ??= c.ScegliBeneficiario(Autore, Spell);
        /// <summary>Il compagno a cui è rivolta la spell, null se non ce n'è uno.</summary>
        public Combattente Compagno => c.ScegliCompagno(Autore, Numeri.PortataCompagno);

        /// <summary>Cura anche i compagni vicini a un punto.</summary>
        public void CuraCompagni(Vector3 dove, float raggio, float quanto)
        {
            foreach (Combattente v in c.Combattenti) if (c.Alleato(Autore, v) && Combattimento.Distanza(v.posizione, dove) <= raggio) c.CuraDa(Autore, v, quanto);
        }

        /// <summary>Conta come andata a segno anche se non c'è un colpo diretto: la serie non si interrompe.</summary>
        public void Riuscita() => haColpito = true;

        // ---------- colpi ----------

        /// <summary>Colpo in mischia davanti a sé.</summary>
        public bool Mischia(float portata, float angolo, Effetti e, Action<Combattente> poi = null)
        {
            bool preso = c.Mischia(Autore, portata, angolo, e, Spell.id, istanza, poi);
            haColpito |= preso;
            return preso;
        }

        /// <summary>Colpo che raggiunge da solo il bersaglio agganciato, se è in vista.</summary>
        public bool ColpisciBersaglio(Effetti e, Action<Combattente> poi = null, bool ancheDietroIMuri = false)
        {
            Combattente v = c.TrovaBersaglio(Autore, Spell.portata, ancheDietroIMuri);
            if (v == null || !ancheDietroIMuri && c.MuroInMezzo(Autore, Autore.Petto, v.Petto))
            {
                // Se in mezzo c'è della roccia, il colpo lo prende lei.
                Combattente dietro = c.TrovaBersaglio(Autore, Spell.portata, true);
                if (dietro != null && c.RocciaInMezzo(Autore.Petto, dietro.Petto) is { } roccia) c.InvestiColate(Spell, roccia.posizione + Vector3.up * 0.2f, 0.1f, e.danno, true);
                return false;
            }
            c.Sospendi(Autore, v, e, Spell.id, istanza, Autore.posizione, false, poi);
            Lampo(v.posizione, 1.2f);
            haColpito = true;
            return true;
        }

        /// <summary>Colpisce subito qualcuno che è già stato preso: la seconda parte di una spell, senza difesa.</summary>
        public void Colpisci(Combattente v, Effetti e, float lampo = 0f)
        {
            if (!v.Vivo) return;
            Vector3 verso = v.posizione - Autore.posizione;
            verso.y = 0f;
            c.ApplicaEffetti(Autore, v, e, Spell.id, istanza, verso.sqrMagnitude > 0.01f ? verso.normalized : Verso, false);
            if (lampo > 0f) Lampo(v.posizione, lampo);
        }

        /// <summary>Un colpo che arriverà tra un po', con il suo avviso. Per esempio l'ultimo di una raffica.</summary>
        public void Annuncia(Combattente v, float tra, Effetti e, Func<bool> arriva, Action<Combattente> poi = null) =>
            c.Annuncia(Autore, v, tra, e, Spell.id, () => Autore.posizione, () => Autore.Vivo && arriva(), poi);

        /// <summary>Colpisce tutti entro un raggio.</summary>
        public bool Area(Vector3 centro, float raggio, Effetti e, Action<Combattente> poi = null, bool mostra = true)
        {
            if (mostra) Lampo(centro, raggio);
            bool preso = false;
            foreach (Combattente v in Avversari())
            {
                Vector3 d = v.posizione - centro;
                if (Mathf.Abs(d.y) > 3f || v.s.Ha(Stato.InVolo, Ora)) continue;
                d.y = 0f;
                if (d.magnitude > raggio + 0.4f) continue;
                c.Sospendi(Autore, v, e, Spell.id, istanza, centro, false, poi);
                preso = true;
            }
            foreach (Entita x in new List<Entita>(c.Entita))
                if (x.bestia != null && x.autore != Autore && !x.finita && Combattimento.Distanza(x.posizione, centro) <= raggio) c.ColpisciBestia(x, Autore, e.danno, Spell.id);
            c.InvestiColate(Spell, centro, raggio, e.danno, e.reazione == Reazione.Pesante);
            haColpito |= preso;
            return preso;
        }

        /// <summary>Colpisce in un istante tutta una linea davanti a sé.</summary>
        public bool Linea(float lunga, float larga, Effetti e, Action<Combattente> poi = null, float gradi = 0f, bool attraversaMuri = false, Vector3? da = null)
        {
            Vector3 partenza = da ?? Qui, verso = Gira(gradi);
            Entita l = c.Crea(GenereEntita.Linea, Autore, Spell.id, partenza, verso, 0.6f);
            l.dati.lunghezza = lunga;
            l.dati.larghezza = larga;
            c.Mostra(l);
            bool preso = c.InLinea(Autore, partenza, verso, lunga, larga / 2f, e, Spell.id, istanza, attraversaMuri, poi);
            haColpito |= preso;
            return preso;
        }

        /// <summary>Un raggio che resta acceso finché dura il canale della spell, e gira con chi lo lancia.</summary>
        public void Raggio(float lungo, float largo, Effetti ogniQuarto)
        {
            haColpito = true;
            Entita r = c.Crea(GenereEntita.Raggio, Autore, Spell.id, Qui, Verso, Spell.canale);
            r.dati.lunghezza = lungo;
            r.dati.larghezza = largo;
            r.istanza = istanza;
            r.effetti = ogniQuarto;
            // Se alla fine non ha toccato nessuno, per l'ultimate è un fallimento.
            r.allaFine = () => { if (r.giaColpiti.Count == 0) c.AzzeraSerie(Autore); };
            c.Mostra(r);
        }

        public void Proiettile(float velocita, float raggio, Effetti e, int quanti = 1, float intervallo = 0f, float apertura = 0f, Volo volo = null)
        {
            haColpito = true; // La serie si azzera quando il proiettile manca, non adesso.
            volo ??= new Volo();
            for (int i = 0; i < quanti; i++)
            {
                float scarto = quanti == 1 ? 0f : Mathf.Lerp(-apertura, apertura, i / (quanti - 1f));
                if (i == 0) Spara(scarto); else Dopo(i * intervallo, () => Spara(scarto));
            }

            void Spara(float scarto)
            {
                Vector3 partenza = volo.da ?? Autore.Petto + Verso * 0.6f;
                Vector3 verso = volo.verso ?? Autore.a.mira + Vector3.up - partenza;
                // Mirando ai propri piedi il proiettile partirebbe verso terra: si tiene quasi orizzontale.
                verso = verso.sqrMagnitude > (volo.verso.HasValue ? 0.01f : 1f) ? verso.normalized : Verso;
                verso.y = Mathf.Clamp(verso.y, -0.5f, 0.5f);
                verso = Quaternion.Euler(0f, scarto, 0f) * verso.normalized;
                float portata = Spell.portata > 0f ? Spell.portata : 25f;
                float vita = volo.durata > 0f ? volo.durata : (portata * (volo.ritorna ? 2.4f : 1f) + 1f) / velocita * (1 + volo.rimbalzi) + 0.5f;
                Entita p = c.Crea(GenereEntita.Proiettile, Autore, Spell.id, partenza, verso, vita);
                p.istanza = volo.istanzaPropria ? c.NuovaIstanza() : istanza;
                p.volo = volo;
                p.dati.velocita = velocita;
                p.dati.raggio = raggio;
                p.dati.larghezza = volo.allarga;
                p.portata = volo.durata > 0f ? velocita * volo.durata : portata;
                p.effetti = e;
                c.Mostra(p);
            }
        }

        /// <summary>Un proiettile che parte da un punto qualsiasi verso un bersaglio.</summary>
        public void Schegge(Vector3 da, Vector3 verso, float velocita, float raggio, Effetti e, int quanti = 1, float apertura = 0f, float intervallo = 0f) =>
            Proiettile(velocita, raggio, e, quanti, intervallo, apertura, new Volo { da = da, verso = verso });

        /// <summary>Avvisa a terra e dopo un po' colpisce chi è rimasto lì. Non si para: bisogna spostarsi.</summary>
        public void CadeDallAlto(Vector3 punto, float raggio, float tra, Effetti e, Action<Vector3> poi = null, int variante = 0)
        {
            haColpito = true;
            Entita segno = c.Crea(GenereEntita.Segno, Autore, Spell.id, punto, Verso, tra);
            segno.dati.raggio = raggio;
            segno.dati.aspetto = variante;
            c.Mostra(segno);
            Dopo(tra, () =>
            {
                Lampo(punto, raggio);
                c.InvestiColate(Spell, punto, raggio, e.danno, e.reazione == Reazione.Pesante);
                foreach (Combattente v in new List<Combattente>(Avversari()))
                    if (Combattimento.Distanza(v.posizione, punto) <= raggio + 0.3f && !v.s.Ha(Stato.InVolo, Ora) && !(e.soloATerra && v.posizione.y - punto.y > 0.35f)) Colpisci(v, e);
                poi?.Invoke(punto);
            });
        }

        /// <summary>Corre in avanti e colpisce chi incontra.</summary>
        public void Slancio(float metri, float secondi, Effetti e, float raggio = 0.9f, bool trapassa = false, Action<Combattente> poi = null, Action manca = null)
        {
            haColpito = true;
            c.Lanciati(Autore, Spell, istanza, metri, secondi, raggio, e, trapassa, poi, manca);
        }

        /// <summary>Vola addosso a qualcuno e si ferma davanti a lui.</summary>
        public void Raggiungi(Combattente v)
        {
            Vector3 d = v.posizione - Qui;
            d.y = 0f;
            float metri = Mathf.Max(0f, d.magnitude - 1.6f);
            if (metri < 0.2f) return;
            Autore.s.spinta = d.normalized * (metri / 0.3f);
            Autore.s.spintaFino = Ora + Tempo.Istanti(0.3f);
        }

        /// <summary>Compare in un altro punto del foglio.</summary>
        public void Compare(Vector3 dove)
        {
            Lampo(Qui, 0.9f);
            Vector3 p = c.SulFoglio(dove);
            Autore.teletrasporto = p;
            Autore.posizione = Autore.precedente = p;
            Lampo(p, 0.9f);
        }

        /// <summary>Compare alle spalle di qualcuno.</summary>
        public void AlleSpalleDi(Combattente v, float distanza = 1.5f) => Compare(v.posizione - v.fronte * distanza);

        // ---------- terreno ----------

        /// <summary>
        /// Lancia una colata di lava. Le tonde vogliono raggio e altezza, il muro larghezza e altezza, la passerella lunghezza, larghezza e altezza.
        /// Senza un punto di partenza esce da sottoterra.
        /// </summary>
        public Entita Cola(FormaMateria forma, Vector3 dove, float altezza, float raggio = 0f, float larghezza = 0f, float lunghezza = 0f, float velocita = 0f, float scotta = 0f, bool dallaMano = true, Vector3? verso = null, float ritardo = 0f)
        {
            haColpito = true;
            Vector3 v = verso ?? dove - Qui;
            v.y = 0f;
            return c.Cola(Autore, Spell.id, istanza, forma, dove, v.sqrMagnitude > 0.1f ? v.normalized : Verso, dallaMano ? Autore.Petto + Vector3.up * 0.2f + Verso * 0.7f : null, raggio, larghezza, lunghezza, altezza, velocita, scotta, ritardo);
        }

        public Entita Zona(Vector3 centro, float raggio, float durata, bool ghiaccio = false, float dannoAlSecondo = 0f, float rallenta = 0f, bool scivola = false, bool ovunque = false) =>
            Zona(centro, raggio, durata, new Suolo { ghiaccio = ghiaccio, dannoAlSecondo = dannoAlSecondo, rallenta = rallenta, scivola = scivola, ovunque = ovunque });

        public Entita Zona(Vector3 centro, float raggio, float durata, Suolo suolo, int variante = 0)
        {
            haColpito = true;
            Entita z = c.Crea(GenereEntita.Zona, Autore, Spell.id, centro, Verso, durata);
            z.dati.raggio = raggio;
            z.dati.aspetto = variante;
            z.suolo = suolo;
            z.istanza = istanza;
            if (suolo.segue == null) c.InvestiColate(Spell, centro, suolo.ovunque ? 99f : raggio, 0f, false);
            c.Mostra(z);
            return z;
        }

        public Entita Striscia(float lunghezza, float larghezza, float durata, float velocita, bool ghiaccio = false, float dannoAlSecondo = 0f, float rallenta = 0f, bool scivola = false, bool veloceChiLancia = false) =>
            Striscia(lunghezza, larghezza, durata, velocita, new Suolo { ghiaccio = ghiaccio, dannoAlSecondo = dannoAlSecondo, rallenta = rallenta, scivola = scivola, veloceChiLancia = veloceChiLancia });

        public Entita Striscia(float lunghezza, float larghezza, float durata, float velocita, Suolo suolo)
        {
            haColpito = true;
            Entita z = c.Crea(GenereEntita.Striscia, Autore, Spell.id, Qui, Verso, durata);
            z.dati.lunghezza = lunghezza;
            z.dati.larghezza = larghezza;
            z.dati.velocita = velocita;
            z.suolo = suolo;
            c.InvestiColate(Spell, Qui, Verso, lunghezza, larghezza / 2f, 0f, false);
            c.Mostra(z);
            return z;
        }

        /// <summary>Un muro di traverso. Ferma i proiettili; se è solido ferma anche le persone.</summary>
        public Entita Muro(Vector3 centro, float larghezza, float durata, float dannoAlSecondo = 0f, bool solido = false, float altezza = 3f, Vector3? verso = null, AspettoCreatura aspetto = AspettoCreatura.Nessuno)
        {
            Vector3 v = verso ?? centro - Qui;
            v.y = 0f;
            Entita m = c.Crea(GenereEntita.Muro, Autore, Spell.id, centro, v.sqrMagnitude > 0.1f ? v.normalized : Verso, durata);
            m.dati.larghezza = larghezza;
            m.dati.altezza = altezza;
            m.dati.solido = solido;
            m.dati.aspetto = (int)aspetto;
            m.suolo = new Suolo { dannoAlSecondo = dannoAlSecondo };
            c.InvestiColate(Spell, centro, 1f, 0f, false);
            c.Mostra(m);
            return m;
        }

        /// <summary>Un anello di muri attorno a un punto, con un varco per ogni lato mancante.</summary>
        public void Anello(Vector3 centro, float raggio, int lati, float durata, float altezza, AspettoCreatura aspetto, float dannoAlSecondo = 0f)
        {
            float largo = 2f * raggio * Mathf.Sin(Mathf.PI / lati) + 0.1f;
            for (int i = 0; i < lati; i++)
            {
                Vector3 p = Attorno(centro, raggio, (i + 0.5f) / lati);
                Muro(p, largo, durata, dannoAlSecondo, solido: true, altezza: altezza, verso: p - centro, aspetto: aspetto);
            }
        }

        /// <summary>Toglie ciò che sta a terra vicino a un punto, di chiunque sia. Restituisce quante cose ha tolto.</summary>
        public int Cancella(Vector3 dove, float raggio)
        {
            int n = 0;
            foreach (Entita e in new List<Entita>(c.Entita))
            {
                bool terreno = (GenereEntita)e.dati.genere is GenereEntita.Zona or GenereEntita.Striscia or GenereEntita.Muro or GenereEntita.Colata;
                if (!terreno || e.finita || e.Ovunque || Combattimento.Distanza(e.posizione, dove) > raggio + e.dati.raggio && !e.Contiene(dove, Ora, raggio)) continue;
                e.finita = true;
                n++;
            }
            return n;
        }

        // ---------- creature e copie ----------

        /// <summary>Evoca un essere che combatte da solo.</summary>
        public Entita Evoca(Vector3 dove, float raggio, Bestia b)
        {
            haColpito = true;
            Entita e = c.Crea(GenereEntita.Creatura, Autore, Spell.id, dove, Verso, b.durata);
            e.dati.raggio = raggio;
            e.dati.aspetto = (int)b.aspetto;
            e.dati.velocita = b.velocita;
            e.bestia = b;
            e.vita = b.vita;
            e.prossimoMorso = Ora + Tempo.Istanti(0.4f);
            c.Mostra(e);
            return e;
        }

        /// <summary>Le creature di chi lancia, tutte o solo di un tipo.</summary>
        public List<Entita> Mie(Predicate<Bestia> quali = null)
        {
            var mie = new List<Entita>();
            foreach (Entita e in c.Entita) if (e.bestia != null && e.autore == Autore && !e.finita && (quali == null || quali(e.bestia))) mie.Add(e);
            return mie;
        }

        /// <summary>Manda via le creature grandi: se ne può avere una sola alla volta.</summary>
        public void CongedaGrandi()
        {
            foreach (Entita e in Mie(b => b.aspetto is AspettoCreatura.Serpente or AspettoCreatura.SqualoBianco or AspettoCreatura.Kraken)) e.finita = true;
        }

        public void Sparisci(Entita e) => e.finita = true;

        // ---------- su di sé ----------

        public void Io(Stato s, float durata) => Autore.s.stati[s] = Ora + Tempo.Istanti(durata);
        public void Su(Combattente v, Stato s, float durata) { if (v != null && v.Vivo) v.s.stati[s] = Ora + Tempo.Istanti(durata); }

        public void Scudo(float quanto, float durata, float quotaRestituita = 0f, float rallentaInMischia = 0f, Action<Combattente> rotto = null)
        {
            Combattente chi = Beneficiario;
            chi.s.scudo = quanto;
            chi.s.scudoFino = Ora + Tempo.Istanti(durata);
            chi.scudoAssorbito = 0f;
            chi.scudoQuotaRestituita = quotaRestituita;
            chi.scudoRallentaInMischia = rallentaInMischia;
            chi.scudoRotto = rotto;
            if (chi != Autore) Tratto(Qui, chi.posizione, 0.25f);
        }

        public void CuoreDiMagma(float durata) => Autore.s.cuoreDiMagmaFino = Ora + Tempo.Istanti(durata);
        public void CuoreGelido(float durata) => Autore.s.cuoreGelidoFino = Ora + Tempo.Istanti(durata);
        public void Veloce(float durata) => Autore.s.veloceFino = Ora + Tempo.Istanti(durata);

        public void FormaDiBasalto(float durata)
        {
            Autore.s.basaltoFino = Ora + Tempo.Istanti(durata);
            Autore.s.radicatoFino = 0;
        }

        public void Bozzolo(float durata, float cura)
        {
            Autore.s.bozzoloFino = Ora + Tempo.Istanti(durata);
            Autore.malanni.Clear();
            Autore.s.bruciaFino = 0;
            CuraNelTempo(cura, durata, 4);
        }

        public void Cura(float quanto)
        {
            if (Beneficiario != Autore) Tratto(Qui, Beneficiario.posizione, 0.25f);
            c.CuraDa(Autore, Beneficiario, quanto);
        }

        public void CuraNelTempo(float quanto, float durata, int volte = 8, Func<bool> finche = null)
        {
            Combattente chi = Beneficiario;
            if (chi != Autore) Tratto(Qui, chi.posizione, 0.25f);
            for (int i = 1; i <= volte; i++) Dopo(durata * i / volte, () => { if (finche == null || finche()) c.CuraDa(Autore, chi, quanto / volte); });
        }

        public bool Purifica()
        {
            bool tolto = c.Purifica(Beneficiario);
            if (tolto && Beneficiario != Autore) Autore.purificati++;
            return tolto;
        }
        public void Ricarica(float quanto) => Combattimento.Ricarica(Autore, quanto);
        /// <summary>Riempie la barra di potere.</summary>
        public void Potere(float quanto) => Combattimento.CaricaPotere(Autore, quanto);
        /// <summary>La spell torna subito pronta.</summary>
        public void Pronta(float tra = 0f) => Autore.a.ImpostaPronta(Autore.a.posto, Ora + Tempo.Istanti(tra));
        /// <summary>I prossimi colpi ignorano gli scudi.</summary>
        public void FiloPerfetto(int colpi) => Autore.filoPerfetto = colpi;

        // ---------- su altri ----------

        public void Rallenta(Combattente v, float quanto, float durata, bool somma = false) => c.Rallenta(v, quanto, durata, somma);
        public void Controlla(Combattente v, Controllo tipo, float durata) => c.Controlla(Autore, v, tipo, durata);
        public void Spingi(Combattente v, Vector3 verso, float metri) => c.Spingi(v, verso, metri, Autore, false);
        public void Attira(Combattente v) => c.Spingi(v, (Qui - v.posizione).normalized, 12f, Autore, true);
        public void ToglieVantaggio(Combattente v) => c.ToglieVantaggio(v);
        public int CancellaProiettili(float raggio) => c.CancellaProiettili(Autore, raggio);
        public bool Vede(Combattente v) => c.Vede(Autore, v);

        /// <summary>Un danno nel tempo addosso a qualcuno.</summary>
        public void Ammala(Combattente v, float alSecondo, float durata, Stato stato = Stato.Nessuno, Func<bool> finche = null, Action allaFine = null) =>
            c.Ammala(Autore, v, Spell.id, alSecondo, durata, stato, false, finche, allaFine);

        /// <summary>Una maledizione: dura, si può accorciare colpendo chi l'ha lanciata, e carica la sua barra.</summary>
        public void Maledici(Combattente v, float alSecondo = 0f, float durata = 8f, Action allaFine = null) =>
            c.Ammala(Autore, v, Spell.id, alSecondo, durata, Stato.Maledetto, true, null, allaFine);

        public int Maledizioni(Combattente v) => c.Maledizioni(Autore, v);
        public void RinnovaMaledizioni(Combattente v)
        {
            foreach (Malanno m in v.malanni) if (m.maledizione && m.autore == Autore) { m.fino = Ora + Tempo.Istanti(8f); }
        }

        /// <summary>Protegge un compagno: metà dei suoi danni li prende chi lancia.</summary>
        public void Proteggi(Combattente v, float durata)
        {
            v.legatoA = Autore;
            Su(v, Stato.LegameDiVita, durata);
        }

        /// <summary>Lega qualcuno a sé: si divideranno i danni.</summary>
        public void Lega(Combattente v, float durata)
        {
            Autore.legatoA = v;
            Io(Stato.LegameDiVita, durata);
        }

        // ---------- stelle del Paladino ----------

        public const int StelleMassime = 6;

        public List<Entita> Stelle()
        {
            var s = new List<Entita>();
            foreach (Entita e in c.Entita) if (e.dati.genere == (int)GenereEntita.Stella && e.autore == Autore && !e.finita) s.Add(e);
            return s;
        }

        /// <summary>Accende una stella sul campo. Oltre il massimo si spegne la più vecchia.</summary>
        public void AccendiStella(Vector3 dove)
        {
            List<Entita> s = Stelle();
            if (s.Count >= StelleMassime) { s[0].finita = true; s.RemoveAt(0); }
            Entita n = c.Crea(GenereEntita.Stella, Autore, Spell.id, c.SulFoglio(dove, 0.6f), Verso, 25f);
            n.dati.raggio = 0.5f;
            n.allaFine = () => Autore.s.stelle = Stelle().Count;
            c.Mostra(n);
            Autore.s.stelle = s.Count + 1;
        }

        /// <summary>Lo spazio chiuso dalle stelle: vero se un punto è dentro la figura o a ridosso dei suoi lati.</summary>
        public static bool NellaFigura(IReadOnlyList<Entita> stelle, Vector3 p, float margine)
        {
            // Dentro la figura vuol dire dentro almeno un triangolo fatto da tre stelle.
            for (int i = 0; i < stelle.Count; i++)
                for (int j = i + 1; j < stelle.Count; j++)
                {
                    Vector3 a = stelle[i].posizione, b = stelle[j].posizione, ab = b - a, ap = p - a;
                    ab.y = ap.y = 0f;
                    float t = ab.sqrMagnitude < 0.01f ? 0f : Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude);
                    if ((ap - ab * t).magnitude <= margine) return true;
                    for (int k = j + 1; k < stelle.Count; k++)
                    {
                        float s1 = Lato(a, b, p), s2 = Lato(b, stelle[k].posizione, p), s3 = Lato(stelle[k].posizione, a, p);
                        if (s1 >= 0f && s2 >= 0f && s3 >= 0f || s1 <= 0f && s2 <= 0f && s3 <= 0f) return true;
                    }
                }
            return false;
        }

        static float Lato(Vector3 a, Vector3 b, Vector3 p) => (b.x - a.x) * (p.z - a.z) - (b.z - a.z) * (p.x - a.x);

        /// <summary>Fa esplodere lo spazio tra le stelle accese e le spegne. Restituisce quante erano.</summary>
        public int EsplodiFigura(float danno, float perStella, float margine)
        {
            List<Entita> s = Stelle();
            if (s.Count < 3) return 0;
            var e = new Effetti { danno = danno + perStella * (s.Count - 3), reazione = Reazione.Pesante };
            foreach (Combattente v in Avversari())
                if (NellaFigura(s, v.posizione, margine)) { c.Sospendi(Autore, v, e, Spell.id, istanza, v.posizione - Verso, false, null); haColpito = true; }
            foreach (Entita x in s) { Lampo(x.posizione, 1.6f); x.finita = true; }
            for (int i = 0; i < s.Count; i++) for (int j = i + 1; j < s.Count; j++) Tratto(s[i].posizione, s[j].posizione, 0.5f);
            if (Autore.s.Ha(Stato.Potenziato, Ora)) Autore.segni++;
            return s.Count;
        }

        /// <summary>Solo da vedere: una linea tra due punti.</summary>
        public void Tratto(Vector3 a, Vector3 b, float largo)
        {
            Vector3 d = b - a;
            d.y = 0f;
            Entita l = c.Crea(GenereEntita.Linea, Autore, Spell.id, a, d.sqrMagnitude > 0.01f ? d.normalized : Verso, 0.6f);
            l.dati.lunghezza = d.magnitude;
            l.dati.larghezza = largo;
            c.Mostra(l);
        }

        // ---------- particolari ----------

        /// <summary>Passa l'effetto agli altri avversari vicini a chi è stato colpito.</summary>
        public void Contagia(Combattente da, float raggio, Effetti e)
        {
            foreach (Combattente v in new List<Combattente>(Avversari()))
                if (v != da && Vector3.Distance(v.posizione, da.posizione) <= raggio) Colpisci(v, e);
        }

        /// <summary>Fa scoppiare tutto il ghiaccio di chi lancia. Chi è vicino a più pezzi viene colpito una volta sola.</summary>
        public void EsplodiGhiaccio(float raggio, Effetti e)
        {
            foreach (Combattente v in Avversari())
            {
                if (!c.VicinoAlGhiaccio(Autore, v, raggio)) continue;
                c.Sospendi(Autore, v, e, Spell.id, istanza, v.posizione - Autore.fronte, false, null);
                Lampo(v.posizione, raggio);
                haColpito = true;
            }
            foreach (Entita g in new List<Entita>(c.Entita))
            {
                if (!g.Ghiaccio || g.autore != Autore || g.finita) continue;
                if (!g.Ovunque) Lampo(g.posizione, raggio);
                c.InvestiColate(Spell, g.posizione, g.Ovunque ? 99f : raggio, e.danno, true);
                g.finita = true;
            }
        }

        /// <summary>Le schegge conficcate in qualcuno: le toglie e dice quante erano.</summary>
        public int StaccaSchegge(Combattente v)
        {
            int n = v.s.schegge;
            v.s.schegge = 0;
            return n;
        }

        /// <summary>I propri fumi, per allargarli o usarli.</summary>
        public List<Entita> Fumi()
        {
            var f = new List<Entita>();
            foreach (Entita e in c.Entita) if (e.suolo?.fumo == true && e.autore == Autore && !e.finita) f.Add(e);
            return f;
        }

        public bool SulFango(Combattente v) => v.s.fango > 0 || c.SulFango(v);

        /// <summary>Rimette in mostra un'entità dopo averne cambiato le misure.</summary>
        public void Allarga(Entita e, float quanto, float secondiInPiu)
        {
            e.dati.raggio *= quanto;
            e.dati.fine += Tempo.Istanti(secondiInPiu);
            c.Aggiornata(e);
        }

        /// <summary>Solo da vedere: uno scoppio nel punto indicato.</summary>
        public void Lampo(Vector3 dove, float raggio) => c.Lampo(Autore, dove, raggio, Spell.id);
    }
}
