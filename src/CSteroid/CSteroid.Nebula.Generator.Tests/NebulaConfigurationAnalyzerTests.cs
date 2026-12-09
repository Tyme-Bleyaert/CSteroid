using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using static CSteroid.Nebula.Generator.Tests.NebulaTestExecution;

namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaConfigurationAnalyzerTests
    {
        [Fact]
        public async Task Supported_diagnostics_cover_only_registration()
        {
            var analyzer = new NebulaConfigurationAnalyzer();

            Assert.Equal(new[] { "NEB007", "NEB008" }, analyzer.SupportedDiagnostics.Select(descriptor => descriptor.Id));
        }

        [Fact]
        public async Task A_host_without_fluent_registration_reports_NEB007()
        {
            var diagnostics = await Analyze(
                HostProperties("Tailwind", "4"),
                "public sealed class Consumer { }",
                SelectionEvidence("Tailwind", "4"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB007", diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
            Assert.Contains("AddNebula()", diagnostic.GetMessage(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_host_with_parameterless_registration_reports_no_NEB007()
        {
            var diagnostics = await Analyze(
                HostProperties("Tailwind", "4"),
                """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register(IServiceCollection services)
                    {
                        services.AddNebula();
                    }
                }
                """,
                SelectionEvidence("Tailwind", "4"));

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task A_host_with_parameterless_registration_and_a_fluent_mismatch_still_reports_NEB008()
        {
            var diagnostics = await Analyze(
                HostProperties("Tailwind", "4"),
                """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register(IServiceCollection services)
                    {
                        services.AddNebula();
                        services.AddNebula(options => options.Css.UseBootstrap());
                    }
                }
                """,
                SelectionEvidence("Tailwind", "4"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB008", diagnostic.Id);
        }

        [Fact]
        public async Task A_matching_direct_declaration_has_no_diagnostic()
        {
            var diagnostics = await Analyze(
                HostProperties("Tailwind", "4"),
                RegistrationSource("UseTailwind"),
                SelectionEvidence("Tailwind", "4"));

            Assert.Empty(diagnostics);
        }

        [Theory]
        [InlineData("options => options.Css.UseBootstrap()")]
        [InlineData("options => { options.Css.UseBootstrap(); }")]
        public async Task A_single_direct_mismatch_reports_a_fixable_NEB008(string lambda)
        {
            var source = $$"""
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register(IServiceCollection services)
                    {
                        services.AddNebula({{lambda}});
                    }
                }
                """;

            var diagnostics = await Analyze(
                HostProperties("Tailwind", "4"),
                source,
                SelectionEvidence("Tailwind", "4"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB008", diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.Equal("Tailwind", diagnostic.Properties[NebulaDiagnostics.SelectedFrameworkProperty]);
            Assert.Equal("true", diagnostic.Properties[NebulaDiagnostics.CanFixProperty]);
        }

        [Fact]
        public async Task Conflicting_direct_declarations_report_an_error_without_a_fix()
        {
            var diagnostics = await Analyze(HostProperties(), """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register(IServiceCollection services)
                    {
                        services.AddNebula(options =>
                        {
                            options.Css.UsePlain();
                            options.Css.UseTailwind();
                        });
                    }
                }
                """);

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB008", diagnostic.Id);
            Assert.False(diagnostic.Properties.ContainsKey(NebulaDiagnostics.CanFixProperty));
        }

        [Fact]
        public async Task Corroborated_detected_evidence_makes_a_direct_mismatch_fixable()
        {
            var properties = HostProperties();
            properties.Remove("NebulaCssFramework");
            properties.Remove("NebulaCssFrameworkVersion");
            var diagnostics = await Analyze(
                properties,
                RegistrationSource("UseBootstrap"),
                new EvidenceFile("app.css", "@import \"tailwindcss\";"),
                new EvidenceFile("package.json", "{\"dependencies\":{\"tailwindcss\":\"4.1.4\"}}"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB008", diagnostic.Id);
            Assert.Equal("Tailwind", diagnostic.Properties[NebulaDiagnostics.SelectedFrameworkProperty]);
            Assert.Equal("true", diagnostic.Properties[NebulaDiagnostics.CanFixProperty]);
        }

        [Fact]
        public async Task Single_marker_detection_reports_a_mismatch_without_a_fix()
        {
            var properties = HostProperties();
            properties.Remove("NebulaCssFramework");
            properties.Remove("NebulaCssFrameworkVersion");
            var diagnostics = await Analyze(
                properties,
                RegistrationSource("UseBootstrap"),
                new EvidenceFile("app.css", "@import \"tailwindcss\";"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB008", diagnostic.Id);
            Assert.False(diagnostic.Properties.ContainsKey(NebulaDiagnostics.CanFixProperty));
        }

        [Fact]
        public async Task Conditional_configuration_is_left_for_runtime_validation()
        {
            var diagnostics = await Analyze(HostProperties(), """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register(IServiceCollection services, bool useTailwind)
                    {
                        services.AddNebula(options =>
                        {
                            if (useTailwind) options.Css.UseTailwind();
                            else options.Css.UsePlain();
                        });
                    }
                }
                """);

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task A_class_library_does_not_need_registration()
        {
            var diagnostics = await Analyze(
                HostProperties("Tailwind", "4", outputType: "Library"),
                "public sealed class Consumer { }");

            Assert.Empty(diagnostics);
        }

        internal static Task<ImmutableArray<Diagnostic>> Analyze(
            IReadOnlyDictionary<string, string> properties,
            string source,
            params EvidenceFile[] evidence)
        {
            var output = RunGenerator(properties, out var generatorDiagnostics, evidence, source);
            Assert.Empty(generatorDiagnostics);
            AssertCompiles(output);
            return output.WithAnalyzers(
                ImmutableArray.Create<DiagnosticAnalyzer>(new NebulaConfigurationAnalyzer()),
                CreateAnalyzerOptions(properties, evidence)).GetAnalyzerDiagnosticsAsync();
        }

        private static string RegistrationSource(string methodName) => $$"""
            using CSteroid.Nebula;
            using Microsoft.Extensions.DependencyInjection;
            public static class Host
            {
                public static void Register(IServiceCollection services)
                {
                    services.AddNebula(options => options.Css.{{methodName}}());
                }
            }
            """;
    }
}
