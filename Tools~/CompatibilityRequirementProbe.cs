// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
// Copy only into the explicitly marked disposable headless fixture. No GUI, target changes or live project writes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Geurts.GameForge.Compatibility.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>Checks source-only preparation and fresh conditional native requirements in an isolated Editor process.</summary>
public static class CompatibilityRequirementProbe
{
    /// <summary>Describes one private source/golden pair selected explicitly by the test invocation.</summary>
    [Serializable] public sealed class PreparationPair { public string profileId = null; public string sourceRoot = null; public string goldenRoot = null; public string outputRoot = null; }
    /// <summary>Supplies the bounded private preparation inventory.</summary>
    [Serializable] public sealed class PreparationMap { public PreparationPair[] items = Array.Empty<PreparationPair>(); }
    /// <summary>Records one completed native check.</summary>
    [Serializable] public sealed class CheckResult { public string name = null; public bool passed = false; public string detail = null; }
    /// <summary>Keeps source identity, native observations and check results distinct from release acceptance.</summary>
    [Serializable] public sealed class ProbeReport { public string editor = null; public string packageSource = null; public string nativeObservation = null; public List<CheckResult> checks = new List<CheckResult>(); public List<string> diagnostics = new List<string>(); public bool passed = false; }
    private static readonly ProbeReport Report = new ProbeReport();
    /// <summary>Fails a check with an actionable condition.</summary>
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    /// <summary>Reads one explicit command-line value.</summary>
    private static string Argument(string key) { var values = Environment.GetCommandLineArgs(); int index = Array.IndexOf(values, key); Require(index >= 0 && index + 1 < values.Length, "Missing explicit probe argument: " + key); return values[index + 1]; }
    /// <summary>Preserves a complete result while continuing independent checks.</summary>
    private static void Check(string name, Action action) { try { action(); Report.checks.Add(new CheckResult { name = name, passed = true, detail = "Completed" }); } catch (Exception error) { Report.checks.Add(new CheckResult { name = name, detail = error.ToString() }); } }
    /// <summary>Records native check-time diagnostics without filtering them.</summary>
    private static void Capture(string message, string stack, LogType kind) { if (kind == LogType.Warning || kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) Report.diagnostics.Add(kind + ": " + message); }
    /// <summary>Computes exact raw-file identity for cross-language preparation parity.</summary>
    private static string Digest(string path) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
    /// <summary>Compares every source member, including binary/legal/meta files, without reading or writing installed sources.</summary>
    private static void SameTree(string actual, string expected)
    {
        var actualFiles = Directory.GetFiles(actual, "*", SearchOption.AllDirectories).Select(path => path.Substring(actual.TrimEnd(Path.DirectorySeparatorChar).Length + 1)).OrderBy(path => path, StringComparer.Ordinal).ToArray();
        var expectedFiles = Directory.GetFiles(expected, "*", SearchOption.AllDirectories).Select(path => path.Substring(expected.TrimEnd(Path.DirectorySeparatorChar).Length + 1)).OrderBy(path => path, StringComparer.Ordinal).ToArray();
        Require(actualFiles.SequenceEqual(expectedFiles), "Raw golden membership differs");
        foreach (string relative in actualFiles) Require(Digest(Path.Combine(actual, relative)) == Digest(Path.Combine(expected, relative)), "Raw golden differs: " + relative);
    }
    /// <summary>Verifies unknown platform/architecture/target requirements cannot pass the actual policy implementation.</summary>
    private static void RequirementMatrix()
    {
        var evaluate = typeof(CompatibilityPreflight).GetMethod("EvaluateNativeRequirement", BindingFlags.NonPublic | BindingFlags.Static); Require(evaluate != null, "Native gate missing");
        Func<string,RuntimePlatform,bool,string,BuildTarget,bool> admitted = (requirement, platform, width, architecture, target) => ((CompatibilityNativeRequirementReport)evaluate.Invoke(null, new object[] { requirement, platform, width, architecture, target })).Satisfied;
        Require(admitted("windows_x64", RuntimePlatform.WindowsEditor, true, "X64", BuildTarget.StandaloneWindows64), "Reviewed Windows x64 observation rejected");
        Require(!admitted("windows_x64", RuntimePlatform.WindowsEditor, false, "X86", BuildTarget.StandaloneWindows64), "32-bit Editor admitted");
        Require(!admitted("windows_x64", RuntimePlatform.WindowsEditor, true, "Arm64", BuildTarget.StandaloneWindows64), "ARM64 Editor admitted");
        Require(!admitted("windows_x64", RuntimePlatform.WindowsEditor, true, "Unknown", BuildTarget.StandaloneWindows64), "Unknown Editor architecture admitted");
        Require(!admitted("windows_x64", RuntimePlatform.LinuxEditor, true, "X64", BuildTarget.StandaloneWindows64), "Linux Editor admitted");
        Require(!admitted("windows_x64", RuntimePlatform.OSXEditor, true, "X64", BuildTarget.StandaloneWindows64), "macOS Editor admitted");
        Require(!admitted("windows_x64", RuntimePlatform.WindowsEditor, true, "X64", BuildTarget.Android), "Changed target admitted");
        Require(!admitted("unreviewed_target", RuntimePlatform.WindowsEditor, true, "X64", BuildTarget.StandaloneWindows64), "Unknown requirement admitted");
        Require(admitted("", RuntimePlatform.LinuxEditor, false, "Unknown", BuildTarget.Android), "Empty legacy metadata gained a new target restriction");
    }
    /// <summary>Ensures absent optional packages never become required installs and native target inspection stays read-only.</summary>
    private static void MissingPrerequisites()
    {
        var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages(); var installed = new HashSet<string>(packages.Select(package => package.name), StringComparer.Ordinal);
        Require(!installed.Contains("com.geurts.gameforge.god"), "Core fixture unexpectedly contains God");
        var report = CompatibilityPreflight.InspectInstalledPrerequisites(); Require(!report.Admitted && report.NativeRequirementsChecked, "Missing base prerequisites were incorrectly admitted");
        int absent = 0;
        foreach (var profile in CompatibilityPreflight.Profiles().Where(profile => !string.IsNullOrEmpty(profile.optionalInstalledPackageIdentity)))
        {
            if (installed.Contains(profile.optionalInstalledPackageIdentity)) continue;
            absent++; Require(!report.Findings.Any(finding => finding.StartsWith(profile.optionalInstalledPackageIdentity + ":", StringComparison.Ordinal) || finding.StartsWith(profile.optionalInstalledPackageIdentity + " native", StringComparison.Ordinal)), "Absent optional package became a prerequisite");
        }
        Require(absent > 0, "No absent optional package was exercised");
        var assemblies = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies(); Require(!assemblies.Any(assembly => assembly.GetName().Name.StartsWith("QFSW", StringComparison.Ordinal) || assembly.GetName().Name.StartsWith("Sirenix", StringComparison.Ordinal) || assembly.GetName().Name == "Geurts.GameForge.God.Editor"), "Independent core acquired vendor/God runtime references");
    }
    /// <summary>Checks current native observations rather than substituting the source-only report.</summary>
    private static void CurrentNativeTarget()
    {
        var native = CompatibilityPreflight.InspectNativeRequirements("steamworks_net_2025_164_1_unity66_windows_x64"); Report.nativeObservation = native.EditorPlatform + "/" + native.ProcessArchitecture + "/" + native.ActiveBuildTarget;
        Require(native.Satisfied && native.Is64BitEditor && native.ProcessArchitecture == "X64" && native.ActiveBuildTarget == "StandaloneWindows64", native.Reason);
        var empty = CompatibilityPreflight.InspectNativeRequirements("qc_2_6_7_unity66"); Require(empty.Satisfied && string.IsNullOrEmpty(empty.Requirement), "Legacy metadata changed");
    }
    /// <summary>Ensures canceled native actions preserve the reference/warning settings and current target.</summary>
    private static void CanceledActions()
    {
        var before = CompatibilityPreflight.InspectStandaloneApiProfile(); var target = EditorUserBuildSettings.activeBuildTarget;
        CompatibilityPreflight.ApplyStandaloneApiProfile(false); CompatibilityPreflight.ApplyVisibleWarnings(false);
        var after = CompatibilityPreflight.InspectStandaloneApiProfile(); Require(before.CurrentProfile == after.CurrentProfile && before.CurrentEditorProfile == after.CurrentEditorProfile && before.SuppressCommonWarnings == after.SuppressCommonWarnings && target == EditorUserBuildSettings.activeBuildTarget, "Canceled action changed native settings");
        typeof(CompatibilityPreflight).GetMethod("EnsureInstalledNativeRequirements", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
    }
    /// <summary>Runs actual C# Prepare and checks every raw output plus original-source preservation and repeat refusal.</summary>
    private static void Prepare(PreparationPair pair)
    {
        var before = CompatibilityPreflight.Validate(pair.profileId, pair.sourceRoot); Require(before.Admitted && !before.NativeRequirementsChecked, string.Join(" ", before.Findings));
        var result = CompatibilityPreflight.Prepare(pair.profileId, pair.sourceRoot, pair.outputRoot); Require(result.Succeeded && !result.NativeRequirementsChecked, string.Join(" ", result.Findings));
        Require(result.RequiredNativeTarget == before.RequiredNativeTarget, "Source target metadata was lost"); SameTree(pair.outputRoot, pair.goldenRoot);
        var after = CompatibilityPreflight.Validate(pair.profileId, pair.sourceRoot); Require(before.SourceFingerprint == after.SourceFingerprint, "Original source changed");
        var prepared = CompatibilityPreflight.Validate(pair.profileId, pair.outputRoot); Require(prepared.Admitted && prepared.AlreadyCompatible && !prepared.NativeRequirementsChecked, "Prepared source or scope is incorrect");
        var duplicate = CompatibilityPreflight.Prepare(pair.profileId, pair.sourceRoot, pair.outputRoot); Require(!duplicate.Succeeded, "Existing output overwritten"); SameTree(pair.outputRoot, pair.goldenRoot);
    }
    /// <summary>Runs only in the marked disposable fixture and writes complete evidence before exiting.</summary>
    public static void Run() { RunChecks(true); }
    /// <summary>Runs only new private preparation pairs after the same Core native requirements already passed.</summary>
    public static void RunPrepareOnly() { RunChecks(false); }
    /// <summary>Collects the selected native checks without repeating unrelated preparation cases.</summary>
    private static void RunChecks(bool includeNativeRequirements)
    {
        Require(File.Exists("CompatibilityRequirementDisposable.marker"), "Unmarked project refused"); var evidence = Argument("-compatibilityRequirementEvidence"); var map = JsonUtility.FromJson<PreparationMap>(File.ReadAllText(Argument("-compatibilityPreparationMap")));
        var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(CompatibilityPreflight).Assembly); Report.editor = Application.unityVersion; Report.packageSource = package.packageId; Application.logMessageReceived += Capture;
        if (includeNativeRequirements)
        {
            Check("Actual Windows x64 native observations", CurrentNativeTarget); Check("Closed target rejection and legacy matrix", RequirementMatrix); Check("First-install independence and absent optional packages", MissingPrerequisites); Check("Canceled actions and fresh installed requirement check", CanceledActions);
        }
        foreach (var pair in map.items) { var selected = pair; Check("Raw native Prepare " + pair.profileId, () => Prepare(selected)); }
        Application.logMessageReceived -= Capture; Report.passed = Report.checks.All(result => result.passed) && Report.diagnostics.Count == 0; File.WriteAllText(evidence, JsonUtility.ToJson(Report, true)); EditorApplication.Exit(Report.passed ? 0 : 1);
    }
}
