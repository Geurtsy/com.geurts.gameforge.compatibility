# Additional actual-game Unity source cohorts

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
