// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Geurts.GameForge.Compatibility.Editor.Tests")]

namespace Geurts.GameForge.Compatibility.Editor
{
    /// <summary>Filesystem-only preparation of exact reviewed installed sources into retained private copies.</summary>
    public static partial class CompatibilityPreflight
    {
        /// <summary>Checks the final project-relative package destination and its existing ancestors before adoption.</summary>
        internal static string AutomaticPackageDestination(string projectRoot, string leaf)
        {
            if (leaf == null || leaf.Length != 12 || leaf.Any(character => !(character >= '0' && character <= '9' || character >= 'a' && character <= 'f'))) throw new InvalidDataException("Invalid automatic package directory identity.");
            return CheckedPath(Path.Combine(projectRoot, "Packages", "GeurtsCompatibility", leaf));
        }
        /// <summary>Recovers interrupted read-only checks without granting another write/adoption attempt.</summary>
        internal static AutomaticSourceResult RecheckAutomaticSource(CompatibilityProfile profile, string root, AutomaticManifestSnapshot manifest, string priorOutcome)
        {
            var report = ValidateSource(profile, root, false, manifest);
            const string suffix = " Source still needs review; use Retry after resolving the cause.";
            string outcome = priorOutcome.EndsWith(suffix, StringComparison.Ordinal) ? priorOutcome : priorOutcome + suffix;
            return new AutomaticSourceResult { Profile = profile, InstalledRoot = root, AlreadyCompatible = report.Admitted && report.AlreadyCompatible,
                Fingerprint = report.SourceFingerprint, PreviousOutcome = true, Error = report.Admitted && report.AlreadyCompatible ? null : outcome };
        }

        /// <summary>Binds automatic retry suppression to current reviewed member file observations, so source changes permit a fresh check.</summary>
        internal static string AutomaticSourceKey(CompatibilityProfile profile, string root)
        {
            string members = string.Join("\n", profile.files.Select(file => file.path + "|" + FileStamp(SourcePath(root, file.path))));
            return PackageVersion + "|" + profile.identifier + "|" + root + "|" + members;
        }

        /// <summary>Admits and prepares one captured installed source; never writes to that source or a Unity cache.</summary>
        internal static AutomaticSourceResult PrepareAutomaticSource(CompatibilityProfile profile, string installedRoot, string privateParent, string ownPackage, AutomaticManifestSnapshot manifestSnapshot = null, string projectRoot = null)
        {
            var result = new AutomaticSourceResult { Profile = profile, InstalledRoot = installedRoot };
            try
            {
                string root = CheckedPath(installedRoot);
                var admission = ValidateSource(profile, root, false, manifestSnapshot);
                if (!admission.Admitted) throw new InvalidDataException(string.Join(" ", admission.Findings));
                result.Fingerprint = admission.SourceFingerprint;
                if (admission.AlreadyCompatible) { result.AlreadyCompatible = true; return result; }
                string workspace = CheckedPath(Path.Combine(privateParent, Guid.NewGuid().ToString("N").Substring(0, 12)));
                string exported = CheckedPath(Path.Combine(workspace, "original"));
                string prepared = CheckedPath(Path.Combine(workspace, "prepared"));
                RejectInstalled(workspace);
                var inventory = Inventory(root);
                foreach (var member in inventory) SourcePath(exported, member.path);
                Directory.CreateDirectory(exported);
                foreach (var member in inventory)
                {
                    string source = SourcePath(root, member.path), destination = SourcePath(exported, member.path);
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    File.Copy(source, destination, false);
                    if (FileStamp(destination) != member.inputStamp) throw new IOException("Source changed during export: " + member.path);
                }
                if (InventoryStamp(Inventory(root)) != result.Fingerprint) throw new IOException("Source changed during export; installed bytes were preserved.");
                var preparation = PrepareProfile(profile, exported, prepared, ownPackage, manifestSnapshot);
                if (!preparation.Succeeded) throw new InvalidDataException(string.Join(" ", preparation.Findings));
                result.PreparedRoot = prepared;
                result.OriginalRoot = exported;
                result.ManifestPath = preparation.ManifestPath;
                var preparedInventory = Inventory(prepared); result.PreparedFingerprint = InventoryStamp(preparedInventory);
                if (!profile.privateLicensedSource && !string.IsNullOrEmpty(projectRoot))
                {
                    result.StagedRoot = CheckedPath(Path.Combine(projectRoot, "Temp", "GeurtsCompatibility", Guid.NewGuid().ToString("N").Substring(0, 12)));
                    string destinationRoot = AutomaticPackageDestination(projectRoot, Path.GetFileName(result.StagedRoot));
                    foreach (var member in preparedInventory)
                    {
                        SourcePath(destinationRoot, member.path);
                        string destination = SourcePath(result.StagedRoot, member.path); Directory.CreateDirectory(Path.GetDirectoryName(destination)); File.Copy(SourcePath(prepared, member.path), destination, false);
                    }
                    if (InventoryStamp(Inventory(result.StagedRoot)) != InventoryStamp(preparedInventory)) throw new IOException("Staged package copy differs from the reviewed private output.");
                }
                if (InventoryStamp(Inventory(root)) != result.Fingerprint) throw new IOException("Source changed during preparation/staging; installed bytes were preserved.");
            }
            catch (Exception error) { result.Error = error.GetType().Name + ": " + error.Message; }
            return result;
        }

