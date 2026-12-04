# Private source preparation

## Normal automatic flow

Compatibility checks installed dependencies when Unity opens and packages change. Leave automatic repairs enabled; no executable selection, Python invocation, folder browsing or Apply button is needed. It runs only in idle Edit Mode on Unity 6000.6.3f1, 6000.6.8f1 or 6000.6.10f1. Each dependency must still match its reviewed source version and edit contexts. The Compatibility window shows status, pause and exceptional Retry.

Exact known package sources are exported and prepared privately, preserving notices and unmodified members. Native UPM selects a relative local package below `Packages/GeurtsCompatibility/`, so repaired dependencies travel with the project. Private originals and preparation proofs stay under local application-data `GeurtsCompatibility`. Cache files are never patched. Exact known licensed Quantum Console C# fixes are applied to its discovered Assets root, retaining private originals and existing metadata. Missing or ambiguous patch contexts, duplicate licensed roots, source races and unsatisfied native targets fail visibly. Automatic behavior neither acquires absent packages nor updates Forge releases. Exact reviewed rendering core, URP and required Shader Graph profiles use the same private source-preserving preparation and native local UPM adoption. No unreviewed fork, cache write, warning suppression, feature exclusion or pipeline migration is authorized.

The service records attempts and pending package adoption before dispatch, resumes by verifying actual registered source after reload, and avoids automatic retry loops after interruptions. Resolve the reported cause before using Retry. Pausing stops new adoption; an already dispatched UPM operation may finish. Original/private output retention supports review and manual restoration without deleting user work.

## Exceptional first-install and advanced manual flow

If existing compilation errors prevent Unity from ever loading this newly installed Editor assembly, automation cannot execute yet. Use the standalone bootstrap below, or resolve that initial compilation block. The following manual workflow is an advanced exception; its steps do not describe the normal automatic behavior.

1. Obtain the dependency through its authorized licensed/vendor owner. For QC, keep your licensed source private. Export a separate source tree outside the Unity project's Assets, Library and PackageCache folders. This package never distributes or uploads paid source.
2. In Unity choose that export and run Validate. If Unity cannot compile, run the bootstrap instead:

```powershell
python '<CompatibilityPackage>/Tools~/compatibility.py' profiles
python '<CompatibilityPackage>/Tools~/compatibility.py' validate --profile qc_2_6_7_unity66 --source 'C:/Private/QC-original'
python '<CompatibilityPackage>/Tools~/compatibility.py' prepare --profile qc_2_6_7_unity66 --source 'C:/Private/QC-original' --destination 'C:/Private/QC-prepared-unique'
```

3. Prepare requires a brand-new destination outside the source/core repository and installed/cache scopes. It preserves source BOM/newlines, unmodified members and original bytes; only exact admitted files change. Existing files, links, missing or ambiguous patch contexts, mixed newline styles, traversal and overlong paths are rejected. A late source race/write failure can leave a partial private output: originals remain intact. Inspect it and retry to a different fresh path; no automatic cleanup deletes it.
   Each standalone inventory pass validates a file path once. Preparation still takes fresh inventories across admission, copying and output verification.
4. Retain the neighboring `<destination>.GeurtsCompatibilityPreparation.json` inventory proof. This is a prepared source snapshot, not an automatically created Git commit. Keep license/copyright notices. In this advanced manual flow, use the dependency owner's explicit import/UPM source selection and immutable source workflow to adopt it. Manual Prepare does not edit installed sources or adopt its output. Automatic mode has only the narrow adoption authority described above.
5. In the native Editor inspect and explicitly confirm the coherent Standalone/Editor reference profile and visible warnings if needed. The Python tool never changes Unity settings.
6. Run complete unsuppressed compiler/shader qualification and required behavior tests. A green source admission report alone is insufficient. The reviewed private maintained FishNet owner is documented in [PrivateFishNetOwner](PrivateFishNetOwner.md); the new exact official FishNet tag 4.7.3 profile is available separately from the historical private source. Other unknown dependencies remain outside declared profiles.

