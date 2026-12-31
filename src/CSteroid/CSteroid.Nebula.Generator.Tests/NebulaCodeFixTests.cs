using System.Collections.Immutable;
using System.Text;
using CSteroid.Nebula.CodeFixes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using static CSteroid.Nebula.Generator.Tests.NebulaTestExecution;

namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaCodeFixTests
    {
        [Fact]
        public async Task A_direct_mismatch_is_corrected_and_clears_NEB008()
        {
            const string source = """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register(IServiceCollection services)
                    {
                        services.AddNebula(options => options.Css.UseBootstrap());
                    }
                }
                """;
            var properties = HostProperties();
            properties.Remove("NebulaCssFramework");
            properties.Remove("NebulaCssFrameworkVersion");
            var evidence = new[]
            {
                new EvidenceFile("app.css", "@import \"tailwindcss\";"),
                new EvidenceFile("package.json", "{\"dependencies\":{\"tailwindcss\":\"4.1.4\"}}")
            };
            var diagnostic = Assert.Single(await NebulaConfigurationAnalyzerTests.Analyze(properties, source, evidence));
            using var fixture = new Fixture(source);

            var action = Assert.Single(await fixture.GetActionsAsync(diagnostic));
            var changedText = await fixture.ApplyAsync(action);

            Assert.Contains("UseTailwind()", changedText, StringComparison.Ordinal);
            Assert.DoesNotContain("UseBootstrap()", changedText, StringComparison.Ordinal);
            Assert.Empty(await NebulaConfigurationAnalyzerTests.Analyze(properties, changedText, evidence));
        }

        [Fact]
        public async Task A_direct_mismatch_can_select_bulma()
        {
            const string source = """
                using CSteroid.Nebula;
                using Microsoft.Extensions.DependencyInjection;
                public static class Host
                {
                    public static void Register(IServiceCollection services)
                    {
                        services.AddNebula(options => options.Css.UsePlain());
                    }
                }
                """;
            var properties = HostProperties();
            properties.Remove("NebulaCssFramework");
            properties.Remove("NebulaCssFrameworkVersion");
            var evidence = new[]
            {
                new EvidenceFile(
                    "Components/App.razor",
                    "<link rel=\"stylesheet\" href=\"https://cdn.jsdelivr.net/npm/bulma@1.0.4/css/bulma.min.css\">"),
                new EvidenceFile("package.json", "{\"dependencies\":{\"bulma\":\"1.0.4\"}}")
            };
            var diagnostic = Assert.Single(await NebulaConfigurationAnalyzerTests.Analyze(properties, source, evidence));
            using var fixture = new Fixture(source);

            var action = Assert.Single(await fixture.GetActionsAsync(diagnostic));
            var changedText = await fixture.ApplyAsync(action);

            Assert.Contains("UseBulma()", changedText, StringComparison.Ordinal);
            Assert.DoesNotContain("UsePlain()", changedText, StringComparison.Ordinal);
            Assert.Empty(await NebulaConfigurationAnalyzerTests.Analyze(properties, changedText, evidence));
        }

        [Fact]
        public async Task A_conflicting_lambda_has_no_code_fix()
        {
            const string source = """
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
                """;
            var diagnostic = Assert.Single(await NebulaConfigurationAnalyzerTests.Analyze(HostProperties(), source));
            using var fixture = new Fixture(source);

            Assert.Empty(await fixture.GetActionsAsync(diagnostic));
        }

        private sealed class Fixture : IDisposable
        {
            private readonly AdhocWorkspace _workspace;
            private readonly Document _document;

            internal Fixture(string source)
            {
                _workspace = new AdhocWorkspace();
                var project = _workspace.AddProject("NebulaFixTests", LanguageNames.CSharp)
                    .WithMetadataReferences(References)
                    .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
                _document = project.AddDocument("Program.cs", SourceText.From(source, Encoding.UTF8));
            }

            internal async Task<ImmutableArray<CodeAction>> GetActionsAsync(Diagnostic diagnostic)
            {
                var actions = ImmutableArray.CreateBuilder<CodeAction>();
                var context = new CodeFixContext(
                    _document,
                    diagnostic,
                    (action, _) => actions.Add(action),
                    CancellationToken.None);
                await new NebulaFrameworkCodeFixProvider().RegisterCodeFixesAsync(context);
                return actions.ToImmutable();
            }

            internal async Task<string> ApplyAsync(CodeAction action)
            {
                var operations = await action.GetOperationsAsync(CancellationToken.None);
                var apply = Assert.Single(operations.OfType<ApplyChangesOperation>());
                var document = apply.ChangedSolution.GetDocument(_document.Id);
                Assert.NotNull(document);
                return (await document.GetTextAsync()).ToString();
            }

            public void Dispose() => _workspace.Dispose();
        }
    }
}
