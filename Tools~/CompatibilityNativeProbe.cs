// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
// Copy only into an explicitly disposable Unity fixture's Assets/Editor; never a live project.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.Compatibility.Editor;
using UnityEditor;
using UnityEngine;

public static class CompatibilityNativeProbe
{
    [Serializable] private sealed class Result
    {
        public bool passed;
        public string unityVersion;
        public string[] checks;
        public string error;
    }

    public static void ConfigureDisposableProfile()
    {
        string project = Directory.GetParent(Application.dataPath).FullName;
        if (!File.Exists(Path.Combine(project, "CompatibilityDisposableValidation.marker"))) throw new InvalidOperationException("Explicit disposable fixture marker required");
        string[] args = Environment.GetCommandLineArgs();
        int selector = Array.IndexOf(args, "-compatibilityProfileAction");
        if (selector < 0 || selector + 1 >= args.Length) throw new ArgumentException("Select exactly one explicit native profile action per idle Editor launch: Warnings or Api");
        if (args[selector + 1] == "Warnings") CompatibilityPreflight.ApplyVisibleWarnings(true);
        else if (args[selector + 1] == "Api") CompatibilityPreflight.ApplyStandaloneApiProfile(true);
        else throw new ArgumentException("Unknown profile action");
        EditorApplication.Exit(0);
    }

    public static void RunPrepare()
    {
        string[] args = Environment.GetCommandLineArgs();
        string fixtures = args[Array.IndexOf(args, "-compatibilityFixtureSources") + 1];
        string evidence = args[Array.IndexOf(args, "-compatibilityEvidence") + 1];
        var checks = new List<string>(); var result = new Result { unityVersion = Application.unityVersion };
        try
        {
            var project = CompatibilityPreflight.InspectStandaloneApiProfile();
            if (project.RequiresChange || project.SuppressCommonWarnings) throw new Exception("Strict coherent native profile required");
            foreach (var pair in new[] { new[] { "qc_2_6_7_unity66", "qc-original" }, new[] { "input_1_20_1_unity66", "input-registry" } })
            {
                string source = Path.Combine(fixtures, pair[1]);
                var before = CompatibilityPreflight.Validate(pair[0], source);
                var prepared = CompatibilityPreflight.Prepare(pair[0], source, Path.Combine(fixtures, pair[1] + "-native-prepared"));
                var after = CompatibilityPreflight.Validate(pair[0], source);
                if (!prepared.Succeeded || before.SourceFingerprint != after.SourceFingerprint) throw new Exception(string.Join(" ", prepared.Findings));
                checks.Add(pair[0] + " actual C# Prepare complete; original fingerprint unchanged");
                var collision = CompatibilityPreflight.Prepare(pair[0], source, prepared.OutputRoot);
                if (collision.Succeeded) throw new Exception("Existing native output overwritten");
                checks.Add(pair[0] + " native repeat preserves existing output");
            }
            result.passed = true; result.checks = checks.ToArray();
        }
        catch (Exception error) { result.error = error.ToString(); result.checks = checks.ToArray(); }
        Directory.CreateDirectory(evidence); File.WriteAllText(Path.Combine(evidence, "native-prepare-result.json"), JsonUtility.ToJson(result, true));
        EditorApplication.Exit(result.passed ? 0 : 1);
    }