All source/catalogue updates are manual. Each teammate acquires licensed tools individually and explicitly prepares/adopts the same reviewed source cohort. Keep paid sources and proof containing private machine paths outside public repositories.

## Unsuppressed compiler qualification

After the actual selected Unity Editor has compiled the project, run the central explicit qualifier with that exact installed Editor path and a fresh private evidence destination outside the project:

```powershell
python '<CompatibilityPackage>/Tools~/qualify_compilers.py' --project 'C:/Private/DisposableUnityProject' --unity-editor 'C:/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe' --destination 'C:/Private/CompilerQualification-unique'
```

The tool never starts Unity or changes native/generated/cache responses. It inventories **every** discovered source-bearing actual Csc response, all source/reference/analyzer/additional-file inputs, sibling rsp2 layers, diagnostic-policy inputs/ruleset includes and the assigned Unity SDK. Only private copies remove NoWarn/warning exceptions and ruleset severity overrides, restoring compiler/analyzer defaults before warning4/warnings-as-errors. Default informational/style suggestions are not promoted into new requirements. Sources, references, analyzers, defines and assembly/output basenames remain intact.

Global analyzerconfig severity overrides are removed in private copies while non-diagnostic generator preferences, BOM/newlines, basename and global priority remain intact. Scoped analyzerconfigs without severity overrides retain their exact native path. Mixed scoped severity/generator policy currently fails closed with the exact path: relocating it could change generator scope, so it is never silently rewritten or ignored. Reports require `diagnosticPolicyVersion: native-default-diagnostics-v1`, per-assembly policy observations and unchanged native/private-policy file membership, size and modification time (not content hashes). Unknown layouts, missing inputs, diagnostics, changed inputs or incomplete coverage fail qualification.

Qualification uses up to four independent compilers by default, capped at half the logical CPUs and the actual response count. `--workers 1` selects serial operation; a positive `--workers N` selects an explicit concurrency budget. Each job reads unchanged native references and writes only its own private outputs. Reports remain in native discovery order, retain every assembly and unchanged-input/policy check, and record `parallelWorkers`, total, inventory and compiler durations. Repeated references share one invocation-local input observation; every unique path is validated again after compilation. Each path check uses one no-follow metadata read per component to detect symbolic links and directory junctions. No persisted result cache or cross-candidate skip exists. Warnings, timeouts, launch failures, changed inputs and incomplete coverage still fail.

Preserve qualification.json, private response/config copies and full compiler logs. No dependency feature or source/reference/analyzer input is excluded to obtain a pass. See [effective-policy evidence](Evidence/DiagnosticPolicyControls.json); earlier warning-flags-only results establish compiler and enabled-analyzer coverage, not removal of native analyzer severity suppression.

Unity's immutable-package native warn0 policy is reported separately rather than patched. This compiler qualification supplements actual native behavior/shader/runtime acceptance; it never substitutes for them or certifies sources that changed after the input snapshot. Keep evidence private where dependency paths or sources are licensed.

## Multiplayer dependency preparation

The optional installed-package profiles `fishnet_4_7_3_unity66` and `steamworks_net_2025_165_0_unity66_windows_x64` support the installer-qualified dependency graph. FishNet's official tag 4.7.3 has UPM version 4.7.2 and prepares as 4.7.3-geurts.1; exact contexts come from commit 73f30cf2425dc808a4f463f0a233d386010810b3. Latest upstream 4.7.4 has missing Yak methods and is not admitted. Steamworks.NET 2025.165.0 (SDK 1.65) prepares as 2025.165.1-geurts.1, retaining native binaries/signatures, callback roots and all upstream members. The newest verified compatible source is selected by Multiplayer's release metadata, not by a floating version or this profile name.

Prepare privately, retain originals/notices/GUIDs and adopt through the existing relative native UPM owner. Unknown or changed contexts remain blocks. No runtime/native Steam initialization or package acquisition is performed by these profiles. Compilation, actual native C# preparation and focused host/client checks are recorded in Validation.json; source admission alone is insufficient.
