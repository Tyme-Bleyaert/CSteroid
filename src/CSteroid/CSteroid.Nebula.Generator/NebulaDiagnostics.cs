using Microsoft.CodeAnalysis;

namespace CSteroid.Nebula.Generator
{
    public static class NebulaDiagnostics
    {
        public const string MissingRegistrationId = "NEB007";
        public const string FluentMismatchId = "NEB008";
        public const string AsyncVoidLifecycleId = "NEB2002";
        public const string DynamicComponentParameterMismatchId = "NEB2006";
        public const string SelectedFrameworkProperty = "SelectedFramework";
        public const string CanFixProperty = "CanFix";

        public static readonly DiagnosticDescriptor NoExplicitSelection = new DiagnosticDescriptor(
            "NEB001",
            "No explicit Nebula CSS framework",
            "No explicit Nebula CSS framework was configured. This build selects Plain. Set NebulaCssFramework and NebulaCssFrameworkVersion to choose another adapter.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Info,
            true);

        public static readonly DiagnosticDescriptor ConflictingEvidence = new DiagnosticDescriptor(
            "NEB002",
            "Conflicting Nebula CSS framework evidence",
            "Nebula found conflicting CSS framework evidence. This build selects Plain. Set NebulaCssFramework and NebulaCssFrameworkVersion explicitly for framework styling. Evidence: {0}.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Warning,
            true);

        public static readonly DiagnosticDescriptor InsufficientEvidence = new DiagnosticDescriptor(
            "NEB003",
            "Insufficient Nebula CSS framework evidence",
            "Nebula could not verify one supported CSS framework and major version. This build selects Plain. Provide supported version evidence or configure NebulaCssFramework and NebulaCssFrameworkVersion. Evidence: {0}. Supported adapters: {1}.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Warning,
            true);

        public static readonly DiagnosticDescriptor InvalidExplicitSelection = new DiagnosticDescriptor(
            "NEB004",
            "Invalid explicit Nebula CSS selection",
            "The explicit Nebula CSS selection '{0}' with version '{1}' is invalid or unsupported. Supported adapters: {2}.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor ConflictingExplicitSelection = new DiagnosticDescriptor(
            "NEB004",
            "Explicit Nebula CSS selection conflicts with evidence",
            "The explicit Nebula CSS selection '{0}' with version '{1}' conflicts with the detected evidence: {2}. Correct the evidence or the explicit selection; Nebula will not fall back silently.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor MissingExplicitStylesheet = new DiagnosticDescriptor(
            "NEB004",
            "Required Nebula framework stylesheet is missing",
            "The explicit Nebula CSS selection '{0}' with version '{1}' requires matching framework stylesheet evidence. Register the stylesheet as NebulaCssStylesheet or reference it from a registered host file. Evidence: {2}.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor ExplicitVersionMismatch = new DiagnosticDescriptor(
            "NEB005",
            "Explicit and detected Nebula CSS versions differ",
            "The explicit Nebula CSS version '{0}' differs from detected evidence '{1}'. The explicit selection wins; verify that the framework stylesheet matches the requested version.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Warning,
            true);

        public static readonly DiagnosticDescriptor MissingRegistration = new DiagnosticDescriptor(
            MissingRegistrationId,
            "Missing Nebula registration",
            "No Nebula registration was found. Call AddNebula() in the executable host to register the generated {0} profile.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Warning,
            true,
            customTags: "CompilationEnd");

        public static readonly DiagnosticDescriptor FluentMismatch = new DiagnosticDescriptor(
            FluentMismatchId,
            "Fluent and generated Nebula profiles differ",
            "The fluent Nebula declaration selects '{0}', but the generated profile selects '{1}'. Declare exactly one matching CSS family.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Error,
            true,
            customTags: "CompilationEnd");

        public static readonly DiagnosticDescriptor AsyncVoidLifecycle = new DiagnosticDescriptor(
            AsyncVoidLifecycleId,
            "Avoid async void component lifecycle methods",
            "Blazor cannot await async void lifecycle method '{0}', so completion and exceptions are not reliably observed. Override '{1}' instead.",
            "CSteroid.Nebula",
            DiagnosticSeverity.Warning,
            true);

        public static readonly DiagnosticDescriptor DynamicComponentParameterMismatch = new DiagnosticDescriptor(
            DynamicComponentParameterMismatchId,
            "Incompatible DynamicComponent parameter value",
            "DynamicComponent dictionary entry '{0}' supplies '{1}', which cannot be assigned to component '{2}' parameter type '{3}'",
            "CSteroid.Nebula",
            DiagnosticSeverity.Warning,
            true);

        public static bool TryGetFluentMethodName(string framework, out string methodName)
        {
            if (NebulaCatalog.TryGetFramework(framework, out var parsed))
            {
                methodName = "Use" + parsed;
                return true;
            }

            methodName = string.Empty;
            return false;
        }
    }
}
