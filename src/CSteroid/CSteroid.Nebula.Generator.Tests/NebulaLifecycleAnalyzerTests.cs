using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using static CSteroid.Nebula.Generator.Tests.NebulaTestExecution;

namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaLifecycleAnalyzerTests
    {
        [Fact]
        public void Supported_diagnostics_cover_only_async_void_lifecycle_methods()
        {
            var analyzer = new NebulaLifecycleAnalyzer();

            Assert.Equal("NEB2002", Assert.Single(analyzer.SupportedDiagnostics).Id);
        }

        [Theory]
        [InlineData("OnInitialized", "", "OnInitializedAsync")]
        [InlineData("OnParametersSet", "", "OnParametersSetAsync")]
        [InlineData("OnAfterRender", "bool firstRender", "OnAfterRenderAsync")]
        public async Task Async_void_lifecycle_overrides_report_NEB2002(
            string methodName,
            string parameters,
            string asyncMethodName)
        {
            var compilation = CreateCompilation($$"""
                using System.Threading.Tasks;
                using Microsoft.AspNetCore.Components;
                public sealed class Counter : ComponentBase
                {
                    protected override async void {{methodName}}({{parameters}})
                    {
                        await Task.Yield();
                    }
                }
                """);

            var diagnostic = Assert.Single(await Analyze(compilation));
            Assert.Equal(NebulaDiagnostics.AsyncVoidLifecycleId, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
            Assert.Contains(methodName, diagnostic.GetMessage(), StringComparison.Ordinal);
            Assert.Contains(asyncMethodName, diagnostic.GetMessage(), StringComparison.Ordinal);
            var identifier = compilation.SyntaxTrees.Single().GetRoot().FindToken(diagnostic.Location.SourceSpan.Start);
            Assert.Equal(methodName, identifier.ValueText);
        }

        [Fact]
        public async Task An_indirect_component_override_reports_NEB2002()
        {
            var diagnostics = await Analyze(CreateCompilation("""
                using System.Threading.Tasks;
                using Microsoft.AspNetCore.Components;
                public abstract class CounterBase : ComponentBase
                {
                    protected override void OnInitialized() { }
                }
                public sealed class Counter : CounterBase
                {
                    protected override async void OnInitialized()
                    {
                        await Task.Yield();
                    }
                }
                """));

            Assert.Equal(NebulaDiagnostics.AsyncVoidLifecycleId, Assert.Single(diagnostics).Id);
        }

        [Fact]
        public async Task An_async_void_lifecycle_override_without_await_still_reports_NEB2002()
        {
            var diagnostics = await Analyze(CreateCompilation("""
                using Microsoft.AspNetCore.Components;
                public sealed class Counter : ComponentBase
                {
                    protected override async void OnInitialized() { }
                }
                """));

            Assert.Equal(NebulaDiagnostics.AsyncVoidLifecycleId, Assert.Single(diagnostics).Id);
        }

        [Fact]
        public async Task Synchronous_and_task_returning_lifecycle_overrides_have_no_diagnostic()
        {
            var diagnostics = await Analyze(CreateCompilation("""
                using System.Threading.Tasks;
                using Microsoft.AspNetCore.Components;
                public sealed class Counter : ComponentBase
                {
                    protected override void OnInitialized() { }
                    protected override async Task OnInitializedAsync() { await Task.Yield(); }
                    protected override void OnParametersSet() { }
                    protected override async Task OnParametersSetAsync() { await Task.Yield(); }
                    protected override void OnAfterRender(bool firstRender) { }
                    protected override async Task OnAfterRenderAsync(bool firstRender) { await Task.Yield(); }
                }
                """));

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task Helpers_event_handlers_hidden_methods_and_unrelated_overrides_have_no_diagnostic()
        {
            var diagnostics = await Analyze(CreateCompilation("""
                using System;
                using System.Threading.Tasks;
                using Microsoft.AspNetCore.Components;
                public sealed class Counter : ComponentBase
                {
                    private async void HandleClick() { await Task.Yield(); }
                    private async void LoadAsync() { await Task.Yield(); }
                    protected new async void OnInitialized() { await Task.Yield(); }
                    private void Register()
                    {
                        Action callback = async () => await Task.Yield();
                        callback();
                    }
                }
                public abstract class OtherBase
                {
                    protected virtual void OnInitialized() { }
                }
                public sealed class Other : OtherBase
                {
                    protected override async void OnInitialized() { await Task.Yield(); }
                }
                """));

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task Razor_generated_code_reports_at_the_mapped_component_location()
        {
            const string source = """
                // <auto-generated />
                using System.Threading.Tasks;
                using Microsoft.AspNetCore.Components;
                public sealed class Counter : ComponentBase
                {
                #line 42 "Pages/Counter.razor"
                    protected override async void OnInitialized() { await Task.Yield(); }
                #line default
                }
                """;
            var original = CreateCompilation(source);
            var razorTree = CSharpSyntaxTree.ParseText(source, path: "Counter.razor.g.cs");
            var compilation = original.ReplaceSyntaxTree(original.SyntaxTrees.Single(), razorTree);

            var diagnostic = Assert.Single(await Analyze(compilation));
            var mapped = diagnostic.Location.GetMappedLineSpan();
            Assert.True(mapped.HasMappedPath);
            Assert.Equal("Pages/Counter.razor", mapped.Path);
            Assert.Equal(41, mapped.StartLinePosition.Line);
        }

        private static Task<ImmutableArray<Diagnostic>> Analyze(Compilation compilation)
        {
            AssertCompiles(compilation);
            return compilation.WithAnalyzers(
                ImmutableArray.Create<DiagnosticAnalyzer>(new NebulaLifecycleAnalyzer())).GetAnalyzerDiagnosticsAsync();
        }
    }
}
