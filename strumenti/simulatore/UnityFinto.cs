// Il minimo di UnityEngine e NUnit che serve alle regole e ai loro controlli, senza Unity.
// Le formule seguono quelle di Unity: un duello simulato qui deve dare lo stesso risultato dell'editor.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : default; } }
        public static Vector2 zero => default;
        public static Vector2 up => new(0, 1);
        public static Vector2 right => new(1, 0);
        public static Vector2 ClampMagnitude(Vector2 v, float max) => v.sqrMagnitude > max * max ? v.normalized * max : v;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float k) => new(a.x * k, a.y * k);
        public static Vector2 operator /(Vector2 a, float k) => new(a.x / k, a.y / k);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public override string ToString() => $"({x:F2}, {y:F2})";
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public static Vector3 zero => default;
        public static Vector3 one => new(1, 1, 1);
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 down => new(0, -1, 0);
        public static Vector3 forward => new(0, 0, 1);
        public static Vector3 back => new(0, 0, -1);
        public static Vector3 right => new(1, 0, 0);
        public static Vector3 left => new(-1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : default; } }
        public void Normalize() => this = normalized;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b)
        {
            float d = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude);
            return d < 1e-15f ? 0f : MathF.Acos(Math.Clamp(Dot(a, b) / d, -1f, 1f)) * Mathf.Rad2Deg;
        }
        public static float SignedAngle(Vector3 a, Vector3 b, Vector3 asse) => Angle(a, b) * (Dot(asse, Cross(a, b)) < 0f ? -1f : 1f);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float passo)
        {
            Vector3 d = b - a;
            float m = d.magnitude;
            return m <= passo || m < 1e-7f ? b : a + d / m * passo;
        }
        public static Vector3 ClampMagnitude(Vector3 v, float max) => v.sqrMagnitude > max * max ? v.normalized * max : v;
        public static Vector3 Reflect(Vector3 v, Vector3 n) => v - n * (2f * Dot(v, n));
        public static Vector3 RotateTowards(Vector3 a, Vector3 b, float maxRad, float _)
        {
            float angolo = Angle(a, b) * Mathf.Deg2Rad;
            if (angolo < 1e-5f) return b;
            float t = Mathf.Min(1f, maxRad / angolo), s = MathF.Sin(angolo);
            if (s < 1e-4f) { float r = maxRad; return new Vector3(a.x * MathF.Cos(r) + a.z * MathF.Sin(r), a.y, a.z * MathF.Cos(r) - a.x * MathF.Sin(r)); }
            return a * (MathF.Sin((1f - t) * angolo) / s) + b * (MathF.Sin(t * angolo) / s);
        }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => new(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 9.99999944E-11f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => $"({x:F2}, {y:F2}, {z:F2})";
    }

    public struct Quaternion
    {
        float x, y, z, w;
        public static Quaternion identity => new() { w = 1 };
        // Come Unity: prima Z, poi X, poi Y.
        public static Quaternion Euler(float ax, float ay, float az)
        {
            Quaternion Asse(float a, int i) { float h = a * Mathf.Deg2Rad / 2f, s = MathF.Sin(h); return new Quaternion { x = i == 0 ? s : 0, y = i == 1 ? s : 0, z = i == 2 ? s : 0, w = MathF.Cos(h) }; }
            return Asse(ay, 1) * Asse(ax, 0) * Asse(az, 2);
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new()
        {
            x = a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, y = a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            z = a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, w = a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z
        };
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            Vector3 t = Vector3.Cross(u, v) * 2f;
            return v + t * q.w + Vector3.Cross(u, t);
        }
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Infinity = float.PositiveInfinity;
        public static float Abs(float a) => MathF.Abs(a);
        public static int Abs(int a) => Math.Abs(a);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Min(params float[] a) => a.Min();
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Max(params float[] a) => a.Max();
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
        public static float MoveTowards(float a, float b, float passo) => Abs(b - a) <= passo ? b : a + MathF.Sign(b - a) * passo;
        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0f, l);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }
        public static float MoveTowardsAngle(float a, float b, float passo) { float d = DeltaAngle(a, b); return -passo < d && d < passo ? b : MoveTowards(a, a + d, passo); }
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Atan2(float a, float b) => MathF.Atan2(a, b);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Sign(float a) => a >= 0f ? 1f : -1f;
        public static float Floor(float a) => MathF.Floor(a);
        public static int RoundToInt(float a) => (int)Math.Round(a);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1E-06f * Max(Abs(a), Abs(b)), 1.401298E-45f * 8f);
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class HeaderAttribute : Attribute { public HeaderAttribute(string _) { } }
    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string _) { } }
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
}

