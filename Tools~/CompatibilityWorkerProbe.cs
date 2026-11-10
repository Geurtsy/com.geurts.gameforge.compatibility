// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Reflection;
using Geurts.GameForge.Compatibility.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>Disposable texture-import probe proving that asset workers never own automatic repairs or their journal.</summary>
[InitializeOnLoad]
public sealed class CompatibilityWorkerProbe : AssetPostprocessor
{
    /// <summary>Observes actual import-worker initialization without depending on a texture cache miss.</summary>
    static CompatibilityWorkerProbe() { ObserveWorker(); }

    /// <summary>Records actual worker observations without acquiring packages or changing project state/preferences.</summary>
    private void OnPreprocessTexture()
    {
        ObserveWorker();
    }

    /// <summary>Reads the actual worker role and verifies that the automatic service owns no worker update callback.</summary>
    private static void ObserveWorker()
    {
        if (!AssetDatabase.IsAssetImportWorkerProcess()) return;
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        if (!File.Exists(Path.Combine(root, "AutomaticRepairProbe.json"))) return;
        bool subscribed = (bool)typeof(CompatibilityAutomaticRepair).GetField("_subscribed", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        bool disabled = !CompatibilityAutomaticRepair.Enabled;
        string directory = Path.Combine(root, "WorkerIsolation"); Directory.CreateDirectory(directory);
        int process = System.Diagnostics.Process.GetCurrentProcess().Id;
        File.WriteAllText(Path.Combine(directory, process + ".json"), JsonUtility.ToJson(new WorkerResult { process = process, automaticDisabled = disabled, updateUnsubscribed = !subscribed, version = CompatibilityPreflight.PackageVersion }, true));
        if (!disabled || subscribed) throw new InvalidOperationException("Asset import worker incorrectly owns automatic compatibility repairs.");
    }

    /// <summary>Actual process-role observations, separate from source/compiler/runtime acceptance.</summary>
    [Serializable]
    private sealed class WorkerResult { public int process; public bool automaticDisabled; public bool updateUnsubscribed; public string version; }
}
