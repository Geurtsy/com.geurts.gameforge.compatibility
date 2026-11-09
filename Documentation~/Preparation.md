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

The tool never starts Unity or changes native/generated/cache responses. It inventories **every** discovered source-bearing actual Csc response, all source/reference/analyzer/additional-file inputs, including sibling rsp2 options/inputs and the actual assigned Unity SDK. It compiles private response copies with all NoWarn/warning exceptions removed and warning4/warnings-as-errors, redirects outputs outside the project, and checks all inputs remain byte-identical afterward. An unknown compiler layout, missing input, failed assembly, diagnostic, changed input or incomplete closure fails qualification. Preserve qualification.json, private copied responses and compiler logs. No dependency feature or source/reference input is excluded to obtain a pass.

Unity's immutable-package native warn0 policy is reported separately rather than patched. This compiler qualification supplements actual native behavior/shader/runtime acceptance; it never substitutes for them or certifies sources that changed after the input snapshot. Keep evidence private where dependency paths or sources are licensed.