namespace Unity.Scripting.LifecycleManagement
{
    [AttributeUsage(AttributeTargets.All)] public class NoAutoStaticsCleanupAttribute : Attribute { }
}

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Method)] public class TestAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class SetUpAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class ExplicitAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)] public class TestCaseAttribute : Attribute { public object[] dati; public TestCaseAttribute(params object[] d) => dati = d; }
    [AttributeUsage(AttributeTargets.Parameter)] public class ValueSourceAttribute : Attribute { public string nome; public ValueSourceAttribute(string n) => nome = n; }
    public class Fallito : Exception { public Fallito(string m) : base(m) { } }

    public class Regola
    {
        public Func<object, bool> vale; public string dice;
        public Regola Within(double t) { double a = atteso; return new Regola { vale = o => Math.Abs(Convert.ToDouble(o) - a) <= t, dice = $"{a} ± {t}" }; }
        internal double atteso;
        public Regola And => new Regola { prima = this };
        Regola prima;
        Regola Insieme(Regola r) { Regola p = prima; return new Regola { vale = o => p.vale(o) && r.vale(o), dice = p.dice + " e " + r.dice }; }
        public Regola GreaterThan(object v) => Insieme(Is.GreaterThan(v));
        public Regola LessThan(object v) => Insieme(Is.LessThan(v));
    }

    public static class Is
    {
        static double N(object o) => Convert.ToDouble(o);
        static bool Pari(object a, object b)
        {
            if (a is null || b is null) return a is null && b is null;
            if (a is not string && a is IEnumerable x && b is IEnumerable y) return x.Cast<object>().SequenceEqual(y.Cast<object>(), Comparer.Uno);
            if (a.GetType() != b.GetType() && a is IConvertible && b is IConvertible) try { return N(a) == N(b); } catch { return false; }
            return a.Equals(b);
        }
        class Comparer : IEqualityComparer<object> { public static readonly Comparer Uno = new(); bool IEqualityComparer<object>.Equals(object a, object b) => Pari(a, b); public int GetHashCode(object o) => 0; }
        static double Prova(object o) { try { return N(o); } catch { return double.NaN; } }
        public static Regola EqualTo(object v) => new() { vale = o => Pari(o, v), dice = $"{v}", atteso = v is IConvertible and not string ? Prova(v) : 0 };
        public static Regola GreaterThan(object v) => new() { vale = o => N(o) > N(v), dice = $"> {v}" };
        public static Regola GreaterThanOrEqualTo(object v) => new() { vale = o => N(o) >= N(v), dice = $">= {v}" };
        public static Regola AtLeast(object v) => GreaterThanOrEqualTo(v);
        public static Regola LessThan(object v) => new() { vale = o => N(o) < N(v), dice = $"< {v}" };
        public static Regola LessThanOrEqualTo(object v) => new() { vale = o => N(o) <= N(v), dice = $"<= {v}" };
        public static Regola AtMost(object v) => LessThanOrEqualTo(v);
        public static Regola InRange(object a, object b) => new() { vale = o => N(o) >= N(a) && N(o) <= N(b), dice = $"tra {a} e {b}" };
        public static Regola True => EqualTo(true);
        public static Regola False => EqualTo(false);
        public static Regola Zero => EqualTo(0);
        public static Regola Positive => GreaterThan(0);
        public static Regola Negative => LessThan(0);
        public static Regola Null => new() { vale = o => o is null, dice = "null" };
        public static Regola Empty => new() { vale = o => !((IEnumerable)o).Cast<object>().Any(), dice = "vuoto" };
        public static Regola Unique => new() { vale = o => { var l = ((IEnumerable)o).Cast<object>().ToList(); return l.Distinct().Count() == l.Count; }, dice = "senza doppioni" };
        public static class Not
        {
            static Regola No(Regola r) => new() { vale = o => !r.vale(o), dice = "non " + r.dice };
            public static Regola EqualTo(object v) => No(Is.EqualTo(v));
            public static Regola Null => No(Is.Null);
            public static Regola Empty => No(Is.Empty);
            public static Regola Zero => No(Is.Zero);
        }
    }

    public static class Assert
    {
        public static void That(bool vero, string testo = null) { if (!vero) throw new Fallito(testo ?? "atteso vero"); }
        public static void That(object o, Regola r, string testo = null) { if (!r.vale(o)) throw new Fallito($"atteso {r.dice}, trovato {o}. {testo}"); }
        public static void Fail(string testo) => throw new Fallito(testo);
    }
}
