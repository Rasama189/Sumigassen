using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Regole
{
    public enum FormaPezzo { Blocco, Colonna, Rampa }

    /// <summary>Un ostacolo dell'arena. Il centro è alla base, le misure sono in metri.</summary>
    public readonly struct PezzoArena
    {
        public readonly FormaPezzo forma;
        public readonly Vector3 centro, misura;
        public readonly float giro;

        public PezzoArena(FormaPezzo forma, Vector3 centro, Vector3 misura, float giro = 0f)
        {
            this.forma = forma;
            this.centro = centro;
            this.misura = misura;
            this.giro = giro;
        }

        /// <summary>Lo stesso pezzo dall'altra parte del foglio.</summary>
        public PezzoArena Opposto => new(forma, new Vector3(-centro.x, centro.y, -centro.z), misura, giro + 180f);

        /// <summary>Distanza in orizzontale tra un punto e il pezzo. Zero se ci è dentro.</summary>
        public float Distanza(Vector3 p)
        {
            Vector3 d = Quaternion.Euler(0f, -giro, 0f) * new Vector3(p.x - centro.x, 0f, p.z - centro.z);
            if (forma == FormaPezzo.Colonna) return Mathf.Max(0f, d.magnitude - misura.x / 2f);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(d.x) - misura.x / 2f), Mathf.Max(0f, Mathf.Abs(d.z) - misura.z / 2f)).magnitude;
        }
    }

    /// <summary>Un foglio su cui si combatte: quadrato, con gli ostacoli uguali per entrambi i lati.</summary>
    public sealed class Arena
    {
        /// <summary>Metà del lato del foglio, in metri. Oltre si cade.</summary>
        public const float MezzoLato = 15f;
        /// <summary>Sotto questa quota si è fuori dal foglio e si viene eliminati.</summary>
        public const float QuotaEliminazione = -4f;
        /// <summary>Distanza tra due arene aperte nello stesso momento: abbastanza da non vedersi e non sfiorarsi.</summary>
        public const float Distanza = 140f;

        public string nome;
        public Elemento elemento;
        public PezzoArena[] pezzi;
        public Vector3[] partenze = { new(0f, 0.1f, -9f), new(0f, 0.1f, 9f) };

        /// <summary>Dove sta l'arena di un incontro. Gli incontri si contano da 1.</summary>
        public static Vector3 Centro(int incontro) => new((incontro - 1) % 4 * Distanza, 0f, (incontro - 1) / 4 * Distanza);
    }

    /// <summary>Le arene del gioco. Ognuna descrive metà foglio: l'altra metà si ottiene girandola di mezzo giro.</summary>
    [NoAutoStaticsCleanup]
    public static class Arene
    {
        public static readonly IReadOnlyList<Arena> Tutte = new[]
        {
            Nuova("Cuore del vulcano", Elemento.Fuoco,
                new PezzoArena(FormaPezzo.Colonna, new Vector3(-7.5f, 0f, 3.5f), new Vector3(1.8f, 4f, 1.8f)),
                new PezzoArena(FormaPezzo.Blocco, new Vector3(9.5f, 0f, 8f), new Vector3(5f, 1.5f, 5f)),
                new PezzoArena(FormaPezzo.Rampa, new Vector3(9.5f, 0f, 3.4f), new Vector3(3f, 1.5f, 4.2f)),
                new PezzoArena(FormaPezzo.Blocco, new Vector3(-6f, 0f, 9.5f), new Vector3(4.5f, 2.2f, 0.8f), 25f)),
            Nuova("Lago ghiacciato", Elemento.Acqua,
                new PezzoArena(FormaPezzo.Colonna, new Vector3(-5.5f, 0f, 5.5f), new Vector3(1.6f, 3.2f, 1.6f)),
                new PezzoArena(FormaPezzo.Colonna, new Vector3(9.5f, 0f, 3f), new Vector3(2f, 4f, 2f)),
                new PezzoArena(FormaPezzo.Blocco, new Vector3(6f, 0f, 10f), new Vector3(5f, 1.2f, 1.2f), -15f)),
            Nuova("Isole nel vento", Elemento.Aria,
                new PezzoArena(FormaPezzo.Blocco, new Vector3(-9f, 0f, 7f), new Vector3(4.5f, 2f, 4.5f), 10f),
                new PezzoArena(FormaPezzo.Rampa, new Vector3(-4.6f, 0f, 6.2f), new Vector3(2.6f, 2f, 4.4f), -80f),
                new PezzoArena(FormaPezzo.Colonna, new Vector3(6.5f, 0f, 5f), new Vector3(1.4f, 5f, 1.4f))),
            Nuova("Cava di pietra", Elemento.Terra,
                new PezzoArena(FormaPezzo.Blocco, new Vector3(-7f, 0f, 4f), new Vector3(6f, 2.4f, 1f), -30f),
                new PezzoArena(FormaPezzo.Blocco, new Vector3(9f, 0f, 9f), new Vector3(4f, 1.4f, 4f)),
                new PezzoArena(FormaPezzo.Blocco, new Vector3(5f, 0f, 4f), new Vector3(1.6f, 1.2f, 1.6f), 40f)),
            Nuova("Cimitero d'inchiostro", Elemento.Oscurita,
                new PezzoArena(FormaPezzo.Blocco, new Vector3(-5f, 0f, 5f), new Vector3(1.4f, 1.8f, 0.6f), 15f),
                new PezzoArena(FormaPezzo.Blocco, new Vector3(5f, 0f, 7f), new Vector3(1.4f, 1.8f, 0.6f), -20f),
                new PezzoArena(FormaPezzo.Blocco, new Vector3(-10f, 0f, 9f), new Vector3(4f, 2.6f, 4f)),
                new PezzoArena(FormaPezzo.Colonna, new Vector3(10f, 0f, 2.5f), new Vector3(1.5f, 4.5f, 1.5f))),
            Nuova("Tempio di vetro", Elemento.Luce,
                new PezzoArena(FormaPezzo.Colonna, new Vector3(-7f, 0f, 7f), new Vector3(1.5f, 5f, 1.5f)),
                new PezzoArena(FormaPezzo.Colonna, new Vector3(7f, 0f, 7f), new Vector3(1.5f, 5f, 1.5f)),
                new PezzoArena(FormaPezzo.Blocco, new Vector3(-11f, 0f, 1.6f), new Vector3(2.5f, 1.2f, 3f)))
        };

        static Arena Nuova(string nome, Elemento elemento, params PezzoArena[] meta)
        {
            var pezzi = new List<PezzoArena>(meta);
            foreach (PezzoArena p in meta) pezzi.Add(p.Opposto);
            return new Arena { nome = nome, elemento = elemento, pezzi = pezzi.ToArray() };
        }

        public static Arena Trova(int numero) => Tutte[Mathf.Clamp(numero, 0, Tutte.Count - 1)];
    }
}
