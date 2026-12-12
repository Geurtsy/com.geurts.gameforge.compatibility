# Geurts Game Forge Compatibility

Version **0.6.10** automatically applies reviewed local compatibility fixes when Unity opens and packages change. No Python, executable picker or source-folder selection is needed in the normal flow. Minimum Unity: 6000.6.3f1; automatic repairs are reviewed for Unity 6000.6.3f1, 6000.6.8f1 and 6000.6.10f1.

Open **Tools > Geurts Game Forge > Compatibility** to see progress, reasons for blocked repairs, or pause automation for this project. Work waits for idle Edit Mode. Repeated events are coalesced and interrupted adoption is journaled instead of blindly repeated. Retry is an exceptional recovery action after resolving a block.

Exact known package sources are copied and prepared under the current user's private local application-data `GeurtsCompatibility` folder. Native Unity Package Manager selects a project-relative copy below `Packages/GeurtsCompatibility/`; repaired package sources travel with the project. Library/PackageCache is never patched. Private original/preparation proofs remain in local application data. Licensed Quantum Console C# repairs retain private originals and existing `.meta` files. No paid source is bundled or uploaded. Absent optional packages are not acquired. Forge release updates remain manual.

The exact reviewed Standalone/Editor API profile and visible compiler warnings are applied automatically. Unknown/custom sources are preserved with a reason. Installed URP, rendering core and Shader Graph may be repaired through exact reviewed Compatibility profiles. Private managed output preserves upstream notices, all source members and Unity GUIDs. Unknown versions and missing or ambiguous patch contexts fail closed; no pipeline migration or unreviewed fork is authorized. The unchanged zero-warning and native rendering gates still apply.

**First-install limit:** Unity must load Compatibility's independent Editor assembly before automation can run. Existing errors preventing that first domain load require bootstrap recovery. The collapsed advanced tools and [preparation guide](Documentation~/Preparation.md) cover this exception. This core has no God, Odin or Quantum Console assembly dependency.

Source repairs do not certify full project compilation, rendering or runtime behavior. See the [API](Documentation~/API.md), [validation](Documentation~/Validation.md) and [profile provenance](Documentation~/Profiles.md). Owning [source and releases](https://github.com/Geurtsy/com.geurts.gameforge.compatibility) are private; consumer installation remains separate.

## Changes

- **0.4.2:** Preserves the Core multiplier input action in stripped Windows Players with Input System enabled. Core 17.6.0 prepares as 17.6.3-geurts.1; reprepare from the retained original. Native/host parity and a real Windows networking build qualify the reviewed change.

- **0.4.1:** Optional Unity Pipeline 1.0.0-pre.1 preparation guards a Player-only verifier declaration; all Player behavior and metadata remain intact. See the current scoped validation record.

- **0.3.0:** Reactivates exact reviewed URP/Core and required Shader Graph preparation through the normal independent automatic repair owner, with source-preserving native UPM adoption and explicit qualification limits.

- **0.2.0:** Automatic startup/package-change repairs, private local UPM adoption, licensed C# repairs with original retention, project pause/status/recovery, interrupted-operation guards and protection of official Unity rendering packages.
- **0.1.1:** Corrected uGUI Unicode replacement and canonical prepared Git manifest admission.
- **0.1.0:** Independent source admission, exact preparation profiles and compiler qualification tools. Historical validation and its appearance waiver remain scoped to that release.
