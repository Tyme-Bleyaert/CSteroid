using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CSteroid.Nebula.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CSteroid.Nebula.CodeFixes
{
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(NebulaFrameworkCodeFixProvider)), Shared]
    public sealed class NebulaFrameworkCodeFixProvider : CodeFixProvider
    {
        public override ImmutableArray<string> FixableDiagnosticIds => ImmutableArray.Create(
            NebulaDiagnostics.FluentMismatchId);

        public override FixAllProvider? GetFixAllProvider() => null;

        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var diagnostic = context.Diagnostics.FirstOrDefault();
            if (diagnostic is null ||
                !diagnostic.Properties.TryGetValue(NebulaDiagnostics.CanFixProperty, out var canFix) ||
                canFix != "true" ||
                !diagnostic.Properties.TryGetValue(NebulaDiagnostics.SelectedFrameworkProperty, out var framework) ||
                framework is null ||
                !NebulaDiagnostics.TryGetFluentMethodName(framework, out var methodName))
            {
                return;
            }

            var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            if (root is null)
            {
                return;
            }

            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            var useAccess = node.DescendantNodesAndSelf()
                .OfType<MemberAccessExpressionSyntax>()
                .Where(member => member.Parent is InvocationExpressionSyntax)
                .Where(member => member.Name.Identifier.ValueText.StartsWith("Use", System.StringComparison.Ordinal))
                .ToArray();
            if (useAccess.Length != 1)
            {
                return;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    "Use the generated " + framework + " profile",
                    cancellationToken => ReplaceFrameworkAsync(
                        context.Document,
                        root,
                        useAccess[0],
                        methodName,
                        cancellationToken),
                    NebulaDiagnostics.FluentMismatchId + ":" + framework),
                diagnostic);
        }

        private static Task<Document> ReplaceFrameworkAsync(
            Document document,
            SyntaxNode root,
            MemberAccessExpressionSyntax useAccess,
            string methodName,
            CancellationToken cancellationToken)
        {
            var replacement = useAccess.WithName(
                SyntaxFactory.IdentifierName(methodName).WithTriviaFrom(useAccess.Name));
            return Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(useAccess, replacement)));
        }
    }
}