        /// <summary>Checks all reviewed members immediately before adoption using file membership and observations.</summary>
        internal static void CheckAutomaticSourceUnchanged(AutomaticSourceResult result)
        {
            foreach (var file in result.Profile.files)
                if (FileStamp(SourcePath(result.InstalledRoot, file.path)) != FileStamp(SourcePath(result.OriginalRoot, file.path)))
                    throw new IOException("Source changed before adoption: " + file.path + ". Original project bytes retained.");
            var prepared = ValidateSource(result.Profile, result.StagedRoot ?? result.PreparedRoot, false);
            if (!prepared.Admitted || !prepared.AlreadyCompatible || prepared.SourceFingerprint != result.PreparedFingerprint) throw new IOException("Prepared source changed before adoption.");
        }

        /// <summary>Replaces only reviewed licensed C# members while retaining originals and all existing Unity metadata.</summary>
        internal static void ApplyAutomaticAssetRepair(AutomaticSourceResult result, string assetsRoot)
        {
            string root = CheckedPath(result.InstalledRoot);
            string assets = CheckedPath(assetsRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!root.StartsWith(assets, StringComparison.OrdinalIgnoreCase) || !result.Profile.privateLicensedSource) throw new InvalidOperationException("Licensed automatic repair requires a discovered source below this project's Assets.");
            CheckAutomaticSourceUnchanged(result);
            var replacements = new List<(string Target, string Prepared, string LocalBackup)>();
            try
            {
                foreach (var file in result.Profile.files)
                {
                    string target = SourcePath(root, file.path), prepared = SourcePath(result.PreparedRoot, file.path);
                    if (FileStamp(target) == FileStamp(prepared)) continue;
                    if (!file.path.EndsWith(".cs", StringComparison.Ordinal)) throw new InvalidOperationException("Automatic licensed writes are restricted to reviewed C# files.");
                    string backup = SourcePath(result.OriginalRoot, file.path);
                    if (FileStamp(target) != FileStamp(backup)) throw new IOException("Source changed before replacement: " + file.path);
                    string staging = target + "." + Guid.NewGuid().ToString("N");
                    string temporary = CheckedPath(staging + ".tmp");
                    string localBackup = CheckedPath(staging + ".bak");
                    string displaced = CheckedPath(Path.Combine(result.OriginalRoot, "displaced", file.path));
                    Directory.CreateDirectory(Path.GetDirectoryName(displaced));
                    try
                    {
                        File.Copy(prepared, temporary, false);
                        replacements.Add((target, prepared, localBackup));
                        // Windows requires the replacement, target and rollback copy on the same volume.
                        File.Replace(temporary, target, localBackup);
                        File.Copy(localBackup, displaced, false);
                        if (FileStamp(displaced) != FileStamp(backup)) throw new IOException("Concurrent edit retained in private displaced backup: " + file.path);
                    }
                    finally { if (File.Exists(temporary)) File.Delete(temporary); }
                }
            }
            catch (Exception adoptionError)
            {
                var rollbackErrors = new List<Exception>();
                foreach (var item in replacements.AsEnumerable().Reverse())
                {
                    if (!File.Exists(item.LocalBackup)) continue;
                    try
                    {
                        if (!File.Exists(item.Target)) File.Move(item.LocalBackup, item.Target);
                        else if (FileStamp(item.Target) == FileStamp(item.Prepared)) File.Replace(item.LocalBackup, item.Target, null);
                    }
                    catch (Exception rollbackError)
                    {
                        rollbackErrors.Add(new IOException("Original retained beside the source: " + item.LocalBackup, rollbackError));
                    }
                }
                if (rollbackErrors.Count > 0)
                    throw new AggregateException("Licensed source adoption and rollback encountered errors.", new[] { adoptionError }.Concat(rollbackErrors));
                throw;
            }
            foreach (var item in replacements) File.Delete(item.LocalBackup);
        }
    }

    /// <summary>Captured private preparation result; contains no Unity objects and no license credentials.</summary>
    internal sealed class AutomaticSourceResult
    {
        internal CompatibilityProfile Profile;
        internal string InstalledRoot;
        internal string Fingerprint;
        internal string PreparedRoot;
        internal string OriginalRoot;
        internal string ManifestPath;
        internal string StagedRoot;
        internal string PreparedFingerprint;
        internal string Error;
        internal bool AlreadyCompatible;
        internal bool PreviousOutcome;
    }

    /// <summary>Native-thread admission of one exact raw cache manifest and its metadata-free reviewed authored content.</summary>
    internal sealed class AutomaticManifestSnapshot
    {
        internal string RawText;
        internal string AuthoredText;
    }
}
