# Validation status

## Compatibility 0.6.9 compiler input inventory

The qualifier reads each unique file's metadata before and after all compiler invocations. Each pass checks its ancestor directories and confirms their identities after collecting file metadata. Same-path directory replacement fails validation. A matched metadata benchmark on 7,771 game compiler inputs returned identical observations. The median was 3.59 seconds for the earlier scan and 0.46 seconds for the revised scan. See the [release evidence](Validation.json) for the complete compiler check.

## Compatibility 0.6.8 Windows source replacement

The [current validation record](Validation.json) tracks the candidate's cross-volume replacement and rollback evidence.

## Compatibility 0.6.7 inventory checks

The standalone host inventories paths and stamps in one pass. [0.6.7 release evidence](Validation.0.6.7.json).

## Compatibility 0.6.6 release checks

The existing Windows release job uses the shared committed Unity metadata action. Unity 6000.6.10f1 passed 5 focused Editor checks for this package. The shared fixture compiled 31 assemblies with zero default C# diagnostics. [0.6.6 candidate evidence](Validation.0.6.6.json).

## Host path observations in 0.6.5

One no-follow metadata read identifies symbolic links and Windows directory junctions in each path component. Missing output paths still require checks of their existing ancestors. The Windows fixture refused a directory junction and both existing and missing descendants.

Four alternating scan pairs over 5,484 real compiler input paths measured medians of 2.72 and 1.58 seconds. In one sequential 103-assembly Unity 6000.6.10f1 replay pair, input inventory took 6.25 and 3.48 seconds. The replays retained identical compiler inputs and private arguments with zero diagnostics. The exact Git candidate also imported and passed strict Editor compilation in a separate minimal project. [Scope and results](Validation.0.6.5.json).

## Compiler-path screening in 0.6.4

The paired Windows Unity 6000.6.10f1 fixture walked 1,097 native compiler paths and five synthetic root-layout controls. Both implementations found the same two distinct roots. Median processing time was 13.46 ms before and 2.42 ms after per scan. Separate allocation samples recorded 19,848 and 83 managed allocation events per scan.

The automatic discovery check selected the same three prepared packages and preserved the manifest. All 31 Editor tests and 33 host checks passed. The complete 15-assembly compiler replay retained default diagnostics with zero warnings or errors. [Exact-scope evidence](Validation.0.6.5.json).

## Automatic discovery profile reuse in 0.6.3

The same Unity 6000.6.10f1 Windows x64 Editor admitted the same three profiles before and after the change. Nine alternating sample pairs measured a median of 110.93 ms versus 88.91 ms per discovery scan. Separate-process timings varied. The isolated 16-assembly compiler closure passed with zero diagnostics and unchanged inputs.

An eight-package fixture covered prepared Git sources, a blocked native target, an ambiguous source, and an unreviewed version. It reduced catalogue loads from seven to one while retaining all four native observations and both prepared-source checks. The fixtures measured discovery without dispatching preparation or package adoption. See [Validation.json](Validation.0.6.5.json) for the source and limits.

## Completed preparation while the Editor is busy in 0.6.2

The exact completed-preparation branch retained one task across 10,000 busy updates in a .NET 8.0.21 fixture. It previously allocated 720,000 bytes replacing that task. The updated branch allocated zero bytes. Idle adoption, pause, errors and the already-compatible result matched the previous behavior. The reload lock released once in each case.

Unity 6000.6.10f1 compiled the isolated package and its test dependencies. Strict qualification passed all four source-bearing assemblies with zero diagnostics and unchanged inputs. The fixture exercised the repair decision with Editor-state doubles. It did not dispatch native package adoption or update a game project. See [Validation.json](Validation.0.6.5.json) for the tested implementation.

## Unity dependency diagnostics in 0.6.1

An isolated ComeSwimWithMe snapshot used Unity 6000.6.10f1 with Windows x64 selected and the reviewed native reference settings. The native probe verified that Unity registered and admitted local Unity Version Control 2.14.1-geurts.1, Unity Pipeline 1.0.2-geurts.1 and uGUI 2.6.3-geurts.1. Host preparation preserved all members, original bytes and metadata, including the upgrade from prior prepared uGUI 2.6.2-geurts.1.

