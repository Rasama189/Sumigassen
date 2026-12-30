using UnityEngine;

namespace Sumi.Regole.Test
{
    /// <summary>
    /// Un corpo che cammina sull'arena simulata come farebbe quello vero: sale le discese e i gradini bassi,
    /// si ferma contro la roccia, ci si arrampica e ci cade giù.
    /// </summary>
    public static class CorpoFinto
    {
        const float Gradino = 0.3f, Raggio = 0.4f;

        /// <summary>Vero se davanti c'è una parete su cui arrampicarsi.</summary>
        public static bool Parete(Combattimento arena, Vector3 piedi, Vector3 verso)
        {
            verso.y = 0f;
            return verso.sqrMagnitude > 0.01f && Quota(arena, piedi + verso.normalized * (Raggio + 0.3f)) > piedi.y + Gradino;
        }

        static float Quota(Combattimento arena, Vector3 p)
        {
            float q = 0f;
            foreach (Entita e in arena.Colate)
                if (arena.Ora >= e.dati.calore.Roccia && !e.finita && e.Sagoma.Cima(p, out float cima, out float sotto) && p.y > sotto - 1.7f && cima > q) q = cima;
            return q;
        }

        public static void Muovi(Combattimento arena, Combattente c, ref StatoMovimento m, Vector3 passo)
        {
            Vector3 p = arena.Rialza(c.posizione), avanti = new(passo.x, 0f, passo.z);
            // Prima dritto, poi un asse alla volta: così si scivola lungo le pareti invece di restarci attaccati.
            foreach (Vector3 prova in new[] { avanti, new Vector3(passo.x, 0f, 0f), new Vector3(0f, 0f, passo.z) })
            {
                Vector3 bordo = prova.sqrMagnitude > 0f ? prova.normalized * Raggio * 0.5f : default;
                float qui = Quota(arena, p + prova), davanti = Quota(arena, p + prova + bordo);
                float limite = p.y + Gradino + prova.magnitude;
                if (qui > limite || davanti > limite + Raggio * 0.5f) continue;
                p += prova;
                break;
            }
            p.y += passo.y;
            bool dentro = Mathf.Abs(p.x - arena.centro.x) <= Arena.MezzoLato && Mathf.Abs(p.z - arena.centro.z) <= Arena.MezzoLato;
            float suolo = Quota(arena, p);
            m.aTerra = dentro && p.y <= suolo + (m.velocita.y <= 0f && p.y - passo.y <= suolo + 0.35f && c.posizione.y - suolo < 0.35f ? 0.1f : 0f);
            if (m.aTerra) p.y = suolo;
            c.posizione = p;
        }
    }
}
