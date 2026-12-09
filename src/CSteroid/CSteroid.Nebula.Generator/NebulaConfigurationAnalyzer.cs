using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CSteroid.Nebula.Generator
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NebulaConfigurationAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(
            NebulaDiagnostics.MissingRegistration,
            NebulaDiagnostics.FluentMismatch);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationAction(Analyze);
        }

        private static void Analyze(CompilationAnalysisContext context)
        {
            var evidence = context.Options.AdditionalFiles
                .OrderBy(file => file.Path, StringComparer.Ordinal)
                .Select(file => EvidenceFile.Read(file, context.CancellationToken))
                .Where(file => file is not null)
                .Select(file => file!)
                .ToArray();
            var selection = NebulaSelectionParser.Parse(
                NebulaBuildConfiguration.Read(context.Options.AnalyzerConfigOptionsProvider.GlobalOptions),
                evidence);
            if (selection?.Adapter is null || selection.Confidence == NebulaDetectionConfidence.None)
            {
                return;
            }

            var registrations = new List<InvocationExpressionSyntax>();
            foreach (var tree in context.Compilation.SyntaxTrees.OrderBy(tree => tree.FilePath, StringComparer.Ordinal))
            {
                var root = tree.GetRoot(context.CancellationToken);
                foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    if (IsRegistrationInvocation(invocation))
                    {
                        registrations.Add(invocation);
                    }
                }
            }

            if (registrations.Count == 0)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NebulaDiagnostics.MissingRegistration,
                    Location.None,
                    selection.Adapter.FrameworkName));
                return;
            }

            foreach (var registration in registrations)
            {
                AnalyzeRegistration(context, registration, selection.Adapter, selection.Confidence);
            }
        }

        private static bool IsRegistrationInvocation(InvocationExpressionSyntax invocation)
        {
            var isAddNebula = invocation.Expression switch
            {
                MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText == "AddNebula",
                IdentifierNameSyntax identifier => identifier.Identifier.ValueText == "AddNebula",
                _ => false
            };
            if (!isAddNebula)
            {
                return false;
            }

            var arguments = invocation.ArgumentList.Arguments;
            return arguments.Count == 0 ||
                arguments.Count == 1 && arguments[0].Expression is LambdaExpressionSyntax;
        }

        private static void AnalyzeRegistration(
            CompilationAnalysisContext context,
            InvocationExpressionSyntax registration,
            NebulaAdapter selectedAdapter,
            NebulaDetectionConfidence confidence)
        {
            if (registration.ArgumentList.Arguments.Count != 1 ||
                !(registration.ArgumentList.Arguments[0].Expression is LambdaExpressionSyntax lambda))
            {
                return;
            }

            if (!TryReadDirectDeclarations(lambda, out var declarations))
            {
                return;
            }

            var families = declarations
                .Select(declaration => declaration.Framework)
                .Distinct()
                .OrderBy(framework => framework.ToString(), StringComparer.Ordinal)
                .ToArray();
            if (families.Length > 1)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    NebulaDiagnostics.FluentMismatch,
                    registration.GetLocation(),
                    string.Join(", ", families.Select(framework => framework.ToString())),
                    selectedAdapter.FrameworkName));
                return;
            }

            if (families.Length == 0 || families[0] == selectedAdapter.Framework)
            {
                return;
            }

            var canFix = declarations.Count == 1 &&
                (confidence == NebulaDetectionConfidence.Explicit ||
                 confidence == NebulaDetectionConfidence.Corroborated);
            var properties = canFix
                ? ImmutableDictionary<string, string?>.Empty
                    .Add(NebulaDiagnostics.SelectedFrameworkProperty, selectedAdapter.FrameworkName)
                    .Add(NebulaDiagnostics.CanFixProperty, "true")
                : ImmutableDictionary<string, string?>.Empty;
            context.ReportDiagnostic(Diagnostic.Create(
                NebulaDiagnostics.FluentMismatch,
                declarations[0].Invocation.GetLocation(),
                properties,
                families[0].ToString(),
                selectedAdapter.FrameworkName));
        }

        private static bool TryReadDirectDeclarations(
            LambdaExpressionSyntax lambda,
            out List<DirectDeclaration> declarations)
        {
            declarations = new List<DirectDeclaration>();
            var parameterName = lambda switch
            {
                SimpleLambdaExpressionSyntax simple => simple.Parameter.Identifier.ValueText,
                ParenthesizedLambdaExpressionSyntax parenthesized when parenthesized.ParameterList.Parameters.Count == 1 =>
                    parenthesized.ParameterList.Parameters[0].Identifier.ValueText,
                _ => null
            };
            if (parameterName is null)
            {
                return false;
            }

            if (lambda.Body is InvocationExpressionSyntax expression)
            {
                return TryAddDeclaration(expression, parameterName, declarations);
            }

            if (!(lambda.Body is BlockSyntax block))
            {
                return false;
            }

            foreach (var statement in block.Statements)
            {
                if (!(statement is ExpressionStatementSyntax expressionStatement) ||
                    !(expressionStatement.Expression is InvocationExpressionSyntax invocation) ||
                    !TryAddDeclaration(invocation, parameterName, declarations))
                {
                    declarations.Clear();
                    return false;
                }
            }

            return true;
        }

        private static bool TryAddDeclaration(
            InvocationExpressionSyntax invocation,
            string parameterName,
            List<DirectDeclaration> declarations)
        {
            if (invocation.ArgumentList.Arguments.Count != 0 ||
                !(invocation.Expression is MemberAccessExpressionSyntax useAccess) ||
                !(useAccess.Expression is MemberAccessExpressionSyntax cssAccess) ||
                cssAccess.Name.Identifier.ValueText != "Css" ||
                !(cssAccess.Expression is IdentifierNameSyntax parameter) ||
                parameter.Identifier.ValueText != parameterName)
            {
                return false;
            }

            var methodName = useAccess.Name.Identifier.ValueText;
            if (!methodName.StartsWith("Use", StringComparison.Ordinal) ||
                !NebulaCatalog.TryGetFramework(methodName.Substring(3), out var framework))
            {
                return false;
            }

            declarations.Add(new DirectDeclaration(framework, invocation));
            return true;
        }

        private sealed class DirectDeclaration
        {
            internal DirectDeclaration(NebulaFrameworkKind framework, InvocationExpressionSyntax invocation)
            {
                Framework = framework;
                Invocation = invocation;
            }

            internal NebulaFrameworkKind Framework { get; }

            internal InvocationExpressionSyntax Invocation { get; }
        }
    }
}