Native compilation completed with zero compiler diagnostics. The strict qualifier covered the same 115 source-bearing assembly identities as the baseline and reported zero diagnostics with unchanged inputs and diagnostic policies. The baseline recorded eleven Unity Version Control, one Unity Pipeline and three TextMeshPro Editor diagnostics. See [Validation.json](Validation.0.6.5.json) for exact implementation and preservation evidence. This fixture does not exercise a Windows player or a live project installation.

## Unity 6000.6.10f1 admission in 0.6.0

The exact Git candidate passed a Windows Unity 6000.6.10f1 native fixture with StandaloneWindows64 selected. The normal automatic flow established the Standalone and Editor reference profiles, enabled visible warnings and changed the prior prepared Input System 1.20.2-geurts.1 to the local 1.20.3-geurts.1. Native cancellation retained the observed settings. The old source produced one unused-field diagnostic before adoption. The new source keeps the UI label under the same compile condition as its existing uses.

The native upgrade retained all 2,067 members. Only the expected declaration and package manifest changed, with no metadata changes. Host preparation also validated exact stock 1.20.1, preserved the original bytes and metadata, and prepared all 17 declared files. A cold rebuild after adoption completed without compiler warnings or errors. The strict default-diagnostic qualifier compiled all six actual source-bearing responses with zero diagnostics and unchanged inputs and policy copies. See [Validation.json](Validation.0.6.5.json) for the implementation commit and scope.

This fixture covers the independent core and Input System without Unity UI. Whole-game dependencies, player compilation and native services require their owning evidence.

## Compiler qualification 0.5.0

Bounded concurrent qualification retains all native source/reference/analyzer inputs, default diagnostic severity, warning4/warnings-as-errors, private output identity and final input observations. New host failure/race cases and a matched real compiler closure comparison are recorded in Validation/CompilerPerformance. Prior C# and compatibility-profile behavior remains bound to its original evidence; only the package version literal changes in Editor code.

A single Windows Unity 6000.6.8f1 serial-then-parallel comparison on the same stopped candidate checked 107 assemblies and 6317 unique inputs with zero diagnostics and identical compiler arguments. Qualification took 314.12s versus 106.73s; native original capture took 81.62s versus 4.82s for 213 files with identical manifests. Filesystem warmth and host load may affect timing; this does not measure a whole Unity rebuild or guarantee every queue request duration.

## Input System Player 0.4.2

Core 17.6.0 prepares as 17.6.3-geurts.1. The exact multiplier InputAction field keeps its name, type, location and null default; all registration/use callbacks remain. An internal borrowed diagnostic getter keeps the field meaningful when rendering-debugger UI is compiled out. No feature, warning or dependency input is excluded. Host preparation and three malformed-source controls pass; native public Prepare matches all 3107 raw host output members with retained metadata. The real Windows x64 Development Mono High-stripping build has zero warnings/errors, and all 144 actual source-bearing compiler responses pass default-diagnostic qualification with unchanged inputs and zero diagnostics. Prior results below retain their original inputs and scope.

## Unity Pipeline 0.4.1

The optional Unity Pipeline 1.0.0-pre.1 profile changes only its Player-only verifier declaration and package version. All 778 source members and Unity metadata are preserved, with exactly those two changed files. Missing/duplicate declaration and wrong-version cases are refused; prepared output is readmitted. Both original and prepared Player conditional branches compile with the assigned Unity SDK and default diagnostics. This is not a native Player build or push/network behavior test.

The existing native compiler adapter rebuilt the actual Merchant's Gambit/menu project at Unity 6000.6.8f1 with candidate `2351f29e74dacd87a18c4bfb54472139d8b1b64d`. All 106 actual C# assemblies passed complete default-diagnostic qualification with zero diagnostics and unchanged inputs/policy copies. The prior unmodified package failed exactly one CS0169 diagnostic; no warning filter or feature exclusion was added. The original compiler attempt remains retained privately. The existing native MainMenuVerification.Run also passed its navigation, Settings, input-policy and isolated save/load assertions with the prepared dependency.

