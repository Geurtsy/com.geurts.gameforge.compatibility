// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Geurts.GameForge.Compatibility.Editor;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

/// <summary>Disposable native-fixture lifecycle probe; requires private licensed source paths supplied by its local configuration.</summary>
[InitializeOnLoad]
public static class AutomaticRepairLifecycleProbe
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    private static readonly string ConfigurationPath = Path.Combine(Root, "AutomaticRepairProbe.json");
    private static AddRequest _request;
    private static double _phaseStarted;
    private static string _cacheRoot;
    private static string _cacheFingerprint;

    /// <summary>Resumes polling after domain reload only in the explicitly marked disposable fixture.</summary>
    static AutomaticRepairLifecycleProbe() { if (!AssetDatabase.IsAssetImportWorkerProcess() && File.Exists(ConfigurationPath)) { EditorApplication.update += Tick; EditorApplication.QueuePlayerLoopUpdate(); } }

    /// <summary>Starts the native automatic-service test without manual repair API calls.</summary>
    public static void Start()
    {
        EditorSettings.refreshImportMode = AssetDatabase.RefreshImportMode.OutOfProcessPerQueue;
        AssetDatabase.DesiredWorkerCount = 2; AssetDatabase.ForceToDesiredWorkerCount();
        SessionState.SetInt("CompatibilityProbePhase", 1); SessionState.SetFloat("CompatibilityProbeStarted", (float)EditorApplication.timeSinceStartup);
        SessionState.SetString("CompatibilityProbeRuntimeFingerprint", RuntimeFingerprint());
        CompatibilityAutomaticRepair.Enabled = true; CompatibilityAutomaticRepair.Retry();
        File.Copy(Path.Combine(Root, "WorkerProbe.png"), Path.Combine(Root, "Assets", "CompatibilityWorkerProbe-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".png")); AssetDatabase.Refresh();
        EditorApplication.QueuePlayerLoopUpdate();
    }

    /// <summary>Hashes a complete private test tree including metadata, independent of native compiler suppression policy.</summary>
    private static string Fingerprint(string root, bool metadataOnly = false)
    {
        using (var hash = SHA256.Create())
        {
            var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories).Where(path => !metadataOnly || path.EndsWith(".meta", StringComparison.Ordinal)).OrderBy(path => path, StringComparer.Ordinal);
            string text = string.Join("\n", files.Select(path => path.Substring(root.Length) + "|" + BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)))));
            return BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text)));
        }
    }

    /// <summary>Observes the service's owned work fields without changing its normal trigger behavior.</summary>
    private static bool Busy()
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var type = typeof(CompatibilityAutomaticRepair);
        return (bool)type.GetField("_subscribed", flags).GetValue(null) || type.GetField("_preparation", flags).GetValue(null) != null || type.GetField("_addition", flags).GetValue(null) != null || (bool)type.GetField("_queued", flags).GetValue(null) || ((System.Collections.ICollection)type.GetField("Candidates", flags).GetValue(null)).Count > 0;
    }

    /// <summary>Runs real import, package-registration, pause, resume and reload-idempotence checks across native domains.</summary>
    private static void Tick()
    {
        int phase = SessionState.GetInt("CompatibilityProbePhase", 0); if (phase == 0) return;
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup - SessionState.GetFloat("CompatibilityProbeStarted", 0) > 600) throw new TimeoutException("Lifecycle probe timeout. " + CompatibilityAutomaticRepair.Status);
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            var configuration = JsonUtility.FromJson<ProbeConfiguration>(File.ReadAllText(ConfigurationPath));
            if (phase == 1 && !Busy())
            {
                string target = Path.Combine(Root, "Assets", "Plugins", "QFSW", "Quantum Console");
                SessionState.SetString("CompatibilityProbeMetadata", Fingerprint(target, true));
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var file in CompatibilityPreflight.Profiles().Single(item => item.identifier == "qc_2_6_7_unity66").files)
                        File.Copy(Path.Combine(configuration.originalQuantumConsole, file.path), Path.Combine(target, file.path), true);
                }
                finally { AssetDatabase.StopAssetEditing(); }
                SessionState.SetInt("CompatibilityProbePhase", 2); AssetDatabase.Refresh(); return;
            }
            if (phase == 2 && !Busy())
            {
                string target = Path.Combine(Root, "Assets", "Plugins", "QFSW", "Quantum Console");
                var admission = CompatibilityPreflight.Validate("qc_2_6_7_unity66", target);
                if (!admission.AlreadyCompatible) throw new InvalidOperationException("Automatic QC import repair failed: " + CompatibilityAutomaticRepair.Status);
                if (Fingerprint(target, true) != SessionState.GetString("CompatibilityProbeMetadata", "")) throw new InvalidOperationException("QC metadata changed.");
                SessionState.SetBool("CompatibilityProbeQuantumConsolePassed", true);
                SessionState.SetInt("CompatibilityProbePhase", 3); _request = Client.Add("com.unity.ugui@2.6.0"); return;
            }
            if (phase == 3)
            {
                if (_request != null && !_request.IsCompleted) return;
                if (_request != null && _request.Status != StatusCode.Success) throw new InvalidOperationException(_request.Error.message);
                var package = PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == "com.unity.ugui");
                if (package == null || package.version != "2.6.0") return;
                _cacheRoot = package.resolvedPath; _cacheFingerprint = Fingerprint(_cacheRoot);
                SessionState.SetString("CompatibilityProbeCacheRoot", _cacheRoot); SessionState.SetString("CompatibilityProbeCacheFingerprint", _cacheFingerprint);
                SessionState.SetInt("CompatibilityProbePhase", 4); return;
            }
            if (phase == 4 && !Busy())
            {
                var package = PackageInfo.GetAllRegisteredPackages().Single(item => item.name == "com.unity.ugui");
                if (package.version != "2.6.2-geurts.1" || package.source != PackageSource.Local) throw new InvalidOperationException("Automatic UPM repair failed: " + CompatibilityAutomaticRepair.Status);
                if (!CompatibilityPreflight.Validate("ugui_2_6_0_unity66", package.resolvedPath).AlreadyCompatible) throw new InvalidOperationException("Resolved local UPM repair not admitted.");
                string cache = SessionState.GetString("CompatibilityProbeCacheRoot", ""), expected = SessionState.GetString("CompatibilityProbeCacheFingerprint", "");
                if (Directory.Exists(cache) && Fingerprint(cache) != expected) throw new InvalidOperationException("Original package cache changed before native cleanup.");
                string privateParent = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeurtsCompatibility");
                bool originalRetained = Directory.GetFiles(privateParent, "*.GeurtsCompatibilityPreparation.json", SearchOption.AllDirectories).Any(path =>
                {
                    var proof = JsonUtility.FromJson<ProbePreparation>(File.ReadAllText(path));
                    return proof.profileId == "ugui_2_6_0_unity66" && Directory.Exists(proof.sourceRoot) && Fingerprint(proof.sourceRoot) == expected;
                });
                if (!originalRetained) throw new InvalidOperationException("Original package bytes not retained privately. Native UPM may prune its obsolete cache after adoption.");
                SessionState.SetBool("CompatibilityProbePackagePassed", true);
                CompatibilityAutomaticRepair.Enabled = false; SessionState.SetInt("CompatibilityProbePhase", 5); _request = Client.Add("com.unity.ugui@2.6.0"); _phaseStarted = 0; return;
            }
            if (phase == 5)
            {
                if (_request != null && !_request.IsCompleted) return;
                if (_request != null && _request.Status != StatusCode.Success) throw new InvalidOperationException(_request.Error.message);
                if (_phaseStarted == 0) { _phaseStarted = EditorApplication.timeSinceStartup; return; }
                if (EditorApplication.timeSinceStartup - _phaseStarted < 4) return;
                var package = PackageInfo.GetAllRegisteredPackages().Single(item => item.name == "com.unity.ugui");
                if (package.version != "2.6.0") throw new InvalidOperationException("Paused service adopted source unexpectedly.");
                SessionState.SetBool("CompatibilityProbePausePassed", true); SessionState.SetInt("CompatibilityProbePhase", 6); CompatibilityAutomaticRepair.Enabled = true; return;
            }
            if (phase == 6 && !Busy())
            {
                var package = PackageInfo.GetAllRegisteredPackages().Single(item => item.name == "com.unity.ugui");
                if (package.version != "2.6.2-geurts.1" || package.source != PackageSource.Local) throw new InvalidOperationException("Resume/reintroduced baseline repair failed: " + CompatibilityAutomaticRepair.Status);
                SessionState.SetString("CompatibilityProbeFinalManifest", File.ReadAllText(Path.Combine(Root, "Packages", "manifest.json")));
                SessionState.SetInt("CompatibilityProbePhase", 7); EditorUtility.RequestScriptReload(); return;
            }
            if (phase == 7 && !Busy())
            {
                if (File.ReadAllText(Path.Combine(Root, "Packages", "manifest.json")) != SessionState.GetString("CompatibilityProbeFinalManifest", "")) throw new InvalidOperationException("Repeated startup changed package selection.");
                if (CompatibilityAutomaticRepair.IsBlocked) throw new InvalidOperationException("Reload left a false blocked status: " + CompatibilityAutomaticRepair.Status);
                var state = JsonUtility.FromJson<ProbeState>(File.ReadAllText(Path.Combine(Root, "Library", "GeurtsGameForge", "compatibility-automatic.json")));
                if (!string.IsNullOrEmpty(state.lastError)) throw new InvalidOperationException("Automatic cycle captured an operational exception: " + state.lastError);
                string workerDirectory = Path.Combine(Root, "WorkerIsolation");
                var workers = Directory.Exists(workerDirectory) ? Directory.GetFiles(workerDirectory, "*.json").Select(path => JsonUtility.FromJson<ProbeWorker>(File.ReadAllText(path))).ToArray() : Array.Empty<ProbeWorker>();
                if (workers.Any(worker => !worker.automaticDisabled || !worker.updateUnsubscribed)) throw new InvalidOperationException("An observed asset worker incorrectly owned automatic repairs.");
                SessionState.SetInt("CompatibilityProbeWorkerObservations", workers.Length);
                if (RuntimeFingerprint() != SessionState.GetString("CompatibilityProbeRuntimeFingerprint", "")) throw new InvalidOperationException("Runtime source changed during native qualification.");
                Finish(true, "QC import, private UPM adoption, original cache/metadata preservation, pause, resume, baseline reintroduction and reload idempotence passed.");
            }
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    /// <summary>Writes only a concise private-fixture receipt and exits the native test process.</summary>
    private static void Finish(bool passed, string detail)
    {
        SessionState.SetInt("CompatibilityProbePhase", 0);
        File.WriteAllText(Path.Combine(Root, "AutomaticRepairResult.json"), JsonUtility.ToJson(new ProbeResult { passed = passed, detail = detail, status = CompatibilityAutomaticRepair.Status, unityVersion = Application.unityVersion, runtimeFingerprint = SessionState.GetString("CompatibilityProbeRuntimeFingerprint", ""), workerObservations = SessionState.GetInt("CompatibilityProbeWorkerObservations", 0) }, true));
        EditorApplication.Exit(passed ? 0 : 1);
    }

    /// <summary>Binds the native workflow to exact code, profile and stylesheet bytes, excluding subsequently authored evidence.</summary>
    private static string RuntimeFingerprint()
    {
        string package = PackageInfo.FindForAssembly(typeof(CompatibilityPreflight).Assembly).resolvedPath;
        using (var algorithm = SHA256.Create())
        {
            var paths = Directory.GetFiles(Path.Combine(package, "Editor"), "*.cs", SearchOption.AllDirectories).Concat(Directory.GetFiles(Path.Combine(package, "Styles"), "*.uss")).Concat(new[] { Path.Combine(package, "Profiles", "CompatibilityProfiles.json") }).OrderBy(path => path, StringComparer.Ordinal);
            string text = string.Join("\n", paths.Select(path => path.Substring(package.Length).Replace('\\', '/') + "|" + BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(path)))));
            return BitConverter.ToString(algorithm.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text)));
        }
    }

    /// <summary>Private local test configuration; the package does not bundle licensed fixture bodies.</summary>
    [Serializable]
    private sealed class ProbeConfiguration { public string originalQuantumConsole = ""; }

    /// <summary>Reads only the public preparation proof fields needed to compare retained original bytes.</summary>
    [Serializable]
    private sealed class ProbePreparation { public string profileId = ""; public string sourceRoot = ""; }

    /// <summary>Reads the latest operational error separately from expected source-admission blocks.</summary>
    [Serializable]
    private sealed class ProbeState { public string lastError = ""; }

    /// <summary>Reads actual asset-worker isolation receipts from the disposable import probe.</summary>
    [Serializable]
    private sealed class ProbeWorker { public bool automaticDisabled = false; public bool updateUnsubscribed = false; }

    /// <summary>Native lifecycle result with separate source and full-project verification limits.</summary>
    [Serializable]
    private sealed class ProbeResult { public bool passed; public string detail; public string status; public string unityVersion; public string runtimeFingerprint; public int workerObservations; }
}
