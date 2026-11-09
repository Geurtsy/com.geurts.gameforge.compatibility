// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Compatibility.Editor
{
    /// <summary>Independent no-code preflight and private-source preparation before God or licensed libraries compile.</summary>
    public sealed class CompatibilityWindow : EditorWindow
    {
        private CompatibilityProfile[] _profiles;
        private DropdownField _profile;
        private TextField _source;
        private TextField _parent;
        private HelpBox _result;
        private HelpBox _project;

        /// <summary>Opens the standalone prerequisite tool without dependency acquisition or automatic checks.</summary>
        [MenuItem("Tools/Geurts Game Forge/Compatibility")]
        public static void Open()
        {
            bool existing = HasOpenInstances<CompatibilityWindow>();
            var window = GetWindow<CompatibilityWindow>("Forge Compatibility");
            if (!existing && !window.docked)
            {
                window.minSize = new Vector2(380, 480);
                Rect main = EditorGUIUtility.GetMainWindowPosition();
                var size = new Vector2(Mathf.Max(380, Mathf.Min(1000, main.width - 40)), Mathf.Max(480, Mathf.Min(760, main.height - 80)));
                window.position = new Rect(main.center - size * 0.5f, size);
            }
        }

        /// <summary>Builds a shared-theme Toolkit surface; opening reads only local profile metadata.</summary>
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ApplyTheme(rootVisualElement);
            var scroll = new ScrollView(); scroll.AddToClassList("forge-scroll"); rootVisualElement.Add(scroll);
            BuildContent(scroll);
        }

        /// <summary>Applies the actual installed shared theme, or its recorded dependency-free bootstrap snapshot.</summary>
        internal static void ApplyTheme(VisualElement root)
        {
            root.AddToClassList("geurts-forge");
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.geurts.gameforge.god/Editor/ForgeEditorTheme.uss") ??
                AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.geurts.gameforge.compatibility/Styles/CompatibilityBootstrap.uss");
            if (sheet != null) root.styleSheets.Add(sheet);
        }

        /// <summary>Creates the explicit actions and local metadata views without source or project checks on opening.</summary>
        private void BuildContent(VisualElement scroll)
        {
            var title = new Label("Geurts Game Forge Compatibility"); title.AddToClassList("forge-title"); scroll.Add(title);
            var help = Section("Help", false);
            help.Add(new HelpBox("Validate checks exact known source hashes and previews reviewed API changes. Prepare copies into a fresh private source folder; originals, installed Assets and PackageCache are never patched. Select the prepared revision through its licensed/vendor/UPM owner flow, then run all required zero-warning checks.\n\nBefore God: this tool requires no God/Odin/QC. If broken vendor code prevents Unity from compiling, use the package's standalone host preparation tool.\n\nProject profile changes are separate explicit actions. They may affect application APIs and recompilation. No profile/source admission proves that all project dependencies compile or run.\n\nNo automatic downloads/updates, paid source distribution, warning filters or global settings changes are performed.", HelpBoxMessageType.Info)); scroll.Add(help);
            _result = new HelpBox("Source profile: Not checked. No source scan or preparation has run.", HelpBoxMessageType.Info); scroll.Add(_result);
            var source = Section("Source admission and private preparation", true);
            try { _profiles = CompatibilityPreflight.Profiles(); }
            catch (Exception error) { _profiles = Array.Empty<CompatibilityProfile>(); _result.text = "Unavailable: " + error.Message; _result.messageType = HelpBoxMessageType.Error; }
            _profile = new DropdownField("Known profile", _profiles.Select(item => item.name).ToList(), _profiles.Length == 0 ? -1 : 0); source.Add(_profile);
            _source = new TextField("Source export root"); source.Add(_source);
            source.Add(new Button(() => { string selected = EditorUtility.OpenFolderPanel("Select source export root (read only)", "", ""); if (!string.IsNullOrEmpty(selected)) _source.value = selected; }) { text = "Choose Source Folder" });
            _parent = new TextField("Private output parent") { value = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) }; source.Add(_parent);
            source.Add(new Button(() => { string selected = EditorUtility.OpenFolderPanel("Select private output parent", _parent.value, ""); if (!string.IsNullOrEmpty(selected)) _parent.value = selected; }) { text = "Choose Output Parent" });
            source.Add(new HelpBox("Prepare creates a new uniquely named private folder and its neighboring preparation proof. Paid Quantum Console source remains private and must not be uploaded through this package.", HelpBoxMessageType.Warning));
            source.Add(new Button(ValidateSource) { text = "Validate Selected Source (Read Only)" });
            source.Add(new Button(PrepareSource) { text = "Prepare Fresh Private Source" }); scroll.Add(source);
            _source.RegisterValueChangedCallback(_ => InvalidateSource()); _profile.RegisterValueChangedCallback(_ => InvalidateSource());
            var project = Section("Project API and compiler-warning profiles", true);
            _project = new HelpBox("Project profile: Not checked. No settings changed.", HelpBoxMessageType.Info); project.Add(_project);
            project.Add(new Button(InspectProject) { text = "Inspect Current Project (Read Only)" });
            project.Add(new Button(() => ConfirmApply(false)) { text = "Apply Reviewed Standalone + Editor API Profile" });
            project.Add(new Button(() => ConfirmApply(true)) { text = "Enable Visible Compiler Warnings" }); scroll.Add(project);
        }

        /// <summary>Creates an accessible labelled collapsible shared-style content card.</summary>
        private static Foldout Section(string label, bool open)
        { var section = new Foldout { text = label, value = open }; section.AddToClassList("forge-card"); return section; }

        /// <summary>Marks previous source results stale without scanning or changing authored inputs.</summary>
        private void InvalidateSource() { _result.text = "Source selection changed: Not checked. Validate explicitly."; _result.messageType = HelpBoxMessageType.Info; }

        /// <summary>Reads the chosen profile identity without executing catalogue-provided code.</summary>
        private string SelectedProfile()
        {
            if (_profile.index < 0 || _profile.index >= _profiles.Length) throw new InvalidOperationException("Choose an available profile first.");
            return _profiles[_profile.index].identifier;
        }

        /// <summary>Shows actual bounded source admission separately from compilation readiness.</summary>
        private void ValidateSource()
        {
            try { var report = CompatibilityPreflight.Validate(SelectedProfile(), _source.value); _result.text = (report.Admitted ? "Admitted source; compilation Not checked.\n" : "Blocked: ") + string.Join("\n", report.Findings); _result.messageType = report.Admitted ? HelpBoxMessageType.Info : HelpBoxMessageType.Error; }
            catch (Exception error) { _result.text = "Failed: " + error.Message; _result.messageType = HelpBoxMessageType.Error; }
        }

        /// <summary>Prepares only a fresh private revision after an explicit button action.</summary>
        private void PrepareSource()
        {
            try
            {
                string identifier = SelectedProfile();
                string destination = Path.Combine(_parent.value, identifier + "-" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6));
                var report = CompatibilityPreflight.Prepare(identifier, _source.value, destination);
                _result.text = (report.Succeeded ? "Private source prepared: " + report.OutputRoot + "\nProof: " + report.ManifestPath + "\n" : "Failed: ") + string.Join("\n", report.Findings);
                _result.messageType = report.Succeeded ? HelpBoxMessageType.Info : HelpBoxMessageType.Error;
            }
            catch (Exception error) { _result.text = "Failed: " + error.Message; _result.messageType = HelpBoxMessageType.Error; }
        }

        /// <summary>Displays native settings and warning visibility without implying a successful build.</summary>
        private void InspectProject()
        {
            var report = CompatibilityPreflight.InspectStandaloneApiProfile();
            _project.text = "Standalone: " + report.CurrentProfile + "; Editor: " + report.CurrentEditorProfile + "; suppressCommonWarnings: " + report.SuppressCommonWarnings + "\n" + report.Reason + "\nFull compilation and actual response-file filters: Not checked.";
            _project.messageType = report.RequiresChange || report.SuppressCommonWarnings ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info;
        }

        /// <summary>Requires a fresh cancel-default confirmation before either narrowly scoped native settings action.</summary>
        private void ConfirmApply(bool warningsOnly)
        {
            string message = warningsOnly ? "Set only PlayerSettings.suppressCommonWarnings=false. This enables warnings; it does not hide existing warnings or prove compilation." : "Change only Standalone and Editor assembly API compatibility to .NET Framework 4.8 for the exact reviewed Unity profile. This can change available APIs and trigger recompilation. No other project/global settings are selected.";
            if (!CompatibilityConfirmationWindow.Confirm(message)) return;
            try { if (warningsOnly) CompatibilityPreflight.ApplyVisibleWarnings(true); else CompatibilityPreflight.ApplyStandaloneApiProfile(true); InspectProject(); }
            catch (Exception error) { _project.text = "Failed: " + error.Message; _project.messageType = HelpBoxMessageType.Error; }
        }
    }

    /// <summary>Small prerequisite-independent confirmation with cancellation on Enter, Escape and window closure.</summary>
    internal sealed class CompatibilityConfirmationWindow : EditorWindow
    {
        private string _message;
        private bool _accepted;

        /// <summary>Returns true only for an explicit Apply click, never a default key or close action.</summary>
        internal static bool Confirm(string message)
        {
            var window = CreateInstance<CompatibilityConfirmationWindow>(); window._message = message;
            window.titleContent = new GUIContent("Confirm Compatibility Change"); window.minSize = new Vector2(380, 240);
            Rect main = EditorGUIUtility.GetMainWindowPosition(); window.position = new Rect(main.center - new Vector2(270, 140), new Vector2(540, 280));
            window.ShowModalUtility(); bool accepted = window._accepted; if (window) DestroyImmediate(window); return accepted;
        }

        /// <summary>Builds explicit Apply/Cancel controls and keeps default keyboard actions non-mutating.</summary>
        public void CreateGUI()
        {
            CompatibilityWindow.ApplyTheme(rootVisualElement);
            rootVisualElement.style.paddingLeft = 12; rootVisualElement.style.paddingRight = 12; rootVisualElement.style.paddingTop = 12;
            rootVisualElement.Add(new HelpBox(_message, HelpBoxMessageType.Warning));
            var cancel = new Button(Close) { text = "Cancel (default)" }; rootVisualElement.Add(cancel);
            rootVisualElement.Add(new Button(() => { _accepted = true; Close(); }) { text = "Apply These Exact Settings" });
            rootVisualElement.RegisterCallback<KeyDownEvent>(evt => { if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter || evt.keyCode == KeyCode.Escape) { evt.StopImmediatePropagation(); Close(); } });
            cancel.Focus();
        }
    }
}
