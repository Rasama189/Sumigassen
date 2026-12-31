using System;
using System.Collections.Generic;
using System.Text;
using Sumi.Regole;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Sumi.Aspetto
{
    /// <summary>
    /// Cuce un personaggio: prende il corpo e i pezzi scelti, li adatta alla corporatura, li colora e ne fa una forma sola.
    /// I pezzi nascono in Blender (strumenti/modelli) e arrivano qui già misurati sul corpo di base.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class Sarto
    {
        const float Scala = 1f / 12000f;
        const byte Cima = 0x80;

        sealed class Pezzo
        {
            public Vector3[] punti, normali;
            public byte[] ruoli;
            public BoneWeight[] pesi;
            public ushort[] triangoli;
            public byte[] copre;
            /// <summary>Solo per i cappelli: 0 lascia tutti i capelli, 1 nasconde la cima, 2 li nasconde tutti.</summary>
            public int capelli;
        }

        sealed class Corpo
        {
            public string[] ossa;
            public int[] padri;
            public Vector3[] perni;
            public byte[] ruoli;
            public BoneWeight[] pesi;
            public ushort[] triangoli;
            public Vector3[][] punti, normali, griglie;
            public float[] altezze;
            public int nx, ny, nz;
            public float passo;
            public Vector3 da;
        }

        static readonly Dictionary<Capo, string> file = new()
        {
            [Capo.Espressione] = "espressioni", [Capo.Segno] = "segni", [Capo.Capelli] = "capelli", [Capo.Cappello] = "cappello", [Capo.Armatura] = "armatura",
            [Capo.Spalle] = "spalle", [Capo.Guanti] = "guanti", [Capo.Gambali] = "gambali", [Capo.Stivali] = "stivali", [Capo.Mantello] = "mantello", [Capo.Arma] = "armi"
        };
        static readonly Dictionary<string, byte[]> grezzi = new();
        static readonly Dictionary<(string, int), Pezzo> letti = new();
        static Corpo corpo;

        /// <summary>Rilegge i file da capo: serve agli strumenti, quando i pezzi sono appena stati rifatti.</summary>
        public static void Dimentica() { grezzi.Clear(); letti.Clear(); corpo = null; }

        // ---------- leggere i file ----------

        static byte[] File(string nome)
        {
            TextAsset t = Resources.Load<TextAsset>("Guardaroba/" + nome);
            if (t == null) throw new InvalidOperationException($"Manca Guardaroba/{nome}: rifallo con strumenti/modelli/tutto.sh.");
            byte[] b = t.bytes;
            Resources.UnloadAsset(t);
            return b;
        }

        ref struct Lettore
        {
            readonly ReadOnlySpan<byte> b;
            int qui;
            public Lettore(byte[] b, int da) { this.b = b; qui = da; }
            public int Intero() { int v = BitConverter.ToInt32(b[qui..]); qui += 4; return v; }
            public float Numero() { float v = BitConverter.ToSingle(b[qui..]); qui += 4; return v; }
            public byte Byte() => b[qui++];
            public byte[] Byte(int quanti) { byte[] r = b.Slice(qui, quanti).ToArray(); qui += quanti; return r; }
            public string Testo() { int n = Byte(); string s = Encoding.UTF8.GetString(b.Slice(qui, n)); qui += n; return s; }
            public Vector3 Punto() { float x = Numero(), y = Numero(); return new Vector3(x, y, Numero()); }
            short Corto() { short v = BitConverter.ToInt16(b[qui..]); qui += 2; return v; }
            public Vector3[] Punti(int n) { var r = new Vector3[n]; for (int i = 0; i < n; i++) { float x = Corto(), y = Corto(); r[i] = new Vector3(x, y, Corto()) * Scala; } return r; }
            public Vector3[] Normali(int n) { var r = new Vector3[n]; for (int i = 0; i < n; i++) { float x = (sbyte)Byte(), y = (sbyte)Byte(); r[i] = new Vector3(x, y, (sbyte)Byte()).normalized; } return r; }
            public ushort[] Triangoli(int n) { var r = new ushort[n * 3]; for (int i = 0; i < r.Length; i++) r[i] = (ushort)Corto(); return r; }
            public BoneWeight[] Pesi(int n)
            {
                var r = new BoneWeight[n];
                int w = qui + n * 4;
                for (int i = 0; i < n; i++)
                {
                    int j = qui + i * 4, k = w + i * 4;
                    r[i] = new BoneWeight { boneIndex0 = b[j], boneIndex1 = b[j + 1], boneIndex2 = b[j + 2], boneIndex3 = b[j + 3], weight0 = b[k] / 255f, weight1 = b[k + 1] / 255f, weight2 = b[k + 2] / 255f, weight3 = b[k + 3] / 255f };
                }
                qui += n * 8;
                return r;
            }
        }

        static Corpo IlCorpo()
        {
            if (corpo != null) return corpo;
            var l = new Lettore(File("corpo"), 4);
            var c = new Corpo();
            int ossa = l.Intero(), punti = l.Intero(), triangoli = l.Intero(), forme = l.Intero();
            c.ossa = new string[ossa];
            c.padri = new int[ossa];
            c.perni = new Vector3[ossa];
            for (int i = 0; i < ossa; i++) { c.padri[i] = (sbyte)l.Byte(); c.ossa[i] = l.Testo(); c.perni[i] = l.Punto(); }
            c.ruoli = l.Byte(punti);
            c.pesi = l.Pesi(punti);
            c.triangoli = l.Triangoli(triangoli);
            c.punti = new Vector3[forme][];
            c.normali = new Vector3[forme][];
            c.griglie = new Vector3[forme][];
            c.altezze = new float[forme];
            for (int k = 0; k < forme; k++) { c.altezze[k] = l.Numero(); c.punti[k] = l.Punti(punti); c.normali[k] = l.Normali(punti); }
            (c.nx, c.ny, c.nz) = (l.Intero(), l.Intero(), l.Intero());
            c.passo = l.Numero();
            c.da = l.Punto();
            for (int k = 0; k < forme; k++) c.griglie[k] = l.Punti(c.nx * c.ny * c.nz);
            return corpo = c;
        }

        static Pezzo Leggi(string nome, int quale)
        {
            if (letti.TryGetValue((nome, quale), out Pezzo p)) return p;
            if (!grezzi.TryGetValue(nome, out byte[] b)) grezzi[nome] = b = File(nome);
            if (quale < 0 || quale >= BitConverter.ToInt32(b, 4)) return letti[(nome, quale)] = null;
            var l = new Lettore(b, BitConverter.ToInt32(b, 8 + quale * 4));
            int n = l.Intero(), t = l.Intero();
            p = new Pezzo { capelli = l.Byte(), punti = l.Punti(n), normali = l.Normali(n), ruoli = l.Byte(n), pesi = l.Pesi(n), triangoli = l.Triangoli(t), copre = l.Byte((IlCorpo().pesi.Length + 7) / 8) };
            return letti[(nome, quale)] = p;
        }

        /// <summary>Quanti pezzi ci sono nel file di un tipo: deve essere uguale ai nomi che conosce il guardaroba.</summary>
        public static int NelFile(Capo capo) { byte[] b = File(file[capo]); return BitConverter.ToInt32(b, 4); }

        // ---------- la corporatura ----------

        // Lo spostamento sta in una griglia intorno al corpo, misurata in Blender. La griglia ha gli assi di Blender e copre solo la metà sinistra.
        static Vector3 Sposta(Corpo c, Vector3[] g, Vector3 p, out Vector3 dx, out Vector3 dy, out Vector3 dz)
        {
            float bx = -p.x, by = -p.z, bz = p.y, segno = bx < 0f ? -1f : 1f;
            float fx = Mathf.Clamp((bx * segno - c.da.x) / c.passo, 0f, c.nx - 1.001f), fy = Mathf.Clamp((by - c.da.y) / c.passo, 0f, c.ny - 1.001f), fz = Mathf.Clamp((bz - c.da.z) / c.passo, 0f, c.nz - 1.001f);
            int ix = (int)fx, iy = (int)fy, iz = (int)fz, q = (ix * c.ny + iy) * c.nz + iz, sx = c.ny * c.nz, sy = c.nz;
            float tx = fx - ix, ty = fy - iy, tz = fz - iz;
            Vector3 a = Vector3.LerpUnclamped(g[q], g[q + 1], tz), b = Vector3.LerpUnclamped(g[q + sy], g[q + sy + 1], tz), d = Vector3.LerpUnclamped(g[q + sx], g[q + sx + 1], tz), e = Vector3.LerpUnclamped(g[q + sx + sy], g[q + sx + sy + 1], tz);
            Vector3 v = Vector3.LerpUnclamped(Vector3.LerpUnclamped(a, b, ty), Vector3.LerpUnclamped(d, e, ty), tx);
            dx = (Vector3.LerpUnclamped(d, e, ty) - Vector3.LerpUnclamped(a, b, ty)) / c.passo;
            dy = Vector3.LerpUnclamped(b - a, e - d, tx) / c.passo;
            dz = Vector3.LerpUnclamped(Vector3.LerpUnclamped(g[q + 1] - g[q], g[q + sy + 1] - g[q + sy], ty), Vector3.LerpUnclamped(g[q + sx + 1] - g[q + sx], g[q + sx + sy + 1] - g[q + sx + sy], ty), tx) / c.passo;
            return new Vector3(-v.x * segno, v.z, -v.y);
        }

        static Vector3 Normale(Vector3 p, Vector3 n, Vector3 dx, Vector3 dy, Vector3 dz)
        {
            // Nella metà destra tutto è allo specchio: si fa il conto a sinistra e si torna indietro.
            float segno = -p.x < 0f ? -1f : 1f;
            var b = new Vector3(-n.x * segno, -n.z, n.y);
            var r = new Vector3(b.x - Vector3.Dot(dx, b), b.y - Vector3.Dot(dy, b), b.z - Vector3.Dot(dz, b)).normalized;
            return new Vector3(-r.x * segno, r.z, -r.y);
        }

        // ---------- cucire ----------

        public readonly struct Fatto
        {
            public readonly Mesh forma;
            public readonly string[] ossa;
            public readonly int[] padri;
            /// <summary>Dove sta ogni osso a riposo, nella corporatura scelta.</summary>
            public readonly Vector3[] perni;
            public readonly float altezza;
            public Fatto(Mesh forma, string[] ossa, int[] padri, Vector3[] perni, float altezza) { this.forma = forma; this.ossa = ossa; this.padri = padri; this.perni = perni; this.altezza = altezza; }
        }

        static readonly Capo[] addosso = { Capo.Espressione, Capo.Segno, Capo.Capelli, Capo.Cappello, Capo.Armatura, Capo.Spalle, Capo.Guanti, Capo.Gambali, Capo.Stivali, Capo.Mantello, Capo.Arma };

        /// <param name="soloQuesti">Se c'è, si cuciono solo questi posti: serve per le figurine del guardaroba.</param>
        /// <param name="diLegno">Al posto del corpo c'è il manichino del disegnatore: occhi e segni ci sono dipinti sopra.</param>
        public static Fatto Cuci(Abito abito, Stile stile, int sottoclasse, Capo[] soloQuesti = null, bool diLegno = false)
        {
            Corpo c = IlCorpo();
            int forma = Mathf.Clamp(abito[Capo.Corporatura], 0, c.punti.Length - 1);
            Vector3[] griglia = c.griglie[forma];
            var pezzi = new List<(Capo capo, Pezzo pezzo)>();
            Pezzo cappello = abito[Capo.Cappello] > 0 ? Leggi(file[Capo.Cappello], abito[Capo.Cappello] - 1) : null;
            int nascosti = cappello?.capelli ?? 0;
            foreach (Capo capo in addosso)
            {
                if (soloQuesti != null && Array.IndexOf(soloQuesti, capo) < 0 && (capo != Capo.Espressione || diLegno)) continue;
                // Le armi stanno in fila, due per sottoclasse. Quella di sempre non è qui: la monta Figura.
                int quale = capo == Capo.Arma ? abito[capo] > 0 ? sottoclasse * 2 + abito[capo] - 1 : -1 : Guardaroba.SiToglie(capo) ? abito[capo] - 1 : abito[capo];
                if (quale < 0 || capo == Capo.Capelli && nascosti == 2) continue;
                if (Leggi(file[capo] + (diLegno && capo is Capo.Espressione or Capo.Segno && diLegno ? "_legno" : ""), quale) is { } p) pezzi.Add((capo, p));
            }

            if (diLegno) pezzi.Add((Capo.Corporatura, Leggi("manichino", 0)));

            // La pelle che sta sotto un vestito non si disegna: costa meno, e non può bucarlo.
            var coperti = new bool[c.pesi.Length];
            foreach ((Capo _, Pezzo p) in pezzi) for (int i = 0; i < coperti.Length; i++) if ((p.copre[i >> 3] & 1 << (i & 7)) != 0) coperti[i] = true;

            int quanti = c.pesi.Length;
            foreach ((Capo _, Pezzo p) in pezzi) quanti += p.punti.Length;
            var punti = new Vector3[quanti];
            var normali = new Vector3[quanti];
            var pesi = new BoneWeight[quanti];
            var colori = new Color32[quanti];
            var ombre = new Vector4[quanti];
            var triangoli = new List<int>(90000);
            var tavola = new (Color32 colore, Vector4 ombra)[(int)Ruolo.LegnoChiaro + 1];

            void Colora(Capo capo)
            {
                for (int r = 0; r < tavola.Length; r++)
                {
                    (Color colore, Color ombra) = Tinte.Di((Ruolo)r, capo, abito, stile);
                    bool piatto = Tinte.Piatto((Ruolo)r);
                    colore.a = piatto || r == (int)Ruolo.Luce ? 1f : 0f;
                    tavola[r] = (colore, new Vector4(ombra.r, ombra.g, ombra.b, piatto ? 0f : (Ruolo)r == Ruolo.LegnoChiaro ? 0.75f : 1f));
                }
            }

            int da = c.pesi.Length;
            Colora(Capo.Corporatura);
            Array.Copy(c.punti[forma], punti, da);
            Array.Copy(c.normali[forma], normali, da);
            Array.Copy(c.pesi, pesi, da);
            for (int i = 0; i < da; i++) (colori[i], ombre[i]) = tavola[c.ruoli[i]];
            for (int i = 0; i < c.triangoli.Length; i += 3)
            {
                int a = c.triangoli[i], b = c.triangoli[i + 1], d = c.triangoli[i + 2];
                if (diLegno || coperti[a] && coperti[b] && coperti[d]) continue;
                triangoli.Add(a); triangoli.Add(b); triangoli.Add(d);
            }

            // Un'arma in mano non cambia forma con la corporatura: si sposta soltanto con la mano che la tiene.
            int armaS = Array.IndexOf(c.ossa, "Arma.S"), armaD = Array.IndexOf(c.ossa, "Arma.D");
            foreach ((Capo capo, Pezzo p) in pezzi)
            {
                Colora(capo);
                bool senzaCima = capo == Capo.Capelli && nascosti == 1;
                for (int i = 0; i < p.punti.Length; i++)
                {
                    Vector3 v = p.punti[i], n = p.normali[i];
                    if (forma != 1 && (p.pesi[i].boneIndex0 == armaS || p.pesi[i].boneIndex0 == armaD)) v += Sposta(c, griglia, c.perni[p.pesi[i].boneIndex0], out _, out _, out _);
                    else if (forma != 1)
                    {
                        Vector3 s = Sposta(c, griglia, v, out Vector3 dx, out Vector3 dy, out Vector3 dz);
                        n = Normale(v, n, dx, dy, dz);
                        v += s;
                    }
                    punti[da + i] = v;
                    normali[da + i] = n;
                    (colori[da + i], ombre[da + i]) = tavola[p.ruoli[i] & ~Cima];
                }
                Array.Copy(p.pesi, 0, pesi, da, p.pesi.Length);
                for (int i = 0; i < p.triangoli.Length; i += 3)
                {
                    if (senzaCima && (p.ruoli[p.triangoli[i]] & Cima) != 0) continue;
                    triangoli.Add(da + p.triangoli[i]); triangoli.Add(da + p.triangoli[i + 1]); triangoli.Add(da + p.triangoli[i + 2]);
                }
                da += p.punti.Length;
            }

            var perni = new Vector3[c.perni.Length];
            var riposo = new Matrix4x4[c.perni.Length];
            for (int i = 0; i < perni.Length; i++)
            {
                perni[i] = c.perni[i] + (forma == 1 ? Vector3.zero : Sposta(c, griglia, c.perni[i], out _, out _, out _));
                riposo[i] = Matrix4x4.Translate(-perni[i]);
            }

            var m = new Mesh { name = "Personaggio", hideFlags = HideFlags.DontSave, indexFormat = quanti > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = punti, normals = normali, colors32 = colori, boneWeights = pesi, bindposes = riposo };
            m.SetUVs(0, ombre);
            m.SetTriangles(triangoli, 0);
            m.bounds = new Bounds(new Vector3(0f, 1.1f, 0f), new Vector3(2.6f, 3f, 2.6f));
            return new Fatto(m, c.ossa, c.padri, perni, c.altezze[forma]);
        }
    }
}
