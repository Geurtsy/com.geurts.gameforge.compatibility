# Compatibility 0.1.0 consumer API

Editor assembly and namespace: `Geurts.GameForge.Compatibility.Editor`. The assembly references only native Unity/.NET APIs. It does not implement IBrick and has no God/vendor reference. Consumers add this prerequisite before God; the core can also be prepared through its standalone host tool when broken vendor sources prevent Editor compilation.

- `CompatibilityWindow.Open()` opens the explicit tool. Stable menu: `Tools/Geurts Game Forge/Compatibility`.
- `CompatibilityPreflight.Profiles()` returns the package-owned exact profile catalogue.
- `Validate(string profileId, string sourceRoot)` returns `CompatibilityValidationReport`: ProfileId, Admitted, AlreadyCompatible, Findings, SourceFingerprint. It reads/version-checks/hashes sources and dry-runs transformations; it does not write or prove compilation.
- `Prepare(string profileId, string sourceRoot, string freshPrivateDestination)` returns `CompatibilityPreparationResult`: Succeeded, OutputRoot, ManifestPath, Findings. See private preparation boundaries.
- `InspectInstalledPrerequisites()` centralizes registered uGUI/Input roots, optional-present Test Framework, compiler-discovered licensed QC roots, native API settings and warning visibility. Missing/unknown/unprepared sources fail admission with reasons. God and BigBang should show these findings and navigate to the core, without duplicating profile IDs/root discovery. This is declared-profile admission, never full project/compilation readiness.
- `InspectStandaloneApiProfile()` returns SupportedEditor, RequiresChange, CurrentProfile, RequiredProfile, CurrentEditorProfile, RequiredEditorProfile, SuppressCommonWarnings and Reason. Exact reference-profile cohort: Unity 6000.6.3f1, both Standalone and Editor .NET Framework 4.8. Newer hosts are unverified and receive no forced migration.
- `ApplyStandaloneApiProfile(bool userConfirmed)` applies both native settings only on explicit true, exact reviewed Editor, idle Edit Mode. A false confirmation changes nothing.
- `ApplyVisibleWarnings(bool userConfirmed)` explicitly sets only `PlayerSettings.suppressCommonWarnings=false`. No warning filters are introduced. False changes nothing.

UI confirmations cancel on Enter, Escape or window close; only the explicit Apply click grants current action consent. All Apply actions may trigger native recompilation. They do not save unrelated assets, alter global settings or disable features to conceal warnings. Full actual compiler-response closure and native runtime checks remain required after changing sources/profiles.

Results contain operational reasons, not credentials. Source fingerprints bind ordered relative paths and raw SHA-256 values. They certify the inventoried source bytes only, not license ownership or successful compilation.
