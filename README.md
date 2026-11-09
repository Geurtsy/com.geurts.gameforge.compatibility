# Geurts Game Forge Compatibility

Required, vendor-free Editor preflight core for Geurts Game Forge. This 0.1.0 unreleased candidate keeps exact compatibility recipes, evidence boundaries and explicit preparation in one package. Minimum Unity: 6000.6.3f1.

Open **Tools > Geurts Game Forge > Compatibility**. Choose an existing source root and click **Validate**. **Prepare** creates a fresh private copy with reviewed changes and a neighboring hash-inventory proof. Import/select that prepared source through its licensed/vendor/UPM owner flow, then run full zero-warning compilation and required behavior checks. Source admission alone does not certify a project.

If vendor code prevents Unity compilation, use the included Python bootstrap before starting Unity. It requires an existing Python 3.10+ interpreter; nothing installs automatically. See [Preparation](Documentation~/Preparation.md).

Standalone and Editor API compatibility changes and warning visibility are separate, explicitly confirmed actions. They do not run on opening the window or on package installation. No God, Odin or Quantum Console is required to compile this prerequisite core. Normal Forge packages retain their own dependencies.

The [private source repository](https://github.com/Geurtsy/com.geurts.gameforge.compatibility) has a reviewed candidate branch. No main/tag release, catalogue adoption or consumer installation is implied. [API](Documentation~/API.md), [validation](Documentation~/Validation.md), and [profile provenance](Documentation~/Profiles.md) describe exactly what is implemented and checked.

Optional package profiles activate only for actually selected/installed dependencies. Source preparation never certifies native platform readiness; Windows x64-only profiles additionally require fresh actual Editor/target admission. The central catalogue currently contains 23 profiles and 184 exact file records. Sprite's six new native-authored metadata operations are an unadmitted test candidate: effective importer API/native C# preparation proof remains pending. Complete project/native/runtime qualification remains separate.