A separate newly authored native preparation helper launch was rejected by automatic approval review, including after explicit user confirmation, with only “blocked by policy.” That helper was not executed and no native C# Prepare parity pass is claimed for this profile. Actual project compiler and existing menu assertions provide separate acceptance through existing supported adapters; no rejected helper is substituted or reported as passed. Other platform, rendering, Player and physical/network feature scopes remain unverified.

## Automatic repair 0.3.0

Current nonvisual qualification is recorded in Validation.json: 29 host checks, 28 native Core cases, actual native Core/URP Prepare with complete raw Python/C# parity and original preservation, supported relative UPM adoption, and the complete recorded default-diagnostic compiler closure. Core and URP outputs are17.6.2-geurts.1; Shader Graph remains17.6.1-geurts.1. The standalone build reports zero warnings/errors. Source admission uses versioned contexts/counts, not digests. Visual checks are not performed or required. Unperformed native Steam and other feature/platform scopes remain explicit. Earlier receipts below retain their original source/results; they do not certify current behavior.

The first-install negative control confirmed that neither newly installed source nor a precompiled Editor assembly initializes when unrelated compilation errors prevent the first domain load. Automatic repair requires its independent assembly to load first; the normal flow requires no Python or executable selection. Historical receipts and appearance waivers below remain bound to their original sources/releases and are not current automatic-feature acceptance.

## Historical evidence

## Current 0.1.1 correction

The uGUI manifest preparation token now matches the actual reviewed Unicode input. Native canonical admission uses the existing C# ASCII-escaped representation. Input/output source hashes remain unchanged. The actual SDK export prepares successfully with original files preserved. Fresh native prerequisite admission and compiler evidence are required for this update; older receipts below retain their original scope.

## Historical 0.1.0 acceptance

Current 0.1.0 release eligibility is recorded in [the source-bound release receipt](Evidence/Release0.1.0.json). Visual acceptance is explicitly user-waived, not passed, following “Ignore visual checks and push. Continue live queue.” Desktop control remains stopped. Compiler and functional gates were not waived. Remote publication and consumer installation are verified separately.

The historical evidence below retains its original scope. Current coverage adds the complete production native/default-diagnostic 192-assembly closure (zero diagnostics, 13,041 inputs unchanged), DX11 Linear shader qualification (zero diagnostics), 67-frame boot/campaign smoke, and all 32,490 prepared source members unchanged through repeat import and runtime checks. Core C# and the corrected qualifier remain byte-identical to their recorded source identities. Sprite source admission uses exact native-authored canonical metadata, 251-member golden parity, preserved identity/geometry/PNGs and native import idempotence. Its additional numeric getter and Sprite-specific C#Prepare probes remain unrun; those extra probes are neither passed nor waived and are not prescribed owner release gates. No sentinel-equivalence claim is made.

Implemented: independent C# core/API/window, shared-theme bootstrap, four base plus nineteen conditional optional source profiles, native explicit profile/warning actions, standalone Python admission/preparation, safe fresh private output and provenance proofs.

Verified so far: own Editor C# source compilation against Unity 6000.6.3f1 native/.NET references with no God/Odin/QC references, warning level 4 and warnings-as-errors; no C# diagnostics. Ten authored host safety tests pass (including distribution-metadata preservation). Actual four-cohort private golden preparation passed across32exact transformed files and4,854inventoried members, with original bytes unchanged. The normal Input registry distribution also prepares without stripping unrelated metadata. Native core-only source/golden/cancel/missing-prerequisite checks passed; actual native C#Prepare passed four checks for QC and registry Input source preservation/existing-output conflicts. Full raw C# and Python outputs match across2,655copied source members. The independent core-only fixture's complete two-assembly native Csc response closure qualifies at warn4/warnaserror with zero C#diagnostics and all source/reference/analyzer/response inputs unchanged.

