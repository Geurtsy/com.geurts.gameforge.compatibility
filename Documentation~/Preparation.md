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
6. Run complete unsuppressed compiler/shader qualification and required behavior tests. A green source admission report alone is insufficient. Unknown project dependencies such as FishNet are outside these declared profiles until separately reviewed.

All source/catalogue updates are manual. Each teammate acquires licensed tools individually and explicitly prepares/adopts the same reviewed source cohort. Keep paid sources and proof containing private machine paths outside public repositories.
