# Additional actual-game Unity source cohorts

Current 0.2.0 policy: historical rendering-core, URP and Shader Graph private outputs listed below are evidence only. Preparation rejects these profiles. Automatic checks retain official Unity packages and report custom rendering sources for separately reviewed migration.

These eleven profiles apply only to packages actually installed/selected. They add no mandatory imports, automatic updates, global defines or feature exclusions. Their exact source hashes, bounded transforms and output hashes live in the single package catalogue.

| Optional package | Original | Prepared | Owning revision |
|---|---|---|---|
| com.unity.collab-proxy | 2.13.6 | 2.13.7-geurts.1 | 1a8805e868df5e7cf7207fd0c4412444dcd6f9c0 |
| com.unity.learn.iet-framework | 6.0.7 | 6.0.8-geurts.1 | 1a8805e868df5e7cf7207fd0c4412444dcd6f9c0 |
| com.unity.netcode.gameobjects | 2.13.3 | 2.13.4-geurts.1 | 1a8805e868df5e7cf7207fd0c4412444dcd6f9c0 |
| com.unity.services.core | 1.18.0 | 1.18.1-geurts.1 | 1a8805e868df5e7cf7207fd0c4412444dcd6f9c0 |
| com.unity.services.multiplayer | 2.4.1 | 2.4.2-geurts.1 | 1a8805e868df5e7cf7207fd0c4412444dcd6f9c0 |
| com.unity.splines | 2.9.1 | 2.9.2-geurts.1 | 1a8805e868df5e7cf7207fd0c4412444dcd6f9c0 |
| com.unity.timeline | 6.6.0 | 6.6.1-geurts.1 | 1a8805e868df5e7cf7207fd0c4412444dcd6f9c0 |
| com.unity.visualscripting | 1.9.12 | 1.9.13-geurts.1 | 1a8805e868df5e7cf7207fd0c4412444dcd6f9c0 |
| com.unity.render-pipelines.core | 17.6.0 | 17.6.1-geurts.1 | 7ded5204ebb2f99e5bf779299389f5019affd02b |
| com.unity.render-pipelines.universal | 17.6.0 | 17.6.1-geurts.1 | 7ded5204ebb2f99e5bf779299389f5019affd02b |
| com.unity.shadergraph | 17.6.0 | 17.6.1-geurts.1 | 7ded5204ebb2f99e5bf779299389f5019affd02b |

The private Misc baseline is `fa6e39f5b80c584acf5dbaf38bec2d47e8bdf537`; Graphics uses exact shipped 17.6 baseline `4ed43074006f3a7bb172330e352b4ce3d8e7881f`, not a newer staging tree. The separate Splines 2.8.4 baseline is not substituted for the game's actual 2.9.1 source. Official archive hashes and full owner inventories are retained by the owning private source receipts.

The reviewed packet covers 103 source/manifest files. Its 22 actual native component compiler recipes pass with zero diagnostics and 9,815 unchanged inputs. Method/accessor, serialized-schema and default-value contracts are checked; legal, notice and metadata bytes remain untouched. Explicit existing defaults and declaration guards preserve intended storage/legacy usage; no dummy reads or warning filters are added.

One unused private trailing TilingJob field is removed. Fresh native job bindings and affected rendering/runtime behavior must regenerate and pass; the component packet does not certify job ABI or full native behavior. The complete combined game C# graph, native import/shader/serialization/render/runtime and publication gates remain required.

Rider is a normal explicit upstream update to official 3.1.0, not a private source transform. Its component proof includes the new AssemblyLoading source (43 sources, zero diagnostics); the new autoReferenced=false assembly definition needs a fresh native graph. It is recorded here rather than represented as a fake no-op repair. No project manifest is changed by Core.

See [Preparation](Preparation.md) for fresh private export/adoption and [Validation](Validation.md) for current acceptance limits. Earlier clean 37-assembly Forge evidence is historical and does not certify this larger actual-game graph.

## First-party repair cohort snapshot

These independently verified owning releases fix their own Forge code. Core records their evidence; it does not duplicate first-party implementation in vendor transforms. This is a repair-cohort snapshot, not a competing current package catalogue. Normal installation remains manually selected through the authoritative catalogue, with required acceptance and confirmations.

| Owning repair release | Immutable source | Existing minimum God |
|---|---|---|
| [com.geurts.gameforge.audio 0.9.6](https://github.com/Geurtsy/com.geurts.gameforge.audio/releases/tag/v0.9.6) | 6180f1448c3ab07293f3505b70995654659134cb | 0.38.3 |
| [com.geurts.gameforge.objectpooling 0.8.4](https://github.com/Geurtsy/com.geurts.gameforge.objectpooling/releases/tag/v0.8.4) | 3089e5d809ecd2c37e83f4fc4fce70bcd3072fc3 | 0.38.3 |
| [com.geurts.gameforge.saveload 0.4.2](https://github.com/Geurtsy/com.geurts.gameforge.saveload/releases/tag/v0.4.2) | 5c54778c75f897d425255342a1d397ff87aaad27 | 0.38.4 |
| [com.geurts.gameforge.settings 0.7.5](https://github.com/Geurtsy/com.geurts.gameforge.settings/releases/tag/v0.7.5) | 06c440c9432149bc3f2d22041215f9b2d138ab52 | 0.38.3 |

The existing minimum God dependencies are retained. Diagnostics and User Interface repairs are separate pending owning candidates at this checkpoint; no release is inferred from their component compiler success. These records do not certify the complete game's native/shader/runtime graph or override Core's appearance hold.
