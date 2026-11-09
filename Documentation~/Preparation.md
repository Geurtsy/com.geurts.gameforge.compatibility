# Private source preparation

1. Obtain the dependency through its authorized licensed/vendor owner. For QC, keep your licensed source private. Export a separate source tree outside the Unity project's Assets, Library and PackageCache folders. This package never distributes or uploads paid source.
2. In Unity choose that export and run Validate. If Unity cannot compile, run the bootstrap instead:

```powershell
python '<CompatibilityPackage>/Tools~/compatibility.py' profiles
python '<CompatibilityPackage>/Tools~/compatibility.py' validate --profile qc_2_6_7_unity66 --source 'C:/Private/QC-original'
python '<CompatibilityPackage>/Tools~/compatibility.py' prepare --profile qc_2_6_7_unity66 --source 'C:/Private/QC-original' --destination 'C:/Private/QC-prepared-unique'
```

3. Prepare requires a brand-new destination outside the source/core repository and installed/cache scopes. It preserves source BOM/newlines, unmodified members and original bytes; only exact admitted files change. Existing files, links, unfamiliar hashes, mixed newline styles, traversal and overlong paths are rejected. A late source race/write failure can leave a partial private output: originals remain intact. Inspect it and retry to a different fresh path; no automatic cleanup deletes it.
4. Retain the neighboring `<destination>.GeurtsCompatibilityPreparation.json` inventory proof. This is a prepared source snapshot, not an automatically created Git commit. Keep license/copyright notices. Use the dependency owner's explicit import/UPM source selection and immutable source workflow to adopt it. This package does not edit Assets, PackageCache, game manifests or global settings on your behalf.
5. In the native Editor inspect and explicitly confirm the coherent Standalone/Editor reference profile and visible warnings if needed. The Python tool never changes Unity settings.
6. Run complete unsuppressed compiler/shader qualification and required behavior tests. A green source admission report alone is insufficient. The reviewed private maintained FishNet owner is documented in [PrivateFishNetOwner](PrivateFishNetOwner.md); no automatic Core FishNet preparation profile is supplied. Other unknown dependencies remain outside declared profiles.

All source/catalogue updates are manual. Each teammate acquires licensed tools individually and explicitly prepares/adopts the same reviewed source cohort. Keep paid sources and proof containing private machine paths outside public repositories.

## Unsuppressed compiler qualification

After the actual selected Unity Editor has compiled the project, run the central explicit qualifier with that exact installed Editor path and a fresh private evidence destination outside the project:

```powershell
python '<CompatibilityPackage>/Tools~/qualify_compilers.py' --project 'C:/Private/DisposableUnityProject' --unity-editor 'C:/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe' --destination 'C:/Private/CompilerQualification-unique'
```

The tool never starts Unity or changes native/generated/cache responses. It inventories **every** discovered source-bearing actual Csc response, all source/reference/analyzer/additional-file inputs, sibling rsp2 layers, diagnostic-policy inputs/ruleset includes and the assigned Unity SDK. Only private copies remove NoWarn/warning exceptions and ruleset severity overrides, restoring compiler/analyzer defaults before warning4/warnings-as-errors. Default informational/style suggestions are not promoted into new requirements. Sources, references, analyzers, defines and assembly/output basenames remain intact.

Global analyzerconfig severity overrides are removed in private copies while non-diagnostic generator preferences, BOM/newlines, basename and global priority remain intact. Scoped analyzerconfigs without severity overrides retain their exact native path. Mixed scoped severity/generator policy currently fails closed with the exact path: relocating it could change generator scope, so it is never silently rewritten or ignored. Reports require `diagnosticPolicyVersion: native-default-diagnostics-v1`, per-assembly policy observations and unchanged native/private-policy input hashes. Unknown layouts, missing inputs, diagnostics, changed inputs or incomplete coverage fail qualification.

Preserve qualification.json, private response/config copies and full compiler logs. No dependency feature or source/reference/analyzer input is excluded to obtain a pass. See [effective-policy evidence](Evidence/DiagnosticPolicyControls.json); earlier warning-flags-only results establish compiler and enabled-analyzer coverage, not removal of native analyzer severity suppression.

Unity's immutable-package native warn0 policy is reported separately rather than patched. This compiler qualification supplements actual native behavior/shader/runtime acceptance; it never substitutes for them or certifies sources that changed after the input snapshot. Keep evidence private where dependency paths or sources are licensed.
