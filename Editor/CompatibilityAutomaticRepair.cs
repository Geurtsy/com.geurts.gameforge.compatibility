// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.Compatibility.Editor
{
    /// <summary>Runs bounded local compatibility repairs on Editor startup and package changes, independently of God and licensed assemblies.</summary>
    [InitializeOnLoad]
    public static class CompatibilityAutomaticRepair
    {
        private static readonly bool MainEditorProcess = !AssetDatabase.IsAssetImportWorkerProcess();
        private static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        private static readonly string StatePath = Path.Combine(ProjectRoot, "Library", "GeurtsGameForge", "compatibility-automatic.json");
        private static readonly string PreferencePath = Path.Combine(ProjectRoot, "UserSettings", "GeurtsCompatibility.json");
        private static readonly Queue<AutomaticCandidate> Candidates = new Queue<AutomaticCandidate>();
        private static AutomaticRepairState _state;
        private static Task<AutomaticSourceResult> _preparation;
        private static AutomaticCandidate _candidate;
        private static string _attemptKey;
        private static AddRequest _addition;
        private static bool _queued;
        private static bool _subscribed;
        private static bool _reloadLocked;
        private static double _notBefore;
        private static double _requestStarted;
        private static readonly List<string> Findings = new List<string>();

        /// <summary>Subscribes to local lifecycle events and defers work until Unity is idle.</summary>
        static CompatibilityAutomaticRepair()
        {
            if (!MainEditorProcess) { _state = new AutomaticRepairState { enabled = false, status = "Automatic repair runs only in the main Editor process." }; return; }
            try { _state = File.Exists(StatePath) ? JsonUtility.FromJson<AutomaticRepairState>(File.ReadAllText(StatePath)) : new AutomaticRepairState(); }
            catch (Exception error) { _state = new AutomaticRepairState { enabled = false, blocked = true, status = "Automatic repair paused: saved state could not be read. " + error.Message }; }
            if (_state == null) _state = new AutomaticRepairState { enabled = false, blocked = true, status = "Automatic repair paused: invalid saved state." };
            try
            {
                if (File.Exists(PreferencePath))
                {
                    var preference = JsonUtility.FromJson<AutomaticRepairPreference>(File.ReadAllText(PreferencePath));
                    if (preference == null || preference.formatVersion != 1) throw new InvalidDataException("Unknown preference format.");
                    _state.enabled = preference.enabled;
                }
            }
            catch (Exception error) { _state.enabled = false; _state.blocked = true; _state.status = "Automatic repair paused: project preference could not be read. " + error.Message; }
            Events.registeredPackages += OnPackagesChanged;
            CompilationPipeline.compilationFinished += OnCompilationFinished;
            EditorApplication.quitting += OnQuitting;
            QueueCheck();
        }

        /// <summary>Gets or changes this project's automatic-repair preference; pausing never undoes applied repairs.</summary>
        public static bool Enabled
        {
            get => _state.enabled;
            set
            {
                if (!MainEditorProcess) throw new InvalidOperationException("Automatic repair preferences belong to the main Editor process.");
                WriteAtomic(PreferencePath, JsonUtility.ToJson(new AutomaticRepairPreference { enabled = value }, true));
                _state.enabled = value; if (!value) _state.blocked = false; Save(); if (value) QueueCheck(); else Publish("Automatic repairs paused for this project. Existing repairs retained.");
            }
        }

        /// <summary>Gets the last bounded operation status; it never claims project-wide compilation or runtime readiness.</summary>
        public static string Status => _state.status;

        /// <summary>Reports an actionable block separately from informational progress for truthful status presentation.</summary>
        public static bool IsBlocked => _state.blocked;

        /// <summary>Queues a local check without acquiring absent packages or changing Forge package releases.</summary>
        public static void QueueCheck()
        {
            if (!MainEditorProcess || !_state.enabled) return;
            _queued = true; _notBefore = EditorApplication.timeSinceStartup + 1;
            Subscribe();
        }

        /// <summary>Retries an interrupted or failed local operation after an explicit user action.</summary>
        public static void Retry()
        {
            if (!MainEditorProcess || _preparation != null || _addition != null) return;
            _state.attempts = Array.Empty<AutomaticAttempt>(); _state.pendingIdentity = ""; _state.pendingRoot = ""; _state.lastError = ""; _state.blocked = false; Save(); QueueCheck();
        }

        /// <summary>Coalesces package additions, removals and changes into one deferred check.</summary>
        private static void OnPackagesChanged(PackageRegistrationEventArgs arguments) => QueueCheck();

        /// <summary>Rechecks after compilation, including failures while this independent assembly remains loaded.</summary>
        private static void OnCompilationFinished(object context) => QueueCheck();

        /// <summary>Owns an update callback only while there is pending work.</summary>
        private static void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true; EditorApplication.update += Tick;
        }

        /// <summary>Releases the owned update callback and assembly-reload lock.</summary>
        private static void OnQuitting()
        {
            if (_subscribed) EditorApplication.update -= Tick;
            _subscribed = false;
            UnlockReload();
        }

        /// <summary>Releases only this service's lock after a background private copy completes.</summary>
        private static void UnlockReload()
        {
            if (!_reloadLocked) return;
            _reloadLocked = false; EditorApplication.UnlockReloadAssemblies();
        }

        /// <summary>Serializes preparation and native package adoption while retaining idle, pause and reentrancy guards.</summary>
        private static void Tick()
        {
            try
            {
                if (_addition != null)
                {
                    if (!_addition.IsCompleted)
                    {
                        if (EditorApplication.timeSinceStartup - _requestStarted > 120) Publish("Package Manager is still resolving the repair. Waiting for its current operation; no duplicate request will be started.");
                        return;
                    }
                    bool succeeded = _addition.Status == StatusCode.Success;
                    string failure = succeeded ? "" : _addition.Error?.message ?? "Unknown Package Manager error";
                    _addition = null;
                    if (!succeeded) { Candidates.Clear(); _queued = false; Remember("Blocked: " + failure + ". Use Retry after resolving the cause.", true); Publish(string.Join("\n", Findings)); OnQuitting(); return; }
                    else { _queued = true; _notBefore = EditorApplication.timeSinceStartup + 1; }
                }
                if (_preparation != null && _preparation.IsCompleted)
                {
                    var completed = _preparation; _preparation = null; UnlockReload();
                    var result = completed.GetAwaiter().GetResult();
                    if (!_state.enabled) { Publish("Paused. Any prepared private copy was retained; no source adoption was started."); Candidates.Clear(); }
                    else if (!string.IsNullOrEmpty(result.Error)) Remember(result.PreviousOutcome ? result.Error : _candidate.Label + ": blocked. " + result.Error, true);
                    else if (result.AlreadyCompatible) Remember(_candidate.Label + ": reviewed source already compatible.");
                    else if (!Idle()) { _preparation = Task.FromResult(result); Subscribe(); return; }
                    else Adopt(result);
                    if (_addition != null) return;
                }
                if (!Idle() || _preparation != null || _addition != null) return;
                if (!_state.enabled) { Candidates.Clear(); _queued = false; OnQuitting(); return; }
                if (Candidates.Count > 0) { Begin(Candidates.Dequeue()); return; }
                if (_queued && EditorApplication.timeSinceStartup >= _notBefore) { _queued = false; Discover(); return; }
                if (!_queued)
                {
                    if (Findings.Count > 0) Publish(string.Join("\n", Findings) + "\nFull project compilation and runtime behavior: not checked by automatic repair.");
                    OnQuitting();
                }
            }
            catch (Exception error)
            {
                _preparation = null; UnlockReload(); Candidates.Clear(); _queued = false;
                _state.status = "Automatic repair blocked: " + error.GetType().Name + ": " + error.Message + ". Originals/private copies retained; use Retry after resolving the cause.";
                _state.blocked = true; _state.lastError = error.ToString(); Debug.LogException(error);
                try { Save(); }
                catch (Exception saveError) { Debug.LogError(_state.status + " State could not be saved: " + saveError.Message); }
                finally { OnQuitting(); }
            }
        }

        /// <summary>Requires idle Edit Mode before source adoption or project setting changes.</summary>
        private static bool Idle() => !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer;

        /// <summary>Discovers only registered packages and compiler/import-indexed licensed sources; unknown versions remain visible.</summary>
        private static void Discover()
        {
            Findings.Clear();
            _state.blocked = false;
            var packages = PackageInfo.GetAllRegisteredPackages();
            if (!string.IsNullOrEmpty(_state.pendingIdentity))
            {
                var adopted = packages.SingleOrDefault(item => item.name == _state.pendingIdentity);
                bool verified = adopted != null && SamePath(adopted.resolvedPath, _state.pendingRoot) && CompatibilityPreflight.Validate(_state.pendingProfile, adopted.resolvedPath).AlreadyCompatible;
                Findings.Add(verified ? adopted.name + ": private local repair resolved and verified." : _state.pendingIdentity + ": interrupted or unresolved package adoption. Use Retry after checking Package Manager; no automatic duplicate request.");
                if (!verified) { _state.blocked = true; Publish(string.Join("\n", Findings)); return; }
                ForgetAttempt(_state.pendingAttemptKey);
                _state.pendingIdentity = ""; _state.pendingRoot = ""; Save();
            }
            if (!CompatibilityPreflight.InspectStandaloneApiProfile().SupportedEditor) { _state.blocked = true; Publish("Automatic repairs are not reviewed for Unity " + Application.unityVersion + ". Reviewed Editors: 6000.6.3f1 and 6000.6.8f1. Existing sources and settings retained."); return; }
            var profiles = CompatibilityPreflight.Profiles();
            foreach (var package in packages)
            {
                if (CompatibilityPreflight.IsProtectedRenderingPackage(package.name))
                {
                    bool official = CompatibilityPreflight.IsOfficialRenderingPackage(package);
                    _state.blocked |= !official;
                    Findings.Add(package.name + (official ? ": official Unity rendering package retained." : ": unsupported rendering source retained. Review migration to the official Unity package manually."));
                    continue;
                }
                var matching = profiles.Where(profile => !profile.privateLicensedSource && CompatibilityPreflight.PackageIdentityFromProfile(profile) == package.name).ToArray();
                if (matching.Length == 0) continue;
                var exact = matching.Where(profile => package.version == profile.sourceVersion || package.version == profile.outputVersion).ToArray();
                if (exact.Length != 1) { _state.blocked = true; Findings.Add(package.name + ": no unique reviewed profile for version " + package.version + "; unchanged."); continue; }
                if (!CompatibilityPreflight.InspectNativeRequirements(exact[0].identifier).Satisfied) { _state.blocked = true; Findings.Add(package.name + ": native requirement not satisfied; unchanged."); continue; }
                // A previously prepared Git cache may contain authenticated UPM metadata; validate it on the native thread without exporting it.
                if (package.source == PackageSource.Git && package.version == exact[0].outputVersion)
                {
                    var report = CompatibilityPreflight.Validate(exact[0].identifier, package.resolvedPath);
                    _state.blocked |= !report.Admitted || !report.AlreadyCompatible;
                    Findings.Add(package.name + (report.Admitted && report.AlreadyCompatible ? ": reviewed prepared Git source retained." : ": prepared Git source not admitted. " + string.Join(" ", report.Findings)));
                    continue;
                }
                Candidates.Enqueue(new AutomaticCandidate { Profile = exact[0], Root = package.resolvedPath, Identity = package.name, Label = package.name, Manifest = CompatibilityPreflight.CaptureAutomaticManifest(exact[0], package) });
            }
            var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var assembly in CompilationPipeline.GetAssemblies())
                foreach (string source in assembly.sourceFiles) AddQuantumRoot(roots, Path.GetFullPath(source));
            foreach (string identity in AssetDatabase.FindAssets("QuantumConsole t:MonoScript")) AddQuantumRoot(roots, Path.GetFullPath(AssetDatabase.GUIDToAssetPath(identity)));
            if (roots.Count == 1) Candidates.Enqueue(new AutomaticCandidate { Profile = profiles.Single(item => item.identifier == "qc_2_6_7_unity66"), Root = roots.Single(), Identity = "", Label = "Quantum Console" });
            else if (roots.Count > 1) { _state.blocked = true; Findings.Add("Quantum Console: multiple roots found; unchanged. Resolve duplicate imports before Retry."); }
            else Findings.Add("Quantum Console: not discovered; no licensed source acquired.");
            var native = CompatibilityPreflight.InspectStandaloneApiProfile();
            try
            {
                if (native.RequiresChange) { CompatibilityPreflight.ApplyStandaloneApiProfile(true); Findings.Add("Reviewed Standalone and Editor API profiles applied."); }
                if (native.SuppressCommonWarnings && Idle()) { CompatibilityPreflight.ApplyVisibleWarnings(true); Findings.Add("Compiler warnings made visible."); }
            }
            catch (Exception error) { _state.blocked = true; Findings.Add("Native settings unchanged: " + error.Message); }
            Publish("Checking installed compatibility profiles. No executable selection is required.");
        }

        /// <summary>Accepts only the exact known script suffix, preserving unknown folder layouts.</summary>
        private static void AddQuantumRoot(HashSet<string> roots, string source)
        {
            const string suffix = "/Source/Scripts/QuantumConsole.cs";
            string normalized = source.Replace('\\', '/');
            if (normalized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) roots.Add(normalized.Substring(0, normalized.Length - suffix.Length));
        }

        /// <summary>Records an attempt before any private writes and moves expensive filesystem work off the UI thread.</summary>
        private static void Begin(AutomaticCandidate candidate)
        {
            _candidate = candidate;
            string key = CompatibilityPreflight.AutomaticSourceKey(candidate.Profile, candidate.Root);
            var previous = (_state.attempts ?? Array.Empty<AutomaticAttempt>()).FirstOrDefault(item => item.key == key);
            if (previous != null)
            {
                _attemptKey = key;
                Publish("Rechecking " + candidate.Label + "; previous write/adoption attempts will not be repeated.");
                EditorApplication.LockReloadAssemblies(); _reloadLocked = true;
                _preparation = Task.Run(() => CompatibilityPreflight.RecheckAutomaticSource(candidate.Profile, candidate.Root, candidate.Manifest, previous.message));
                return;
            }
            _attemptKey = key;
            _state.attempts = (_state.attempts ?? Array.Empty<AutomaticAttempt>()).Concat(new[] { new AutomaticAttempt { key = key, blocked = true, message = candidate.Label + ": previous preparation interrupted. Private copies retained; use Retry to inspect again." } }).ToArray(); Save();
            string parent = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeurtsCompatibility");
            string ownPackage = PackageInfo.FindForAssembly(typeof(CompatibilityPreflight).Assembly).resolvedPath;
            Publish("Checking " + candidate.Label + "; preparing an exact private copy only if required.");
            EditorApplication.LockReloadAssemblies(); _reloadLocked = true;
            _preparation = Task.Run(() => CompatibilityPreflight.PrepareAutomaticSource(candidate.Profile, candidate.Root, parent, ownPackage, candidate.Manifest, ProjectRoot));
        }

        /// <summary>Adopts only a still-admitted private result through supported Unity APIs.</summary>
        private static void Adopt(AutomaticSourceResult result)
        {
            var requirement = CompatibilityPreflight.InspectNativeRequirements(result.Profile.identifier);
            if (!requirement.Satisfied) throw new InvalidOperationException("Native target changed before adoption: " + requirement.Reason);
            CompatibilityPreflight.CheckAutomaticSourceUnchanged(result);
            if (result.Profile.privateLicensedSource)
            {
                AssetDatabase.StartAssetEditing();
                try { CompatibilityPreflight.ApplyAutomaticAssetRepair(result, Application.dataPath); }
                finally { AssetDatabase.StopAssetEditing(); }
                AssetDatabase.Refresh(); Remember(_candidate.Label + ": reviewed C# fixes applied; originals retained privately at " + result.OriginalRoot + ". Unity metadata retained."); ForgetAttempt(_attemptKey);
                return;
            }
            var current = PackageInfo.GetAllRegisteredPackages().SingleOrDefault(item => item.name == _candidate.Identity);
            if (current == null || !SamePath(current.resolvedPath, result.InstalledRoot)) throw new IOException("Package selection changed during preparation; no adoption started.");
            if (string.IsNullOrEmpty(result.StagedRoot)) throw new IOException("Prepared package staging is missing.");
            string stagingParent = Path.GetFullPath(Path.Combine(ProjectRoot, "Temp", "GeurtsCompatibility")).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!Path.GetFullPath(result.StagedRoot).StartsWith(stagingParent, StringComparison.OrdinalIgnoreCase)) throw new IOException("Prepared staging escaped this project's owned temporary scope.");
            string leaf = Path.GetFileName(result.StagedRoot);
            string destination = CompatibilityPreflight.AutomaticPackageDestination(ProjectRoot, leaf);
            if (Directory.Exists(destination) || File.Exists(destination)) throw new IOException("Existing package destination retained: " + destination);
            _state.pendingIdentity = current.name; _state.pendingProfile = result.Profile.identifier; _state.pendingRoot = destination; _state.pendingAttemptKey = _attemptKey; Save();
            Directory.CreateDirectory(Path.GetDirectoryName(destination)); Directory.Move(result.StagedRoot, destination);
            Publish(current.name + ": resolving reviewed project-local source. Original cache and private preparation proof retained.");
            _requestStarted = EditorApplication.timeSinceStartup;
            _addition = Client.Add("file:GeurtsCompatibility/" + leaf);
        }

        /// <summary>Retains the exact attempt outcome across reloads without repeating failed writes.</summary>
        private static void Remember(string message, bool blocked = false)
        {
            var attempt = (_state.attempts ?? Array.Empty<AutomaticAttempt>()).FirstOrDefault(item => item.key == _attemptKey);
            if (attempt != null) { attempt.message = message; attempt.blocked = blocked; }
            _state.blocked |= blocked;
            Findings.Add(message); Save();
        }

        /// <summary>Allows a successfully repaired baseline to be repaired again if a later import reintroduces it.</summary>
        private static void ForgetAttempt(string key)
        {
            _state.attempts = (_state.attempts ?? Array.Empty<AutomaticAttempt>()).Where(item => item.key != key).ToArray(); Save();
        }

        /// <summary>Compares normalized native package roots without trusting textual relative paths.</summary>
        private static bool SamePath(string first, string second) => Path.GetFullPath(first).TrimEnd('\\', '/').Equals(Path.GetFullPath(second).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

        /// <summary>Persists concise status without saving assets or unrelated project settings.</summary>
        private static void Publish(string status) { if (_state.status == status) return; _state.status = status; Save(); }

        /// <summary>Atomically saves this project's preference and interrupted-operation guard in its local Library.</summary>
        private static void Save()
        {
            WriteAtomic(StatePath, JsonUtility.ToJson(_state, true));
        }

        /// <summary>Writes only an owned state/preference file without saving unrelated assets or settings.</summary>
        private static void WriteAtomic(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp"; File.WriteAllText(temporary, text);
            for (int attempt = 0; ; attempt++)
            {
                try { if (File.Exists(path)) File.Replace(temporary, path, null, true); else File.Move(temporary, path); return; }
                catch (IOException) when (attempt < 4 && File.Exists(temporary))
                {
                    // Indexers can briefly deny replacement. Bound this rare retry to 40 ms; never spin indefinitely or overwrite an uncertain partial result.
                    System.Threading.Thread.Sleep(10);
                }
            }
        }
    }

    /// <summary>Project-local automatic repair preference, status and no-duplicate recovery journal.</summary>
    [Serializable]
    internal sealed class AutomaticRepairState
    {
        public bool enabled = true;
        public string status = "Waiting for Unity to finish loading before checking compatibility.";
        public AutomaticAttempt[] attempts = Array.Empty<AutomaticAttempt>();
        public string pendingIdentity = "";
        public string pendingProfile = "";
        public string pendingRoot = "";
        public string pendingAttemptKey = "";
        public bool blocked;
        public string lastError = "";
    }

    /// <summary>Per-project user preference, retained when Unity's generated Library is rebuilt.</summary>
    [Serializable]
    internal sealed class AutomaticRepairPreference
    {
        public int formatVersion = 1;
        public bool enabled = true;
    }

    /// <summary>One source-bound outcome, invalidated automatically when reviewed input bytes change.</summary>
    [Serializable]
    internal sealed class AutomaticAttempt
    {
        public string key;
        public string message;
        public bool blocked;
    }

    /// <summary>Native-thread snapshot for one exact installed profile, without retained Unity objects.</summary>
    internal sealed class AutomaticCandidate
    {
        internal CompatibilityProfile Profile;
        internal string Root;
        internal string Identity;
        internal string Label;
        internal AutomaticManifestSnapshot Manifest;
    }
}
