// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;

namespace Geurts.GameForge.Compatibility.Editor
{
    /// <summary>Exact, independently authored transformation data; no vendor body is bundled.</summary>
    [Serializable]
    public sealed class CompatibilityOperation
    {
        public string kind;
        public string before;
        public string after;
        public int expectedMatches = 1;
    }

    /// <summary>One admitted source file and its exact normalized result, preserving source BOM and newline style.</summary>
    [Serializable]
    public sealed class CompatibilityFileProfile
    {
        public string path;
        public string[] inputNormalizedHashes;
        public string outputNormalizedHash;
        public CompatibilityOperation[] operations;
        public CompatibilityHashVariant[] additionalHashVariants;
        public string[] preparedManifestCanonicalHashes;
    }

    /// <summary>Exact paired source/output hashes for a distribution's metadata-preserving variant.</summary>
    [Serializable]
    public sealed class CompatibilityHashVariant
    {
        public string inputNormalizedHash;
        public string outputNormalizedHash;
    }

    /// <summary>A versioned compatibility recipe with exact source hashes, scope and licensing boundary.</summary>
    [Serializable]
    public sealed class CompatibilityProfile
    {
        public string identifier;
        public string name;
        public string sourceVersion;
        public string outputVersion;
        public string versionMarker;
        public string versionMarkerContains;
        public string notice;
        public bool privateLicensedSource;
        public CompatibilityFileProfile[] files;
    }

    /// <summary>One read-only source admission result, separate from compilation or whole-package readiness.</summary>
    public sealed class CompatibilityValidationReport
    {
        public string ProfileId { get; internal set; }
        public bool Admitted { get; internal set; }
        public bool AlreadyCompatible { get; internal set; }
        public string[] Findings { get; internal set; } = Array.Empty<string>();
        public string SourceFingerprint { get; internal set; }
    }

    /// <summary>Actual fresh-private-source output and its durable preparation proof.</summary>
    public sealed class CompatibilityPreparationResult
    {
        public bool Succeeded { get; internal set; }
        public string OutputRoot { get; internal set; }
        public string ManifestPath { get; internal set; }
        public string[] Findings { get; internal set; } = Array.Empty<string>();
    }

    /// <summary>Native project API and warning configuration observations; none certify compilation.</summary>
    public sealed class CompatibilityProjectReport
    {
        public bool SupportedEditor { get; internal set; }
        public bool RequiresChange { get; internal set; }
        public string CurrentProfile { get; internal set; }
        public string RequiredProfile { get; internal set; }
        public string CurrentEditorProfile { get; internal set; }
        public string RequiredEditorProfile { get; internal set; }
        public bool SuppressCommonWarnings { get; internal set; }
        public string Reason { get; internal set; }
    }

    /// <summary>Single package-owned data container used by Unity's supported JSON codec.</summary>
    [Serializable]
    internal sealed class CompatibilityProfileCatalogue
    {
        public int formatVersion = 0;
        public CompatibilityProfile[] profiles = Array.Empty<CompatibilityProfile>();
    }

    /// <summary>Durable raw-file inventory proof for preparation, never a claim of completed Unity validation.</summary>
    [Serializable]
    internal sealed class CompatibilityPreparationManifest
    {
        public int formatVersion = 1;
        public string profileId;
        public string sourceRoot;
        public string outputRoot;
        public string sourceFingerprint;
        public string preparedUtc;
        public string compilation = "Not checked";
        public bool privateLicensedSource;
        public CompatibilityPreparedFile[] files;
    }

    /// <summary>Exact before/after bytes of one privately copied source member.</summary>
    [Serializable]
    internal sealed class CompatibilityPreparedFile
    {
        public string path;
        public string inputRawHash;
        public string outputRawHash;
    }
}
