// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        public const string PackageVersion = "0.6.10";
        private static readonly string[] ReviewedEditorVersions =
        {
            "6000.6.3f1",
            "6000.6.8f1",
            "6000.6.10f1"
        };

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
                    var candidates = group.Where(item => MatchesSourceVersion(item, package.version) || package.version == item.outputVersion).ToArray();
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
                    foreach (string source in assembly.sourceFiles) AddQuantumRoot(roots, source);
                if (roots.Count != 1) { admitted = false; findings.Add("Quantum Console: expected one native compiler-discovered licensed root, found " + roots.Count + ". Use explicit source Validate; no source is downloaded or guessed."); }
                else
                {
                    var source = Validate("qc_2_6_7_unity66", roots.Single()); admitted &= source.Admitted && source.AlreadyCompatible;
                    findings.Add("Quantum Console: " + string.Join(" ", source.Findings)); fingerprints.Add("qc:" + source.SourceFingerprint);
                }
            }
            catch (Exception error) { admitted = false; findings.Add(error.GetType().Name + ": " + error.Message); }
            findings.Add("Installed prerequisite admission is scoped to declared profiles. All actual project/compiler/shader inputs still require unsuppressed zero-warning qualification; no whole-project compatibility claim.");
            return new CompatibilityValidationReport { ProfileId = "installed_prerequisites", Admitted = admitted, AlreadyCompatible = admitted, Findings = findings.ToArray(), SourceFingerprint = string.Join("\n", fingerprints), NativeRequirementsChecked = true };
        }

        /// <summary>Resolves only potential Quantum Console scripts, then requires the exact known source layout.</summary>
        /// <param name="roots">The deduplicated roots collected during this operation.</param>
        /// <param name="source">A compiler- or asset-indexed native source path.</param>
        internal static void AddQuantumRoot(HashSet<string> roots, string source)
        {
            // A Windows short name may expand to the reviewed filename during full path resolution.
            if (string.IsNullOrEmpty(source) ||
                (source.IndexOf("QuantumConsole.cs", StringComparison.OrdinalIgnoreCase) < 0 && source.IndexOf('~') < 0))
                return;

            const string suffix = "/Source/Scripts/QuantumConsole.cs";
            string absolute = Path.GetFullPath(source).Replace('\\', '/');
            if (absolute.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                roots.Add(absolute.Substring(0, absolute.Length - suffix.Length));
        }

        /// <summary>Checks declared identity/version and bounded patch contexts; it does not certify compilation or licensing.</summary>
        public static CompatibilityValidationReport Validate(string profileId, string sourceRoot)
        {
            try { return ValidateSource(Select(profileId), sourceRoot); }
            catch (Exception error) { return new CompatibilityValidationReport { ProfileId = profileId, Findings = new[] { error.GetType().Name + ": " + error.Message } }; }
        }

        /// <summary>Reuses one operation's resolved profile snapshot without repeatedly parsing the full catalogue on the Editor thread.</summary>
        /// <param name="profile">The exact profile selected from the operation's validated catalogue.</param>
        /// <param name="sourceRoot">The source folder to admit and inspect.</param>
        /// <param name="nativeManifest">Whether the caller can consult registered Unity packages on the Editor thread.</param>
        /// <param name="manifestSnapshot">Optional authored manifest metadata captured before background preparation.</param>
        /// <returns>The bounded source-admission result.</returns>
        internal static CompatibilityValidationReport ValidateSource(CompatibilityProfile profile, string sourceRoot, bool nativeManifest = true, AutomaticManifestSnapshot manifestSnapshot = null)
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
                    string text = Decode(original, out _, out _);
                    if (file.path == "package.json")
                    {
                        if (manifestSnapshot != null && text == manifestSnapshot.RawText) text = manifestSnapshot.AuthoredText;
                        if (AdmitPreparedManifest(file, text) || nativeManifest && AdmitInstalledManifest(profile, file, root, text)) continue;
                        if (TryPrepareManifest(file, text, out _)) { complete = false; continue; }
                    }
                    string output = Transform(text, file);
                    if (output == text) continue;
                    complete = false;
                }
                var inventory = Inventory(root);
                report.Admitted = true; report.AlreadyCompatible = complete; report.SourceFingerprint = InventoryStamp(inventory);
                report.Findings = new[] { "Source admission only: " + profile.files.Length + " exact profile files plus version marker; other members are inventoried/preserved, not certified.", profile.notice, "Source-only admission. Required native target: " + (string.IsNullOrEmpty(profile.requiredNativeTarget) ? "none declared by this profile" : profile.requiredNativeTarget) + "; native requirements are NOT checked by Validate/Prepare.", "Unity compilation, native behavior and all dependency warnings remain Not checked." };
            }
            catch (Exception error) { report.Findings = new[] { error.GetType().Name + ": " + error.Message }; }
            return report;
        }

        /// <summary>Copies into a fresh private source root, transforms only admitted files and records complete file membership, length and modification times.</summary>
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
                        if (manifestSnapshot != null && text == manifestSnapshot.RawText) text = manifestSnapshot.AuthoredText;
                        if (TryPrepareManifest(file, text, out string manifestOutput))
                        {
                            byte[] manifestBytes = StrictEncoding.GetBytes(manifestOutput.Replace("\n", newline));
                            transformed[file.path] = bom ? new byte[] { 239, 187, 191 }.Concat(manifestBytes).ToArray() : manifestBytes;
                            continue;
                        }
                    }
                    string output = Transform(text, file);
                    if (output == text) { transformed[file.path] = original; continue; }
                    byte[] payload = StrictEncoding.GetBytes(output.Replace("\n", newline));
                    transformed[file.path] = bom ? new byte[] { 239, 187, 191 }.Concat(payload).ToArray() : payload;
                }
                // Every source and destination is admitted before the first write. Originals remain immutable.
                Directory.CreateDirectory(destination);
                foreach (var member in inventory)
                {
                    string source = SourcePath(root, member.path), target = SourcePath(destination, member.path);
                    if (FileStamp(source) != member.inputStamp) throw new IOException("Source changed after review: " + member.path);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)); CheckedPath(target);
                    if (transformed.TryGetValue(member.path, out var bytes))
                    {
                        using (var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(bytes, 0, bytes.Length);
                    }
                    else File.Copy(source, target, false);
                    member.outputStamp = FileStamp(target);
                    if (!transformed.ContainsKey(member.path) && member.outputStamp != member.inputStamp) throw new IOException("Copy verification failed: " + member.path);
                }
                if (InventoryStamp(Inventory(root)) != admission.SourceFingerprint) throw new IOException("Source membership or file observations changed during preparation; inspect the partial private output.");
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
        /// <param name="profile">The exact profile selected for the current operation.</param>
        /// <returns>The current platform, architecture and build-target observation.</returns>
        internal static CompatibilityNativeRequirementReport ObserveNativeRequirement(CompatibilityProfile profile)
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
            var current = PlayerSettings.GetApiCompatibilityLevel(NamedBuildTarget.Standalone);
            var editor = PlayerSettings.GetEditorAssembliesCompatibilityLevel();
            string editorVersion = Application.unityVersion;
            bool supported = ReviewedEditorVersions.Contains(editorVersion, StringComparer.Ordinal);
            return new CompatibilityProjectReport { SupportedEditor = supported, CurrentProfile = current.ToString(), RequiredProfile = ApiCompatibilityLevel.NET_Unity_4_8.ToString(),
                CurrentEditorProfile = editor.ToString(), RequiredEditorProfile = EditorAssembliesCompatibilityLevel.NET_Unity_4_8.ToString(),
                RequiresChange = current != ApiCompatibilityLevel.NET_Unity_4_8 || editor != EditorAssembliesCompatibilityLevel.NET_Unity_4_8,
                SuppressCommonWarnings = PlayerSettings.suppressCommonWarnings,
                Reason = supported
                    ? $"Reviewed Unity {editorVersion} reference profile. Verify the Standalone and Editor reference assemblies and compiler diagnostics after changes."
                    : $"Automatic repairs are not reviewed for Unity {editorVersion}. Reviewed Editors: {string.Join(", ", ReviewedEditorVersions)}. Existing sources and settings retained." };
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

        /// <summary>Checks registered package identity/version; native UPM fingerprint metadata is informational only.</summary>
        private static bool AdmitInstalledManifest(CompatibilityProfile profile, CompatibilityFileProfile file, string root, string text)
        {
            var package = PackageInfo.GetAllRegisteredPackages().SingleOrDefault(item => Path.GetFullPath(item.resolvedPath).TrimEnd('\\', '/') == Path.GetFullPath(root).TrimEnd('\\', '/'));
            return package != null && package.name == PackageIdentityFromProfile(profile) && package.version == profile.outputVersion && AdmitPreparedManifest(file, text);
        }

        /// <summary>Extracts one manifest string used by the declared package identity/version context.</summary>
        private static string ManifestValue(string text, string key) => Regex.Match(text, "\"" + Regex.Escape(key) + "\"[ \t\r\n]*:[ \t\r\n]*\"(?<value>[^\"]*)\"").Groups["value"].Value;

        /// <summary>Recognizes the declared prepared package name/version without a checksum.</summary>
        private static bool AdmitPreparedManifest(CompatibilityFileProfile file, string text)
        {
            var declaration = file.operations?.FirstOrDefault(operation => operation.kind == "replace" && ManifestValue(operation.after ?? "", "version").Length > 0);
            if (declaration == null) return false;
            return (ManifestValue(declaration.after, "name").Length == 0 || ManifestValue(text, "name") == ManifestValue(declaration.after, "name")) && ManifestValue(text, "version") == ManifestValue(declaration.after, "version");
        }

        /// <summary>Changes only the declared package version, retaining all other authored metadata.</summary>
        private static bool TryPrepareManifest(CompatibilityFileProfile file, string text, out string output)
        {
            output = text;
            if (AdmitPreparedManifest(file, text)) return true;
            string currentVersion = ManifestValue(text, "version");
            if (currentVersion.Length == 0) return false;

            var declaration = file.operations?.SingleOrDefault(operation =>
                operation.kind == "replace" && ManifestValue(operation.before ?? "", "version") == currentVersion);
            if (declaration == null || (ManifestValue(declaration.before, "name").Length > 0 && ManifestValue(text, "name") != ManifestValue(declaration.before, "name"))) return false;
            string replacement = ManifestValue(declaration.after, "version");
            output = Regex.Replace(text, "(\"version\"[ \t\r\n]*:[ \t\r\n]*\")[^\"]*(\")", match => match.Groups[1].Value + replacement + match.Groups[2].Value, RegexOptions.CultureInvariant);
            return true;
        }

        /// <summary>Captures native metadata for a selected package without validating a content digest or cache-leaf hash.</summary>
        internal static AutomaticManifestSnapshot CaptureAutomaticManifest(CompatibilityProfile profile, PackageInfo package)
        {
            var file = profile.files.SingleOrDefault(item => item.path == "package.json");
            if (file == null || !MatchesSourceVersion(profile, package.version) || package.name != PackageIdentityFromProfile(profile)) return null;
            string text = Decode(File.ReadAllBytes(SourcePath(package.resolvedPath, file.path)), out _, out _);
            string authored = Regex.Replace(text, ",[ \t\r\n]*\"_fingerprint\"[ \t\r\n]*:[ \t\r\n]*\"[^\"]*\"(?=[ \t\r\n]*}[ \t\r\n]*$)", "");
            return TryPrepareManifest(file, authored, out _) ? new AutomaticManifestSnapshot { RawText = text, AuthoredText = authored } : null;
        }

        /// <summary>Accepts the exact upstream source or the declared previous prepared release.</summary>
        internal static bool MatchesSourceVersion(CompatibilityProfile profile, string version) =>
            !string.IsNullOrEmpty(version) && (version == profile.sourceVersion || version == profile.priorPreparedVersion);

        /// <summary>Reads only the exact package identity declared by a reviewed profile.</summary>
        internal static string PackageIdentityFromProfile(CompatibilityProfile profile)
        {
            if (!string.IsNullOrEmpty(profile.optionalInstalledPackageIdentity)) return profile.optionalInstalledPackageIdentity;
            var marker = Regex.Match(profile.versionMarkerContains ?? "", "\"name\":\\s*\"(?<identity>[^\"]+)\"");
            return marker.Success ? marker.Groups["identity"].Value : "";
        }

        /// <summary>Applies reviewed public-API transforms in their declared order.</summary>
        private static string Transform(string text, CompatibilityFileProfile file)
        {
            if (file.operations == null) throw new InvalidDataException("Missing operations: " + file.path);
            // Unwind known replacement stages only in memory so later patches may refine an earlier output.
            // Replay verifies the complete declared sequence without digest admission or duplicate insertions.
            for (int index = file.operations.Length - 1; index >= 0; index--)
            {
                var stage = file.operations[index];
                if (stage.kind == "replace" && !string.IsNullOrEmpty(stage.after) && CompatibilityTransforms.IsApplied(text, stage))
                    text = text.Replace(stage.after, stage.before);
            }
            foreach (var operation in file.operations) if (!CompatibilityTransforms.IsApplied(text, operation)) text = CompatibilityTransforms.Apply(text, operation);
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

        /// <summary>Observes file length and modification time for ordinary concurrent-edit detection; no content is hashed.</summary>
        private static string FileStamp(string path) { var file = new FileInfo(path); return file.Length + ":" + file.LastWriteTimeUtc.Ticks; }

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
                    else result.Add(new CompatibilityPreparedFile { path = child.Substring(root.TrimEnd(Path.DirectorySeparatorChar).Length + 1).Replace('\\', '/'), inputStamp = FileStamp(child) });
                }
            }
            result.Sort((first, second) => StringComparer.Ordinal.Compare(first.path, second.path));
            return result;
        }

        /// <summary>Binds exact ordered source membership/raw bytes without machine-specific absolute roots.</summary>
        private static string InventoryStamp(IEnumerable<CompatibilityPreparedFile> files) => string.Join("\n", files.Select(file => file.path + "\0" + file.inputStamp));
    }
}
