using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CSteroid.Nebula.Generator
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NebulaLifecycleAnalyzer : DiagnosticAnalyzer
    {
        private const string ComponentBaseMetadataName = "Microsoft.AspNetCore.Components.ComponentBase";

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(NebulaDiagnostics.AsyncVoidLifecycle);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(
                GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(Register);
        }

        private static void Register(CompilationStartAnalysisContext context)
        {
            var componentBase = context.Compilation.GetTypeByMetadataName(ComponentBaseMetadataName);
            if (componentBase is null)
            {
                return;
            }

            var lifecycleMethods = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
            AddLifecycleMethod(lifecycleMethods, componentBase, "OnInitialized", 0, "OnInitializedAsync");
            AddLifecycleMethod(lifecycleMethods, componentBase, "OnParametersSet", 0, "OnParametersSetAsync");
            AddLifecycleMethod(lifecycleMethods, componentBase, "OnAfterRender", 1, "OnAfterRenderAsync");
            context.RegisterSymbolAction(
                symbolContext => Analyze(symbolContext, lifecycleMethods),
                SymbolKind.Method);
        }

        private static void AddLifecycleMethod(
            Dictionary<ISymbol, string> lifecycleMethods,
            INamedTypeSymbol componentBase,
            string methodName,
            int parameterCount,
            string asyncMethodName)
        {
            var method = componentBase.GetMembers(methodName)
                .OfType<IMethodSymbol>()
                .FirstOrDefault(candidate =>
                    candidate.MethodKind == MethodKind.Ordinary && candidate.Parameters.Length == parameterCount);
            if (method is not null)
            {
                lifecycleMethods.Add(method, asyncMethodName);
            }
        }

        private static void Analyze(
            SymbolAnalysisContext context,
            Dictionary<ISymbol, string> lifecycleMethods)
        {
            var method = (IMethodSymbol)context.Symbol;
            if (method.MethodKind != MethodKind.Ordinary ||
                !method.IsAsync ||
                !method.ReturnsVoid ||
                !method.IsOverride)
            {
                return;
            }

            for (var overridden = method.OverriddenMethod; overridden is not null; overridden = overridden.OverriddenMethod)
            {
                if (!lifecycleMethods.TryGetValue(overridden.OriginalDefinition, out var asyncMethodName))
                {
                    continue;
                }

                var location = method.Locations.FirstOrDefault(candidate => candidate.IsInSource);
                if (location is not null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        NebulaDiagnostics.AsyncVoidLifecycle,
                        location,
                        method.Name,
                        asyncMethodName));
                }

                return;
            }
        }
    }
}
