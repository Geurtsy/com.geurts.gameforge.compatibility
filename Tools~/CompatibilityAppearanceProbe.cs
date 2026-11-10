// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.Compatibility.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>Restores only this explicitly marked disposable fixture's native tool window for appearance checks across domain reloads.</summary>
[InitializeOnLoad]
public static class CompatibilityAppearanceProbe
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    private static readonly string Marker = Path.Combine(Root, "CompatibilityAppearance.json");
    private static string _lastConfiguration;

    /// <summary>Defers window operations and refuses import-worker execution.</summary>
    static CompatibilityAppearanceProbe() { if (!AssetDatabase.IsAssetImportWorkerProcess()) { EditorApplication.update += Tick; EditorApplication.delayCall += Tick; } }

    /// <summary>Starts only in a fixture containing its explicit appearance marker.</summary>
    public static void Start() { if (!File.Exists(Marker)) throw new InvalidOperationException("Explicit disposable appearance marker required."); _lastConfiguration = null; Tick(); EditorApplication.QueuePlayerLoopUpdate(); }

    /// <summary>Applies a changed test size once without repeatedly moving an existing window.</summary>
    private static void Tick()
    {
        if (!File.Exists(Marker) || EditorApplication.isCompiling) return;
        EditorApplication.QueuePlayerLoopUpdate();
        string text = File.ReadAllText(Marker); if (text == _lastConfiguration) return;
        var configuration = JsonUtility.FromJson<AppearanceConfiguration>(text);
        if (configuration.width < 380 || configuration.height < 480) throw new InvalidOperationException("Unsupported appearance fixture size.");
        _lastConfiguration = text; CompatibilityWindow.Open();
        var window = EditorWindow.GetWindow<CompatibilityWindow>(); window.position = new Rect(40, 40, configuration.width, configuration.height); window.Repaint();
    }

    /// <summary>Native logical test dimensions; production code contains no desktop control protocol.</summary>
    [Serializable]
    private sealed class AppearanceConfiguration { public int width = 960; public int height = 640; }
}
