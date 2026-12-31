using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using static CSteroid.Nebula.Generator.Tests.NebulaTestExecution;

namespace CSteroid.Nebula.Generator.Tests
{
    public sealed class NebulaDynamicComponentAnalyzerTests
    {
        private const string DefaultParameters = """
            [Parameter] public string Text { get; set; } = "";
            [Parameter] public MarkupString Markup { get; set; }
            [Parameter] public long Number { get; set; }
            [Parameter] public int Integer { get; set; }
            [Parameter] public int? NullableInteger { get; set; }
            [Parameter] public object Object { get; set; } = new object();
            [Parameter] public IComparable<int> Interface { get; set; } = 0;
            [Parameter] public BaseValue Reference { get; set; } = new BaseValue();
            [Parameter] public DerivedValue NarrowReference { get; set; } = new DerivedValue();
            [Parameter] public ImplicitTarget Implicit { get; set; } = new ImplicitTarget();
            [Parameter] public RightValue Unrelated { get; set; } = new RightValue();
            """;

        [Fact]
        public void Supported_diagnostics_cover_only_dynamic_component_parameter_mismatches()
        {
            var analyzer = new NebulaDynamicComponentAnalyzer();

            var descriptor = Assert.Single(analyzer.SupportedDiagnostics);
            Assert.Equal(NebulaDiagnostics.DynamicComponentParameterMismatchId, descriptor.Id);
            Assert.Equal("NEB2006", descriptor.Id);
            Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
            Assert.Equal("CSteroid.Nebula", descriptor.Category);
        }

