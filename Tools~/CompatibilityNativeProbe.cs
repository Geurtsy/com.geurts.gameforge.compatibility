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
