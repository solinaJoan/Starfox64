#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Eina d'editor: genera l'executable de Windows a Build/Binari/ (la carpeta "Binari" del lliurament).
// Fa servir les escenes de Build Settings (Menu, Game, Credits) i deixa un resum a la consola.
//
// Menú: Starfox > Generar executable (Windows)
public static class BuildTool
{
    private const string OutputDir = "Build/Binari";
    private const string ExeName = "Starfox64.exe";

    [MenuItem("Starfox/Generar executable (Windows)")]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            Debug.LogError("BuildTool: no hi ha cap escena activa a Build Settings.");
            return;
        }

        Directory.CreateDirectory(OutputDir);
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(OutputDir, ExeName),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary s = report.summary;
        string full = Path.GetFullPath(OutputDir);

        if (s.result == BuildResult.Succeeded)
            Debug.Log($"BuildTool: executable generat a {full}\\{ExeName} " +
                      $"({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime.TotalSeconds:0} s, " +
                      $"escenes: {string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension))}).");
        else
            Debug.LogError($"BuildTool: la build ha fallat ({s.result}) amb {s.totalErrors} errors. " +
                           "Mireu els missatges anteriors de la consola.");
    }
}
#endif
