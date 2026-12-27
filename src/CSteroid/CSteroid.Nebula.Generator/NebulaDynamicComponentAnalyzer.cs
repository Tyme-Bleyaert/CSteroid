using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace CSteroid.Nebula.Generator
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NebulaDynamicComponentAnalyzer : DiagnosticAnalyzer
    {
        private const string DynamicComponentMetadataName = "Microsoft.AspNetCore.Components.DynamicComponent";
        private const string RenderTreeBuilderMetadataName = "Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder";
        private const string ParameterAttributeMetadataName = "Microsoft.AspNetCore.Components.ParameterAttribute";
        private const string RuntimeHelpersMetadataName = "Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers";

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(NebulaDiagnostics.DynamicComponentParameterMismatch);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(
                GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(Register);
        }

        private static void Register(CompilationStartAnalysisContext context)
        {
            var dynamicComponent = context.Compilation.GetTypeByMetadataName(DynamicComponentMetadataName);
            var renderTreeBuilder = context.Compilation.GetTypeByMetadataName(RenderTreeBuilderMetadataName);
            var parameterAttribute = context.Compilation.GetTypeByMetadataName(ParameterAttributeMetadataName);
            var runtimeHelpers = context.Compilation.GetTypeByMetadataName(RuntimeHelpersMetadataName);
            if (dynamicComponent is null ||
                renderTreeBuilder is null ||
                parameterAttribute is null ||
                runtimeHelpers is null ||
                !(context.Compilation is CSharpCompilation compilation))
            {
                return;
            }

            var parameterDictionaryType = GetParameterDictionaryType(dynamicComponent);
            if (parameterDictionaryType is null)
            {
                return;
            }

            context.RegisterOperationAction(
                operationContext => Analyze(
                    operationContext,
                    compilation,
                    dynamicComponent,
                    renderTreeBuilder,
                    parameterAttribute,
                    runtimeHelpers,
                    parameterDictionaryType),
                OperationKind.Invocation);
        }

        private static ITypeSymbol? GetParameterDictionaryType(INamedTypeSymbol dynamicComponent)
        {
            foreach (var member in dynamicComponent.GetMembers("Parameters"))
            {
                if (member is IPropertySymbol property)
                {
                    return property.Type;
                }
            }

            return null;
        }

        private static void Analyze(
            OperationAnalysisContext context,
            CSharpCompilation compilation,
            INamedTypeSymbol dynamicComponent,
            INamedTypeSymbol renderTreeBuilder,
            INamedTypeSymbol parameterAttribute,
            INamedTypeSymbol runtimeHelpers,
            ITypeSymbol parameterDictionaryType)
        {
            var open = (IInvocationOperation)context.Operation;
            if (!IsBuilderMethod(open, renderTreeBuilder, "OpenComponent") ||
                !open.TargetMethod.IsGenericMethod ||
                open.TargetMethod.TypeArguments.Length != 1 ||
                !SymbolEqualityComparer.Default.Equals(open.TargetMethod.TypeArguments[0], dynamicComponent))
            {
                return;
            }

            if (!(open.Parent is IExpressionStatementOperation expressionStatement) ||
                !(expressionStatement.Parent is IBlockOperation block))
            {
                return;
            }

            var openBuilder = GetBuilderSymbol(open.Instance);
            var semanticModel = open.SemanticModel;
            if (openBuilder is null || semanticModel is null)
            {
                return;
            }

            var openIndex = FindStatement(block, expressionStatement, context.CancellationToken);
            if (openIndex < 0)
            {
                return;
            }

            INamedTypeSymbol? componentType = null;
            List<DictionaryEntry>? entries = null;
            for (var index = openIndex + 1; index < block.Operations.Length; index++)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                if (!(block.Operations[index] is IExpressionStatementOperation sibling) ||
                    !(sibling.Operation is IInvocationOperation invocation))
                {
                    return;
                }

                var builder = GetBuilderSymbol(invocation.Instance);
                if (builder is null || !SymbolEqualityComparer.Default.Equals(openBuilder, builder))
                {
                    return;
                }

                if (IsBuilderMethod(invocation, renderTreeBuilder, "CloseComponent"))
                {
                    if (componentType is null || entries is null)
                    {
                        return;
                    }

                    ReportIncompatibleEntries(
                        context,
                        compilation,
                        semanticModel,
                        componentType,
                        parameterAttribute,
                        entries);
                    return;
                }

                if (!IsBuilderMethod(invocation, renderTreeBuilder, "AddComponentParameter") &&
                    !IsBuilderMethod(invocation, renderTreeBuilder, "AddAttribute"))
                {
                    return;
                }

                if (!TryReadBuilderParameter(invocation, semanticModel, context.CancellationToken, out var name, out var value))
                {
                    return;
                }

                if (string.Equals(name, "Type", StringComparison.Ordinal))
                {
                    if (componentType is not null)
                    {
                        return;
                    }

                    var unwrapped = UnwrapTypeCheck(value, runtimeHelpers);
                    if (!(unwrapped is ITypeOfOperation typeOf) ||
                        !(typeOf.TypeOperand is INamedTypeSymbol namedType) ||
                        namedType.TypeKind == TypeKind.Error)
                    {
                        return;
                    }

                    componentType = namedType;
                }
                else if (string.Equals(name, "Parameters", StringComparison.Ordinal))
                {
                    if (entries is not null ||
                        !TryReadDictionaryEntries(
                            UnwrapTypeCheck(value, runtimeHelpers),
                            compilation,
                            parameterDictionaryType,
                            semanticModel,
                            context.CancellationToken,
                            out entries))
                    {
                        return;
                    }
                }
                else
                {
                    return;
                }
            }
        }

        private static int FindStatement(
            IBlockOperation block,
            IExpressionStatementOperation statement,
            System.Threading.CancellationToken cancellationToken)
        {
            for (var index = 0; index < block.Operations.Length; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (ReferenceEquals(block.Operations[index], statement))
                {
                    return index;
                }
            }

            return -1;
        }

        private static bool IsBuilderMethod(
            IInvocationOperation invocation,
            INamedTypeSymbol renderTreeBuilder,
            string methodName)
        {
            return string.Equals(invocation.TargetMethod.Name, methodName, StringComparison.Ordinal) &&
                SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, renderTreeBuilder);
        }

        private static ISymbol? GetBuilderSymbol(IOperation? instance)
        {
            switch (instance)
            {
                case IParameterReferenceOperation parameter:
                    return parameter.Parameter;
                case ILocalReferenceOperation local:
                    return local.Local;
                case IFieldReferenceOperation field:
                    return field.Field;
                default:
                    return null;
            }
        }

        private static bool TryReadBuilderParameter(
            IInvocationOperation invocation,
            SemanticModel semanticModel,
            System.Threading.CancellationToken cancellationToken,
            out string name,
            out IOperation value)
        {
            name = string.Empty;
            value = null!;
            if (invocation.Arguments.Length != 3 ||
                !(invocation.Arguments[1].Value.Syntax is ExpressionSyntax nameExpression))
            {
                return false;
            }

            var constantName = semanticModel.GetConstantValue(nameExpression, cancellationToken);
            if (!constantName.HasValue || !(constantName.Value is string constantString))
            {
                return false;
            }

            name = constantString;
            value = invocation.Arguments[2].Value;
            return true;
        }

        private static IOperation UnwrapTypeCheck(IOperation value, INamedTypeSymbol runtimeHelpers)
        {
            var current = value;
            while (true)
            {
                if (current is IConversionOperation conversion)
                {
                    current = conversion.Operand;
                    continue;
                }

                if (current is IParenthesizedOperation parenthesized)
                {
                    current = parenthesized.Operand;
                    continue;
                }

                if (current is IInvocationOperation invocation &&
                    string.Equals(invocation.TargetMethod.Name, "TypeCheck", StringComparison.Ordinal) &&
                    SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, runtimeHelpers) &&
                    invocation.Arguments.Length == 1)
                {
                    current = invocation.Arguments[0].Value;
                    continue;
                }

                return current;
            }
        }

        private static bool TryReadDictionaryEntries(
            IOperation value,
            CSharpCompilation compilation,
            ITypeSymbol parameterDictionaryType,
            SemanticModel semanticModel,
            System.Threading.CancellationToken cancellationToken,
            out List<DictionaryEntry> entries)
        {
            entries = null!;
            if (!(value is IObjectCreationOperation creation) ||
                creation.Type is null ||
                creation.Type.TypeKind == TypeKind.Error ||
                creation.Initializer is null ||
                creation.Arguments.Length != 0)
            {
                return false;
            }

            var dictionaryConversion = compilation.ClassifyConversion(creation.Type, parameterDictionaryType);
            if (!dictionaryConversion.IsIdentity &&
                !(dictionaryConversion.IsImplicit && dictionaryConversion.IsReference))
            {
                return false;
            }

            var result = new List<DictionaryEntry>();
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var initializer in creation.Initializer.Initializers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!TryReadDictionaryEntry(initializer, semanticModel, cancellationToken, out var entry) ||
                    !keys.Add(entry.Name))
                {
                    return false;
                }

                result.Add(entry);
            }

            entries = result;
            return true;
        }

        private static bool TryReadDictionaryEntry(
            IOperation initializer,
            SemanticModel semanticModel,
            System.Threading.CancellationToken cancellationToken,
            out DictionaryEntry entry)
        {
            entry = default;
            IOperation key;
            IOperation value;
            if (initializer is IInvocationOperation add &&
                string.Equals(add.TargetMethod.Name, "Add", StringComparison.Ordinal) &&
                add.Arguments.Length == 2)
            {
                key = add.Arguments[0].Value;
                value = add.Arguments[1].Value;
            }
            else if (initializer is ISimpleAssignmentOperation assignment &&
                assignment.Target is IPropertyReferenceOperation indexer &&
                indexer.Property.IsIndexer &&
                indexer.Arguments.Length == 1)
            {
                key = indexer.Arguments[0].Value;
                value = assignment.Value;
            }
            else
            {
                return false;
            }

            if (!(key.Syntax is ExpressionSyntax keyExpression) ||
                !(value.Syntax is ExpressionSyntax valueExpression))
            {
                return false;
            }

            var constantKey = semanticModel.GetConstantValue(keyExpression, cancellationToken);
            if (!constantKey.HasValue || !(constantKey.Value is string name))
            {
                return false;
            }

            entry = new DictionaryEntry(name, valueExpression);
            return true;
        }

        private static void ReportIncompatibleEntries(
            OperationAnalysisContext context,
            CSharpCompilation compilation,
            SemanticModel semanticModel,
            INamedTypeSymbol componentType,
            INamedTypeSymbol parameterAttribute,
            List<DictionaryEntry> entries)
        {
            var parameters = GetParameters(componentType, parameterAttribute, context.CancellationToken);
            foreach (var entry in entries)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                if (!parameters.TryGetValue(entry.Name, out var parameter))
                {
                    continue;
                }

                var constantValue = semanticModel.GetConstantValue(entry.Value, context.CancellationToken);
                if (constantValue.HasValue && constantValue.Value is null)
                {
                    continue;
                }

                var sourceType = semanticModel.GetTypeInfo(entry.Value, context.CancellationToken).Type;
                if (sourceType is null ||
                    ClassifyCompatibility(compilation, sourceType, parameter.Type) != Compatibility.Incompatible)
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(
                    NebulaDiagnostics.DynamicComponentParameterMismatch,
                    entry.Value.GetLocation(),
                    entry.Name,
                    sourceType.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),
                    componentType.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),
                    parameter.Type.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat)));
            }
        }

        private static Dictionary<string, IPropertySymbol> GetParameters(
            INamedTypeSymbol componentType,
            INamedTypeSymbol parameterAttribute,
            System.Threading.CancellationToken cancellationToken)
        {
            var parameters = new Dictionary<string, IPropertySymbol>(StringComparer.OrdinalIgnoreCase);
            for (var type = componentType; type is not null; type = type.BaseType)
            {
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var member in type.GetMembers())
                {
                    if (!(member is IPropertySymbol property) ||
                        property.IsStatic ||
                        property.IsIndexer ||
                        property.SetMethod is null ||
                        property.DeclaredAccessibility != Accessibility.Public)
                    {
                        continue;
                    }

                    var hasParameterAttribute = false;
                    foreach (var attribute in property.GetAttributes())
                    {
                        if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, parameterAttribute))
                        {
                            hasParameterAttribute = true;
                            break;
                        }
                    }

                    if (hasParameterAttribute && !parameters.ContainsKey(property.Name))
                    {
                        parameters.Add(property.Name, property);
                    }
                }
            }

            return parameters;
        }

        private static Compatibility ClassifyCompatibility(
            CSharpCompilation compilation,
            ITypeSymbol source,
            ITypeSymbol target)
        {
            if (IsUnknownType(source) || IsUnknownType(target))
            {
                return Compatibility.Unknown;
            }

            if (target.SpecialType == SpecialType.System_Object || target.TypeKind == TypeKind.Dynamic)
            {
                return Compatibility.Compatible;
            }

            if (source.TypeKind == TypeKind.Dynamic)
            {
                return Compatibility.Unknown;
            }

            if (IsNullable(source))
            {
                var sourceUnderlying = ((INamedTypeSymbol)source).TypeArguments[0];
                var nonNullVerdict = ClassifyCompatibility(compilation, sourceUnderlying, target);
                return nonNullVerdict == Compatibility.Compatible
                    ? Compatibility.Compatible
                    : Compatibility.Unknown;
            }

            if (IsNullable(target))
            {
                var targetUnderlying = ((INamedTypeSymbol)target).TypeArguments[0];
                return ClassifyCompatibility(compilation, source, targetUnderlying);
            }

            var conversion = compilation.ClassifyConversion(source, target);
            if (conversion.IsIdentity ||
                conversion.IsImplicit && (conversion.IsReference || conversion.IsBoxing))
            {
                return Compatibility.Compatible;
            }

            if (source.IsReferenceType && source.NullableAnnotation == NullableAnnotation.Annotated)
            {
                return Compatibility.Unknown;
            }

            if (source.IsValueType || source is INamedTypeSymbol { IsSealed: true })
            {
                return Compatibility.Incompatible;
            }

            if (conversion.IsExplicit && (conversion.IsReference || conversion.IsUnboxing))
            {
                return Compatibility.Unknown;
            }

            if (source.TypeKind == TypeKind.Class &&
                (target.TypeKind == TypeKind.Class || target.IsValueType))
            {
                return Compatibility.Incompatible;
            }

            return Compatibility.Unknown;
        }

        private static bool IsUnknownType(ITypeSymbol type)
        {
            return type.TypeKind == TypeKind.Error ||
                type.TypeKind == TypeKind.TypeParameter ||
                type.TypeKind == TypeKind.Pointer ||
                type.TypeKind == TypeKind.FunctionPointer;
        }

        private static bool IsNullable(ITypeSymbol type)
        {
            return type is INamedTypeSymbol named &&
                named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
                named.TypeArguments.Length == 1;
        }

        private enum Compatibility
        {
            Compatible,
            Incompatible,
            Unknown
        }

        private readonly struct DictionaryEntry
        {
            internal DictionaryEntry(string name, ExpressionSyntax value)
            {
                Name = name;
                Value = value;
            }

            internal string Name { get; }

            internal ExpressionSyntax Value { get; }
        }
    }
}
