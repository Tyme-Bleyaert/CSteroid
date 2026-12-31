using System.Collections.Immutable;
using System.Reflection;
using System.Text;
using CSteroid.Nebula.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Extensions.DependencyInjection;
using TailwindMerge;

namespace CSteroid.Nebula.Generator.Tests
{
    internal static class NebulaTestExecution
    {
        private static readonly Lazy<IReadOnlyList<MetadataReference>> CommonReferences = new(CreateReferences);

        internal static IReadOnlyList<MetadataReference> References => CommonReferences.Value;

        internal static CSharpCompilation CreateCompilation(params string[] sources)
        {
            return CSharpCompilation.Create(
                "NebulaGeneratorTests",
                sources.Select((source, index) => CSharpSyntaxTree.ParseText(source, path: index + ".cs")),
                CommonReferences.Value,
                new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    nullableContextOptions: NullableContextOptions.Enable,
                    deterministic: true));
        }

        internal static Dictionary<string, string> HostProperties(
            string framework = "Plain",
            string version = "",
            string outputType = "Exe",
            bool isWeb = true,
            bool isWebAssembly = false,
            string stylesheet = "")
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["NebulaCssFramework"] = framework,
                ["NebulaCssFrameworkVersion"] = version,
                ["NebulaCssStylesheet"] = stylesheet,
                ["OutputType"] = outputType,
                ["UsingMicrosoftNETSdkWeb"] = isWeb ? "true" : "false",
                ["UsingMicrosoftNETSdkBlazorWebAssembly"] = isWebAssembly ? "true" : "false"
            };
        }

        internal static EvidenceFile[] SelectionEvidence(string framework, string version = "")
        {
            if (string.Equals(framework, "Bootstrap", StringComparison.OrdinalIgnoreCase))
            {
                var detectedVersion = version.Length == 0 || version == "5" ? "5.3.3" : version;
                return new[]
                {
                    new EvidenceFile(
                        "Components/App.razor",
                        "<link rel=\"stylesheet\" href=\"https://cdn.jsdelivr.net/npm/bootstrap@" +
                        detectedVersion + "/dist/css/bootstrap.min.css\">")
                };
            }

            if (string.Equals(framework, "Tailwind", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { new EvidenceFile("app.css", "@import \"tailwindcss\";") };
            }

            if (string.Equals(framework, "Bulma", StringComparison.OrdinalIgnoreCase))
            {
                var detectedVersion = version.Length == 0 || version == "1" ? "1.0.4" : version;
                return new[]
                {
                    new EvidenceFile(
                        "Components/App.razor",
                        "<link rel=\"stylesheet\" href=\"https://cdn.jsdelivr.net/npm/bulma@" +
                        detectedVersion + "/css/bulma.min.css\">")
                };
            }

            return Array.Empty<EvidenceFile>();
        }

        internal static AnalyzerOptions CreateAnalyzerOptions(
            IReadOnlyDictionary<string, string> properties,
            params EvidenceFile[] evidence) =>
            new AnalyzerOptions(
                CreateAdditionalTexts(evidence),
                new TestAnalyzerConfigOptionsProvider(properties));

        internal static GeneratorDriver CreateDriver(
            IReadOnlyDictionary<string, string> properties,
            bool trackIncrementalSteps = false,
            params EvidenceFile[] evidence)
        {
            return CSharpGeneratorDriver.Create(
                new[] { new NebulaGenerator().AsSourceGenerator() },
                additionalTexts: CreateAdditionalTexts(evidence),
                optionsProvider: new TestAnalyzerConfigOptionsProvider(properties),
                driverOptions: new GeneratorDriverOptions(
                    IncrementalGeneratorOutputKind.None,
                    trackIncrementalSteps));
        }

        internal static GeneratorDriver ReplaceEvidence(GeneratorDriver driver, params EvidenceFile[] evidence) =>
            driver.ReplaceAdditionalTexts(CreateAdditionalTexts(evidence));

        internal static GeneratorDriver Run(
            GeneratorDriver driver,
            Compilation compilation,
            out Compilation output,
            out ImmutableArray<Diagnostic> diagnostics)
        {
            driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out output, out diagnostics);
            return driver;
        }

        internal static Compilation RunGenerator(
            IReadOnlyDictionary<string, string> properties,
            out ImmutableArray<Diagnostic> diagnostics,
            params string[] sources)
        {
            Run(CreateDriver(properties), CreateCompilation(sources), out var output, out diagnostics);
            return output;
        }

        internal static Compilation RunGenerator(
            IReadOnlyDictionary<string, string> properties,
            out ImmutableArray<Diagnostic> diagnostics,
            EvidenceFile[] evidence,
            params string[] sources)
        {
            Run(CreateDriver(properties, evidence: evidence), CreateCompilation(sources), out var output, out diagnostics);
            return output;
        }

        internal static string GeneratedSource(GeneratorDriver driver)
        {
            var result = Assert.Single(driver.GetRunResult().Results);
            return Assert.Single(result.GeneratedSources).SourceText.ToString();
        }

        internal static Assembly EmitAndLoad(Compilation compilation)
        {
            AssertCompiles(compilation);
            using var stream = new MemoryStream();
            var result = compilation.Emit(stream);
            Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics.Select(diagnostic => diagnostic.ToString())));
            return Assembly.Load(stream.ToArray());
        }

        internal static object? Invoke(Assembly assembly, string methodName)
        {
            try
            {
                return assembly.GetType("Host", throwOnError: true)!
                    .GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)!
                    .Invoke(null, null);
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                throw exception.InnerException;
            }
        }

        internal static void AssertCompiles(Compilation compilation)
        {
            var errors = compilation.GetDiagnostics()
                .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
                .ToArray();
            Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors.Select(diagnostic => diagnostic.ToString())));
        }

        private static ImmutableArray<AdditionalText> CreateAdditionalTexts(IEnumerable<EvidenceFile> evidence) =>
            evidence.Select(file => (AdditionalText)new TestAdditionalText(file.Path, file.Content)).ToImmutableArray();

        private static IReadOnlyList<MetadataReference> CreateReferences()
        {
            var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Concat(new[]
                {
                    typeof(NebulaFramework).Assembly.Location,
                    typeof(Microsoft.AspNetCore.Components.ComponentBase).Assembly.Location,
                    typeof(Microsoft.AspNetCore.Components.Web.HtmlRenderer).Assembly.Location,
                    typeof(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory).Assembly.Location,
                    typeof(IServiceCollection).Assembly.Location,
                    typeof(ServiceCollection).Assembly.Location,
                    typeof(TwMerge).Assembly.Location
                })
                .Distinct(StringComparer.OrdinalIgnoreCase);
            return paths.Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)).ToArray();
        }

        private sealed class TestAdditionalText : AdditionalText
        {
            private readonly SourceText _text;

            internal TestAdditionalText(string path, string content)
            {
                Path = path;
                _text = SourceText.From(content, Encoding.UTF8);
            }

            public override string Path { get; }

            public override SourceText GetText(CancellationToken cancellationToken = default) => _text;
        }

        private sealed class TestAnalyzerConfigOptionsProvider : AnalyzerConfigOptionsProvider
        {
            private readonly TestAnalyzerConfigOptions _globalOptions;

            internal TestAnalyzerConfigOptionsProvider(IReadOnlyDictionary<string, string> properties)
            {
                _globalOptions = new TestAnalyzerConfigOptions(properties);
            }

            public override AnalyzerConfigOptions GlobalOptions => _globalOptions;

            public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => TestAnalyzerConfigOptions.Empty;

            public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => TestAnalyzerConfigOptions.Empty;
        }

        private sealed class TestAnalyzerConfigOptions : AnalyzerConfigOptions
        {
            internal static readonly TestAnalyzerConfigOptions Empty = new(new Dictionary<string, string>());

            private readonly IReadOnlyDictionary<string, string> _properties;

            internal TestAnalyzerConfigOptions(IReadOnlyDictionary<string, string> properties)
            {
                _properties = properties;
            }

            public override bool TryGetValue(string key, out string value)
            {
                const string prefix = "build_property.";
                if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                    _properties.TryGetValue(key.Substring(prefix.Length), out var property))
                {
                    value = property;
                    return true;
                }

                value = string.Empty;
                return false;
            }
        }
    }
}
