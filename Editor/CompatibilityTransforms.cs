// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Text.RegularExpressions;

namespace Geurts.GameForge.Compatibility.Editor
{
    /// <summary>Independent public-API transformation algorithms; original vendor lines are captured only from the user's admitted private source.</summary>
    internal static class CompatibilityTransforms
    {
        /// <summary>Recognizes the declared prepared context without consulting a content digest.</summary>
        internal static bool IsApplied(string text, CompatibilityOperation operation)
        {
            if (operation.expectedMatches < 1) throw new InvalidDataException("A positive expected match count is required.");
            string before = operation.before ?? "", after = operation.after ?? "";
            switch (operation.kind)
            {
                case "replace":
                    if (before.Length == 0) throw new InvalidDataException("A nonempty public-API token is required.");
                    // Match the longer context first: removals may contain the entire prepared suffix,
                    // while insertions may contain the entire original token.
                    bool insertion = after.Length > before.Length && after.Contains(before);
                    int prepared = after.Length > 0 ? Regex.Matches(insertion ? text : text.Replace(before, ""), Regex.Escape(after)).Count : 0;
                    int original = Regex.Matches(insertion ? text.Replace(after, "") : text, Regex.Escape(before)).Count;
                    if (prepared > 0 && original > 0) throw new InvalidDataException("Mixed original/prepared patch contexts are ambiguous; source was retained.");
                    if (original > 0) return false;
                    return after.Length == 0 || prepared == operation.expectedMatches;
                case "guard_api_line":
                case "prepend_unity66_branch": return text.Contains("#if UNITY_6000_6_OR_NEWER") && after.Length > 0 && text.Contains(after);
                case "development_build_runtime": return text.Contains("if (Debug.isDebugBuild) {");
                case "loaded_assembly_path": return text.Contains("AssemblyExtension.GetLoadedAssemblyPath(") && text.Contains("if (!string.IsNullOrEmpty(");
                case "assembly_reference_block": return text.Contains("UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()");
                case "guard_legacy_fields": return text.Contains("#if !TEXTCORE_1_0_OR_NEWER") && text.Contains(before) && text.Contains(after);
                case "remove_unused_struct": return !Regex.IsMatch(text, @"\bstruct\s+" + Regex.Escape(before) + @"\b");
                case "runtime_development_guard": return text.Contains("if (Application.isEditor || Debug.isDebugBuild)");
                case "field_note":
                case "field_note_first": return after.Length > 0 && text.Contains("// " + after);
                case "steam_runtime_pinvoke": return text.Contains("private static class Native32") && text.Contains("private static class Native64") && text.Contains("if (IntPtr.Size == 8)");
                case "steam_runtime_callbacks": return text.Contains("internal static class MatchmakingCallbackAbi");
                default: return false;
            }
        }

        /// <summary>Applies one bounded, expected-count transformation to normalized source text.</summary>
        internal static string Apply(string text, CompatibilityOperation operation)
        {
            if (operation.expectedMatches < 1) throw new InvalidDataException("A positive expected match count is required.");
            switch (operation.kind)
            {
                case "steam_runtime_pinvoke":
                    return SteamCompatibilityTransforms.Bindings(text, operation.expectedMatches);
                case "steam_runtime_callbacks":
                    return SteamCompatibilityTransforms.Callbacks(text, operation.expectedMatches);
                case "replace":
                    if (string.IsNullOrEmpty(operation.before)) throw new InvalidDataException("A nonempty public-API token is required.");
                    return Replace(text, Regex.Escape(operation.before), match => operation.after, operation.expectedMatches);
                case "guard_api_line":
                    return Replace(text, @"(?m)^([^\n]*" + Regex.Escape(operation.before) + @"[^\n]*)$", match =>
                        "#if UNITY_6000_6_OR_NEWER\n" + match.Value.Replace(operation.before, operation.after) + "\n#else\n" + match.Value + "\n#endif", operation.expectedMatches);
                case "prepend_unity66_branch":
                    return Replace(text, @"(?m)^#if UNITY_6000_0_OR_NEWER\n([^\n]*" + Regex.Escape(operation.before) + @"[^\n]*)$", match =>
                        "#if UNITY_6000_6_OR_NEWER\n" + match.Groups[1].Value.Replace(operation.before, operation.after) + "\n#elif UNITY_6000_0_OR_NEWER\n" + match.Groups[1].Value, operation.expectedMatches);
                case "development_build_runtime":
                    return Replace(text, @"(?m)^#if DEVELOPMENT_BUILD\n(?<development>[^\n]+)\n#elif UNITY_EDITOR\n(?<editor>[^\n]+)\n#endif$", match =>
                        "#if UNITY_EDITOR\n" + match.Groups["editor"].Value + "\n#else\n" + Regex.Match(match.Groups["development"].Value, @"^[ \t]*").Value +
                        "if (Debug.isDebugBuild) { " + match.Groups["development"].Value.Trim() + " }\n#endif", operation.expectedMatches);
                case "loaded_assembly_path":
                    return Replace(text, @"(?m)^(?<indent>[ \t]*)string (?<name>\w+) = (?<assembly>[\w.\[\]]+)\.Location;\n(?<nextIndent>[ \t]*)(?<next>\w+\.ReferencedAssemblies\.Add\(\k<name>\);)$", match =>
                        "#if UNITY_6000_6_OR_NEWER\n" + match.Groups["indent"].Value + "string " + match.Groups["name"].Value + " = UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(" + match.Groups["assembly"].Value + ");\n#else\n" +
                        match.Value.Substring(0, match.Value.IndexOf('\n')) + "\n#endif\n" + match.Groups["nextIndent"].Value + "if (!string.IsNullOrEmpty(" + match.Groups["name"].Value + ")) " + match.Groups["next"].Value, operation.expectedMatches);
                case "assembly_reference_block":
                    return Replace(text, @"(?m)^(?<indent>[ \t]*)var (?<domain>\w+) = System\.AppDomain\.CurrentDomain;\n[ \t]*(?<left>[\w.]+) = \k<domain>\n(?:[^\n]*\n)*?[ \t]*\.ToArray\(\);", match =>
                    {
                        string indentation = match.Groups["indent"].Value;
                        return "#if UNITY_6000_6_OR_NEWER\n" + indentation + match.Groups["left"].Value + " = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()\n" +
                            indentation + "    .Where(a => !(a is System.Reflection.Emit.AssemblyBuilder))\n" +
                            indentation + "    .Select(a => UnityEngine.AssemblyExtension.GetLoadedAssemblyPath(a))\n" +
                            indentation + "    .Where(path => !string.IsNullOrEmpty(path))\n" + indentation + "    .ToArray();\n#else\n" + match.Value + "\n#endif";
                    }, operation.expectedMatches);
                case "guard_legacy_fields":
                    return Replace(text, @"(?m)^(?<indent>[ \t]*)private static [^\n;]+ " + Regex.Escape(operation.before) + @";\n(?:[^\n]*\n)*?[ \t]*private static [^\n;]+ " + Regex.Escape(operation.after) + @";", match =>
                        match.Groups["indent"].Value + "#if !TEXTCORE_1_0_OR_NEWER\n" + match.Value + "\n" + match.Groups["indent"].Value + "#endif", operation.expectedMatches);
                case "remove_unused_struct":
                    return Replace(text, @"(?m)^[ \t]*private struct " + Regex.Escape(operation.before) + @"\n[ \t]*\{\n(?:[ \t]*public [^\n;]+;\n)+[ \t]*\}\n\n", match => "", operation.expectedMatches);
                case "runtime_development_guard":
                    return Replace(text, @"(?m)^#if DEVELOPMENT_BUILD \|\| UNITY_EDITOR\n(?<indent>[ \t]*)(?<statement>[^\n]+)\n#endif$", match => match.Groups["indent"].Value + "if (Application.isEditor || Debug.isDebugBuild)\n" + match.Groups["indent"].Value + "    " + match.Groups["statement"].Value, operation.expectedMatches);
                case "field_note":
                    return Replace(text, @"(?m)^(?<indent>[ \t]*)" + Regex.Escape(operation.before) + "$", match => match.Groups["indent"].Value + "// " + operation.after, operation.expectedMatches);
                case "field_note_first":
                    int occurrence = 0;
                    return Replace(text, @"(?m)^(?<indent>[ \t]*)" + Regex.Escape(operation.before) + "$", match => occurrence++ == 0 ? match.Groups["indent"].Value + "// " + operation.after : match.Value, operation.expectedMatches);
                default: throw new InvalidDataException("Unsupported compatibility transform: " + operation.kind);
            }
        }

