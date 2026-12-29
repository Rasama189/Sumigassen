using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sumi.Aspetto
{
    /// <summary>Particelle fatte dal codice: urti, fiamme, schegge, vapore. Un solo oggetto per tutta la scena.</summary>
    [AutoStaticsCleanup]
    public partial class Scintille : MonoBehaviour
    {
        [SerializeField] Material materiale;

        static Scintille attuale;
        ParticleSystem scie;

        void Awake()
        {
            attuale = this;
            scie = Nuovo(transform, "Scie", 0.28f, 0.09f, gravita: 1.2f, allungate: true);
        }

        /// <summary>Linee di velocità che partono dal punto colpito.</summary>
        public static void Urto(Vector3 dove, Vector3 verso, Color colore, float peso)
        {
            if (attuale == null) return;
            int quante = Mathf.RoundToInt(Mathf.Lerp(8, 26, peso));
            for (int i = 0; i < quante; i++)
            {
                Vector3 v = (verso + Random.insideUnitSphere * 0.9f).normalized * Random.Range(3f, Mathf.Lerp(7f, 14f, peso));
                attuale.Una(dove, v, i % 3 == 0 ? Tavolozza.China : colore, Random.Range(0.05f, Mathf.Lerp(0.09f, 0.16f, peso)), Random.Range(0.14f, 0.32f));
            }
        }

        /// <summary>Schizzi da un cerchio a terra, verso l'alto e verso fuori.</summary>
        public static void Scoppio(Vector3 dove, float raggio, Color a, Color b, int quante)
        {
            if (attuale == null) return;
            for (int i = 0; i < quante; i++)
            {
                Vector2 c = Random.insideUnitCircle;
                Vector3 fuori = new Vector3(c.x, 0, c.y);
                attuale.Una(dove + fuori * raggio * 0.8f + Vector3.up * 0.1f, fuori * Random.Range(1f, 5f) + Vector3.up * Random.Range(3f, 9f), Color.Lerp(a, b, Random.value), Random.Range(0.07f, 0.2f), Random.Range(0.3f, 0.7f));
            }
        }

        public static void Goccia(Vector3 dove, Vector3 velocita, Color colore, float grandezza, float durata) => attuale?.Una(dove, velocita, colore, grandezza, durata);

        void Una(Vector3 dove, Vector3 velocita, Color colore, float grandezza, float durata) =>
            scie.Emit(new ParticleSystem.EmitParams { position = dove, velocity = velocita, startColor = colore, startSize = grandezza, startLifetime = durata }, 1);

        /// <summary>Fiammelle che salgono da un personaggio che brucia.</summary>
        public static ParticleSystem Fiamme(Transform padre)
        {
            if (attuale == null) return null;
            ParticleSystem p = attuale.Nuovo(padre, "Fiamme", 0.55f, 0.24f, gravita: -0.35f, allungate: false);
            p.transform.localPosition = Vector3.up * 0.9f;
            var forma = p.shape;
            forma.enabled = true;
            forma.shapeType = ParticleSystemShapeType.Sphere;
            forma.radius = 0.38f;
            var emissione = p.emission;
            emissione.enabled = true;
            emissione.rateOverTime = 34f;
            var principale = p.main;
            principale.loop = true;
            principale.startSpeed = 0.5f;
            principale.startColor = new ParticleSystem.MinMaxGradient(Tavolozza.Fuoco, Tavolozza.Brace);
            p.Play();
            return p;
        }

        ParticleSystem Nuovo(Transform padre, string nome, float durata, float grandezza, float gravita, bool allungate)
        {
            var g = new GameObject(nome);
            g.transform.SetParent(padre, false);
            var p = g.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var principale = p.main;
            principale.startLifetime = durata;
            principale.startSize = grandezza;
            principale.gravityModifier = gravita;
            principale.simulationSpace = ParticleSystemSimulationSpace.World;
            principale.maxParticles = 600;
            principale.playOnAwake = false;
            var emissione = p.emission;
            emissione.enabled = false;
            var forma = p.shape;
            forma.enabled = false;
            var dimensione = p.sizeOverLifetime;
            dimensione.enabled = true;
            dimensione.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var disegno = g.GetComponent<ParticleSystemRenderer>();
            disegno.sharedMaterial = materiale;
            if (allungate)
            {
                disegno.renderMode = ParticleSystemRenderMode.Stretch;
                disegno.velocityScale = 0.05f;
                disegno.lengthScale = 1.5f;
            }
            p.Play();
            return p;
        }
    }
}