Not verified by source admission: complete project/dependency/compiler/shader closure, real rendered UI/physical interactions, commercial license ownership, game behavior, release/catalogue publication. The consumer owner separately tests declared dependency fixes; Dreadvault's broader closure has additional blockers. No historical warn0 fixture qualifies as strict zero-warning proof.

Unity itself appends `-warn:0` for immutable Git package native compilation, even after visible warnings are enabled. That native default was observed and was never rewritten. The separate compiler evidence copies every actual source-bearing response outside the project, preserves source/reference/define/analyzer inputs, removes all warning filters/exceptions from those private copies, redirects all outputs privately and applies warning4/warnings-as-errors. It is independent unsuppressed qualification, alongside native behavioral checks; it does not claim Unity's original flags became strict. The historical host suite had fifteen checks. The current suite passes25checks:11preparation,8compiler-qualification and6Steam-transform safety cases.

The disposable native profile probe initially attempted two Apply actions within one Editor invocation; the second correctly refused while recompilation was active. Subsequent isolated actions established both native Framework4.8 settings and visible warnings. The shipped probe requires exactly one explicit profile action per idle launch. No live project settings were changed by these tests.

See Validation.json for source revision, evidence SHA values and separate limits. Public source contains no QC vendor bodies; full private prepared sources and native cache logs remain outside this repository.

Core434176a native UPM correction passed all three real registered Git-package manifest cases and changed fingerprint/name/new-key/unregistered-root negatives without modifying installed/cache files. Host operation declarations now use provider none, because independently invoked host tools are not God automation providers. Compiler qualification also inventories each sibling rsp2, preserves its pathmap/inputs/options, redirects outputs from both response layers and applies final warning 4/error arguments last. Native invocation uses noconfig/nostdlib, preventing implicit compiler-response configuration.

Copied qualification preserves each original output basename, including the DLL assembly identity, reference DLL, PDB and documentation outputs. Unique private directories change output location only, retaining InternalsVisibleTo and source-generator assembly semantics. A dedicated regression and fresh actual two-assembly qualification pass cover this boundary.

## New conditional profile and native-target candidate

The new optional-profile/native-target hook changes Core C# identity beyond the earlier 434/619 source. Historical core-only and 37-assembly evidence remains bound to those exact prior inputs. Fresh focused compilation/native admission and source-only preparation checks now pass for the changed implementation; historical results are not rebound.

Seven additional Unity2D/Cinemachine source profiles cover 36 exact files. Component proof is nine compiler recipes with zero diagnostics and unchanged inputs, eight headless native behavior checks with zero captured diagnostics, and 3,023-member raw golden preparation parity. Initial optional HDRP assembly-reference observations remain a separate fresh-graph limitation. These profiles are conditional, not mandatory packages. See [scope and pins](OptionalUnityPackages.md).

## Current db8 executable and profile evidence

Current Core Editor source is bound byte-for-byte to `db8c79417a1870ec7ae6c86e20418a2dceb175df`: all five Editor C# files match the actual Git-resolved native package. Complete actual Core-only native Csc closure passes 2/2 with zero diagnostics and 316 unchanged inputs. One original native package response ends in warn0; only private complete-response copies remove filters and apply warning 4/error. Source/reference/analyzer/rsp2/assembly identity is preserved. Inputs remain unchanged after the native Editor exits.

Two scoped native invocations pass 12/12 and 11/11, with 23 unique checks and zero captured check-time diagnostics/exit0. This is not presented as a single 23-test run. Actual WindowsEditor/X64/StandaloneWindows64 observation, closed rejection/unknown/legacy matrix, absent optional packages/independent first installation, canceled settings and fresh installed-requirement inspection pass. C#Prepare reproduces the raw golden outputs for all 19 new optional source profiles:27,850members with original preservation and existing-output refusal. Steam's 284 members use the explicitly documented original-newline/BOM policy; its proof records nativeRequirementsChecked=false/windows_x64 rather than certifying a target.

