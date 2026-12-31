using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using static CSteroid.Nebula.Generator.Tests.NebulaTestExecution;

namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaGeneratorTests
    {
        [Theory]
        [InlineData("Plain", "", "NebulaFramework.Plain", "nebula.plain.css", "nebula-button nebula-button--primary")]
        [InlineData("Bootstrap", "5", "NebulaFramework.Bootstrap", "nebula.bootstrap5.css", "btn btn-primary")]
        [InlineData("Tailwind", "4.3.5", "NebulaFramework.Tailwind", "nebula.tailwind4.css", "bg-blue-600 text-white")]
        [InlineData("Bulma", "1.0.4", "NebulaFramework.Bulma", "nebula.bulma1.css", "button is-primary")]
        public void Explicit_selection_emits_only_the_selected_profile(
            string framework,
            string version,
            string expectedFramework,
            string expectedAsset,
            string expectedClasses)
        {
            var driver = Run(
                CreateDriver(
                    HostProperties(framework, version),
                    evidence: SelectionEvidence(framework, version)),
                CreateCompilation("public sealed class Consumer { }"),
                out var output,
                out var diagnostics);

            Assert.Empty(diagnostics);
            AssertCompiles(output);
            var source = GeneratedSource(driver);
            Assert.Contains(expectedFramework, source);
            Assert.Contains(expectedAsset, source);
            Assert.Contains(expectedClasses, source);
            Assert.Contains("internal static class NebulaServiceCollectionExtensions", source);
            Assert.Equal(1, output.SyntaxTrees.Count(tree => tree.FilePath.EndsWith("Nebula.g.cs", StringComparison.Ordinal)));

            if (framework != "Plain")
            {
                Assert.DoesNotContain("nebula-button nebula-button--primary", source);
            }

            if (framework != "Bootstrap")
            {
                Assert.DoesNotContain("btn btn-primary", source);
            }

            if (framework != "Tailwind")
            {
                Assert.DoesNotContain("bg-blue-600 text-white", source);
                Assert.DoesNotContain("TailwindMerge.TwMerge", source);
            }

            if (framework != "Bulma")
            {
                Assert.DoesNotContain("button is-primary", source);
                Assert.DoesNotContain("nebula.bulma1.css", source);
            }
        }

        [Theory]
        [InlineData("Bootstrap")]
        [InlineData("Tailwind")]
        [InlineData("Bulma")]
        public void The_only_supported_major_is_used_when_version_is_omitted(string framework)
        {
            var output = RunGenerator(
                HostProperties(framework),
                out var diagnostics,
                SelectionEvidence(framework),
                "public sealed class Consumer { }");

            Assert.Empty(diagnostics);
            AssertCompiles(output);
        }

        [Theory]
        [InlineData("Unknown", "")]
        [InlineData("Plain", "1")]
        [InlineData("Bootstrap", "4")]
        [InlineData("Tailwind", "not-a-version")]
        [InlineData("Bulma", "0")]
        public void Invalid_explicit_selection_fails_without_emitting_source(string framework, string version)
        {
            var output = RunGenerator(
                HostProperties(framework, version),
                out var diagnostics,
                "public sealed class Consumer { }");

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB004", diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.DoesNotContain(output.SyntaxTrees, tree => tree.FilePath.EndsWith("Nebula.g.cs", StringComparison.Ordinal));
        }

        [Fact]
        public void Missing_explicit_selection_emits_plain_with_an_info_diagnostic()
        {
            var properties = HostProperties();
            properties.Remove("NebulaCssFramework");

            var output = RunGenerator(properties, out var diagnostics, "public sealed class Consumer { }");

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB001", diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Info, diagnostic.Severity);
            AssertCompiles(output);
        }

        [Fact]
        public void Detected_evidence_selects_a_framework_without_explicit_properties()
        {
            var properties = HostProperties();
            properties.Remove("NebulaCssFramework");
            properties.Remove("NebulaCssFrameworkVersion");

            var output = RunGenerator(
                properties,
                out var diagnostics,
                new[] { new EvidenceFile("app.css", "@import \"tailwindcss\";") },
                "public sealed class Consumer { }");

            Assert.Empty(diagnostics);
            AssertCompiles(output);
            Assert.Contains("NebulaFramework.Tailwind", output.SyntaxTrees.Single(tree =>
                tree.FilePath.EndsWith("Nebula.g.cs", StringComparison.Ordinal)).ToString());
        }

        [Fact]
        public void An_explicit_adapter_without_stylesheet_evidence_fails_without_emitting_source()
        {
            var output = RunGenerator(
                HostProperties("Bootstrap", "5"),
                out var diagnostics,
                "public sealed class Consumer { }");

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal("NEB004", diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.Contains("stylesheet", diagnostic.GetMessage(), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(output.SyntaxTrees, tree => tree.FilePath.EndsWith("Nebula.g.cs", StringComparison.Ordinal));
        }

        [Fact]
        public void Conflicting_detected_evidence_emits_plain_with_NEB002()
        {
            var properties = HostProperties();
            properties.Remove("NebulaCssFramework");
            properties.Remove("NebulaCssFrameworkVersion");
            var output = RunGenerator(
                properties,
                out var diagnostics,
                new[]
                {
                    new EvidenceFile("app.css", "@import \"tailwindcss\";"),
                    new EvidenceFile("package.json", "{\"dependencies\":{\"bootstrap\":\"5.3.3\"}}")
                },
                "public sealed class Consumer { }");

            Assert.Equal("NEB002", Assert.Single(diagnostics).Id);
            AssertCompiles(output);
            Assert.Contains("NebulaFramework.Plain", output.SyntaxTrees.Single(tree =>
                tree.FilePath.EndsWith("Nebula.g.cs", StringComparison.Ordinal)).ToString());
        }

        [Theory]
        [InlineData("Library", true, false)]
        [InlineData("Exe", false, false)]
        [InlineData("WinExe", false, false)]
        public void Non_host_projects_emit_nothing(string outputType, bool isWeb, bool isWebAssembly)
        {
            var output = RunGenerator(
                HostProperties("Tailwind", "4", outputType, isWeb, isWebAssembly),
                out var diagnostics,
                "public sealed class Consumer { }");

            Assert.Empty(diagnostics);
            Assert.DoesNotContain(output.SyntaxTrees, tree => tree.FilePath.EndsWith("Nebula.g.cs", StringComparison.Ordinal));
        }

        [Fact]
        public void WebAssembly_executables_emit_the_selected_profile()
        {
            var output = RunGenerator(
                HostProperties("Bootstrap", "5", "Exe", false, true),
                out var diagnostics,
                SelectionEvidence("Bootstrap", "5"),
                "public sealed class Consumer { }");

            Assert.Empty(diagnostics);
            AssertCompiles(output);
        }

        [Fact]
        public void Component_mode_emits_only_the_declared_public_components()
        {
            var properties = HostProperties("Plain", outputType: "Library", isWeb: false);
            properties["NebulaGenerateComponents"] = "true";
            var driver = Run(
                CreateDriver(properties),
                CreateCompilation("public sealed class Consumer { }"),
                out var output,
                out var diagnostics);

            Assert.Empty(diagnostics);
            var source = GeneratedSource(driver);
            Assert.Contains("public sealed partial class NebulaNavigationLink", source);
            Assert.Contains("public sealed partial class NebulaBadge", source);
            Assert.Contains("NebulaComponent.NavigationLink", source);
            Assert.Contains("NebulaComponent.Badge", source);
            Assert.Contains("builder.AddMultipleAttributes(1, AdditionalAttributes);", source);
            Assert.Contains("builder.AddAttribute(2, \"href\"", source);
            Assert.Contains("builder.AddContent(8, Text);", source);
            Assert.DoesNotContain("class NebulaRenderers", source);
            Assert.DoesNotContain(output.SyntaxTrees, tree => tree.FilePath.EndsWith("Nebula.g.cs", StringComparison.Ordinal));
            Assert.Equal(1, output.SyntaxTrees.Count(tree => tree.FilePath.EndsWith("Nebula.Components.g.cs", StringComparison.Ordinal)));
        }

        [Fact]
        public void Repeated_runs_produce_byte_identical_stable_utf8_lf_output()
        {
            var properties = HostProperties("Tailwind", "4");
            var compilation = CreateCompilation("public sealed class Consumer { }");
            var evidence = SelectionEvidence("Tailwind", "4");
            var first = Run(CreateDriver(properties, evidence: evidence), compilation, out _, out var firstDiagnostics);
            var second = Run(CreateDriver(properties, evidence: evidence), compilation, out _, out var secondDiagnostics);

            Assert.Empty(firstDiagnostics);
            Assert.Empty(secondDiagnostics);
            var result = Assert.Single(first.GetRunResult().Results);
            var source = Assert.Single(result.GeneratedSources);
            Assert.Equal(source.SourceText.ToString(), GeneratedSource(second));
            Assert.Equal(65001, source.SourceText.Encoding!.CodePage);
            Assert.DoesNotContain("\r", source.SourceText.ToString());
            Assert.Equal("Nebula.g.cs", source.HintName);
            Assert.StartsWith("// <auto-generated />", source.SourceText.ToString());
        }

        [Fact]
        public void An_unrelated_edit_keeps_detection_and_configuration_cached()
        {
            var compilation = CreateCompilation(
                "public sealed class Consumer { }",
                "public sealed class Unrelated { public int Value { get; set; } }");
            var driver = Run(
                CreateDriver(
                    HostProperties("Tailwind", "4"),
                    trackIncrementalSteps: true,
                    evidence: SelectionEvidence("Tailwind", "4")),
                compilation,
                out _,
                out var diagnostics);
            Assert.Empty(diagnostics);
            var expected = GeneratedSource(driver);
            var original = compilation.SyntaxTrees.Single(tree => tree.FilePath == "1.cs");
            var edited = CSharpSyntaxTree.ParseText(
                "public sealed class Unrelated { public string? Name { get; set; } }",
                path: original.FilePath);

            driver = Run(driver, compilation.ReplaceSyntaxTree(original, edited), out _, out diagnostics);

            Assert.Empty(diagnostics);
            Assert.Equal(expected, GeneratedSource(driver));
            var result = Assert.Single(driver.GetRunResult().Results);
            var detectionStep = Assert.Single(Assert.Single(result.TrackedSteps, pair => pair.Key == "Nebula.Detection").Value);
            Assert.Equal(IncrementalStepRunReason.Cached, Assert.Single(detectionStep.Outputs).Reason);
            var configurationStep = Assert.Single(Assert.Single(result.TrackedSteps, pair => pair.Key == "Nebula.Configuration").Value);
            Assert.Equal(IncrementalStepRunReason.Cached, Assert.Single(configurationStep.Outputs).Reason);
        }

        [Fact]
        public void Replacing_evidence_invalidates_detection_and_caches_configuration()
        {
            var properties = HostProperties();
            properties.Remove("NebulaCssFramework");
            properties.Remove("NebulaCssFrameworkVersion");
            var compilation = CreateCompilation("public sealed class Consumer { }");
            var driver = Run(
                CreateDriver(
                    properties,
                    trackIncrementalSteps: true,
                    evidence: SelectionEvidence("Bootstrap", "5")),
                compilation,
                out _,
                out var diagnostics);

            Assert.Empty(diagnostics);
            var initialSource = GeneratedSource(driver);
            Assert.Contains("NebulaFramework.Bootstrap", initialSource);
            Assert.Contains("nebula.bootstrap5.css", initialSource);

            driver = ReplaceEvidence(
                driver,
                new EvidenceFile(
                    "Components/App.razor",
                    "<script src=\"https://cdn.jsdelivr.net/npm/@tailwindcss/browser@4.1.4\"></script>"));
            driver = Run(driver, compilation, out var output, out diagnostics);

            Assert.Empty(diagnostics);
            AssertCompiles(output);
            var result = Assert.Single(driver.GetRunResult().Results);
            var generatedSource = Assert.Single(result.GeneratedSources);
            Assert.Equal("Nebula.g.cs", generatedSource.HintName);
            Assert.Equal(1, output.SyntaxTrees.Count(tree => tree.FilePath.EndsWith("Nebula.g.cs", StringComparison.Ordinal)));
            var source = generatedSource.SourceText.ToString();
            Assert.Contains("NebulaFramework.Tailwind", source);
            Assert.Contains("nebula.tailwind4.css", source);
            Assert.DoesNotContain("NebulaFramework.Bootstrap", source);
            Assert.DoesNotContain("nebula.bootstrap5.css", source);
            var detectionStep = Assert.Single(Assert.Single(result.TrackedSteps, pair => pair.Key == "Nebula.Detection").Value);
            Assert.Equal(IncrementalStepRunReason.Modified, Assert.Single(detectionStep.Outputs).Reason);
            var configurationStep = Assert.Single(Assert.Single(result.TrackedSteps, pair => pair.Key == "Nebula.Configuration").Value);
            Assert.Equal(IncrementalStepRunReason.Cached, Assert.Single(configurationStep.Outputs).Reason);
        }
    }
}
