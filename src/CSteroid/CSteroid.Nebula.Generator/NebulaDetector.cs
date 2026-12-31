using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace CSteroid.Nebula.Generator
{
    internal enum NebulaDetectionConfidence
    {
        None,
        SingleMarker,
        Corroborated,
        Explicit
    }

    internal readonly struct NebulaExplicitConfiguration
    {
        internal NebulaExplicitConfiguration(string framework, string frameworkVersion, string stylesheetPath)
        {
            Framework = framework?.Trim() ?? string.Empty;
            FrameworkVersion = frameworkVersion?.Trim() ?? string.Empty;
            StylesheetPath = stylesheetPath?.Trim() ?? string.Empty;
        }

        internal string Framework { get; }

        internal string FrameworkVersion { get; }

        internal string StylesheetPath { get; }

        internal bool HasSelection => Framework.Length > 0 || FrameworkVersion.Length > 0;
    }

    internal sealed class EvidenceFile
    {
        internal EvidenceFile(string path, string content)
        {
            Path = path ?? string.Empty;
            Content = content ?? string.Empty;
        }

        internal string Path { get; }

        internal string Content { get; }

        internal static EvidenceFile? Read(AdditionalText file, CancellationToken cancellationToken)
        {
            var text = file.GetText(cancellationToken);
            return text is null ? null : new EvidenceFile(file.Path, text.ToString());
        }
    }

    internal sealed class NebulaDetectionResult : IEquatable<NebulaDetectionResult>
    {
        internal NebulaDetectionResult(
            NebulaAdapter? adapter,
            string version,
            NebulaDetectionConfidence confidence,
            ImmutableArray<Diagnostic> diagnostics)
        {
            Adapter = adapter;
            Version = version;
            Confidence = confidence;
            Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
        }

        internal NebulaAdapter? Adapter { get; }

        internal NebulaFrameworkKind? Family => Adapter?.Framework;

        internal string Version { get; }

        internal NebulaDetectionConfidence Confidence { get; }

        internal ImmutableArray<Diagnostic> Diagnostics { get; }

        public bool Equals(NebulaDetectionResult? other)
        {
            if (ReferenceEquals(this, other))
            {
                return true;
            }

            if (other is null || Family != other.Family ||
                !string.Equals(Version, other.Version, StringComparison.Ordinal) ||
                Confidence != other.Confidence || Diagnostics.Length != other.Diagnostics.Length)
            {
                return false;
            }

            for (var index = 0; index < Diagnostics.Length; index++)
            {
                if (!DiagnosticEquals(Diagnostics[index], other.Diagnostics[index]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as NebulaDetectionResult);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = Family.GetHashCode();
                hash = hash * 31 + StringComparer.Ordinal.GetHashCode(Version);
                hash = hash * 31 + Confidence.GetHashCode();
                foreach (var diagnostic in Diagnostics)
                {
                    hash = hash * 31 + StringComparer.Ordinal.GetHashCode(diagnostic.Id);
                    hash = hash * 31 + diagnostic.Severity.GetHashCode();
                    hash = hash * 31 + StringComparer.Ordinal.GetHashCode(diagnostic.GetMessage(CultureInfo.InvariantCulture));
                }

                return hash;
            }
        }

        private static bool DiagnosticEquals(Diagnostic left, Diagnostic right) =>
            string.Equals(left.Id, right.Id, StringComparison.Ordinal) &&
            left.Severity == right.Severity &&
            string.Equals(
                left.GetMessage(CultureInfo.InvariantCulture),
                right.GetMessage(CultureInfo.InvariantCulture),
                StringComparison.Ordinal);
    }

    internal static class NebulaDetector
    {
        private const int MaximumFiles = 32;
        private const int MaximumFileLength = 2 * 1024 * 1024;
        private const int MaximumTotalLength = 4 * 1024 * 1024;
        private const int MaximumMatchesPerMarker = 8;
        private const int MaximumDiagnosticEvidence = 8;
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);

        private static readonly Regex HostComments = new Regex(
            @"<!--[\s\S]*?-->|@\*[\s\S]*?\*@",
            RegexOptions.CultureInvariant,
            RegexTimeout);

        private static readonly Regex CssComments = new Regex(
            @"/\*[\s\S]*?\*/",
            RegexOptions.CultureInvariant,
            RegexTimeout);

        private static readonly Regex ExplicitVersion = new Regex(
            @"^v?(?<version>(?:0|[1-9]\d*)(?:\.(?:0|[1-9]\d*)){0,2}(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?)$",
            RegexOptions.CultureInvariant,
            RegexTimeout);

        private static readonly Regex EvidenceVersion = new Regex(
            @"(?<!\d)(?<version>(?:0|[1-9]\d*)(?:\.(?:0|[1-9]\d*)){0,2}(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?)",
            RegexOptions.CultureInvariant,
            RegexTimeout);

        internal static NebulaDetectionResult Detect(
            NebulaExplicitConfiguration explicitConfig,
            IReadOnlyList<EvidenceFile> evidence)
        {
            var observations = ReadObservations(evidence, out var skippedEvidence);
            return explicitConfig.HasSelection
                ? SelectExplicit(explicitConfig, observations)
                : SelectAutomatic(observations, skippedEvidence);
        }

        private static NebulaDetectionResult SelectExplicit(
            NebulaExplicitConfiguration configuration,
            Observation[] observations)
        {
            if (configuration.Framework.Length == 0 ||
                !NebulaCatalog.TryGetFramework(configuration.Framework, out var framework))
            {
                return Invalid(configuration);
            }

            ObservedVersion? parsedVersion = null;
            if (configuration.FrameworkVersion.Length > 0 &&
                !TryReadExplicitVersion(configuration.FrameworkVersion, out parsedVersion))
            {
                return Invalid(configuration);
            }

            if (framework == NebulaFrameworkKind.Plain)
            {
                return parsedVersion is null || parsedVersion.Major == 0
                    ? Result(NebulaCatalog.Select(framework, null), string.Empty, NebulaDetectionConfidence.Explicit)
                    : Invalid(configuration);
            }

            var adapter = NebulaCatalog.Select(framework, parsedVersion?.Major);
            if (adapter is null)
            {
                return Invalid(configuration);
            }

            var sameFamily = observations.Where(observation => observation.Family == framework).ToArray();
            var contradictory = sameFamily.Where(observation =>
                observation.Major > 0 && observation.Major != adapter.Major).ToArray();
            if (contradictory.Length > 0)
            {
                return ConflictingExplicit(configuration, contradictory);
            }

            var compatible = sameFamily.Where(observation =>
                observation.Major == 0 || observation.Major == adapter.Major).ToArray();
            if (!compatible.Any(observation => observation.ProvidesStylesheet))
            {
                var otherFamily = observations.Where(observation =>
                    observation.Major > 0 && observation.Family != framework).ToArray();
                return sameFamily.Length == 0 && otherFamily.Length > 0
                    ? ConflictingExplicit(configuration, otherFamily)
                    : MissingStylesheet(configuration, observations);
            }

            var version = parsedVersion?.Normalized ?? DetectedVersion(adapter, compatible);
            var diagnostics = ImmutableArray<Diagnostic>.Empty;
            if (parsedVersion is not null && parsedVersion.ComponentCount > 1)
            {
                var detectedVersions = compatible.Where(observation =>
                    observation.IsExact && observation.ComponentCount >= parsedVersion.ComponentCount).ToArray();
                if (detectedVersions.Length > 0 &&
                    !detectedVersions.Any(observation => VersionsMatch(parsedVersion, observation)))
                {
                    diagnostics = ImmutableArray.Create(Diagnostic.Create(
                        NebulaDiagnostics.ExplicitVersionMismatch,
                        Location.None,
                        parsedVersion.Normalized,
                        DescribeEvidence(detectedVersions)));
                }
            }

            return Result(adapter, version, NebulaDetectionConfidence.Explicit, diagnostics);
        }

        private static NebulaDetectionResult SelectAutomatic(Observation[] observations, bool skippedEvidence)
        {
            var strong = observations.Where(observation => observation.Major > 0).ToArray();
            var strongFamilies = strong.Select(observation => observation.Family).Distinct().ToArray();
            if (strongFamilies.Length > 1)
            {
                return Fallback(NebulaDiagnostics.ConflictingEvidence, observations);
            }

            var supported = strong.Where(observation =>
                observation.Family != NebulaFrameworkKind.Plain &&
                NebulaCatalog.Select(observation.Family, observation.Major) is not null).ToArray();
            if (supported.Length > 0)
            {
                var family = supported[0].Family;
                var adapter = NebulaCatalog.Select(family, supported[0].Major);
                if (adapter is null || strong.Any(observation =>
                    observation.Family == family && observation.Major != adapter.Major))
                {
                    return Fallback(NebulaDiagnostics.InsufficientEvidence, observations);
                }

                var compatible = observations.Where(observation =>
                    observation.Family == family &&
                    (observation.Major == 0 || observation.Major == adapter.Major)).ToArray();
                var independent = compatible.Where(observation =>
                    observation.Major > 0 || !compatible.Any(other =>
                        other.Major > 0 && other.ProvidesStylesheet &&
                        string.Equals(other.Path, observation.Path, StringComparison.Ordinal))).ToArray();
                var confidence = independent.Select(observation => observation.Kind).Distinct().Count() > 1
                    ? NebulaDetectionConfidence.Corroborated
                    : NebulaDetectionConfidence.SingleMarker;
                return Result(adapter, DetectedVersion(adapter, compatible), confidence);
            }

            if (observations.Select(observation => observation.Family).Distinct().Count() > 1)
            {
                return Fallback(NebulaDiagnostics.ConflictingEvidence, observations);
            }

            return strong.Length > 0 || observations.Length > 0 || skippedEvidence
                ? Fallback(NebulaDiagnostics.InsufficientEvidence, observations)
                : Result(
                    NebulaCatalog.Select(NebulaFrameworkKind.Plain, null),
                    string.Empty,
                    NebulaDetectionConfidence.None,
                    ImmutableArray.Create(Diagnostic.Create(NebulaDiagnostics.NoExplicitSelection, Location.None)));
        }

        private static Observation[] ReadObservations(
            IReadOnlyList<EvidenceFile> evidence,
            out bool skippedEvidence)
        {
            skippedEvidence = false;
            var candidates = new SortedDictionary<string, string>(StringComparer.Ordinal);
            if (evidence is not null)
            {
                foreach (var file in evidence)
                {
                    if (file is null)
                    {
                        continue;
                    }

                    var path = NormalizePath(file.Path);
                    if (path.Length == 0)
                    {
                        continue;
                    }

                    if (!candidates.TryGetValue(path, out var existing) ||
                        string.CompareOrdinal(file.Content, existing) < 0)
                    {
                        candidates[path] = file.Content;
                    }
                }
            }

            var observations = new List<Observation>();
            var filesRead = 0;
            var totalLength = 0;
            foreach (var pair in candidates)
            {
                if (filesRead >= MaximumFiles || pair.Value.Length > MaximumFileLength ||
                    totalLength + pair.Value.Length > MaximumTotalLength)
                {
                    skippedEvidence = true;
                    continue;
                }

                filesRead++;
                totalLength += pair.Value.Length;
                try
                {
                    ReadFile(pair.Key, pair.Value, observations);
                }
                catch (RegexMatchTimeoutException)
                {
                    skippedEvidence = true;
                }
            }

            return observations
                .GroupBy(observation => observation.Key, StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(observation => observation.Path, StringComparer.Ordinal)
                .ThenBy(observation => observation.MarkerId, StringComparer.Ordinal)
                .ThenBy(observation => observation.Version, StringComparer.Ordinal)
                .ToArray();
        }

        private static void ReadFile(string path, string content, List<Observation> observations)
        {
            var fileName = GetFileName(path);
            var isHost = path.EndsWith(".razor", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".html", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase);
            var isCss = path.EndsWith(".css", StringComparison.OrdinalIgnoreCase);
            var isPackage = string.Equals(fileName, "package.json", StringComparison.OrdinalIgnoreCase);
            var isLibMan = string.Equals(fileName, "libman.json", StringComparison.OrdinalIgnoreCase);
            var isBundlerConfig =
                fileName.StartsWith("tailwind.config.", StringComparison.OrdinalIgnoreCase) ||
                fileName.StartsWith("postcss.config.", StringComparison.OrdinalIgnoreCase) ||
                fileName.StartsWith("vite.config.", StringComparison.OrdinalIgnoreCase) ||
                fileName.StartsWith("webpack.config.", StringComparison.OrdinalIgnoreCase);

            var uncommented = isHost
                ? HostComments.Replace(content, string.Empty)
                : isCss
                    ? CssComments.Replace(content, string.Empty)
                    : content;
            foreach (var marker in NebulaCatalog.DetectionMarkers)
            {
                if (!Applies(marker.Kind, isHost, isCss, isPackage, isLibMan, isBundlerConfig))
                {
                    continue;
                }

                var input = isCss && marker.Kind == NebulaDetectionMarkerKind.CssBanner
                    ? content
                    : uncommented;

                if (marker.Kind == NebulaDetectionMarkerKind.LocalStylesheet)
                {
                    AddMatches(path, path, marker, observations);
                }

                AddMatches(path, input, marker, observations);
            }
        }

        private static bool Applies(
            NebulaDetectionMarkerKind kind,
            bool isHost,
            bool isCss,
            bool isPackage,
            bool isLibMan,
            bool isBundlerConfig)
        {
            switch (kind)
            {
                case NebulaDetectionMarkerKind.CdnStylesheet:
                case NebulaDetectionMarkerKind.LocalStylesheet:
                    return isHost || isCss;
                case NebulaDetectionMarkerKind.CssBanner:
                case NebulaDetectionMarkerKind.CssDirective:
                    return isCss;
                case NebulaDetectionMarkerKind.PackageDependency:
                    return isPackage;
                case NebulaDetectionMarkerKind.LibManLibrary:
                    return isLibMan;
                case NebulaDetectionMarkerKind.BundlerPlugin:
                    return isBundlerConfig;
                default:
                    return false;
            }
        }

        private static void AddMatches(
            string path,
            string input,
            NebulaDetectionMarker marker,
            List<Observation> observations)
        {
            var matches = 0;
            foreach (Match match in marker.Expression.Matches(input))
            {
                ObservedVersion? version = null;
                var group = match.Groups["version"];
                if (group.Success && group.Value.Length > 0 &&
                    !TryReadEvidenceVersion(group.Value, out version))
                {
                    continue;
                }

                var major = version?.Major ?? marker.Major;
                observations.Add(new Observation(path, marker, version, major));
                matches++;
                if (matches >= MaximumMatchesPerMarker)
                {
                    break;
                }
            }
        }

        private static string NormalizePath(string path)
        {
            var value = (path ?? string.Empty).Trim().Replace('\\', '/');
            if (value.Length == 0)
            {
                return string.Empty;
            }

            var segments = value.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            var normalized = new List<string>(segments.Length);
            foreach (var segment in segments)
            {
                if (segment == ".")
                {
                    continue;
                }

                if (segment == "..")
                {
                    return string.Empty;
                }

                normalized.Add(segment);
            }

            var prefix = value.StartsWith("/", StringComparison.Ordinal) ? "/" : string.Empty;
            return prefix + string.Join("/", normalized);
        }

        private static string GetFileName(string path)
        {
            var separator = path.LastIndexOf('/');
            return separator < 0 ? path : path.Substring(separator + 1);
        }

        private static bool TryReadExplicitVersion(string value, out ObservedVersion? version)
        {
            var match = ExplicitVersion.Match(value.Trim());
            if (!match.Success)
            {
                version = null;
                return false;
            }

            return TryCreateVersion(match.Groups["version"].Value, true, out version);
        }

        private static bool TryReadEvidenceVersion(string value, out ObservedVersion? version)
        {
            var match = EvidenceVersion.Match(value.Trim());
            if (!match.Success)
            {
                version = null;
                return false;
            }

            var normalized = match.Groups["version"].Value;
            var trimmed = value.Trim();
            var isExact = string.Equals(trimmed, normalized, StringComparison.Ordinal) ||
                string.Equals(trimmed, "v" + normalized, StringComparison.Ordinal);
            return TryCreateVersion(normalized, isExact, out version);
        }

        private static bool TryCreateVersion(string value, bool isExact, out ObservedVersion? version)
        {
            var numericEnd = value.IndexOfAny(new[] { '-', '+' });
            var numeric = numericEnd < 0 ? value : value.Substring(0, numericEnd);
            var parts = numeric.Split('.');
            if (parts.Length == 0 || parts.Length > 3 ||
                !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var major))
            {
                version = null;
                return false;
            }

            version = new ObservedVersion(value, major, parts.Length, isExact);
            return true;
        }

        private static bool VersionsMatch(ObservedVersion explicitVersion, Observation detected)
        {
            if (explicitVersion.ComponentCount == 1)
            {
                return explicitVersion.Major == detected.Major;
            }

            if (explicitVersion.ComponentCount == 2)
            {
                return detected.ComponentCount >= 2 &&
                    (string.Equals(explicitVersion.Normalized, detected.Version, StringComparison.OrdinalIgnoreCase) ||
                     detected.Version.StartsWith(explicitVersion.Normalized + ".", StringComparison.Ordinal));
            }

            return string.Equals(explicitVersion.Normalized, detected.Version, StringComparison.OrdinalIgnoreCase);
        }

        private static string DetectedVersion(NebulaAdapter adapter, Observation[] observations)
        {
            var exact = observations.Where(observation => observation.IsExact)
                .Select(observation => observation.Version)
                .Where(version => version.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(version => version, StringComparer.Ordinal)
                .ToArray();
            return exact.Length == 1
                ? exact[0]
                : adapter.Major.ToString(CultureInfo.InvariantCulture);
        }

        private static NebulaDetectionResult Fallback(
            DiagnosticDescriptor descriptor,
            Observation[] observations)
        {
            var diagnostic = descriptor == NebulaDiagnostics.ConflictingEvidence
                ? Diagnostic.Create(descriptor, Location.None, DescribeEvidence(observations))
                : Diagnostic.Create(
                    descriptor,
                    Location.None,
                    DescribeEvidence(observations),
                    NebulaCatalog.SupportedAdapters);
            return Result(
                NebulaCatalog.Select(NebulaFrameworkKind.Plain, null),
                string.Empty,
                NebulaDetectionConfidence.None,
                ImmutableArray.Create(diagnostic));
        }

        private static NebulaDetectionResult Invalid(NebulaExplicitConfiguration configuration)
        {
            return Error(Diagnostic.Create(
                NebulaDiagnostics.InvalidExplicitSelection,
                Location.None,
                configuration.Framework.Length == 0 ? "(unspecified)" : configuration.Framework,
                configuration.FrameworkVersion.Length == 0 ? "(unspecified)" : configuration.FrameworkVersion,
                NebulaCatalog.SupportedAdapters));
        }

        private static NebulaDetectionResult ConflictingExplicit(
            NebulaExplicitConfiguration configuration,
            Observation[] evidence)
        {
            return Error(Diagnostic.Create(
                NebulaDiagnostics.ConflictingExplicitSelection,
                Location.None,
                configuration.Framework,
                DisplayVersion(configuration.FrameworkVersion),
                DescribeEvidence(evidence)));
        }

        private static NebulaDetectionResult MissingStylesheet(
            NebulaExplicitConfiguration configuration,
            Observation[] observations)
        {
            return Error(Diagnostic.Create(
                NebulaDiagnostics.MissingExplicitStylesheet,
                Location.None,
                configuration.Framework,
                DisplayVersion(configuration.FrameworkVersion),
                DescribeEvidence(observations)));
        }

        private static NebulaDetectionResult Error(Diagnostic diagnostic) =>
            new NebulaDetectionResult(null, string.Empty, NebulaDetectionConfidence.None, ImmutableArray.Create(diagnostic));

        private static NebulaDetectionResult Result(
            NebulaAdapter? adapter,
            string version,
            NebulaDetectionConfidence confidence,
            ImmutableArray<Diagnostic>? diagnostics = null) =>
            new NebulaDetectionResult(adapter, version, confidence, diagnostics ?? ImmutableArray<Diagnostic>.Empty);

        private static string DisplayVersion(string version) => version.Length == 0 ? "(unspecified)" : version;

        private static string DescribeEvidence(Observation[] observations)
        {
            var evidence = observations.Select(observation =>
                    observation.Path + " [" + observation.MarkerId +
                    (observation.Version.Length == 0 ? string.Empty : " " + observation.Version) + "]")
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .Take(MaximumDiagnosticEvidence)
                .ToArray();
            return evidence.Length == 0 ? "(none)" : string.Join("; ", evidence);
        }

        private sealed class ObservedVersion
        {
            internal ObservedVersion(string normalized, int major, int componentCount, bool isExact)
            {
                Normalized = normalized;
                Major = major;
                ComponentCount = componentCount;
                IsExact = isExact;
            }

            internal string Normalized { get; }

            internal int Major { get; }

            internal int ComponentCount { get; }

            internal bool IsExact { get; }
        }

        private sealed class Observation
        {
            internal Observation(
                string path,
                NebulaDetectionMarker marker,
                ObservedVersion? version,
                int major)
            {
                Path = path;
                Family = marker.Framework;
                Major = major;
                Version = version?.Normalized ??
                    (marker.Major > 0 ? marker.Major.ToString(CultureInfo.InvariantCulture) : string.Empty);
                ComponentCount = version?.ComponentCount ?? (marker.Major > 0 ? 1 : 0);
                IsExact = version?.IsExact ?? false;
                Kind = marker.Kind;
                ProvidesStylesheet = marker.ProvidesStylesheet;
                MarkerId = marker.Id;
                Key = path + "\u001f" + marker.Id + "\u001f" + Version;
            }

            internal string Path { get; }

            internal NebulaFrameworkKind Family { get; }

            internal int Major { get; }

            internal string Version { get; }

            internal int ComponentCount { get; }

            internal bool IsExact { get; }

            internal NebulaDetectionMarkerKind Kind { get; }

            internal bool ProvidesStylesheet { get; }

            internal string MarkerId { get; }

            internal string Key { get; }
        }
    }
}
