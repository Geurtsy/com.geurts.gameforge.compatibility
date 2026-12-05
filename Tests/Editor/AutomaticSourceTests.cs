// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UnityEngine.UIElements;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Compatibility.Editor.Tests
{
    /// <summary>Native filesystem regression tests for automatic preparation, byte preservation and safe adoption.</summary>
    public sealed class AutomaticSourceTests
    {
        private string _root;
        private string _source;
        private string _output;
        private CompatibilityProfile _profile;
        private const string Before = "// BEFORE\n";
        private const string After = "// AFTER\n";

        /// <summary>Creates a private synthetic licensed source, with metadata and an unrelated binary asset.</summary>
        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "GFAT_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            _source = Path.Combine(_root, "Assets", "Vendor"); _output = Path.Combine(_root, "private"); Directory.CreateDirectory(_source);
            File.WriteAllText(Path.Combine(_source, "Version.txt"), "Vtest\n");
            File.WriteAllText(Path.Combine(_source, "Reviewed.cs"), Before);
            File.WriteAllText(Path.Combine(_source, "Reviewed.cs.meta"), "guid: 0123456789abcdef0123456789abcdef\n");
            File.WriteAllBytes(Path.Combine(_source, "Unrelated.bin"), new byte[] { 0, 255, 128, 3 });
            _profile = new CompatibilityProfile { identifier = "synthetic_exact", privateLicensedSource = true, versionMarker = "Version.txt", versionMarkerContains = "Vtest", files = new[] { new CompatibilityFileProfile { path = "Reviewed.cs", inputNormalizedHashes = new[] { "ignored legacy digest" }, outputNormalizedHash = "ignored legacy digest", operations = new[] { new CompatibilityOperation { kind = "replace", before = "BEFORE", after = "AFTER", expectedMatches = 1 } } } } };
        }

        /// <summary>Deletes only the explicitly created synthetic test root.</summary>
        [TearDown]
        public void TearDown()
        {
            string temporary = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string target = Path.GetFullPath(_root);
            if (!target.StartsWith(temporary, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(target).StartsWith("GFAT_", StringComparison.Ordinal)) throw new InvalidOperationException("Test cleanup escaped its named temporary scope.");
            if (Directory.Exists(target)) Directory.Delete(target, true);
        }

        /// <summary>Preserves normalized roots and duplicate detection while skipping unrelated or unknown layouts.</summary>
        [Test]
        public void QuantumRootScreeningPreservesExactLayoutAndDuplicateRoots()
        {
            var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CompatibilityPreflight.AddQuantumRoot(roots, Path.Combine(_source, "Source", "Scripts", "Other.cs"));
            CompatibilityPreflight.AddQuantumRoot(roots, Path.Combine(_source, "Unknown", "Scripts", "QuantumConsole.cs"));
            CompatibilityPreflight.AddQuantumRoot(roots, Path.Combine(_source, "Source", "Scripts", "QuantumConsole.cs.meta"));
            Assert.That(roots, Is.Empty);

            CompatibilityPreflight.AddQuantumRoot(roots, Path.Combine(_source, "Source", "Scripts", "Intermediate", "..", "quantumconsole.CS"));
            CompatibilityPreflight.AddQuantumRoot(roots, Path.Combine(_source.Replace('\\', '/'), "Source", "Scripts", "QuantumConsole.cs"));
            Assert.That(roots, Is.EquivalentTo(new[] { Path.GetFullPath(_source).Replace('\\', '/') }));

            string other = Path.Combine(_root, "Assets", "SecondVendor");
            CompatibilityPreflight.AddQuantumRoot(roots, Path.Combine(other, "Source", "Scripts", "QuantumConsole.cs"));
            Assert.That(roots.Count, Is.EqualTo(2));
        }

        /// <summary>Runs real automatic preparation against the captured synthetic profile.</summary>
        private AutomaticSourceResult Prepare() => CompatibilityPreflight.PrepareAutomaticSource(_profile, _source, _output, Path.Combine(_root, "core"));

        /// <summary>Hashes normalized synthetic profile text.</summary>
        private static string Digest(string value) { using (var algorithm = SHA256.Create()) return BitConverter.ToString(algorithm.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }

        /// <summary>Checks that cache-like installed roots remain byte-for-byte unchanged during export/preparation.</summary>
        [Test]
        public void PreparationPreservesInstalledSourcesAndUnrelatedBinary()
        {
            var result = Prepare(); Assert.That(result.Error, Is.Null); Assert.That(result.ManifestPath, Does.EndWith(".GeurtsCompatibilityPreparation.json"));
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Is.EqualTo(Before));
            Assert.That(File.ReadAllText(Path.Combine(result.PreparedRoot, "Reviewed.cs")), Is.EqualTo(After));
            Assert.That(File.ReadAllBytes(Path.Combine(result.PreparedRoot, "Unrelated.bin")), Is.EqualTo(new byte[] { 0, 255, 128, 3 }));
        }

        /// <summary>Refuses edited vendor input before any private workspace is created.</summary>
        [Test]
        public void MissingPatchContextCreatesNoPreparedCopyAndPreservesUserEdit()
        {
            File.WriteAllText(Path.Combine(_source, "Reviewed.cs"), "// user change\n"); var result = Prepare();
            Assert.That(result.Error, Does.Contain("Transform expected")); Assert.That(Directory.Exists(_output), Is.False);
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Is.EqualTo("// user change\n"));
        }

        /// <summary>Removing digests never makes mixed original/prepared source a completed repair.</summary>
        [Test]
        public void MixedPatchContextsAreRefusedBeforeWriting()
        {
            File.WriteAllText(Path.Combine(_source, "Reviewed.cs"), Before + After);
            Assert.That(Prepare().Error, Does.Contain("Mixed original/prepared"));
            Assert.That(Directory.Exists(_output), Is.False);
        }

        /// <summary>Recognizes complete removal/insertion contexts rather than mistaking a shared suffix for a finished patch.</summary>
        [TestCase("OLD_KEEP", "KEEP")]
        [TestCase("KEEP", "NEW_KEEP")]
        public void OverlappingPatchContextsRemainIdempotent(string before, string after)
        {
            var file = new CompatibilityFileProfile { operations = new[] { new CompatibilityOperation { kind = "replace", before = before, after = after, expectedMatches = 1 } } };
            Assert.That(CompatibilityTransforms.IsApplied(before, file.operations[0]), Is.False);
            string prepared = CompatibilityTransforms.Apply(before, file.operations[0]);
            Assert.That(prepared, Is.EqualTo(after)); Assert.That(CompatibilityTransforms.IsApplied(prepared, file.operations[0]), Is.True);
        }

        /// <summary>Later reviewed replacements may refine an earlier output without failing the repeat check.</summary>
        [Test]
        public void SequentialReplacementContextsRemainIdempotent()
        {
            _profile.files[0].operations = new[] {
                new CompatibilityOperation { kind = "replace", before = "BEFORE", after = "BETWEEN", expectedMatches = 1 },
                new CompatibilityOperation { kind = "replace", before = "BETWEEN", after = "AFTER", expectedMatches = 1 } };
            var result = Prepare(); Assert.That(result.Error, Is.Null);
            Assert.That(File.ReadAllText(Path.Combine(result.PreparedRoot, "Reviewed.cs")), Is.EqualTo(After));
            Assert.That(CompatibilityPreflight.RecheckAutomaticSource(_profile, result.PreparedRoot, null, "Earlier check").AlreadyCompatible, Is.True);
        }

        /// <summary>A repaired source is idempotent and does not create another private copy.</summary>
        [Test]
        public void AlreadyCompatibleCreatesNoWorkspace()
        {
            File.WriteAllText(Path.Combine(_source, "Reviewed.cs"), After); var result = Prepare();
            Assert.That(result.AlreadyCompatible, Is.True); Assert.That(Directory.Exists(_output), Is.False);
        }

        /// <summary>An interrupted prior check is cleared by current compatible bytes without preparing another copy.</summary>
        [Test]
        public void InterruptedReadOnlyCheckRecoversCompatibleSource()
        {
            File.WriteAllText(Path.Combine(_source, "Reviewed.cs"), After);
            var result = CompatibilityPreflight.RecheckAutomaticSource(_profile, _source, null, "Interrupted");
            Assert.That(result.AlreadyCompatible, Is.True); Assert.That(result.Error, Is.Null); Assert.That(Directory.Exists(_output), Is.False);
        }

        /// <summary>Rechecking an incomplete failed attempt never silently reauthorizes another source write.</summary>
        [Test]
        public void InterruptedWriteAttemptStillNeedingRepairDoesNotAutomaticallyWrite()
        {
            var result = CompatibilityPreflight.RecheckAutomaticSource(_profile, _source, null, "Interrupted");
            Assert.That(result.AlreadyCompatible, Is.False); Assert.That(result.Error, Does.Contain("use Retry"));
            Assert.That(CompatibilityPreflight.RecheckAutomaticSource(_profile, _source, null, result.Error).Error, Is.EqualTo(result.Error));
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Is.EqualTo(Before)); Assert.That(Directory.Exists(_output), Is.False);
        }

        /// <summary>Preserves original BOM and CRLF while matching declared patch contexts.</summary>
        [Test]
        public void PreparationPreservesBomAndNewlines()
        {
            File.WriteAllBytes(Path.Combine(_source, "Reviewed.cs"), new byte[] { 239, 187, 191 }.Concat(Encoding.UTF8.GetBytes(Before.Replace("\n", "\r\n"))).ToArray());
            var result = Prepare(); Assert.That(result.Error, Is.Null);
            Assert.That(File.ReadAllBytes(Path.Combine(result.PreparedRoot, "Reviewed.cs")), Is.EqualTo(new byte[] { 239, 187, 191 }.Concat(Encoding.UTF8.GetBytes(After.Replace("\n", "\r\n"))).ToArray()));
        }

        /// <summary>Applies the exact source fix while retaining source metadata and private originals.</summary>
        [Test]
        public void LicensedAdoptionRetainsMetadataAndOriginals()
        {
            byte[] metadata = File.ReadAllBytes(Path.Combine(_source, "Reviewed.cs.meta")); var result = Prepare();
            CompatibilityPreflight.ApplyAutomaticAssetRepair(result, Path.Combine(_root, "Assets"));
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Is.EqualTo(After));
            Assert.That(File.ReadAllText(Path.Combine(result.OriginalRoot, "Reviewed.cs")), Is.EqualTo(Before));
            Assert.That(File.ReadAllText(Path.Combine(result.OriginalRoot, "displaced", "Reviewed.cs")), Is.EqualTo(Before));
            Assert.That(File.ReadAllBytes(Path.Combine(_source, "Reviewed.cs.meta")), Is.EqualTo(metadata));
            Assert.That(Directory.GetFiles(_source, "*.bak"), Is.Empty);
        }

        /// <summary>Adopts project-volume files while retaining the displaced original in private temporary storage.</summary>
        [Test]
        public void LicensedAdoptionKeepsAtomicReplacementOnProjectVolume()
        {
            string temp = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Temp"));
            string fixture = Path.Combine(temp, "GFAT_" + Guid.NewGuid().ToString("N"));
            string assets = Path.Combine(fixture, "Assets"), installed = Path.Combine(assets, "Vendor");
            Directory.CreateDirectory(installed);
            try
            {
                foreach (string file in Directory.GetFiles(_source)) File.Copy(file, Path.Combine(installed, Path.GetFileName(file)));
                var result = CompatibilityPreflight.PrepareAutomaticSource(_profile, installed, _output, Path.Combine(_root, "core"));
                Assert.That(result.Error, Is.Null);
                CompatibilityPreflight.ApplyAutomaticAssetRepair(result, assets);
                Assert.That(File.ReadAllText(Path.Combine(installed, "Reviewed.cs")), Is.EqualTo(After));
                Assert.That(File.ReadAllText(Path.Combine(result.OriginalRoot, "displaced", "Reviewed.cs")), Is.EqualTo(Before));
                Assert.That(File.ReadAllBytes(Path.Combine(installed, "Reviewed.cs.meta")), Is.EqualTo(File.ReadAllBytes(Path.Combine(_source, "Reviewed.cs.meta"))));
                Assert.That(Directory.GetFiles(installed, "*.bak"), Is.Empty);
            }
            finally
            {
                if (Path.GetDirectoryName(fixture) != temp || !Path.GetFileName(fixture).StartsWith("GFAT_", StringComparison.Ordinal))
                    throw new InvalidOperationException("Test cleanup escaped the named project temporary root.");
                Directory.Delete(fixture, true);
            }
        }

        /// <summary>Restores the installed original when retaining the private copy fails.</summary>
        [Test]
        public void PrivateBackupFailureRestoresLicensedSource()
        {
            var result = Prepare();
            string privateBackup = Path.Combine(result.OriginalRoot, "displaced", "Reviewed.cs");
            Directory.CreateDirectory(Path.GetDirectoryName(privateBackup));
            File.WriteAllText(privateBackup, "existing backup");

            Assert.Throws<IOException>(() => CompatibilityPreflight.ApplyAutomaticAssetRepair(result, Path.Combine(_root, "Assets")));
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Is.EqualTo(Before));
            Assert.That(File.ReadAllText(privateBackup), Is.EqualTo("existing backup"));
            Assert.That(Directory.GetFiles(_source, "*.bak"), Is.Empty);
        }

        /// <summary>A user edit between preparation and adoption is never overwritten.</summary>
        [Test]
        public void ConcurrentSourceChangeBlocksAdoption()
        {
            var result = Prepare(); File.WriteAllText(Path.Combine(_source, "Reviewed.cs"), "// edited while preparing\n");
            Assert.Throws<IOException>(() => CompatibilityPreflight.ApplyAutomaticAssetRepair(result, Path.Combine(_root, "Assets")));
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Does.Contain("edited while preparing"));
        }

        /// <summary>Refuses adoption when the retained prepared source has been edited.</summary>
        [Test]
        public void ModifiedPreparedCopyBlocksAdoption()
        {
            var result = Prepare(); File.WriteAllText(Path.Combine(result.PreparedRoot, "Reviewed.cs"), "// edited output\n");
            Assert.Throws<IOException>(() => CompatibilityPreflight.ApplyAutomaticAssetRepair(result, Path.Combine(_root, "Assets")));
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Is.EqualTo(Before));
        }

        /// <summary>Prepared output integrity includes unprofiled preserved members and newly added source files.</summary>
        [Test]
        public void AddedUnreviewedPreparedMemberBlocksAdoption()
        {
            var result = Prepare(); File.WriteAllText(Path.Combine(result.PreparedRoot, "Unreviewed.cs"), "// added after preparation\n");
            Assert.Throws<IOException>(() => CompatibilityPreflight.ApplyAutomaticAssetRepair(result, Path.Combine(_root, "Assets")));
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Is.EqualTo(Before));
        }

        /// <summary>Refuses an Assets write outside the selected project scope.</summary>
        [Test]
        public void WrongProjectAssetsRootBlocksAdoption()
        {
            var result = Prepare(); Assert.Throws<InvalidOperationException>(() => CompatibilityPreflight.ApplyAutomaticAssetRepair(result, Path.Combine(_root, "OtherAssets")));
            Assert.That(File.ReadAllText(Path.Combine(_source, "Reviewed.cs")), Is.EqualTo(Before));
        }

        /// <summary>Malformed profile member paths cannot escape the source root.</summary>
        [TestCase("../Reviewed.cs")]
        [TestCase("C:/Reviewed.cs")]
        [TestCase("CON.cs")]
        public void UnsafeProfileMemberIsRejected(string member)
        {
            _profile.files[0].path = member; Assert.That(Prepare().Error, Is.Not.Null); Assert.That(Directory.Exists(_output), Is.False);
        }

        /// <summary>Changing reviewed bytes invalidates the old no-repeat attempt key.</summary>
        [Test]
        public void AttemptKeyChangesWithSourceBytes()
        {
            string first = CompatibilityPreflight.AutomaticSourceKey(_profile, _source);
            File.WriteAllText(Path.Combine(_source, "Reviewed.cs"), After);
            Assert.That(CompatibilityPreflight.AutomaticSourceKey(_profile, _source), Is.Not.EqualTo(first));
        }

        /// <summary>Rendering profiles retain exact admission and refuse missing or unfamiliar exported sources.</summary>
        [TestCase("unity_render_pipelines_core_17_6_0_unity66")]
        [TestCase("unity_render_pipelines_universal_17_6_0_unity66")]
        [TestCase("unity_shadergraph_17_6_0_unity66")]
        public void RenderingPackagesRejectUnreviewedExports(string identifier)
        {
            string exported = Path.Combine(_root, "export"); Directory.CreateDirectory(exported);
            var report = CompatibilityPreflight.Prepare(identifier, exported, _output);
            Assert.That(report.Succeeded, Is.False); Assert.That(report.Findings, Is.Not.Empty);
            Assert.That(Directory.Exists(_output), Is.False);
        }

        /// <summary>Builds an exact manifest profile whose canonical prepared form is independently fixed by the synthetic fixture.</summary>
        private void UseManifestProfile()
        {
            _profile.privateLicensedSource = false; _profile.versionMarker = "package.json"; _profile.versionMarkerContains = "\"name\": \"synthetic\"";
            _profile.files = new[] { new CompatibilityFileProfile { path = "package.json", inputNormalizedHashes = new[] { Digest("{\"name\": \"synthetic\",\"version\": \"1.0.0\"}\n") }, outputNormalizedHash = Digest("{\"name\": \"synthetic\",\"version\": \"1.0.1\"}\n"), preparedManifestCanonicalHashes = new[] { Digest("{\"name\":\"synthetic\",\"version\":\"1.0.1\"}") }, operations = new[] { new CompatibilityOperation { kind = "replace", before = "\"version\": \"1.0.0\"", after = "\"version\": \"1.0.1\"", expectedMatches = 1 } } } };
        }

        /// <summary>Admits whitespace-only manifest distribution variants using complete reviewed canonical output.</summary>
        [Test]
        public void ReviewedManifestFormattingVariantPreparesWithoutDroppingFields()
        {
            UseManifestProfile(); File.WriteAllText(Path.Combine(_source, "package.json"), "{\n  \"name\": \"synthetic\",\n  \"version\": \"1.0.0\"\n}\n");
            var result = Prepare(); Assert.That(result.Error, Is.Null); Assert.That(File.ReadAllText(Path.Combine(result.PreparedRoot, "package.json")), Does.Contain("\"version\": \"1.0.1\""));
        }

        /// <summary>Additional authored manifest fields survive preparation without checksum admission.</summary>
        [Test]
        public void AdditionalManifestPropertyIsPreservedDuringPreparation()
        {
            UseManifestProfile(); string text = "{\"name\": \"synthetic\",\"version\": \"1.0.0\",\"custom\":true}\n"; File.WriteAllText(Path.Combine(_source, "package.json"), text);
            var result = Prepare(); Assert.That(result.Error, Is.Null); Assert.That(File.ReadAllText(Path.Combine(_source, "package.json")), Is.EqualTo(text));
            Assert.That(File.ReadAllText(Path.Combine(result.PreparedRoot, "package.json")), Does.Contain("\"custom\":true"));
        }

        /// <summary>A legacy cache digest does not participate in source admission.</summary>
        [Test]
        public void LegacyCacheDigestDoesNotGatePreparation()
        {
            UseManifestProfile(); File.WriteAllText(Path.Combine(_source, "package.json"), "{\"name\": \"synthetic\",\"version\": \"1.0.0\",\"_fingerprint\":\"0123456789012345678901234567890123456789\"}\n");
            Assert.That(Prepare().Error, Is.Null);
        }

        /// <summary>Unknown public profile selection returns a failure report without throwing.</summary>
        [Test]
        public void UnknownManualProfileReturnsReport() => Assert.That(CompatibilityPreflight.Prepare("unknown", _source, _output).Succeeded, Is.False);

        /// <summary>A short-lived external reader cannot permanently block an otherwise valid project-preference write.</summary>
        [Test]
        public void BriefStateReaderAllowsBoundedPreferenceWrite()
        {
            bool original = CompatibilityAutomaticRepair.Enabled; CompatibilityAutomaticRepair.Enabled = original;
            string path = Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "Library", "GeurtsGameForge", "compatibility-automatic.json");
            var reader = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var release = new System.Threading.Thread(() => { System.Threading.Thread.Sleep(20); reader.Dispose(); }) { IsBackground = true };
            try { release.Start(); CompatibilityAutomaticRepair.Enabled = !original; Assert.That(CompatibilityAutomaticRepair.Enabled, Is.EqualTo(!original)); }
            finally { release.Join(); reader.Dispose(); CompatibilityAutomaticRepair.Enabled = original; }
        }

        /// <summary>The real UI toggle updates the project preference without any source folder or executable selection.</summary>
        [UnityTest]
        public IEnumerator WindowToggleUpdatesAutomaticPreference()
        {
            bool original = CompatibilityAutomaticRepair.Enabled;
            var window = UnityEngine.ScriptableObject.CreateInstance<CompatibilityWindow>();
            try
            {
                window.Show(); window.CreateGUI(); yield return null;
                var toggle = window.rootVisualElement.Query<Toggle>().ToList().Single(item => item.label == "Repair when Unity opens and packages change"); Assert.That(toggle, Is.Not.Null);
                toggle.value = !original; Assert.That(CompatibilityAutomaticRepair.Enabled, Is.EqualTo(!original));
                toggle.value = original; Assert.That(CompatibilityAutomaticRepair.Enabled, Is.EqualTo(original));
            }
            finally { UnityEngine.Object.DestroyImmediate(window); CompatibilityAutomaticRepair.Enabled = original; }
        }
    }
}
