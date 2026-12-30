using System;
using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>Numeri che decidono come si muove un personaggio.</summary>
    [Serializable]
    public struct ParametriMovimento
    {
        [Header("Corsa")]
        [Tooltip("Velocità massima, in metri al secondo")]
        public float velocita;
        [Tooltip("Quanto in fretta si raggiunge la velocità e ci si ferma")]
        public float accelerazione;
        [Tooltip("Spinta verso il basso, in metri al secondo quadrato")]
        public float gravita;

        [Header("Scatto")]
        [Tooltip("Metri percorsi in un istante")]
        public float distanzaScatto;
        [Tooltip("Secondi prima di poterlo rifare")]
        public float ricaricaScatto;

        [Header("Grande salto")]
        [Tooltip("Altezza massima, in metri")]
        public float altezzaSalto;
        [Tooltip("Secondi prima di poterlo rifare")]
        public float ricaricaSalto;

        [Header("Arrampicata")]
        [Tooltip("Metri al secondo verso l'alto")]
        public float velocitaArrampicata;
        [Tooltip("Secondi al massimo su una parete")]
        public float durataArrampicata;
        [Tooltip("Secondi prima di poterla rifare, da quando finisce")]
        public float ricaricaArrampicata;
        [Tooltip("Spinta verso l'alto quando si arriva in cima, per superare il bordo")]
        public float spintaInCima;

        public static ParametriMovimento Base => new ParametriMovimento
        {
            velocita = 6f, accelerazione = 50f, gravita = 25f,
            distanzaScatto = 5f, ricaricaScatto = 5f,
            altezzaSalto = 3f, ricaricaSalto = 3f,
            velocitaArrampicata = 4f, durataArrampicata = 1.2f, ricaricaArrampicata = 6f, spintaInCima = 4f
        };
    }

    /// <summary>Tutto ciò che il movimento ricorda da un istante all'altro. Gli istanti sono contati a 60 al secondo.</summary>
    [Serializable]
    public struct StatoMovimento
    {
        public Vector3 velocita;
        public bool aTerra;
        public bool inArrampicata;
        public uint fineArrampicata;
        public uint scattoPronto;
        public uint saltoPronto;
        public uint arrampicataPronta;
    }

    /// <summary>Cosa vuole fare il giocatore in questo istante e cosa ha attorno.</summary>
    public struct RichiestaMovimento
    {
        public Vector3 direzione;
        /// <summary>Dove è girato il personaggio: lo scatto va qui se non si preme nessuna direzione.</summary>
        public Vector3 fronte;
        public bool scatta;
        public bool salta;
        /// <summary>Il tasto del salto è tenuto premuto.</summary>
        public bool siAggrappa;
        public bool pareteDavanti;

        /// <summary>Frazione di velocità persa. Negativa se si corre di più.</summary>
        public float rallentamento;
        /// <summary>Sul ghiaccio: si parte e ci si ferma con fatica.</summary>
        public bool scivola;
        /// <summary>Una corrente che si somma a qualsiasi movimento, in metri al secondo.</summary>
        public Vector3 corrente;
        /// <summary>Spinta di un colpo o della schivata, in metri al secondo. Prende il posto della corsa.</summary>
        public Vector3 spinta;
        public bool spinto;
        /// <summary>L'attacco base può fare un passo verso l'avversario.</summary>
        public bool avvicina;
    }

    /// <summary>
    /// Regole del movimento. Non sanno nulla di tasti, telecamera o rete:
    /// con gli stessi dati danno sempre lo stesso risultato, sul PC del giocatore e sul server.
    /// </summary>
    public static class Movimento
    {
        const float SpintaATerra = -2f;

        /// <summary>Trasforma il comando (W A S D) in una direzione nel mondo, rispetto a dove guarda la telecamera.</summary>
        public static Vector3 Direzione(Vector2 comando, float angoloVista)
        {
            // Senza questo limite, premendo W e D insieme si correrebbe più veloci.
            comando = Vector2.ClampMagnitude(comando, 1f);
            return Quaternion.Euler(0f, angoloVista, 0f) * new Vector3(comando.x, 0f, comando.y);
        }

        /// <summary>Calcola la nuova velocità dopo un intervallo di tempo, senza mosse speciali.</summary>
        public static Vector3 Passo(Vector3 velocita, Vector3 direzione, bool aTerra, ParametriMovimento p, float tempo)
        {
            var orizzontale = new Vector3(velocita.x, 0f, velocita.z);
            orizzontale = Vector3.MoveTowards(orizzontale, direzione * p.velocita, p.accelerazione * tempo);

            // A terra resta una piccola spinta verso il basso, per non staccarsi dalle discese.
            float verticale = aTerra && velocita.y <= 0f ? SpintaATerra : velocita.y - p.gravita * tempo;

            return new Vector3(orizzontale.x, verticale, orizzontale.z);
        }

        /// <summary>Fa avanzare il movimento di un istante e restituisce lo spostamento da compiere, in metri.</summary>
        public static Vector3 Avanza(ref StatoMovimento stato, RichiestaMovimento r, ParametriMovimento p, uint istante, float tempo) =>
            Mossa(ref stato, r, p, istante, tempo) + r.corrente * tempo;

        static Vector3 Mossa(ref StatoMovimento stato, RichiestaMovimento r, ParametriMovimento p, uint istante, float tempo)
        {
            if (r.scatta && istante >= stato.scattoPronto) return Scatta(ref stato, r, p, istante);

            if (r.spinto)
            {
                if (stato.inArrampicata) FinisciArrampicata(ref stato, p, istante);
                Vector3 v = r.spinta.y != 0f ? r.spinta : new Vector3(r.spinta.x, stato.aTerra ? SpintaATerra : stato.velocita.y - p.gravita * tempo, r.spinta.z);
                // Finita la spinta resta al massimo la velocità di una corsa: altrimenti si scivolerebbe per altri dieci metri, spesso fuori dal foglio.
                Vector3 dopo = Vector3.ClampMagnitude(new Vector3(v.x, 0f, v.z), p.velocita);
                stato.velocita = new Vector3(dopo.x, v.y, dopo.z);
                return v * tempo;
            }

            p.velocita *= Mathf.Clamp(1f - r.rallentamento, 0.1f, 1.6f);
            if (r.scivola) p.accelerazione *= 0.2f;
            stato.velocita = Passo(stato.velocita, r.direzione, stato.aTerra, p, tempo);

            if (r.salta && stato.aTerra && istante >= stato.saltoPronto)
            {
                stato.velocita.y = Mathf.Sqrt(2f * p.gravita * p.altezzaSalto);
                stato.saltoPronto = istante + Tempo.Istanti(p.ricaricaSalto);
            }

            Arrampica(ref stato, r, p, istante);
            return stato.velocita * tempo;
        }

        static Vector3 Scatta(ref StatoMovimento stato, RichiestaMovimento r, ParametriMovimento p, uint istante)
        {
            Vector3 verso = r.direzione.sqrMagnitude > 0.01f ? r.direzione.normalized : r.fronte;
            if (stato.inArrampicata) FinisciArrampicata(ref stato, p, istante);
            stato.scattoPronto = istante + Tempo.Istanti(p.ricaricaScatto);

            // La caduta si azzera: chi è finito oltre il bordo può salvarsi con uno scatto.
            stato.velocita = r.direzione * p.velocita;
            return verso * p.distanzaScatto;
        }

        static void Arrampica(ref StatoMovimento stato, RichiestaMovimento r, ParametriMovimento p, uint istante)
        {
            bool aggrappato = r.siAggrappa && r.pareteDavanti;

            if (stato.inArrampicata && (!aggrappato || istante >= stato.fineArrampicata))
            {
                FinisciArrampicata(ref stato, p, istante);
                bool inCima = r.siAggrappa && !r.pareteDavanti;
                if (inCima) stato.velocita.y = p.spintaInCima;
            }
            // Finché il salto porta su più in fretta dell'arrampicata, si lascia fare al salto.
            else if (!stato.inArrampicata && aggrappato && istante >= stato.arrampicataPronta && stato.velocita.y < p.velocitaArrampicata)
            {
                stato.inArrampicata = true;
                stato.fineArrampicata = istante + Tempo.Istanti(p.durataArrampicata);
            }

            if (stato.inArrampicata) stato.velocita.y = p.velocitaArrampicata;
        }

        static void FinisciArrampicata(ref StatoMovimento stato, ParametriMovimento p, uint istante)
        {
            stato.inArrampicata = false;
            stato.arrampicataPronta = istante + Tempo.Istanti(p.ricaricaArrampicata);
        }
    }
}