        [Theory]
        [InlineData("Text", "new MarkupString(\"<b>Hello</b>\")", "Microsoft.AspNetCore.Components.MarkupString", "string")]
        [InlineData("Markup", "\"World\"", "string", "Microsoft.AspNetCore.Components.MarkupString")]
        public async Task Statically_incompatible_markup_values_report_NEB2006(
            string name,
            string value,
            string sourceType,
            string targetType)
        {
            var diagnostics = await Analyze(RenderSource($"{{ \"{name}\", {value} }}"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal(NebulaDiagnostics.DynamicComponentParameterMismatchId, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
            var message = diagnostic.GetMessage();
            Assert.Contains($"'{name}'", message, StringComparison.Ordinal);
            Assert.Contains(sourceType, message, StringComparison.Ordinal);
            Assert.Contains("TargetComponent", message, StringComparison.Ordinal);
            Assert.Contains(targetType, message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task Numeric_implicit_conversion_is_not_a_runtime_assignment_conversion()
        {
            var diagnostics = await Analyze(RenderSource("{ \"Number\", 7 }"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal(NebulaDiagnostics.DynamicComponentParameterMismatchId, diagnostic.Id);
            Assert.Contains("int", diagnostic.GetMessage(), StringComparison.Ordinal);
            Assert.Contains("long", diagnostic.GetMessage(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task Sealed_user_defined_implicit_conversion_reports_NEB2006()
        {
            var diagnostics = await Analyze(RenderSource("{ \"Implicit\", new ImplicitSource() }"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal(NebulaDiagnostics.DynamicComponentParameterMismatchId, diagnostic.Id);
            Assert.Contains("ImplicitSource", diagnostic.GetMessage(), StringComparison.Ordinal);
            Assert.Contains("ImplicitTarget", diagnostic.GetMessage(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task Unsealed_unrelated_classes_report_when_no_inheritance_direction_can_match()
        {
            var diagnostics = await Analyze(RenderSource("{ \"Unrelated\", new LeftValue() }"));

            Assert.Equal(NebulaDiagnostics.DynamicComponentParameterMismatchId, Assert.Single(diagnostics).Id);
        }

        [Theory]
        [InlineData("{ \"Text\", \"compatible\" }")]
        [InlineData("{ \"Reference\", new DerivedValue() }")]
        [InlineData("{ \"Object\", 7 }")]
        [InlineData("{ \"Object\", ObjectValue }")]
        [InlineData("{ \"Interface\", 7 }")]
        [InlineData("{ \"NullableInteger\", 7 }")]
        [InlineData("{ \"NullableInteger\", NullableInput }")]
        [InlineData("{ \"Integer\", NullableInput }")]
        [InlineData("{ \"Text\", null }")]
        [InlineData("{ \"Integer\", null }")]
        public async Task Identity_reference_boxing_interface_nullable_and_null_values_are_compatible(string entry)
        {
            var diagnostics = await Analyze(RenderSource(entry));

            Assert.Empty(diagnostics);
        }

        [Theory]
        [InlineData("{ \"Text\", ObjectValue }")]
        [InlineData("{ \"Number\", ObjectValue }")]
        [InlineData("{ \"Text\", DynamicValue }")]
        [InlineData("{ \"Markup\", NullableText }")]
        [InlineData("{ \"Number\", NullableInput }")]
        [InlineData("{ \"NarrowReference\", new BaseValue() }")]
        public async Task Subtype_dependent_and_nullable_non_null_mismatches_remain_unknown(string entry)
        {
            var diagnostics = await Analyze(RenderSource(entry));

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task Indirect_component_type_has_no_diagnostic()
        {
            var diagnostics = await Analyze(RenderSource(
                "{ \"Text\", new MarkupString(\"bad\") }",
                typeExpression: "IndirectType"));

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task Indirect_dictionary_has_no_diagnostic()
        {
            var diagnostics = await Analyze(RenderSource("", indirectDictionary: true));

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task An_unrecognized_entry_key_suppresses_the_whole_frame()
        {
            var diagnostics = await Analyze(RenderSource("""
                { "Text", new MarkupString("bad") },
                { GetKey(), "other" }
                """));

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task Duplicate_case_insensitive_dictionary_keys_suppress_the_whole_frame()
        {
            var diagnostics = await Analyze(RenderSource("""
                { "Text", new MarkupString("bad") },
                { "text", "other" }
                """));

            Assert.Empty(diagnostics);
        }

        [Fact]
        public async Task Inherited_parameter_names_are_case_insensitive()
        {
            var diagnostics = await Analyze(RenderSource(
                "{ \"text\", new MarkupString(\"bad\") }",
                targetParameters: "",
                baseParameters: "[Parameter] public string Text { get; set; } = \"\";"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal(NebulaDiagnostics.DynamicComponentParameterMismatchId, diagnostic.Id);
            Assert.Contains("'text'", diagnostic.GetMessage(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task Nameof_keys_and_index_initializers_report_NEB2006()
        {
            var diagnostics = await Analyze(RenderSource(
                "[nameof(TargetComponent.Text)] = new MarkupString(\"bad\")"));

            var diagnostic = Assert.Single(diagnostics);
            Assert.Equal(NebulaDiagnostics.DynamicComponentParameterMismatchId, diagnostic.Id);
            Assert.Contains("'Text'", diagnostic.GetMessage(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task Diagnostic_span_is_exactly_the_offending_value_expression()
        {
            const string value = "new MarkupString(\"<b>Exact</b>\")";
            var source = RenderSource($"{{ \"Text\", {value} }}");

            var diagnostic = Assert.Single(await Analyze(source));
            var start = source.IndexOf(value, StringComparison.Ordinal);
            Assert.True(start >= 0);
            Assert.Equal(new TextSpan(start, value.Length), diagnostic.Location.SourceSpan);
        }

        [Fact]
        public async Task Generated_razor_shape_reports_at_the_mapped_razor_value()
        {
            const string value = "new MarkupString(\"<b>Generated</b>\")";
            var source = $$"""
                // <auto-generated />
                using System;
                using System.Collections.Generic;
                using Microsoft.AspNetCore.Components;
                using Microsoft.AspNetCore.Components.CompilerServices;
                using Microsoft.AspNetCore.Components.Rendering;
                public sealed class TargetComponent : ComponentBase
                {
                    [Parameter] public string Text { get; set; } = "";
                }
                public static class Host
                {
                    public static void Render(RenderTreeBuilder builder)
                    {
                        builder.OpenComponent<DynamicComponent>(0);
                        builder.AddComponentParameter(1, nameof(DynamicComponent.Type), RuntimeHelpers.TypeCheck<Type>(typeof(TargetComponent)));
                        builder.AddComponentParameter(2, nameof(DynamicComponent.Parameters), RuntimeHelpers.TypeCheck<IDictionary<string, object>>(
                            new Dictionary<string, object>
                            {
                #line 27 "Pages/Host.razor"
                                { "Text", {{value}} }
                #line default
                            }));
                        builder.CloseComponent();
                    }
                }
                """;
            var original = CreateCompilation(source);
            var generatedTree = CSharpSyntaxTree.ParseText(source, path: "HostComponent_razor.g.cs");
            var compilation = original.ReplaceSyntaxTree(original.SyntaxTrees.Single(), generatedTree);

            var diagnostic = Assert.Single(await Analyze(compilation));
            var mapped = diagnostic.Location.GetMappedLineSpan();
            Assert.True(mapped.HasMappedPath);
            Assert.Equal("Pages/Host.razor", mapped.Path);
            Assert.Equal(26, mapped.StartLinePosition.Line);
            var start = source.IndexOf(value, StringComparison.Ordinal);
            Assert.Equal(new TextSpan(start, value.Length), diagnostic.Location.SourceSpan);
        }

        [Fact]
        public async Task Direct_add_attribute_calls_use_the_same_supported_shape()
        {
            var source = RenderSource("{ \"Text\", new MarkupString(\"bad\") }")
                .Replace("AddComponentParameter", "AddAttribute", StringComparison.Ordinal);

            var diagnostics = await Analyze(source);

            Assert.Equal(NebulaDiagnostics.DynamicComponentParameterMismatchId, Assert.Single(diagnostics).Id);
        }

        [Fact]
        public async Task Dynamic_component_with_only_a_type_has_no_diagnostic()
        {
            var diagnostics = await Analyze("""
                using System;
                using Microsoft.AspNetCore.Components;
                using Microsoft.AspNetCore.Components.CompilerServices;
                using Microsoft.AspNetCore.Components.Rendering;
                public sealed class TargetComponent : ComponentBase
                {
                    [Parameter] public string Text { get; set; } = "";
                }
                public static class Host
                {
                    public static void Render(RenderTreeBuilder builder)
                    {
                        builder.OpenComponent<DynamicComponent>(0);
                        builder.AddComponentParameter(1, "Type", RuntimeHelpers.TypeCheck<Type>(typeof(TargetComponent)));
                        builder.CloseComponent();
                    }
                }
                """);

            Assert.Empty(diagnostics);
        }

        private static Task<ImmutableArray<Diagnostic>> Analyze(string source)
        {
            return Analyze(CreateCompilation(source));
        }

        private static Task<ImmutableArray<Diagnostic>> Analyze(Compilation compilation)
        {
            AssertCompiles(compilation);
            return compilation.WithAnalyzers(
                ImmutableArray.Create<DiagnosticAnalyzer>(new NebulaDynamicComponentAnalyzer())).GetAnalyzerDiagnosticsAsync();
        }

        private static string RenderSource(
            string entries,
            string targetParameters = DefaultParameters,
            string baseParameters = "",
            string typeExpression = "typeof(TargetComponent)",
            bool indirectDictionary = false)
        {
            var parameters = indirectDictionary
                ? "IndirectParameters"
                : $$"""
                    new Dictionary<string, object>
                    {
                        {{entries}}
                    }
                    """;

            return $$"""
                using System;
                using System.Collections.Generic;
                using Microsoft.AspNetCore.Components;
                using Microsoft.AspNetCore.Components.CompilerServices;
                using Microsoft.AspNetCore.Components.Rendering;
                public class BaseTarget : ComponentBase
                {
                    {{baseParameters}}
                }
                public sealed class TargetComponent : BaseTarget
                {
                    {{targetParameters}}
                }
                public class BaseValue { }
                public sealed class DerivedValue : BaseValue { }
                public class LeftValue { }
                public class RightValue { }
                public sealed class ImplicitSource { }
                public sealed class ImplicitTarget
                {
                    public static implicit operator ImplicitTarget(ImplicitSource source) => new ImplicitTarget();
                }
                public static class Host
                {
                    private static Type IndirectType => typeof(TargetComponent);
                    private static IDictionary<string, object> IndirectParameters { get; } =
                        new Dictionary<string, object> { { "Text", new MarkupString("indirect") } };
                    private static object ObjectValue { get; } = "text";
                    private static dynamic DynamicValue { get; } = "text";
                    private static string? NullableText { get; } = null;
                    private static int? NullableInput { get; } = 7;
                    private static string GetKey() => "Text";
                    public static void Render(RenderTreeBuilder builder)
                    {
                        builder.OpenComponent<DynamicComponent>(0);
                        builder.AddComponentParameter(1, nameof(DynamicComponent.Type), RuntimeHelpers.TypeCheck<Type>({{typeExpression}}));
                        builder.AddComponentParameter(2, nameof(DynamicComponent.Parameters), RuntimeHelpers.TypeCheck<IDictionary<string, object>>({{parameters}}));
                        builder.CloseComponent();
                    }
                }
                """;
        }
    }
}
