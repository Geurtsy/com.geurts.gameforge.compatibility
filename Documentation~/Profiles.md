# Profile scope and provenance

In 0.3.0 automatic repair considers exact installed profiles only. The three reviewed rendering profiles (rendering core, URP and Shader Graph) are executable through this owner. Preparation is conditional on an actually installed exact source and must retain all members, metadata and notices. Prior component evidence remains historical; current combined compiler/rendering acceptance is recorded separately. Unknown versions or missing/ambiguous patch contexts remain unchanged. Automatic mode does not install missing optional packages.

Normalization: strict UTF-8 with optional BOM; CRLF/CR/LF become LF without trimming. Output preserves the original BOM and consistent newline convention. Admission uses declared identity/version and bounded patch contexts with expected match counts, never source/output/manifest digests. Additional unrelated content is retained. Legacy digest profile fields are ignored. Prepared contexts make repeated preparation idempotent. Original older-Editor API branches remain where required.

| Profile | Source cohort | Intended prepared cohort | Scope |
|---|---|---|---|
| qc_2_6_7_unity66 | Licensed Quantum Console 2.6.7 original or exact prior eight-file repair | Private 2.6.7 Unity 6.6 source | Ten files; CurrentAssemblies, loaded assembly paths, current object-finding APIs, runtime development-build detection |
| ugui_2_6_0_unity66 | Unity uGUI 2.6.0, official baseline 0ae77e1f276862440a52cc8cee5f46ceb7ce70ae | 2.6.3-geurts.1 | Three Editor sources, serialized legacy font-data inspection API and manifest. Also accepts 2.6.2-geurts.1. The exact TextMeshPro declarations use the same condition as their callers. |
| input_1_20_1_unity66 | Input System 1.20.1, official baseline a934411756c8862cb0f54da514a9b7cc1c000a2b | 1.20.3-geurts.1 | Seventeen files including the manifest. Matches the optional UI field to the same compile condition as its uses. Also accepts the prior exact 1.20.2-geurts.1 output. |
| testframework_1_8_0_unity66 | Unity 6000.6.3f1 built-in Test Framework 1.8.0 source cohort | 1.8.1-geurts.1 | Two files including manifest; remove an unused private struct. Optional when the test package is present |

Unity-derived cohorts retain Unity Companion License and existing notices and are not official Unity releases. QC source is separately licensed and never bundled. Public recipes contain independently authored API transformations/tokens, not paid vendor source bodies. All unlisted source members are copied/inventoried but not certified by patch-context admission.

Standalone and Editor .NET Framework 4.8 form the exact Unity 6000.6.3f1 reference-profile candidate. This addresses an observed mixed netstandard reference graph; it does not guarantee other dependencies (including a game's FishNet graph) are warning-free. No warning suppression or API/feature exclusion is an acceptable substitute for complete qualification.

Input System Git-tag and registry manifest metadata may differ; preparation changes only the declared version and retains unrelated authored metadata. Native UPM `_fingerprint` metadata is not a source-admission or download-integrity gate. A registered package is identified by native package name/version and its declared patch contexts, not a cache directory digest. Complete original/output inventories record paths, file sizes and modification times for concurrent-change observations; these do not prove byte integrity. Run compiler and behavior acceptance after preparation.

Current inventory: 29 profiles and 324 reviewed file records. Reviewed rendering Core/URP17.6.0 prepare as17.6.3-geurts.1; Shader Graph prepares as17.6.1-geurts.1. Player-variant repairs use explicit existing defaults and borrowed read-only diagnostic views, preserving field identity/layout/resources and effective pipeline behavior. New-source qualification remains scoped to the recorded nonvisual checks.

## Multiplayer dependency preparation

The optional installed-package profiles `fishnet_4_7_3_unity66` and `steamworks_net_2025_165_0_unity66_windows_x64` support the installer-qualified dependency graph. FishNet's official tag 4.7.3 has UPM version 4.7.2 and prepares as 4.7.3-geurts.1; exact contexts come from commit 73f30cf2425dc808a4f463f0a233d386010810b3. Latest upstream 4.7.4 has missing Yak methods and is not admitted. Steamworks.NET 2025.165.0 (SDK 1.65) prepares as 2025.165.1-geurts.1, retaining native binaries/signatures, callback roots and all upstream members. The newest verified compatible source is selected by Multiplayer's release metadata, not by a floating version or this profile name.

Prepare privately, retain originals/notices/GUIDs and adopt through the existing relative native UPM owner. Unknown or changed contexts remain blocks. No runtime/native Steam initialization or package acquisition is performed by these profiles. Compilation, actual native C# preparation and focused host/client checks are recorded in Validation.json; source admission alone is insufficient.

## Unity Version Control and Unity Pipeline

The exact Unity Version Control 2.14.0 source prepares as 2.14.1-geurts.1. Its existing diff, navigation and branch features remain available. The recipe removes seven unreferenced private fields and gives four retained private fields their existing defaults explicitly.

Unity Pipeline 1.0.1 prepares as 1.0.2-geurts.1. Its push-verifier declaration follows the existing Player-only construction and verification locations.

## Unity Pipeline Player-only verifier field

`unity_pipeline_1_0_0_pre_1_editor_field` conditionally prepares installed `com.unity.pipeline` 1.0.0-pre.1 as 1.0.0-pre.1-geurts.1. It adds `#if !UNITY_EDITOR` around the field whose construction and verification calls already exist only in the Player branch. Editor and Player push behavior is preserved. Package identity/version, one exact declaration and one version context are required; unfamiliar contexts fail. All other members, notices and metadata remain intact. Full compiler and native behavior acceptance remains separate.
