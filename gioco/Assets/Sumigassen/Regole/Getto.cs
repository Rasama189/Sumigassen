using UnityEngine;

namespace Sumi.Regole
{
    /// <summary>
    /// Il lancio di una materia densa ed elastica. La testa parte subito, la coda resta attaccata alla mano,
    /// poi si stacca e viene risucchiata in avanti fino a raggiungere la testa.
    /// Dipende solo dal tempo: il server e ogni PC vedono la stessa cosa.
    /// </summary>
    public readonly struct Getto
    {
        const float VoloMinimo = 0.28f, VoloMassimo = 0.8f, Risucchio = 0.2f;

        public readonly Vector3 da, a;
        /// <summary>Secondi in cui la testa tocca terra.</summary>
        public readonly float Volo;
        /// <summary>Secondi in cui la coda si stacca dalla mano.</summary>
        public readonly float Distacco;
        /// <summary>Secondi in cui la coda ha raggiunto la testa.</summary>
        public readonly float Arrivo;
        readonly float arco;

        /// <param name="tenuta">Per quanta parte del volo la coda resta nella mano: più è alta, più il corpo si allunga.</param>
        /// <param name="velocita">Metri al secondo della testa.</param>
        public Getto(Vector3 da, Vector3 a, float tenuta = 0.55f, float velocita = 22f)
        {
            this.da = da;
            this.a = a;
            float distanza = Vector3.Distance(da, a);
            Volo = Mathf.Clamp(distanza / Mathf.Max(1f, velocita), VoloMinimo, VoloMassimo);
            Distacco = Volo * Mathf.Clamp01(tenuta);
            Arrivo = Volo + Risucchio;
            arco = 0.1f + distanza * 0.12f;
        }

        /// <summary>Il punto del percorso: zero è la mano, uno è il bersaglio.</summary>
        public Vector3 Punto(float s) => Vector3.Lerp(da, a, s) + Vector3.up * (4f * arco * s * (1f - s));

        /// <summary>Parte veloce e rallenta appena, perché è pesante.</summary>
        public float Testa(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t / Volo), 1.2f);

        /// <summary>Parte in ritardo e accelera, come tirata da una molla.</summary>
        public float Coda(float t) => Mathf.Min(Testa(t), Mathf.Pow(Mathf.Clamp01((t - Distacco) / (Arrivo - Distacco)), 2.4f));

        /// <summary>Quanta parte del percorso occupa il corpo in questo momento.</summary>
        public float Allungamento(float t) => Testa(t) - Coda(t);
    }

    public enum FaseMateria { Liquida, Crosta, Roccia }

    /// <summary>Come si raffredda la lava, da zero (liquida) a uno (roccia).</summary>
    public static class Raffredda
    {
        public const float Liquida = 3f, Crosta = 2f, ConAcqua = 0.4f;
        public const float SogliaCrosta = 0.6f;

        /// <param name="aTerra">Secondi da quando ha toccato terra. Negativi se è ancora in volo.</param>
        /// <param name="acquaDa">A quanti secondi, con lo stesso conto, è arrivata l'acqua.</param>
        public static float Freddo(float aTerra, float acquaDa = float.PositiveInfinity)
        {
            if (aTerra <= 0f) return 0f;
            float acqua = Mathf.Max(0f, acquaDa);
            if (aTerra <= acqua) return DaSola(aTerra);
            return Mathf.Max(DaSola(aTerra), Mathf.Lerp(DaSola(acqua), 1f, (aTerra - acqua) / ConAcqua));
        }

        static float DaSola(float t) => t < Liquida
            ? t / Liquida * SogliaCrosta
            : Mathf.Lerp(SogliaCrosta, 1f, (t - Liquida) / Crosta);

        public static FaseMateria FaseDi(float freddo) => freddo >= 1f ? FaseMateria.Roccia : freddo >= SogliaCrosta ? FaseMateria.Crosta : FaseMateria.Liquida;
    }
}
