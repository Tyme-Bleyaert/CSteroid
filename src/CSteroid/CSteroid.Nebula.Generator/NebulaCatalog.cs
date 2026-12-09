using System;
using System.Text;
using System.Text.RegularExpressions;

namespace CSteroid.Nebula.Generator
{
    internal enum NebulaFrameworkKind
    {
        Plain,
        Tailwind,
        Bootstrap,
        Bulma
    }

    internal enum NebulaMergePolicy
    {
        Append,
        TailwindMergeNet
    }

    internal sealed class NebulaAdapter
    {
        internal NebulaAdapter(
            string id,
            NebulaFrameworkKind framework,
            int major,
            string stylesheetPath,
            NebulaMergePolicy mergePolicy)
        {
            Id = id;
            Framework = framework;
            Major = major;
            StylesheetPath = stylesheetPath;
            MergePolicy = mergePolicy;
        }

        internal string Id { get; }

        internal NebulaFrameworkKind Framework { get; }

        internal string FrameworkName => Framework.ToString();

        internal int Major { get; }

        internal string StylesheetPath { get; }

        internal NebulaMergePolicy MergePolicy { get; }
    }

    internal enum NebulaDetectionMarkerKind
    {
        CdnStylesheet,
        LocalStylesheet,
        CssBanner,
        PackageDependency,
        LibManLibrary,
        CssDirective,
        BundlerPlugin
    }

    internal sealed class NebulaDetectionMarker
    {
        internal NebulaDetectionMarker(
            string id,
            NebulaFrameworkKind framework,
            int major,
            NebulaDetectionMarkerKind kind,
            string pattern,
            bool providesStylesheet)
        {
            Id = id;
            Framework = framework;
            Major = major;
            Kind = kind;
            ProvidesStylesheet = providesStylesheet;
            Expression = new Regex(
                pattern,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(100));
        }

        internal string Id { get; }

        internal NebulaFrameworkKind Framework { get; }

        internal int Major { get; }

        internal NebulaDetectionMarkerKind Kind { get; }

        internal bool ProvidesStylesheet { get; }

        internal Regex Expression { get; }
    }

    internal sealed class NebulaCatalogEntry
    {
        internal NebulaCatalogEntry(string adapterId, string keyExpression, string classes)
        {
            AdapterId = adapterId;
            KeyExpression = keyExpression;
            Classes = classes;
        }

        internal string AdapterId { get; }

        internal string KeyExpression { get; }

        internal string Classes { get; }
    }

    internal enum NebulaAttributeSource
    {
        Literal,
        Parameter,
        RootClass,
        Style
    }

    [Flags]
    internal enum NebulaRendererKind
    {
        Component = 1,
        Inline = 2,
        Static = 4
    }

    internal sealed class NebulaParameterDeclaration
    {
        internal NebulaParameterDeclaration(string name, string type, bool nullable)
        {
            Name = name;
            Type = type;
            Nullable = nullable;
        }

        internal string Name { get; }

        internal string Type { get; }

        internal bool Nullable { get; }
    }

    internal sealed class NebulaAttributeDeclaration
    {
        internal NebulaAttributeDeclaration(string name, NebulaAttributeSource source, string value)
        {
            Name = name;
            Source = source;
            Value = value;
        }

        internal string Name { get; }

        internal NebulaAttributeSource Source { get; }

        internal string Value { get; }
    }

    internal sealed class NebulaComponentDeclaration
    {
        internal NebulaComponentDeclaration(
            string name,
            string tagName,
            string content,
            NebulaRendererKind renderers,
            NebulaParameterDeclaration[] parameters,
            NebulaAttributeDeclaration[] attributes)
        {
            Name = name;
            TagName = tagName;
            Content = content;
            Renderers = renderers;
            Parameters = parameters;
            Attributes = attributes;
        }

        internal string Name { get; }

        internal string TagName { get; }

        internal string Content { get; }

        internal NebulaRendererKind Renderers { get; }

        internal NebulaParameterDeclaration[] Parameters { get; }

        internal NebulaAttributeDeclaration[] Attributes { get; }
    }

    internal static partial class NebulaCatalog
    {
        internal static string SupportedAdapters
        {
            get
            {
                var result = new StringBuilder();
                for (var index = 0; index < Adapters.Length; index++)
                {
                    var adapter = Adapters[index];
                    if (result.Length > 0)
                    {
                        result.Append(", ");
                    }

                    result.Append(adapter.FrameworkName);
                    if (adapter.Major > 0)
                    {
                        result.Append(' ');
                        result.Append(adapter.Major);
                    }
                }

                return result.ToString();
            }
        }

        internal static bool TryGetFramework(string value, out NebulaFrameworkKind framework)
        {
            foreach (var adapter in Adapters)
            {
                if (string.Equals(adapter.FrameworkName, value, StringComparison.OrdinalIgnoreCase))
                {
                    framework = adapter.Framework;
                    return true;
                }
            }

            framework = default;
            return false;
        }

        internal static NebulaAdapter? Select(NebulaFrameworkKind framework, int? major)
        {
            NebulaAdapter? selected = null;
            foreach (var adapter in Adapters)
            {
                if (adapter.Framework != framework || major.HasValue && adapter.Major != major.Value)
                {
                    continue;
                }

                if (selected is not null)
                {
                    return null;
                }

                selected = adapter;
            }

            return selected;
        }
    }
}
