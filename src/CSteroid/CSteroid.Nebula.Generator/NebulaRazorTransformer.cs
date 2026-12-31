using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;

namespace CSteroid.Nebula.Generator
{
    internal sealed class NebulaRazorTransformResult
    {
        internal NebulaRazorTransformResult(string content, int staticUsageCount, int inlineUsageCount)
        {
            Content = content;
            StaticUsageCount = staticUsageCount;
            InlineUsageCount = inlineUsageCount;
        }

        public string Content { get; }

        public int StaticUsageCount { get; }

        public int InlineUsageCount { get; }

        public bool Changed => StaticUsageCount != 0 || InlineUsageCount != 0;
    }

    internal static class NebulaRazorTransformer
    {
        private const string ProfileName = "__NebulaGeneratedProfile";
        private const string StaticFieldPrefix = "__nebulaGeneratedStatic";
        private const int SequenceBase = 100000;

        public static NebulaRazorTransformResult Transform(string source)
        {
            if (source is null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (source.IndexOf("<Nebula", StringComparison.Ordinal) < 0 ||
                source.IndexOf(ProfileName, StringComparison.Ordinal) >= 0 ||
                source.IndexOf(StaticFieldPrefix, StringComparison.Ordinal) >= 0)
            {
                return Unchanged(source);
            }

            var declarations = new Dictionary<string, NebulaComponentDeclaration>(StringComparer.Ordinal);
            foreach (var declaration in NebulaCatalog.ComponentDeclarations)
            {
                declarations["Nebula" + declaration.Name] = declaration;
            }

            StringBuilder? output = null;
            var staticFields = new List<string>();
            var cursor = 0;
            var search = 0;
            var usageCount = 0;
            var staticUsageCount = 0;
            var inlineUsageCount = 0;
            while (search < source.Length)
            {
                var start = source.IndexOf("<Nebula", search, StringComparison.Ordinal);
                if (start < 0)
                {
                    break;
                }

                search = start + 1;
                if (IsIgnoredRegion(source, start) ||
                    !TryParseUsage(source, start, declarations, out var usage))
                {
                    continue;
                }

                output ??= new StringBuilder(source.Length + 256);
                output.Append(source, cursor, start - cursor);
                var sequence = SequenceBase + usageCount;
                string? staticField = null;
                if (usage.IsStatic)
                {
                    staticField = StaticFieldPrefix + staticUsageCount.ToString(CultureInfo.InvariantCulture);
                    staticFields.Add(staticField);
                    staticUsageCount++;
                }
                else
                {
                    inlineUsageCount++;
                }

                output.Append(RenderUsage(usage, sequence, staticField));
                cursor = usage.EndIndex;
                search = cursor;
                usageCount++;
            }

            if (output is null)
            {
                return Unchanged(source);
            }

            output.Append(source, cursor, source.Length - cursor);
            AppendGeneratedMembers(output, source, staticFields);
            return new NebulaRazorTransformResult(output.ToString(), staticUsageCount, inlineUsageCount);
        }

        private static NebulaRazorTransformResult Unchanged(string source) =>
            new NebulaRazorTransformResult(source, 0, 0);

        private static bool TryParseUsage(
            string source,
            int start,
            IReadOnlyDictionary<string, NebulaComponentDeclaration> declarations,
            out NebulaRazorUsage usage)
        {
            usage = null!;
            var position = start + 1;
            var nameStart = position;
            while (position < source.Length && IsTagNameCharacter(source[position]))
            {
                position++;
            }

            if (position == nameStart ||
                !declarations.TryGetValue(source.Substring(nameStart, position - nameStart), out var declaration))
            {
                return false;
            }

            var arguments = new Dictionary<string, NebulaRazorArgument>(StringComparer.Ordinal);
            while (position < source.Length)
            {
                SkipWhiteSpace(source, ref position);
                if (position + 1 < source.Length && source[position] == '/' && source[position + 1] == '>')
                {
                    var isStatic = true;
                    foreach (var argument in arguments.Values)
                    {
                        isStatic &= argument.IsConstant;
                    }

                    var hasRenderer = isStatic
                        ? (declaration.Renderers & NebulaRendererKind.Static) != 0
                        : (declaration.Renderers & NebulaRendererKind.Inline) != 0;
                    if (!hasRenderer)
                    {
                        return false;
                    }

                    usage = new NebulaRazorUsage(declaration, arguments, isStatic, position + 2);
                    return true;
                }

                if (position >= source.Length || source[position] == '>' || source[position] == '<')
                {
                    return false;
                }

                var attributeStart = position;
                while (position < source.Length && IsAttributeNameCharacter(source[position]))
                {
                    position++;
                }

                if (position == attributeStart)
                {
                    return false;
                }

                var name = source.Substring(attributeStart, position - attributeStart);
                SkipWhiteSpace(source, ref position);
                if (position >= source.Length || source[position] != '=')
                {
                    return false;
                }

                position++;
                SkipWhiteSpace(source, ref position);
                if (position >= source.Length || source[position] != '"' && source[position] != '\'')
                {
                    return false;
                }

                var quote = source[position++];
                var valueStart = position;
                while (position < source.Length && source[position] != quote)
                {
                    position++;
                }

                if (position >= source.Length)
                {
                    return false;
                }

                var rawValue = source.Substring(valueStart, position - valueStart);
                position++;
                if (arguments.ContainsKey(name) ||
                    !TryCreateArgument(declaration, name, rawValue, out var parsedArgument))
                {
                    return false;
                }

                arguments.Add(name, parsedArgument);
            }

            return false;
        }

        private static bool TryCreateArgument(
            NebulaComponentDeclaration declaration,
            string name,
            string rawValue,
            out NebulaRazorArgument argument)
        {
            var parameter = FindParameter(declaration, name);
            var isStyle = string.Equals(name, "Style", StringComparison.Ordinal);
            var isClass = string.Equals(name, "Class", StringComparison.Ordinal);
            if (parameter is null && !isStyle && !isClass)
            {
                argument = null!;
                return false;
            }

            var isString = parameter is null || parameter.Type == "string";
            var value = WebUtility.HtmlDecode(rawValue);
            var isDynamic = value.StartsWith("@", StringComparison.Ordinal);
            if (isDynamic)
            {
                value = value.Substring(1).Trim();
            }
            else if (!isString)
            {
                value = value.Trim();
            }

            if (value.Length == 0 || isString && !isDynamic && rawValue.IndexOf('@') >= 0)
            {
                argument = null!;
                return false;
            }

            var expression = isString && !isDynamic ? StringLiteral(value) : value;
            var isConstant = isString
                ? !isDynamic
                : IsEnumConstant(parameter!.Type, expression);
            argument = new NebulaRazorArgument(name, expression, isConstant);
            return true;
        }

        private static bool IsEnumConstant(string type, string expression)
        {
            var suffix = type + ".";
            var memberStart = expression.LastIndexOf(suffix, StringComparison.Ordinal);
            if (memberStart < 0)
            {
                return false;
            }

            var prefix = expression.Substring(0, memberStart);
            if (prefix.Length != 0 &&
                !string.Equals(prefix, "global::CSteroid.Nebula.", StringComparison.Ordinal) &&
                !string.Equals(prefix, "CSteroid.Nebula.", StringComparison.Ordinal))
            {
                return false;
            }

            var member = expression.Substring(memberStart + suffix.Length);
            if (member.Length == 0)
            {
                return false;
            }

            foreach (var character in member)
            {
                if (!char.IsLetterOrDigit(character) && character != '_')
                {
                    return false;
                }
            }

            return true;
        }

        private static string RenderUsage(NebulaRazorUsage usage, int sequence, string? staticField)
        {
            var declaration = usage.Declaration;
            var output = new StringBuilder();
            output.Append("@{ ");
            if (usage.IsStatic)
            {
                output.Append("global::CSteroid.Nebula.NebulaRenderers.RenderStatic")
                    .Append(declaration.Name)
                    .Append("(__builder, ")
                    .Append(sequence.ToString(CultureInfo.InvariantCulture))
                    .Append(", ")
                    .Append(staticField)
                    .Append(" ??= global::CSteroid.Nebula.NebulaRenderers.CreateStatic")
                    .Append(declaration.Name)
                    .Append("Markup(");
            }
            else
            {
                output.Append("global::CSteroid.Nebula.NebulaRenderers.Render")
                    .Append(declaration.Name)
                    .Append("(__builder, ")
                    .Append(sequence.ToString(CultureInfo.InvariantCulture))
                    .Append(", ");
            }

            output.Append(ProfileName);
            AppendArguments(output, usage);
            output.Append(')');
            if (usage.IsStatic)
            {
                output.Append(')');
            }

            output.Append("; }");
            return output.ToString();
        }

        private static void AppendArguments(StringBuilder output, NebulaRazorUsage usage)
        {
            foreach (var parameter in usage.Declaration.Parameters)
            {
                if (usage.Arguments.TryGetValue(parameter.Name, out var argument))
                {
                    AppendArgument(output, parameter.Name, argument.Expression);
                }
            }

            if (usage.Arguments.TryGetValue("Class", out var classArgument))
            {
                AppendArgument(output, "@class", classArgument.Expression);
            }

            if (usage.Arguments.TryGetValue("Style", out var styleArgument))
            {
                AppendArgument(output, "style", styleArgument.Expression);
            }
        }

        private static void AppendArgument(StringBuilder output, string name, string expression)
        {
            output.Append(", ");
            if (!string.Equals(name, "@class", StringComparison.Ordinal))
            {
                output.Append(char.ToLowerInvariant(name[0])).Append(name.Substring(1));
            }
            else
            {
                output.Append(name);
            }

            output.Append(": ").Append(expression);
        }

        private static void AppendGeneratedMembers(
            StringBuilder output,
            string source,
            IReadOnlyList<string> staticFields)
        {
            var newLine = source.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
            if (!source.EndsWith("\n", StringComparison.Ordinal))
            {
                output.Append(newLine);
            }

            output.Append(newLine).Append("@code {").Append(newLine);
            output.Append("    [global::Microsoft.AspNetCore.Components.Inject]").Append(newLine);
            output.Append("    private global::CSteroid.Nebula.INebulaProfile ")
                .Append(ProfileName).Append(" { get; set; } = default!;").Append(newLine);
            foreach (var field in staticFields)
            {
                output.Append(newLine);
                output.Append("    private string? ").Append(field).Append(';').Append(newLine);
            }

            output.Append('}').Append(newLine);
        }

        private static NebulaParameterDeclaration? FindParameter(
            NebulaComponentDeclaration declaration,
            string name)
        {
            foreach (var parameter in declaration.Parameters)
            {
                if (string.Equals(parameter.Name, name, StringComparison.Ordinal))
                {
                    return parameter;
                }
            }

            return null;
        }

        private static string StringLiteral(string value)
        {
            var output = new StringBuilder(value.Length + 2);
            output.Append('"');
            foreach (var character in value)
            {
                switch (character)
                {
                    case '\\': output.Append("\\\\"); break;
                    case '"': output.Append("\\\""); break;
                    case '\0': output.Append("\\0"); break;
                    case '\a': output.Append("\\a"); break;
                    case '\b': output.Append("\\b"); break;
                    case '\f': output.Append("\\f"); break;
                    case '\n': output.Append("\\n"); break;
                    case '\r': output.Append("\\r"); break;
                    case '\t': output.Append("\\t"); break;
                    case '\v': output.Append("\\v"); break;
                    default: output.Append(character); break;
                }
            }

            return output.Append('"').ToString();
        }

        private static bool IsIgnoredRegion(string source, int candidate)
        {
            var position = 0;
            while (position < candidate)
            {
                var razorComment = source.IndexOf("@*", position, StringComparison.Ordinal);
                var htmlComment = source.IndexOf("<!--", position, StringComparison.Ordinal);
                var code = source.IndexOf("@code", position, StringComparison.Ordinal);
                var functions = source.IndexOf("@functions", position, StringComparison.Ordinal);
                var quote = IndexOfQuote(source, position);
                var next = MinPositive(razorComment, htmlComment, code, functions, quote);
                if (next < 0 || next >= candidate)
                {
                    return false;
                }

                int end;
                if (next == razorComment)
                {
                    var close = source.IndexOf("*@", next + 2, StringComparison.Ordinal);
                    end = close < 0 ? source.Length : close + 2;
                }
                else if (next == htmlComment)
                {
                    var close = source.IndexOf("-->", next + 4, StringComparison.Ordinal);
                    end = close < 0 ? source.Length : close + 3;
                }
                else if (next == code || next == functions)
                {
                    end = FindCodeBlockEnd(source, next);
                }
                else
                {
                    end = FindQuoteEnd(source, next);
                }

                if (candidate > next && candidate < end)
                {
                    return true;
                }

                position = end <= next ? next + 1 : end;
            }

            return false;
        }

        private static int FindCodeBlockEnd(string source, int start)
        {
            var opening = source.IndexOf('{', start);
            if (opening < 0)
            {
                return source.Length;
            }

            var depth = 0;
            var position = opening;
            while (position < source.Length)
            {
                if (source[position] == '"' || source[position] == '\'')
                {
                    position = FindQuoteEnd(source, position);
                    continue;
                }

                if (source[position] == '/' && position + 1 < source.Length && source[position + 1] == '/')
                {
                    var end = source.IndexOf('\n', position + 2);
                    position = end < 0 ? source.Length : end + 1;
                    continue;
                }

                if (source[position] == '/' && position + 1 < source.Length && source[position + 1] == '*')
                {
                    var end = source.IndexOf("*/", position + 2, StringComparison.Ordinal);
                    position = end < 0 ? source.Length : end + 2;
                    continue;
                }

                if (source[position] == '{')
                {
                    depth++;
                }
                else if (source[position] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return position + 1;
                    }
                }

                position++;
            }

            return source.Length;
        }