        /// <summary>Refuses missing/ambiguous source contexts before emitting a changed string.</summary>
        private static string Replace(string text, string pattern, MatchEvaluator replacement, int expected)
        {
            var expression = new Regex(pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
            int found = expression.Matches(text).Count;
            if (found != expected) throw new InvalidDataException("Transform expected " + expected + " matches, found " + found + ". Source was retained.");
            return expression.Replace(text, replacement);
        }
    }
    /// <summary>Canonicalizes JSON string escapes and insignificant whitespace without discarding any authored token, property or value.</summary>
    internal static class CompatibilityManifest
    {
        /// <summary>Preserves token/key order and all decoded string content; no unknown fields are removed.</summary>
        internal static string Canonicalize(string json)
        {
            var output = new System.Text.StringBuilder();
            for (int index = 0; index < json.Length; index++)
            {
                char character = json[index];
                if (character == ' ' || character == '\t' || character == '\r' || character == '\n') continue;
                if (character != '"') { output.Append(character); continue; }
                var value = new System.Text.StringBuilder(); bool closed = false;
                while (++index < json.Length)
                {
                    character = json[index];
                    if (character == '"') { closed = true; break; }
                    if (character < 32) throw new InvalidDataException("Unescaped JSON string control character");
                    if (character != '\\') { value.Append(character); continue; }
                    if (++index >= json.Length) throw new InvalidDataException("Incomplete JSON string escape");
                    switch (json[index])
                    {
                        case '"': value.Append('"'); break; case '\\': value.Append('\\'); break; case '/': value.Append('/'); break;
                        case 'b': value.Append('\b'); break; case 'f': value.Append('\f'); break; case 'n': value.Append('\n'); break; case 'r': value.Append('\r'); break; case 't': value.Append('\t'); break;
                        case 'u':
                            if (index + 4 >= json.Length || !ushort.TryParse(json.Substring(index + 1, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out ushort code)) throw new InvalidDataException("Invalid Unicode JSON escape");
                            value.Append((char)code); index += 4; break;
                        default: throw new InvalidDataException("Unsupported JSON escape");
                    }
                }
                if (!closed) throw new InvalidDataException("Unclosed JSON string");
                output.Append('"');
                foreach (char item in value.ToString())
                {
                    switch (item)
                    {
                        case '"': output.Append("\\\""); break; case '\\': output.Append("\\\\"); break;
                        case '\b': output.Append("\\b"); break; case '\f': output.Append("\\f"); break; case '\n': output.Append("\\n"); break; case '\r': output.Append("\\r"); break; case '\t': output.Append("\\t"); break;
                        default: if (item < 32 || item > 126) output.Append("\\u" + ((int)item).ToString("x4", System.Globalization.CultureInfo.InvariantCulture)); else output.Append(item); break;
                    }
                }
                output.Append('"');
            }
            return output.ToString();
        }
    }

}
