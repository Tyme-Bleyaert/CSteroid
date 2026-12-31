using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CSteroid.Nebula.Generator
{
    internal readonly struct NebulaBuildConfiguration : IEquatable<NebulaBuildConfiguration>
    {
        private NebulaBuildConfiguration(
            string framework,
            string frameworkVersion,
            string stylesheetPath,
            string outputType,
            bool isWeb,
            bool isWebAssembly,
            bool generateComponents)
        {
            Framework = framework;
            FrameworkVersion = frameworkVersion;
            StylesheetPath = stylesheetPath;
            OutputType = outputType;
            IsWeb = isWeb;
            IsWebAssembly = isWebAssembly;
            GenerateComponents = generateComponents;
        }

        internal string Framework { get; }

        internal string FrameworkVersion { get; }

        internal string StylesheetPath { get; }

        internal string OutputType { get; }

        internal bool IsWeb { get; }

        internal bool IsWebAssembly { get; }

        internal bool GenerateComponents { get; }

        internal bool IsExecutableHost =>
            (string.Equals(OutputType, "Exe", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(OutputType, "WinExe", StringComparison.OrdinalIgnoreCase)) &&
            (IsWeb || IsWebAssembly);

        internal static NebulaBuildConfiguration Read(AnalyzerConfigOptionsProvider provider) =>
            Read(provider.GlobalOptions);

        internal static NebulaBuildConfiguration Read(AnalyzerConfigOptions options)
        {
            return new NebulaBuildConfiguration(
                ReadValue(options, "NebulaCssFramework"),
                ReadValue(options, "NebulaCssFrameworkVersion"),
                ReadValue(options, "NebulaCssStylesheet"),
                ReadValue(options, "OutputType"),
                ReadBoolean(options, "UsingMicrosoftNETSdkWeb"),
                ReadBoolean(options, "UsingMicrosoftNETSdkBlazorWebAssembly"),
                ReadBoolean(options, "NebulaGenerateComponents"));
        }

        public bool Equals(NebulaBuildConfiguration other) =>
            string.Equals(Framework, other.Framework, StringComparison.Ordinal) &&
            string.Equals(FrameworkVersion, other.FrameworkVersion, StringComparison.Ordinal) &&
            string.Equals(StylesheetPath, other.StylesheetPath, StringComparison.Ordinal) &&
            string.Equals(OutputType, other.OutputType, StringComparison.Ordinal) &&
            IsWeb == other.IsWeb &&
            IsWebAssembly == other.IsWebAssembly &&
            GenerateComponents == other.GenerateComponents;

        public override bool Equals(object? obj) => obj is NebulaBuildConfiguration other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = StringComparer.Ordinal.GetHashCode(Framework);
                hash = hash * 31 + StringComparer.Ordinal.GetHashCode(FrameworkVersion);
                hash = hash * 31 + StringComparer.Ordinal.GetHashCode(StylesheetPath);
                hash = hash * 31 + StringComparer.Ordinal.GetHashCode(OutputType);
                hash = hash * 31 + IsWeb.GetHashCode();
                hash = hash * 31 + IsWebAssembly.GetHashCode();
                return hash * 31 + GenerateComponents.GetHashCode();
            }
        }

        private static string ReadValue(AnalyzerConfigOptions options, string name) =>
            options.TryGetValue("build_property." + name, out var value)
                ? value.Trim()
                : string.Empty;

        private static bool ReadBoolean(AnalyzerConfigOptions options, string name) =>
            string.Equals(ReadValue(options, name), "true", StringComparison.OrdinalIgnoreCase);
    }

    internal static class NebulaSelectionParser
    {
        internal static NebulaDetectionResult? Parse(
            NebulaBuildConfiguration configuration,
            IReadOnlyList<EvidenceFile> evidence)
        {
            if (!configuration.IsExecutableHost)
            {
                return null;
            }

            return NebulaDetector.Detect(
                new NebulaExplicitConfiguration(
                    configuration.Framework,
                    configuration.FrameworkVersion,
                    configuration.StylesheetPath),
                evidence);
        }
    }
}
