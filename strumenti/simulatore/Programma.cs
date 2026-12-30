using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Sumi.Simulatore
{
    /// <summary>
    /// dotnet run -c Release -- controlli [filtro]     lancia gli stessi controlli dell'editor
    /// dotnet run -c Release -- equilibrio [duelli]    tutte le sottoclassi contro tutte
    /// dotnet run -c Release -- coppia Lava Ghiaccio [duelli]    due sole, con i dettagli
    /// </summary>
    static class Programma
    {
        static int Main(string[] a) => (a.Length > 0 ? a[0] : "controlli") switch
        {
            "controlli" => Controlli(a.Length > 1 ? a[1] : ""),
            "equilibrio" => Equilibrio.Tutte(a),
            "coppia" => Equilibrio.Coppia(a),
            "squadre" => Squadre.Gioca(a),
            "tara" => Equilibrio.Tara(a),
            "tornei" => Tornei.Gioca(a),
            "guadagno" => Guadagno.Misura(a),
            _ => Errore()
        };

        static int Errore() { Console.WriteLine("Comandi: controlli [filtro], equilibrio [duelli per coppia], tara [giri] [duelli per coppia]"); return 2; }

        static int Controlli(string filtro)
        {
            int buoni = 0, cattivi = 0;
            var orologio = Stopwatch.StartNew();
            foreach (Type t in Assembly.GetExecutingAssembly().GetTypes().OrderBy(t => t.Name))
                foreach (MethodInfo m in t.GetMethods())
                {
                    if (m.GetCustomAttribute<ExplicitAttribute>() != null) continue;
                    var casi = Casi(t, m).ToList();
                    foreach (object[] dati in casi)
                    {
                        string nome = $"{t.Name}.{m.Name}({string.Join(", ", dati)})";
                        if (!nome.Contains(filtro, StringComparison.OrdinalIgnoreCase)) continue;
                        try
                        {
                            object prova = Activator.CreateInstance(t);
                            foreach (MethodInfo prima in t.GetMethods()) if (prima.GetCustomAttribute<SetUpAttribute>() != null) prima.Invoke(prova, null);
                            m.Invoke(prova, dati);
                            buoni++;
                        }
                        catch (TargetInvocationException e)
                        {
                            cattivi++;
                            Exception x = e.InnerException;
                            string dove = x.StackTrace?.Split('\n').FirstOrDefault(r => r.Contains(".cs:line") && !r.Contains("UnityFinto"))?.Trim();
                            Console.WriteLine($"NO  {nome}\n    {(x is Fallito ? x.Message : x.GetType().Name + ": " + x.Message)}\n    {dove}");
                        }
                    }
                }
            Console.WriteLine($"{buoni} riusciti, {cattivi} falliti, {orologio.Elapsed.TotalSeconds:F1} s");
            return cattivi == 0 && buoni > 0 ? 0 : 1;
        }

        static IEnumerable<object[]> Casi(Type t, MethodInfo m)
        {
            foreach (TestCaseAttribute c in m.GetCustomAttributes<TestCaseAttribute>()) yield return c.dati.Select((d, i) => d is IConvertible && m.GetParameters()[i].ParameterType is { IsPrimitive: true } p ? Convert.ChangeType(d, p) : d).ToArray();
            if (m.GetCustomAttribute<TestAttribute>() == null) yield break;
            IEnumerable<object[]> tutti = new[] { Array.Empty<object>() };
            foreach (ParameterInfo p in m.GetParameters())
            {
                string nome = p.GetCustomAttribute<ValueSourceAttribute>()?.nome;
                const BindingFlags Dove = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                object fonte = t.GetField(nome, Dove)?.GetValue(null) ?? t.GetProperty(nome, Dove)?.GetValue(null) ?? t.GetMethod(nome, Dove)?.Invoke(null, null);
                var valori = ((System.Collections.IEnumerable)fonte).Cast<object>().ToList();
                tutti = tutti.SelectMany(x => valori.Select(v => x.Append(v).ToArray())).ToList();
            }
            foreach (object[] x in tutti) yield return x;
        }
    }
}