        private static int FindQuoteEnd(string source, int start)
        {
            var quote = source[start];
            var position = start + 1;
            while (position < source.Length)
            {
                if (source[position] == '\\')
                {
                    position += 2;
                    continue;
                }

                if (source[position] == quote)
                {
                    return position + 1;
                }

                position++;
            }

            return source.Length;
        }

        private static int IndexOfQuote(string source, int start)
        {
            var single = source.IndexOf('\'', start);
            var doubleQuote = source.IndexOf('"', start);
            if (single < 0) return doubleQuote;
            if (doubleQuote < 0) return single;
            return Math.Min(single, doubleQuote);
        }

        private static int MinPositive(params int[] values)
        {
            var result = int.MaxValue;
            foreach (var value in values)
            {
                if (value >= 0 && value < result)
                {
                    result = value;
                }
            }

            return result == int.MaxValue ? -1 : result;
        }

        private static bool IsTagNameCharacter(char value) => char.IsLetterOrDigit(value) || value == '_';

        private static bool IsAttributeNameCharacter(char value) =>
            char.IsLetterOrDigit(value) || value == '_' || value == '-' || value == ':' || value == '@';

        private static void SkipWhiteSpace(string source, ref int position)
        {
            while (position < source.Length && char.IsWhiteSpace(source[position]))
            {
                position++;
            }
        }

        private sealed class NebulaRazorArgument
        {
            internal NebulaRazorArgument(string name, string expression, bool isConstant)
            {
                Name = name;
                Expression = expression;
                IsConstant = isConstant;
            }

            internal string Name { get; }
            internal string Expression { get; }
            internal bool IsConstant { get; }
        }

        private sealed class NebulaRazorUsage
        {
            internal NebulaRazorUsage(
                NebulaComponentDeclaration declaration,
                IReadOnlyDictionary<string, NebulaRazorArgument> arguments,
                bool isStatic,
                int endIndex)
            {
                Declaration = declaration;
                Arguments = arguments;
                IsStatic = isStatic;
                EndIndex = endIndex;
            }

            internal NebulaComponentDeclaration Declaration { get; }
            internal IReadOnlyDictionary<string, NebulaRazorArgument> Arguments { get; }
            internal bool IsStatic { get; }
            internal int EndIndex { get; }
        }
    }
}
