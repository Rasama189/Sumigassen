using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

// Compila il gioco per Windows in pubblica/Sumigassen. unity command script run --file ../strumenti/unity/Compila.cs --entry Compila.Windows
public static class Compila
{
    public static string Windows()
    {
        const string Dove = "../pubblica/Sumigassen";
        if (Directory.Exists(Dove)) Directory.Delete(Dove, true);
        PlayerSettings.productName = "Sumigassen";
        PlayerSettings.companyName = "Sumigassen";
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = UnityEngine.FullScreenMode.FullScreenWindow;
        BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Sumigassen/Scene/ArenaDiProva.unity" },
            locationPathName = Dove + "/Sumigassen.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        return $"{r.summary.result}, {r.summary.totalErrors} errori, {r.summary.totalSize / 1048576} MB, {r.summary.totalTime.TotalSeconds:F0} s";
    }
}
