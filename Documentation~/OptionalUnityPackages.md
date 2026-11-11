# Optional Unity package source cohorts

These seven package profiles apply only to actually selected/installed packages. They add no mandatory installation or Forge release updates. Core remains the independent prerequisite. Its automatic known-source repair flow applies to actually installed admitted sources; use explicit private Prepare for exceptional bootstrap recovery; licensed/vendor source and all original notices remain private with their owner.

| Profile | Original source | Prepared source |
|---|---|---|
| 2d_aseprite_6_0_0_unity66 | 6.0.0 | 6.0.1-geurts.1 |
| 2d_common_15_0_0_unity66 | 15.0.0 | 15.0.1-geurts.1 |
| 2d_psdimporter_15_0_1_unity66 | 15.0.1 | 15.0.2-geurts.1 |
| 2d_sprite_1_0_0_unity66 | 1.0.0 | 1.0.2-geurts.1 (native-authored metadata; scoped source admission) |
| 2d_tilemap_1_0_0_unity66 | 1.0.0 | 1.0.1-geurts.1 |
| 2d_tooling_4_0_1_unity66 | 4.0.1 | 4.0.2-geurts.1 |
| cinemachine_6_6_0_unity66 | 6.6.0 | 6.6.1-geurts.1 |

The registry source versions above are the latest compatible with the selected Unity 6000.6 baseline at review time; the newer 2D releases require 6000.7 and were not silently substituted. Sprite, Tilemap and Cinemachine use exact 6000.6.3f1 Editor-built-in source, not a similarly named registry release. In particular the game actually resolves Cinemachine 6.6.0 despite a 3.1.7 manifest entry.

Private owning source: baseline `3cbfd4633b768a88d30f9397a021668e49315fef`, repaired code `5e5b036cb4a94c28d9ff10b77c95236691733f18`, evidence-only descendant `977109ef1a6073522af08c40406ee9a95bce54eb`. No vendor-fork remote is configured or invented. The source provenance record retains official registry archive SHA-1/SHA-256 and Editor identity. All 3,023 original source/media/legal/meta members remain; 705 original native compiler sources matched the immutable game snapshot.

The 43 source operations remove 44 diagnostics. Nine actual affected native compiler recipes pass with zero diagnostics while retaining all references, defines, analyzers, rsp2 options and assembly identities; all 1,695 recorded inputs remained unchanged. Every one of the 36 profile outputs matches the reviewed source, and private Prepare reproduces all 3,023 raw golden members while leaving originals unchanged. Raw Git blob export was used for golden input: a Git archive/export can apply newline conversion and is not assumed to preserve original raw bytes.

Eight focused headless Unity 6000.6.3f1 checks pass with zero captured diagnostics: actual Aseprite/PSD importer persisted keys, Tilemap legacy flag/TileSet collection, populated/absent sample JSON, actual camera fallback and inactive discovery, and PSB import/plugin decoding. The fixture explicitly selects the actual game's Splines 2.9.1-derived cohort `173f51aa837705bc66d7a9281e77819179095c1b`; its minimum 2.8.4 source has separate UAC1018 defects and is not claimed clean.

Serialized names/types/attributes/defaults remain intact. Three reflection-addressed or legacy fields use internal storage with explicit defaults; actual native persistence verifies those keys. Dead nonserialized declarations are removed without inventing reads. Cinemachine keeps Camera.main priority and inactive filtering, uses the supported arbitrary fallback/all-camera API, and preserves earlier-host branches.

This is component source/behavior evidence. Initial fresh import logged unresolved optional HDRP assembly references; no unrelated HDRP installation or feature exclusion was used to hide them. Full fresh native artifact, all-game compiler/shader/runtime/player and appearance acceptance remain separate. The earlier clean 37-assembly Forge graph does not certify these changed Core sources or the 192-assembly game. See [validation](Validation.md) and the package-owned evidence summary.