    public static void RunInstalledManifestCases()
    {
        var checks = new List<string>(); var result = new Result { unityVersion = Application.unityVersion };
        try
        {
            var method = typeof(CompatibilityPreflight).GetMethod("AdmitInstalledManifest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            foreach (var profile in CompatibilityPreflight.Profiles().Where(value => !value.privateLicensedSource))
            {
                var file = profile.files.Single(value => value.path == "package.json");
                var package = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Single(value => profile.versionMarkerContains.Contains(value.name));
                string root = package.resolvedPath, original = File.ReadAllText(Path.Combine(root, "package.json"));
                Func<string, bool> admit = text => (bool)method.Invoke(null, new object[] { profile, file, root, text });
                if (!admit(original)) throw new Exception("Native UPM metadata rejected: " + package.name);
                foreach (string changed in new[] {
                    original.Replace("_fingerprint", "unexpected_metadata"),
                    original.Insert(original.LastIndexOf('}'), ",\"unexpected\":true") })
                    if (!admit(changed)) throw new Exception("Informational metadata incorrectly gated admission: " + package.name);
                string wrongIdentity = System.Text.RegularExpressions.Regex.Replace(original, @"""name""\s*:\s*""[^""]+""", @"""name"":""other.package""");
                if (admit(wrongIdentity)) throw new Exception("Package identity mismatch admitted");
                if ((bool)method.Invoke(null, new object[] { profile, file, Path.GetTempPath(), original })) throw new Exception("Unregistered source metadata accepted");
                checks.Add(package.name + " native identity/version admission ignores digest metadata, preserves authored fields and rejects identity/root mismatch without cache writes");
            }
            result.passed = true; result.checks = checks.ToArray();
        }
        catch (Exception error) { result.error = error.ToString(); result.checks = checks.ToArray(); }
        string[] args = Environment.GetCommandLineArgs(); string evidence = args[Array.IndexOf(args, "-compatibilityEvidence") + 1]; Directory.CreateDirectory(evidence);
        File.WriteAllText(Path.Combine(evidence, "native-installed-manifest-result.json"), JsonUtility.ToJson(result, true)); EditorApplication.Exit(result.passed ? 0 : 1);
    }

    public static void Run()
    {
        var checks = new List<string>(); var result = new Result { unityVersion = Application.unityVersion };
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            string fixtures = args[Array.IndexOf(args, "-compatibilityFixtureSources") + 1];
            string evidence = args[Array.IndexOf(args, "-compatibilityEvidence") + 1];
            var before = CompatibilityPreflight.InspectStandaloneApiProfile();
            var canceled = CompatibilityPreflight.ApplyStandaloneApiProfile(false);
            var warningCanceled = CompatibilityPreflight.ApplyVisibleWarnings(false);
            if (before.CurrentProfile != canceled.CurrentProfile || before.CurrentEditorProfile != canceled.CurrentEditorProfile || before.SuppressCommonWarnings != warningCanceled.SuppressCommonWarnings) throw new Exception("Canceled native settings changed.");
            checks.Add("Native API and warning cancellation preserves settings");
            if (CompatibilityPreflight.Profiles().Length != 4) throw new Exception("Expected four profiles");
            foreach (var pair in new[] { new[] { "qc_2_6_7_unity66", "qc-original" }, new[] { "ugui_2_6_0_unity66", "ugui" }, new[] { "input_1_20_1_unity66", "input" }, new[] { "testframework_1_8_0_unity66", "testframework" } })
            {
                var source = CompatibilityPreflight.Validate(pair[0], Path.Combine(fixtures, pair[1]));
                var prepared = CompatibilityPreflight.Validate(pair[0], Path.Combine(fixtures, pair[1] + "-prepared"));
                if (!source.Admitted || source.AlreadyCompatible || !prepared.Admitted || !prepared.AlreadyCompatible) throw new Exception(pair[0] + ": " + string.Join(" ", source.Findings.Concat(prepared.Findings)));
                checks.Add(pair[0] + " original and prepared golden hash admission");
            }
            var installed = CompatibilityPreflight.InspectInstalledPrerequisites();
            if (installed.Admitted || !installed.Findings.Any(value => value.Contains("missing") || value.Contains("found 0"))) throw new Exception("Empty native fixture falsely admitted prerequisites");
            checks.Add("Missing prerequisites actionable; no vendor/God needed to compile core");
            var unknown = CompatibilityPreflight.Validate("unknown", fixtures);
            if (unknown.Admitted) throw new Exception("Unknown profile admitted");
            checks.Add("Unknown profile fails closed");
            Directory.CreateDirectory(evidence); result.passed = true; result.checks = checks.ToArray();
            File.WriteAllText(Path.Combine(evidence, "native-core-result.json"), JsonUtility.ToJson(result, true));
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            result.error = error.ToString(); result.checks = checks.ToArray();
            string[] args = Environment.GetCommandLineArgs(); string evidence = args[Array.IndexOf(args, "-compatibilityEvidence") + 1]; Directory.CreateDirectory(evidence);
            File.WriteAllText(Path.Combine(evidence, "native-core-result.json"), JsonUtility.ToJson(result, true));
            Debug.LogException(error); EditorApplication.Exit(1);
        }
    }
}
