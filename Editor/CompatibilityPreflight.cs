// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.Compatibility.Editor
{
    /// <summary>God-independent source admission and private preparation, with separately explicit native project-profile changes.</summary>
    public static partial class CompatibilityPreflight
    {
        public const string PackageIdentity = "com.geurts.gameforge.compatibility";
        public const string PackageVersion = "0.2.0";
        private static readonly UTF8Encoding StrictEncoding = new UTF8Encoding(false, true);

        /// <summary>Reads the package-owned compatibility catalogue without source/project changes.</summary>
        public static CompatibilityProfile[] Profiles()
        {
            var package = PackageInfo.FindForAssembly(typeof(CompatibilityPreflight).Assembly);
            if (package == null) throw new InvalidOperationException("Compatibility must be resolved as its own package.");
            var catalogue = JsonUtility.FromJson<CompatibilityProfileCatalogue>(File.ReadAllText(Path.Combine(package.resolvedPath, "Profiles", "CompatibilityProfiles.json"), StrictEncoding));
            if (catalogue == null || catalogue.formatVersion != 1 || catalogue.profiles == null || catalogue.profiles.Length == 0) throw new InvalidDataException("Unsupported or malformed compatibility profile catalogue.");
            var identities = new HashSet<string>(StringComparer.Ordinal);
            foreach (var profile in catalogue.profiles)
                if (profile == null || !Regex.IsMatch(profile.identifier ?? "", "^[a-z0-9]+(?:_[a-z0-9]+)*$") || !identities.Add(profile.identifier) || profile.files == null || profile.files.Length == 0)
                    throw new InvalidDataException("Compatibility profile identities/files are malformed or duplicated.");
            return catalogue.profiles;
        }

        /// <summary>Composes installed prerequisite source admission and native profile observations; never installs, prepares or changes anything.</summary>
        public static CompatibilityValidationReport InspectInstalledPrerequisites()
        {
            var findings = new List<string>(); var fingerprints = new List<string>(); bool admitted = true;
            try
            {
                var native = InspectStandaloneApiProfile();
                if (!native.SupportedEditor || native.RequiresChange || native.SuppressCommonWarnings) admitted = false;
                findings.Add("Native profile: " + native.CurrentProfile + "/" + native.CurrentEditorProfile + "; suppressCommonWarnings=" + native.SuppressCommonWarnings + ". " + native.Reason);
                var packages = PackageInfo.GetAllRegisteredPackages(); var profiles = Profiles();
                foreach (var packageId in new[] { "com.unity.ugui", "com.unity.inputsystem", "com.unity.test-framework" })
                {
                    var package = packages.FirstOrDefault(item => item.name == packageId);
                    bool optional = packageId == "com.unity.test-framework";
                    if (package == null) { if (!optional) { admitted = false; findings.Add("Required source is missing: " + packageId + ". Acquire through its authorized owner."); } continue; }
                    string marker = "\"name\": \"" + packageId + "\"";
                    var profile = profiles.FirstOrDefault(item => !item.privateLicensedSource && item.versionMarkerContains == marker);
                    if (profile == null) { admitted = false; findings.Add("No reviewed compatibility profile for installed " + packageId + " " + package.version + ". Unknown sources are not admitted."); continue; }
                    var source = ValidateSource(profile, package.resolvedPath);
                    admitted &= source.Admitted && source.AlreadyCompatible;
                    findings.Add(packageId + ": " + string.Join(" ", source.Findings)); fingerprints.Add(packageId + ":" + source.SourceFingerprint);
                }
                // Optional profiles never acquire/install their package or become a missing-package prerequisite.
                foreach (var group in profiles.Where(item => !string.IsNullOrEmpty(item.optionalInstalledPackageIdentity)).GroupBy(item => item.optionalInstalledPackageIdentity, StringComparer.Ordinal))
                {
                    var package = packages.FirstOrDefault(item => item.name == group.Key);
                    if (package == null) continue;
                    if (IsProtectedRenderingPackage(package.name))
                    {
                        bool official = IsOfficialRenderingPackage(package);
                        admitted &= official;
                        findings.Add(package.name + (official ? ": official Unity rendering source retained; compilation Not checked." : ": unsupported rendering source. Select an official Unity package through a reviewed migration; automatic replacement is prohibited."));
                        continue;
                    }
                    var candidates = group.Where(item => package.version == item.sourceVersion || package.version == item.outputVersion).ToArray();
                    if (candidates.Length != 1) { admitted = false; findings.Add("Installed optional source has no unique reviewed version profile: " + package.name + " " + package.version + ". No source is changed."); continue; }
                    var profile = candidates[0];
                    var requirement = ObserveNativeRequirement(profile);
                    admitted &= requirement.Satisfied; findings.Add(package.name + " native requirement: " + requirement.Reason);
                    fingerprints.Add(package.name + ":native:" + requirement.EditorPlatform + ":" + requirement.Is64BitEditor + ":" + requirement.ProcessArchitecture + ":" + requirement.ActiveBuildTarget);
                    var source = ValidateSource(profile, package.resolvedPath);
                    admitted &= source.Admitted && source.AlreadyCompatible;
                    findings.Add(package.name + ": " + string.Join(" ", source.Findings)); fingerprints.Add(package.name + ":" + source.SourceFingerprint);
                }
                var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var assembly in UnityEditor.Compilation.CompilationPipeline.GetAssemblies())
                    foreach (string source in assembly.sourceFiles)
                    {
                        string absolute = Path.GetFullPath(source).Replace('\\', '/');
                        const string suffix = "/Source/Scripts/QuantumConsole.cs";
                        if (absolute.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) roots.Add(absolute.Substring(0, absolute.Length - suffix.Length));
                    }
                if (roots.Count != 1) { admitted = false; findings.Add("Quantum Console: expected one native compiler-discovered licensed root, found " + roots.Count + ". Use explicit source Validate; no source is downloaded or guessed."); }
                else
                {
                    var source = Validate("qc_2_6_7_unity66", roots.Single()); admitted &= source.Admitted && source.AlreadyCompatible;
                    findings.Add("Quantum Console: " + string.Join(" ", source.Findings)); fingerprints.Add("qc:" + source.SourceFingerprint);
                }
            }
            catch (Exception error) { admitted = false; findings.Add(error.GetType().Name + ": " + error.Message); }
            findings.Add("Installed prerequisite admission is scoped to declared profiles. All actual project/compiler/shader inputs still require unsuppressed zero-warning qualification; no whole-project compatibility claim.");
            return new CompatibilityValidationReport { ProfileId = "installed_prerequisites", Admitted = admitted, AlreadyCompatible = admitted, Findings = findings.ToArray(), SourceFingerprint = Hash(StrictEncoding.GetBytes(string.Join("\n", fingerprints))), NativeRequirementsChecked = true };
        }

        /// <summary>Checks exact admitted profile inputs and dry-run output hashes; it does not certify compilation or licensing.</summary>
        public static CompatibilityValidationReport Validate(string profileId, string sourceRoot)
        {
            try { return ValidateSource(Select(profileId), sourceRoot); }
            catch (Exception error) { return new CompatibilityValidationReport { ProfileId = profileId, Findings = new[] { error.GetType().Name + ": " + error.Message } }; }
        }

        /// <summary>Reuses one operation's resolved profile snapshot without repeatedly parsing the full catalogue on the Editor thread.</summary>
        private static CompatibilityValidationReport ValidateSource(CompatibilityProfile profile, string sourceRoot, bool nativeManifest = true, AutomaticManifestSnapshot manifestSnapshot = null)
        {
            var report = new CompatibilityValidationReport { ProfileId = profile.identifier };
            try
            {
                report.RequiredNativeTarget = profile.requiredNativeTarget; report.NativeRequirementsChecked = false; string root = CheckedPath(sourceRoot);
                if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Select an existing source root: " + root);
                CheckVersionMarker(profile, root);
                bool complete = true; var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var file in profile.files)
                {
                    if (!paths.Add(file.path)) throw new InvalidDataException("Duplicate profile file: " + file.path);
                    string path = SourcePath(root, file.path); byte[] original = File.ReadAllBytes(path);
                    string text = Decode(original, out _, out _); string hash = Hash(StrictEncoding.GetBytes(text));
                    if (file.path == "package.json")
                    {
                        if (manifestSnapshot != null && Hash(original) == manifestSnapshot.RawHash) text = manifestSnapshot.AuthoredText;
                        if (AdmitPreparedManifest(file, text) || nativeManifest && AdmitInstalledManifest(profile, file, root, text)) continue;
                        if (TryPrepareManifest(file, text, out _)) { complete = false; continue; }
                    }
                    string expected = ExpectedOutputHash(file, hash);
                    if (hash == expected) continue;
                    complete = false;
                    string output = Transform(text, file);
                    if (Hash(StrictEncoding.GetBytes(output)) != expected) throw new InvalidDataException("Transformation output does not match its exact reviewed hash: " + file.path);
                }
                var inventory = Inventory(root);
                report.Admitted = true; report.AlreadyCompatible = complete; report.SourceFingerprint = InventoryFingerprint(inventory);
                report.Findings = new[] { "Source admission only: " + profile.files.Length + " exact profile files plus version marker; other members are inventoried/preserved, not certified.", profile.notice, "Source-only admission. Required native target: " + (string.IsNullOrEmpty(profile.requiredNativeTarget) ? "none declared by this profile" : profile.requiredNativeTarget) + "; native requirements are NOT checked by Validate/Prepare.", "Unity compilation, native behavior and all dependency warnings remain Not checked." };
            }
            catch (Exception error) { report.Findings = new[] { error.GetType().Name + ": " + error.Message }; }
            return report;
        }

        /// <summary>Copies into a fresh private source root, transforms only admitted files and records complete before/after byte hashes.</summary>
        public static CompatibilityPreparationResult Prepare(string profileId, string sourceRoot, string freshPrivateDestination)
        {
            try { return PrepareProfile(Select(profileId), sourceRoot, freshPrivateDestination, PackageInfo.FindForAssembly(typeof(CompatibilityPreflight).Assembly).resolvedPath); }
            catch (Exception error) { return new CompatibilityPreparationResult { Findings = new[] { error.GetType().Name + ": " + error.Message } }; }
        }

        /// <summary>Prepares a captured profile using filesystem operations only, allowing automatic preparation off the Editor thread.</summary>
        private static CompatibilityPreparationResult PrepareProfile(CompatibilityProfile profile, string sourceRoot, string freshPrivateDestination, string ownPackage, AutomaticManifestSnapshot manifestSnapshot = null)
        {
            var result = new CompatibilityPreparationResult();
            try
            {
                result.RequiredNativeTarget = profile.requiredNativeTarget; result.NativeRequirementsChecked = false; string root = CheckedPath(sourceRoot); string destination = CheckedPath(freshPrivateDestination); result.OutputRoot = destination;
                RejectInstalled(root); RejectInstalled(destination);
                if (!profile.privateLicensedSource && IsProtectedRenderingPackage(PackageIdentityFromProfile(profile))) throw new InvalidOperationException("Rendering packages must remain official Unity packages. Private rendering preparation is prohibited.");
                if (destination.Equals(ownPackage, StringComparison.OrdinalIgnoreCase) || destination.StartsWith(ownPackage.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Prepared vendor source must remain outside the Compatibility package/repository.");
                if (destination.Equals(root, StringComparison.OrdinalIgnoreCase) || destination.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Output must be a separate fresh private source root, never inside the source.");
                if (Directory.Exists(destination) || File.Exists(destination)) throw new IOException("Fresh destination required; existing bytes were preserved: " + destination);
                string manifestPath = CheckedPath(destination + ".GeurtsCompatibilityPreparation.json");
                if (File.Exists(manifestPath) || Directory.Exists(manifestPath)) throw new IOException("Existing preparation proof was preserved: " + manifestPath);
                var admission = ValidateSource(profile, root, false, manifestSnapshot);
                if (!admission.Admitted) throw new InvalidDataException(string.Join("\n", admission.Findings));
                var inventory = Inventory(root); var transformed = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
                foreach (var member in inventory) SourcePath(destination, member.path);
                foreach (var file in profile.files)
                {
                    byte[] original = File.ReadAllBytes(SourcePath(root, file.path));
                    string text = Decode(original, out bool bom, out string newline);
                    if (file.path == "package.json" && AdmitPreparedManifest(file, text)) { transformed[file.path] = original; continue; }
                    if (file.path == "package.json")
                    {
                        if (manifestSnapshot != null && Hash(original) == manifestSnapshot.RawHash) text = manifestSnapshot.AuthoredText;
                        if (TryPrepareManifest(file, text, out string manifestOutput))
                        {
                            byte[] manifestBytes = StrictEncoding.GetBytes(manifestOutput.Replace("\n", newline));
                            transformed[file.path] = bom ? new byte[] { 239, 187, 191 }.Concat(manifestBytes).ToArray() : manifestBytes;
                            continue;
                        }
                    }
                    string digest = Hash(StrictEncoding.GetBytes(text)), expected = ExpectedOutputHash(file, digest);
                    if (digest == expected) { transformed[file.path] = original; continue; }
                    string output = Transform(text, file);
                    if (Hash(StrictEncoding.GetBytes(output)) != expected) throw new InvalidDataException("Output hash mismatch: " + file.path);
                    byte[] payload = StrictEncoding.GetBytes(output.Replace("\n", newline));
                    transformed[file.path] = bom ? new byte[] { 239, 187, 191 }.Concat(payload).ToArray() : payload;
                }
                // Every source and destination is admitted before the first write. Originals remain immutable.
                Directory.CreateDirectory(destination);
                foreach (var member in inventory)
                {
                    string source = SourcePath(root, member.path), target = SourcePath(destination, member.path);
                    if (HashFile(source) != member.inputRawHash) throw new IOException("Source changed after review: " + member.path);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)); CheckedPath(target);
                    if (transformed.TryGetValue(member.path, out var bytes))
                    {
                        using (var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(bytes, 0, bytes.Length);
                    }
                    else File.Copy(source, target, false);
                    member.outputRawHash = HashFile(target);
                    if (!transformed.ContainsKey(member.path) && member.outputRawHash != member.inputRawHash) throw new IOException("Copy verification failed: " + member.path);
                }
                if (InventoryFingerprint(Inventory(root)) != admission.SourceFingerprint) throw new IOException("Source membership/bytes changed during preparation; inspect the partial private output.");
                var manifest = new CompatibilityPreparationManifest { profileId = profile.identifier, sourceRoot = root, outputRoot = destination,
                    sourceFingerprint = admission.SourceFingerprint, preparedUtc = DateTime.UtcNow.ToString("O"), privateLicensedSource = profile.privateLicensedSource, nativeRequirementsChecked = false, requiredNativeTarget = profile.requiredNativeTarget ?? "", files = inventory.ToArray() };
                byte[] proof = StrictEncoding.GetBytes(JsonUtility.ToJson(manifest, true));
                using (var stream = new FileStream(manifestPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(proof, 0, proof.Length);
                var verified = ValidateSource(profile, destination, false);
                if (!verified.Admitted || !verified.AlreadyCompatible) throw new InvalidDataException("Prepared output admission failed: " + string.Join("\n", verified.Findings));
                result.Succeeded = true; result.ManifestPath = manifestPath;
                result.Findings = new[] { "Prepared private source only. Original and installed/cache files were not changed.", "Required native target: " + (string.IsNullOrEmpty(profile.requiredNativeTarget) ? "none declared by this profile" : profile.requiredNativeTarget) + "; native requirements were NOT checked by source preparation.", "Import/select this source through its explicit licensed/vendor/UPM owner flow, then run full zero-warning compilation and required checks.", profile.notice };
            }
            catch (Exception error) { result.Findings = new[] { error.GetType().Name + ": " + error.Message, "A fresh private output may be partial. No original source was overwritten; inspect it before an explicit retry to another fresh path." }; }
            return result;
        }

        /// <summary>Reads actual Editor architecture/platform and active target afresh; no setting is changed.</summary>
        public static CompatibilityNativeRequirementReport InspectNativeRequirements(string profileId)
        {
            return ObserveNativeRequirement(Select(profileId));
        }

        /// <summary>Refreshes actual native observations while reusing only this operation's already-resolved profile metadata.</summary>
        private static CompatibilityNativeRequirementReport ObserveNativeRequirement(CompatibilityProfile profile)
        {
            return EvaluateNativeRequirement(profile.requiredNativeTarget, Application.platform, IntPtr.Size == 8, System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(), EditorUserBuildSettings.activeBuildTarget);
        }

        /// <summary>Evaluates a closed reviewed requirement against observations; unknown requirements fail closed.</summary>
        private static CompatibilityNativeRequirementReport EvaluateNativeRequirement(string requirement, RuntimePlatform editorPlatform, bool is64BitEditor, string processArchitecture, BuildTarget buildTarget)
        {
            bool empty = string.IsNullOrEmpty(requirement);
            bool supported = requirement == "windows_x64";
            bool satisfied = empty || supported && editorPlatform == RuntimePlatform.WindowsEditor && is64BitEditor && processArchitecture == "X64" && buildTarget == BuildTarget.StandaloneWindows64;
            return new CompatibilityNativeRequirementReport { Satisfied = satisfied, Requirement = requirement ?? "", EditorPlatform = editorPlatform.ToString(), Is64BitEditor = is64BitEditor, ProcessArchitecture = processArchitecture, ActiveBuildTarget = buildTarget.ToString(),
                Reason = empty ? "No profile-specific native target requirement; source and full compiler/native acceptance remain separate."
                    : !supported ? "Unknown required native target '" + requirement + "'; native admission is blocked."
                    : satisfied ? "Verified current Windows x64 Editor process and StandaloneWindows64 target. This does not certify source, compiler, native Steam activation or game behavior."
                    : "Requires a Windows x64 Editor process and actual active StandaloneWindows64 target. Observed " + editorPlatform + ",64bit=" + is64BitEditor + ",architecture=" + processArchitecture + ",target=" + buildTarget + ". No target or setting was changed." };
        }

        /// <summary>Rechecks actually installed optional package requirements immediately before explicit native profile Apply.</summary>
        private static void EnsureInstalledNativeRequirements()
        {
            var packages = PackageInfo.GetAllRegisteredPackages();
            foreach (var profile in Profiles().Where(item => !string.IsNullOrEmpty(item.optionalInstalledPackageIdentity) && !string.IsNullOrEmpty(item.requiredNativeTarget)))
            {
                if (!packages.Any(item => item.name == profile.optionalInstalledPackageIdentity)) continue;
                var requirement = ObserveNativeRequirement(profile);
                if (!requirement.Satisfied) throw new InvalidOperationException(profile.optionalInstalledPackageIdentity + ": " + requirement.Reason);
            }
        }

        /// <summary>Reports the verified exact-Editor standalone/editor reference profile and visible-warning setting without changes.</summary>
        public static CompatibilityProjectReport InspectStandaloneApiProfile()
        {
            string current = PlayerSettings.GetApiCompatibilityLevel(NamedBuildTarget.Standalone).ToString();
            string editor = PlayerSettings.GetEditorAssembliesCompatibilityLevel().ToString();
            bool supported = Application.unityVersion == "6000.6.3f1" || Application.unityVersion == "6000.6.8f1";
            return new CompatibilityProjectReport { SupportedEditor = supported, CurrentProfile = current, RequiredProfile = ApiCompatibilityLevel.NET_Unity_4_8.ToString(),
                CurrentEditorProfile = editor, RequiredEditorProfile = EditorAssembliesCompatibilityLevel.NET_Unity_4_8.ToString(),
                RequiresChange = PlayerSettings.GetApiCompatibilityLevel(NamedBuildTarget.Standalone) != ApiCompatibilityLevel.NET_Unity_4_8 || PlayerSettings.GetEditorAssembliesCompatibilityLevel() != EditorAssembliesCompatibilityLevel.NET_Unity_4_8,
                SuppressCommonWarnings = PlayerSettings.suppressCommonWarnings,
                Reason = supported ? "Reviewed Unity 6000.6.3f1/6000.6.8f1 reference profile. Both standalone and Editor references must be coherent; source admission is not compilation proof. Verify actual compiler responses and full dependency diagnostics after changes."
                    : "Editor may be eligible for the package, but this exact reference-graph profile is unverified here. No automatic profile migration is permitted." };
        }

        /// <summary>Applies only the explicitly confirmed standalone/editor API profile through native Unity APIs; no unrelated assets or settings are saved.</summary>
        public static CompatibilityProjectReport ApplyStandaloneApiProfile(bool userConfirmed)
        {
            var report = InspectStandaloneApiProfile();
            if (!userConfirmed) { report.Reason = "Canceled: no settings changed."; return report; }
            if (!report.SupportedEditor) throw new InvalidOperationException(report.Reason);
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) throw new InvalidOperationException("Wait until Unity is idle in Edit Mode before applying a profile.");
            EnsureInstalledNativeRequirements();
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Unity_4_8);
            PlayerSettings.SetEditorAssembliesCompatibilityLevel(EditorAssembliesCompatibilityLevel.NET_Unity_4_8);
            return InspectStandaloneApiProfile();
        }

        /// <summary>Explicitly enables compiler warning visibility; it never adds filters or claims compilation succeeded.</summary>
        public static CompatibilityProjectReport ApplyVisibleWarnings(bool userConfirmed)
        {
            if (userConfirmed)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) throw new InvalidOperationException("Wait until Unity is idle in Edit Mode.");
                PlayerSettings.suppressCommonWarnings = false;
            }
            var report = InspectStandaloneApiProfile();
            if (!userConfirmed) report.Reason = "Canceled: warning settings retained.";
            return report;
        }

        /// <summary>Finds one exact package-owned profile, refusing unknown identities.</summary>
        private static CompatibilityProfile Select(string identifier) => Profiles().Single(profile => profile.identifier == identifier);

        /// <summary>Accepts only native Git-package UPM metadata on an otherwise exact reviewed authored manifest; raw bytes remain inventoried.</summary>
        private static bool AdmitInstalledManifest(CompatibilityProfile profile, CompatibilityFileProfile file, string root, string text)
        {
            if (file.preparedManifestCanonicalHashes == null || file.preparedManifestCanonicalHashes.Length == 0) return false;
            var package = PackageInfo.GetAllRegisteredPackages().SingleOrDefault(item => Path.GetFullPath(item.resolvedPath).TrimEnd('\\', '/') == Path.GetFullPath(root).TrimEnd('\\', '/'));
            if (package == null || package.source != UnityEditor.PackageManager.PackageSource.Git || package.version != profile.outputVersion) return false;
            string canonical = CompatibilityManifest.Canonicalize(text);
            var fingerprint = Regex.Match(canonical, ",\"_fingerprint\":\"(?<hash>[0-9a-f]{40})\"}$");
            if (!fingerprint.Success) return false;
            string expectedLeaf = package.name + "@" + fingerprint.Groups["hash"].Value.Substring(0, 12);
            if (!Path.GetFileName(root.TrimEnd('\\', '/')).Equals(expectedLeaf, StringComparison.OrdinalIgnoreCase)) return false;
            string authored = canonical.Substring(0, fingerprint.Index) + "}";
            return file.preparedManifestCanonicalHashes.Contains(Hash(StrictEncoding.GetBytes(authored)));
        }

        /// <summary>Accepts an exact reviewed authored prepared manifest without cache-generated metadata.</summary>
        private static bool AdmitPreparedManifest(CompatibilityFileProfile file, string text)
        {
            return (file.preparedManifestCanonicalHashes ?? Array.Empty<string>()).Contains(Hash(StrictEncoding.GetBytes(CompatibilityManifest.Canonicalize(text))));
        }

        /// <summary>Admits formatting variants only when their complete transformed authored JSON equals an exact reviewed canonical output.</summary>
        private static bool TryPrepareManifest(CompatibilityFileProfile file, string text, out string output)
        {
            output = null;
            if ((file.preparedManifestCanonicalHashes ?? Array.Empty<string>()).Length == 0) return false;
            try { output = Transform(text, file); return AdmitPreparedManifest(file, output); }
            catch (InvalidDataException) { return false; }
        }

        /// <summary>Captures only verified native cache metadata on an otherwise exact reviewed authored manifest.</summary>
        internal static AutomaticManifestSnapshot CaptureAutomaticManifest(CompatibilityProfile profile, PackageInfo package)
        {
            if (package.source != UnityEditor.PackageManager.PackageSource.Registry && package.source != UnityEditor.PackageManager.PackageSource.Git && package.source != UnityEditor.PackageManager.PackageSource.BuiltIn) return null;
            var file = profile.files.SingleOrDefault(item => item.path == "package.json");
            if (file == null || package.version != profile.sourceVersion) return null;
            byte[] raw = File.ReadAllBytes(SourcePath(package.resolvedPath, file.path));
            string text = Decode(raw, out _, out _);
            var fingerprint = Regex.Match(text, ",\\n[ \\t]*\"_fingerprint\":\\s*\"(?<hash>[a-f0-9]{40})\"(?=\\s*}\\s*$)");
            if (!fingerprint.Success || Path.GetFileName(package.resolvedPath.TrimEnd('\\', '/')) != package.name + "@" + fingerprint.Groups["hash"].Value.Substring(0, 12)) return null;
            string authored = text.Remove(fingerprint.Index, fingerprint.Length);
            if (!TryPrepareManifest(file, authored, out _)) return null;
            return new AutomaticManifestSnapshot { RawHash = Hash(raw), AuthoredText = authored };
        }

        /// <summary>Protects Unity's rendering package family from private replacement or source transforms.</summary>
        internal static bool IsProtectedRenderingPackage(string identity) => identity == "com.unity.render-pipelines.core" || identity == "com.unity.render-pipelines.universal" || identity == "com.unity.shadergraph";

        /// <summary>Recognizes native built-in or official Unity-registry rendering distributions, excluding private replacements.</summary>
        internal static bool IsOfficialRenderingPackage(PackageInfo package) => package.source == UnityEditor.PackageManager.PackageSource.BuiltIn || package.source == UnityEditor.PackageManager.PackageSource.Registry && package.registry != null && (package.registry.url ?? "").TrimEnd('/') == "https://packages.unity.com";

        /// <summary>Reads only the exact package identity declared by a reviewed profile.</summary>
        internal static string PackageIdentityFromProfile(CompatibilityProfile profile)
        {
            if (!string.IsNullOrEmpty(profile.optionalInstalledPackageIdentity)) return profile.optionalInstalledPackageIdentity;
            var marker = Regex.Match(profile.versionMarkerContains ?? "", "\"name\":\\s*\"(?<identity>[^\"]+)\"");
            return marker.Success ? marker.Groups["identity"].Value : "";
        }

        /// <summary>Resolves one admitted input to its exact metadata-preserving output, including already-prepared bytes.</summary>
        private static string ExpectedOutputHash(CompatibilityFileProfile file, string input)
        {
            if (input == file.outputNormalizedHash) return input;
            foreach (var variant in file.additionalHashVariants ?? Array.Empty<CompatibilityHashVariant>())
                if (input == variant.outputNormalizedHash) return input;
            if ((file.inputNormalizedHashes ?? Array.Empty<string>()).Contains(input)) return file.outputNormalizedHash;
            foreach (var variant in file.additionalHashVariants ?? Array.Empty<CompatibilityHashVariant>())
                if (input == variant.inputNormalizedHash) return variant.outputNormalizedHash;
            throw new InvalidDataException("Unknown source hash; preserved: " + file.path + " (" + input + ")");
        }

        /// <summary>Applies reviewed public-API transforms in their declared order.</summary>
        private static string Transform(string text, CompatibilityFileProfile file)
        {
            if (file.operations == null) throw new InvalidDataException("Missing operations: " + file.path);
            foreach (var operation in file.operations) text = CompatibilityTransforms.Apply(text, operation);
            return text;
        }

        /// <summary>Checks an owning version/identity marker before any source enumeration.</summary>
        private static void CheckVersionMarker(CompatibilityProfile profile, string root)
        {
            string text = File.ReadAllText(SourcePath(root, profile.versionMarker), StrictEncoding).Replace("\r\n", "\n").Replace("\r", "\n");
            bool valid = profile.privateLicensedSource ? text.Split('\n')[0].TrimStart('\uFEFF').Trim() == profile.versionMarkerContains : text.Contains(profile.versionMarkerContains);
            if (!valid) throw new InvalidDataException("Source version/identity marker does not match profile " + profile.identifier + ".");
        }

        /// <summary>Decodes strict UTF-8 and normalizes only BOM/newlines, retaining the original output convention.</summary>
        private static string Decode(byte[] bytes, out bool bom, out string newline)
        {
            bom = bytes.Length >= 3 && bytes[0] == 239 && bytes[1] == 187 && bytes[2] == 191;
            string text = StrictEncoding.GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));
            string withoutPairs = text.Replace("\r\n", "");
            int styles = (text.Contains("\r\n") ? 1 : 0) + (withoutPairs.Contains("\n") ? 1 : 0) + (withoutPairs.Contains("\r") ? 1 : 0);
            if (styles > 1) throw new InvalidDataException("Mixed newline styles cannot be rewritten safely; original bytes were retained.");
            newline = text.Contains("\r\n") ? "\r\n" : text.Contains("\r") ? "\r" : "\n";
            return text.Replace("\r\n", "\n").Replace("\r", "\n");
        }

        /// <summary>Hashes one raw file without loading large unmodified vendor assets into memory.</summary>
        private static string HashFile(string path) { using (var stream = File.OpenRead(path)) using (var algorithm = SHA256.Create()) return Hex(algorithm.ComputeHash(stream)); }

        /// <summary>Hashes admitted normalized bytes or a stable inventory string.</summary>
        private static string Hash(byte[] bytes) { using (var algorithm = SHA256.Create()) return Hex(algorithm.ComputeHash(bytes)); }

        /// <summary>Formats a digest without changing source file bytes.</summary>
        private static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();

        /// <summary>Rejects links and overlong complete paths before accepting any filesystem participant.</summary>
        private static string CheckedPath(string value)
        {
            string path = Path.GetFullPath(value);
            if (path.Length > 259) throw new IOException("Path exceeds 259 characters (" + path.Length + "): " + path);
            for (string current = path; current != null; current = Path.GetDirectoryName(current))
                try { if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new IOException("Linked path preserved: " + current); }
                catch (FileNotFoundException) { } catch (DirectoryNotFoundException) { }
            return path;
        }

        /// <summary>Resolves a strict relative profile/member path below one admitted root.</summary>
        private static string SourcePath(string root, string relative)
        {
            if (string.IsNullOrWhiteSpace(relative) || relative.Contains("\\") || relative.Split('/').Any(part => part == "." || part == ".." || part == "") || Path.IsPathRooted(relative) || relative.Contains(":")) throw new InvalidDataException("Unsafe profile member: " + relative);
            foreach (string part in relative.Split('/'))
                if (part.TrimEnd(' ', '.') != part || part.IndexOfAny(new[] { '<', '>', '"', '|', '?', '*' }) >= 0 || part.Any(character => character < 32) || Regex.IsMatch(part.Split('.')[0], @"^(?:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])$", RegexOptions.IgnoreCase)) throw new InvalidDataException("Unsafe Windows alias/member: " + relative);
            string path = CheckedPath(Path.Combine(root, relative));
            if (!path.StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Member escaped source root.");
            return path;
        }

        /// <summary>Refuses preparation from or into installed/imported/cache scopes; read-only Validate remains available there.</summary>
        private static void RejectInstalled(string root)
        {
            string[] parts = root.Replace('\\', '/').Split('/');
            if (parts.Any(part => part.Equals("Assets", StringComparison.OrdinalIgnoreCase) || part.Equals("PackageCache", StringComparison.OrdinalIgnoreCase) || part.Equals("Library", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Prepare requires a private source export, not an installed Assets/Library/PackageCache scope: " + root);
        }

        /// <summary>Inventories a contained source tree while excluding only repository metadata.</summary>
        private static List<CompatibilityPreparedFile> Inventory(string root)
        {
            var result = new List<CompatibilityPreparedFile>();
            var pending = new Stack<string>(); pending.Push(root);
            while (pending.Count != 0)
            {
                string directory = CheckedPath(pending.Pop());
                foreach (string child in Directory.GetFileSystemEntries(directory))
                {
                    if (Path.GetFileName(child) == ".git") continue;
                    CheckedPath(child);
                    if (Directory.Exists(child)) pending.Push(child);
                    else result.Add(new CompatibilityPreparedFile { path = child.Substring(root.TrimEnd(Path.DirectorySeparatorChar).Length + 1).Replace('\\', '/'), inputRawHash = HashFile(child) });
                }
            }
            result.Sort((first, second) => StringComparer.Ordinal.Compare(first.path, second.path));
            return result;
        }

        /// <summary>Binds exact ordered source membership/raw bytes without machine-specific absolute roots.</summary>
        private static string InventoryFingerprint(IEnumerable<CompatibilityPreparedFile> files) => Hash(StrictEncoding.GetBytes(string.Join("\n", files.Select(file => file.path + "\0" + file.inputRawHash))));
    }
}
