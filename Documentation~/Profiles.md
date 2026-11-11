# Profile scope and provenance

In 0.3.0 automatic repair considers exact installed profiles only. The three reviewed rendering profiles (rendering core, URP and Shader Graph) are executable through this owner. Preparation is conditional on an actually installed exact source and must retain all members, metadata and notices. Prior component evidence remains historical; current combined compiler/rendering acceptance is recorded separately. Unknown versions or edited profile members remain unchanged. Automatic mode does not install missing optional packages.

Normalization: strict UTF-8; strip optional BOM only for normalized SHA-256; CRLF/CR/LF become LF with no trimming. Private output preserves the input's BOM and consistent newline convention. Every transformation checks expected context count and exact output hash. Original older-Editor API branches remain where the reviewed cohort requires them.

| Profile | Source cohort | Intended prepared cohort | Scope |
|---|---|---|---|
| qc_2_6_7_unity66 | Licensed Quantum Console 2.6.7 original or exact prior eight-file repair | Private 2.6.7 Unity 6.6 source | Ten files; CurrentAssemblies, loaded assembly paths, current object-finding APIs, runtime development-build detection |
| ugui_2_6_0_unity66 | Unity uGUI 2.6.0, official baseline 0ae77e1f276862440a52cc8cee5f46ceb7ce70ae | 2.6.2-geurts.1 | Three Editor sources, serialized legacy font-data inspection API and manifest; preserve font references/runtime fallback while fixing Editor and Player diagnostics |
| input_1_20_1_unity66 | Input System 1.20.1, official baseline a934411756c8862cb0f54da514a9b7cc1c000a2b | 1.20.2-geurts.1 | Sixteen files including manifest; genuine field initialization/dead-field/property storage fixes and runtime development guard |
| testframework_1_8_0_unity66 | Unity 6000.6.3f1 built-in Test Framework 1.8.0 source cohort | 1.8.1-geurts.1 | Two files including manifest; remove an unused private struct. Optional when the test package is present |

Unity-derived cohorts retain Unity Companion License and existing notices and are not official Unity releases. QC source is separately licensed and never bundled. Public recipes contain independently authored API transformations/tokens and hashes, not paid vendor source bodies. All unlisted source members are copied/inventoried but not certified by these hashes.

Standalone and Editor .NET Framework 4.8 form the exact Unity 6000.6.3f1 reference-profile candidate. This addresses an observed mixed netstandard reference graph; it does not guarantee other dependencies (including a game's FishNet graph) are warning-free. No warning suppression or API/feature exclusion is an acceptable substitute for complete qualification.

Input System Git-tag and registry distributions share all15declared C#hashes. Their manifest metadata differs; the catalogue contains an exact paired input/output hash variant for the official registry manifest. Only the version changes, retaining all unrelated metadata. Unity6000.6.3f1 built-in uGUI and TestFramework manifest hashes match the declared Git/source baselines.

Native registered Git packages may contain Unity UPM's appended `_fingerprint` plus whitespace/JSON string-escape reformatting. Native Validate admits only an exact registered Git resolved root, prepared version, matching native cache-leaf fingerprint and an exact reviewed canonical authored manifest after removing that single reserved final field. Every other key/value/token remains bound to the authored canonical hash; raw actual files remain inventoried. Private source Prepare/host Validate retain exact paired byte-normalized hashes and never strip metadata or patch installed sources.

## Conditional package profiles

The additional Unity 2D and Cinemachine profiles are optional and activate native inspection only when their exact package identity is actually registered. They do not install a package or add mandatory dependencies. Select Validate/Prepare explicitly for an exported source tree. See [optional package evidence](OptionalUnityPackages.md) for exact source versions, owner pins and limits.

Profile metadata `optionalInstalledPackageIdentity` selects this conditional registration; `requiredNativeTarget` is empty or a closed native prerequisite such as `windows_x64`. Host and C# source Validate/Prepare always report native requirements as unchecked. Native admission and confirmed reference-profile Apply inspect actual current platform, process architecture and build target again; they never switch them automatically. Unknown requirements or unknown installed source versions fail visibly.

The Steamworks.NET source/target boundary is specified in [Steam source profile](SteamSourceProfile.md). Eleven additional actual-game Unity cohorts and the normal official Rider update are recorded in [additional Unity packages](AdditionalUnityPackages.md). Their component source/schema checks do not replace the pending combined native graph and affected runtime/job/render evidence.

The maintained game's FishNet owner/receipt and explicit private adoption boundary are centralized in [Private FishNet owner](PrivateFishNetOwner.md). This documentation does not add a fake automated preparation profile or redistribute vendor code.

The uGUI 2.6.2 profile repairs the reviewed C# diagnostics and preserves legacy data. Cold IL2CPP conversion at the verified Editor baseline still has three large-method warnings; see the [source-bound build limit](Validation/TmpIl2CppCold/README.md). Source admission is separate from build acceptance. The initializer prototype is not admitted.