All 22 current host safety checks and source metadata/evidence validation pass. The candidate CI on db8 is green. This supersedes earlier pending statements only for the stated Core hook/source preparation/compiler scope. It does not supersede the physically stopped appearance matrix, whole-game/native import/job/render/shader/network/player gates, or manual installation/release boundaries. The historical candidate receipt retained `publicationReady=false`; the current release receipt supersedes that publication decision using the explicit visual waiver and additional nonvisual production proof.

## Effective diagnostic policy correction

The current Sprite profile additionally contains six exact Unity6000.6.3-authored TextureImporter metadata migrations, increasing the current inventory to23profiles/184file records. The initial test-candidate receipt for Sprite1.0.2-geurts.1 is preserved below; current source admission is described at the top of this document. All251Python prepared members match the isolated owning golden; raw PNGs, GUID/internalID/spriteID and authored geometry metadata are preserved, and unknown GUID/name-file-ID mutations are refused without source changes. This does not establish effective importer semantics: `nativeEffectiveImporterApiVerified=false`, `nativeCSharpPrepareVerified=false`, and `publicationReady=false`. In particular no aniso/mipBias sentinel-equivalence claim is made. The first isolated native probe exited before testing at package resolution; a corrected full-pin launch was rejected by automatic review with only `blocked by policy`. No alternate launch was attempted. The separately prepared manual API probe is not executed. Core Editor and diagnostic qualifier bytes remain unchanged; only catalogue data and the exact inventory count in the source validator change. Detailed raw/native-producer/golden evidence is in `Validation/SpriteNativeMetadataCandidate/HostGolden.json`.

The earlier copied-response results above removed warning flags but retained native rulesets. A real Unity SDK/analyzer negative control proves that ImmutablePackage.ruleset can suppress UAC1001 even with warning4/warnings-as-errors. Explicit analyzerconfig severity=None can do the same. Those historical results are limited to compiler and enabled-analyzer diagnostics; they are not rebound as fully default-severity qualification.

The corrected host qualifier restores default diagnostic severity only in private response/global-config copies. Native policy files/includes remain hash-bound and unchanged. Source/reference/analyzer membership, defines, non-diagnostic generator preferences and output assembly identity remain intact. Mixed scoped severity/generator configurations fail visibly rather than changing their scope. Fresh controls catch deliberate compiler and Unity-analyzer warnings, prove actual global/scoped generator-option consumption and retain a deliberately informational diagnostic as nonblocking. The complete current two-assembly native Core response closure also passes under the corrected policy. See [source-bound control evidence](Evidence/DiagnosticPolicyControls.json). That original receipt predates the subsequently recorded production 192/default-severity closure and explicit visual waiver; its source evidence remains unchanged.

The additional documentation/evidence/probe-entrypoint successor retains these exact five Editor C# and 177 profile-file data bytes. The first native invocation tested the full guard/initial preparation path; the second entrypoint tested only the additional preparation pairs, avoiding repeated unrelated checks. See CurrentNativeCoreQualification.json and CurrentNativeRequirements.json under Evidence.

## uGUI Player branch follow-up

The actual Diagnostics player build exposed an additional serialized legacy font field used only by Editor migration. The updated uGUI recipe prepares 2.6.2-geurts.1: it preserves that field name, type and references, adds a read-only legacy-data inspection property, and uses the same property in existing Editor migration. Active runtime fallback selection remains unchanged. This increases the current catalogue to 23 profiles and 178 file records; prior 177-file evidence remains historical. [Original-preservation golden](Validation/UguiPlayer262/HostGolden.json) and [actual Editor/Player compiler recipes](Validation/UguiPlayer262/EditorPlayerCompile.json) pass. Actual native C# preparation matches all 1,395 raw Python output members; four native checks preserve the legacy serialized field, ordered persistent references and the separate active fallback table across a native serializer roundtrip. See [native golden parity](Validation/UguiPlayer262/NativeGoldenParity.json) and [serialization checks](Validation/UguiPlayer262/NativeSerialization.json). The first test used ephemeral references and failed its JSON identity assumption; the corrected persistent-asset test passes. No whole-player/render acceptance is claimed.
