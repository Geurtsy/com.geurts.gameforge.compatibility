// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Geurts.GameForge.Compatibility.Editor
{
    /// <summary>Derives runtime-width bindings from exact admitted source declarations without bundling a vendor body.</summary>
    internal static class SteamCompatibilityTransforms
    {
        private const string Footer = "\t}\n}\n\n#endif // !DISABLESTEAMWORKS\n";

        /// <summary>Retains every native signature and selects its Windows library by the actual process pointer size.</summary>
        internal static string Bindings(string source, int expectedMethods)
        {
            // SDK 1.65 added a Unity 7 branch; retain its signatures and choose process width at runtime in both supported Unity cohorts.
            const string sdk165Header = "#if UNITY_7000_0_OR_NEWER\n\t#if UNITY_EDITOR_64 || (UNITY_STANDALONE && !UNITY_EDITOR)\n\t\t#define STEAMWORKS_X64\n\t#elif UNITY_EDITOR_32 || (UNITY_STANDALONE && !UNITY_EDITOR)\n\t\t#define STEAMWORKS_X86\n\t#endif\n#else\n\t#if UNITY_EDITOR_64 || (UNITY_STANDALONE && !UNITY_EDITOR && UNITY_64)\n\t\t#define STEAMWORKS_X64\n\t#elif UNITY_EDITOR_32 || (UNITY_STANDALONE && !UNITY_EDITOR && !UNITY_64)\n\t\t#define STEAMWORKS_X86\n\t#endif\n#endif";
            if (source.Contains("#if UNITY_7000_0_OR_NEWER")) source = Literal(source, sdk165Header, "#if UNITY_EDITOR_64\n    #define STEAMWORKS_X64\n#endif", 1);
            if (!source.EndsWith(Footer, StringComparison.Ordinal)) throw new InvalidDataException("Unrecognized native binding footer.");
            // Keep the admitted header and native declarations separate; only width selection moves to owned wrappers.
            int split = RequiredIndex(source, "#region");
            string header = source.Substring(0, split);
            string members = source.Substring(split, source.Length - split - Footer.Length);
            header = RemoveDirective(header, "#if UNITY_EDITOR_64");
            header = RemoveDirective(header, "#if STEAMWORKS_WIN && STEAMWORKS_X64");
            var declaration = Expression(@"^[\t ]*\[DllImport\([^\n]+\)\]\n(?<attributes>(?:[\t ]*\[[^\n]+\]\n)*)(?<indent>[\t ]*)public static extern (?<return>[\w.<>\[\]]+) (?<name>\w+)\((?<parameters>[^\n]*)\);");
            int count = declaration.Matches(members).Count;
            if (count != expectedMethods || Expression("public static extern ").Matches(members).Count != count) throw new InvalidDataException("Native declaration inventory changed.");
            // Capture every signature/attribute from private input, then forward unchanged arguments to the selected native table.
            string proxies = declaration.Replace(members, match =>
            {
                string indent = match.Groups["indent"].Value;
                string result = match.Groups["return"].Value;
                string name = match.Groups["name"].Value;
                string parameters = match.Groups["parameters"].Value;
                string arguments = Arguments(parameters);
                string statement = result == "void" ? "" : "return ";
                return match.Groups["attributes"].Value + indent + "public static " + result + " " + name + "(" + parameters + ") {\n" +
                    indent + "\tif (IntPtr.Size == 8) { " + statement + "Native64." + name + "(" + arguments + "); }\n" +
                    indent + "\t" + (result == "void" ? "else " : "") + "{ " + statement + "Native32." + name + "(" + arguments + "); }\n" + indent + "}";
            });
            const string library32 = "\t\t\tinternal const string NativeLibraryName = \"steam_api\";";
            const string ticket32 = "\t\t\tinternal const string NativeLibrary_SDKEncryptedAppTicket = \"sdkencryptedappticket\";";
            string library64 = "#if STEAMWORKS_WIN\n\t\t\tinternal const string NativeLibraryName = \"steam_api64\";\n#else\n" + library32 + "\n#endif";
            string ticket64 = "#if STEAMWORKS_WIN\n\t\t\tinternal const string NativeLibrary_SDKEncryptedAppTicket = \"sdkencryptedappticket64\";\n#else\n" + ticket32 + "\n#endif";
            return header + proxies + BindingClass("Native32", library32, ticket32, members) + BindingClass("Native64", library64, ticket64, members) + Footer;
        }

        /// <summary>Keeps both admitted callback ABIs and roots their selected native function pointers for the owner's lifetime.</summary>
        internal static string Callbacks(string source, int expectedTables)
        {
            const string directive = "#if (UNITY_EDITOR_WIN && !UNITY_EDITOR_64) || (!UNITY_EDITOR && UNITY_STANDALONE_WIN && !UNITY_64)\n\t#define NOTHISPTR\n#endif";
            source = Literal(source, directive, "", 1);
            const string helper = "\n\tinternal static class MatchmakingCallbackAbi {\n#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)\n\t\tinternal static bool NoThisPointer => IntPtr.Size == 4;\n#else\n\t\tinternal static bool NoThisPointer => false;\n#endif\n\t}\n";
            int aot = RequiredIndex(source, "#if ENABLE_IL2CPP");
            int endAot = RequiredIndex(source, "#endif", aot);
            int insert = RequiredIndex(source, "namespace Steamworks {", endAot) + "namespace Steamworks {".Length;
            source = source.Insert(insert, helper);
            var blocks = Expression(@"#if NOTHISPTR\n(?<no>.*?)#else\n(?<this>.*?)#endif", true);
            if (blocks.Matches(source).Count != expectedTables) throw new InvalidDataException("Callback table inventory changed.");
            // Retain both callback calling conventions and map each original method to its owning delegate type.
            var typesByMethod = new Dictionary<string, string>(StringComparer.Ordinal);
            source = blocks.Replace(source, match =>
            {
                string noThis = match.Groups["no"].Value;
                string withThis = match.Groups["this"].Value;
                string[] types = Expression(@"(?:private|public) delegate \w+ (\w+)\(").Matches(noThis).Cast<Match>().Select(item => item.Groups[1].Value).ToArray();
                string[] methods = Expression(@"private void (\w+)\(").Matches(noThis).Cast<Match>().Select(item => item.Groups[1].Value).ToArray();
                if (types.Length != methods.Length || types.Length == 0) throw new InvalidDataException("Callback declaration pairing changed.");
                for (int index = 0; index < types.Length; index++) typesByMethod[methods[index]] = types[index];
                foreach (string token in types.Concat(methods)) noThis = Expression(@"\b" + Regex.Escape(token) + @"\b").Replace(noThis, token + "32");
                foreach (string method in methods) withThis = Expression(@"\b" + Regex.Escape(method) + @"\b").Replace(withThis, method + "64");
                return noThis + "\n" + withThis;
            });
            // Root delegates for the callback owner's lifetime before publishing their native function pointers.
            source = Literal(source, "private VTable m_VTable;", "private VTable m_VTable;\n\t\tprivate Delegate[] m_CallbackDelegates;", expectedTables);
            var constructors = Expression(@"m_VTable = new VTable\(\) \{(?<entries>.*?)\};", true);
            if (constructors.Matches(source).Count != expectedTables) throw new InvalidDataException("Callback constructor inventory changed.");
            source = constructors.Replace(source, match =>
            {
                Match[] entries = Expression(@"(m_\w+)\s*=\s*(Internal\w+)").Matches(match.Groups["entries"].Value).Cast<Match>().ToArray();
                if (entries.Length == 0) throw new InvalidDataException("Callback constructor has no entries.");
                var delegates = new List<string>();
                var values = new List<string>();
                for (int index = 0; index < entries.Length; index++)
                {
                    string field = entries[index].Groups[1].Value;
                    string method = entries[index].Groups[2].Value;
                    if (!typesByMethod.TryGetValue(method, out string type)) throw new InvalidDataException("Unrecognized callback method.");
                    delegates.Add("\t\t\t\tMatchmakingCallbackAbi.NoThisPointer ? (Delegate)new " + type + "32(" + method + "32) : new " + type + "(" + method + "64)");
                    values.Add("\t\t\t\t" + field + " = Marshal.GetFunctionPointerForDelegate(m_CallbackDelegates[" + index + "])");
                }
                return "m_CallbackDelegates = new Delegate[] {\n" + string.Join(",\n", delegates) + "\n\t\t\t};\n\t\t\tm_VTable = new VTable() {\n" + string.Join(",\n", values) + "\n\t\t\t};";
            });
            foreach (string type in typesByMethod.Values.Distinct(StringComparer.Ordinal))
            {
                var fields = Expression(@"\[MarshalAs\(UnmanagedType.FunctionPtr\)\]\n(?<indent>[\t ]*)public " + Regex.Escape(type) + @" (?<field>\w+);");
                if (fields.Matches(source).Count < 1) throw new InvalidDataException("Callback function-pointer field missing.");
                source = fields.Replace(source, match => "public IntPtr " + match.Groups["field"].Value + ";");
            }
            if (source.Contains("UNITY_64") || source.Contains("NOTHISPTR")) throw new InvalidDataException("An obsolete callback width directive remains.");
            return source;
        }

        /// <summary>Emits one native binding table, retaining the exact captured declarations and marshalling attributes.</summary>
        private static string BindingClass(string name, string library, string ticket, string members)
            => "\n\t\t[System.Security.SuppressUnmanagedCodeSecurity()]\n\t\tprivate static class " + name + " {\n" + library + "\n" + ticket + "\n" + members + "\n\t\t}\n";

        /// <summary>Preserves ref/out/in forwarding while splitting parameter attributes only at top-level commas.</summary>
        private static string Arguments(string parameters)
        {
            var parts = new List<string>();
            int start = 0, depth = 0;
            for (int index = 0; index < parameters.Length; index++)
            {
                char character = parameters[index];
                if (character == '[' || character == '(') depth++;
                else if (character == ']' || character == ')') depth--;
                else if (character == ',' && depth == 0) { parts.Add(parameters.Substring(start, index - start)); start = index + 1; }
            }
            if (!string.IsNullOrWhiteSpace(parameters)) parts.Add(parameters.Substring(start));
            return string.Join(", ", parts.Select(part =>
            {
                string plain = Expression(@"\[[^\]]+\]\s*").Replace(part, "").Trim();
                Match name = Expression(@"\b(\w+)\s*$").Match(plain);
                if (!name.Success) throw new InvalidDataException("Unrecognized native parameter.");
                Match modifier = Expression(@"\b(ref|out|in)\b").Match(plain);
                return (modifier.Success ? modifier.Groups[1].Value + " " : "") + name.Groups[1].Value;
            }));
        }

        /// <summary>Removes one exact admitted preprocessor block; unfamiliar source fails without writing.</summary>
        private static string RemoveDirective(string text, string startToken)
        {
            int start = RequiredIndex(text, startToken);
            int end = RequiredIndex(text, "\n#endif", start) + "\n#endif".Length;
            return text.Remove(start, end - start);
        }

        /// <summary>Rejects missing transformation boundaries.</summary>
        private static int RequiredIndex(string text, string token, int start = 0)
        {
            int found = text.IndexOf(token, start, StringComparison.Ordinal);
            if (found < 0) throw new InvalidDataException("Expected compatibility source boundary missing.");
            return found;
        }

        /// <summary>Checks expected literal counts before emitting a replacement.</summary>
        private static string Literal(string text, string before, string after, int count)
        {
            var expression = Expression(Regex.Escape(before));
            if (expression.Matches(text).Count != count) throw new InvalidDataException("Compatibility source occurrence count changed.");
            return expression.Replace(text, match => after);
        }

        /// <summary>Bounds regular-expression execution for privately supplied source text.</summary>
        private static Regex Expression(string pattern, bool singleline = false)
            => new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.Multiline | (singleline ? RegexOptions.Singleline : RegexOptions.None), TimeSpan.FromSeconds(2));
    }
}
