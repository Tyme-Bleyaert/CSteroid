using System.Collections.Generic;

namespace CSteroid.Documentation.Content
{
    public sealed record ProjectEntry(string Name, string Category, string Target, string Description, string Analyzer, string SourcePath)
    {
        public string AnchorId => Name.Replace(".", "-").ToLowerInvariant();
    }

    public sealed record DiagnosticEntry(
        string Id,
        string Product,
        string Severity,
        string Title,
        string Explanation,
        string Origin,
        string Fix,
        string? Anchor = null)
    {
        public string AnchorId => Anchor ?? Id.ToLowerInvariant();
    }

    public sealed record SearchEntry(string Title, string Category, string Description, string Url, string Keywords);

    public sealed record NebulaComponentEntry(string Slug, string Name, string Description);

    public static class DocumentationCatalog
    {
        public const string GitHubUrl = "https://github.com/Tyme-Bleyaert/CSteroid";
        public const string SiteBaseUrl = "https://csteroid.dev";

        public static string SourceUrl(string path)
        {
            return GitHubUrl + "/blob/main/" + path.Replace('\\', '/');
        }

        public static IReadOnlyList<ProjectEntry> Projects { get; } = new[]
        {
            new ProjectEntry(
                "CSteroid",
                "Runtime packages",
                "netstandard2.0",
                "Meta-package that references Core and the base model, mapping, and validation generators. ORM generators remain separate.",
                "No compiler integration in this project. Its package dependencies supply the generator DLLs.",
                "src/CSteroid/CSteroid/CSteroid.csproj"),
            new ProjectEntry(
                "CSteroid.Core",
                "Runtime packages",
                "netstandard2.0",
                "Public attributes, enums, mapper contracts, and the synchronous and asynchronous validation rule engine.",
                "No project-specific compiler integration. Generators read the attributes, while applications use the runtime contracts.",
                "src/CSteroid/CSteroid.Core/CSteroid.Core.csproj"),
            new ProjectEntry(
                "CSteroid.BlazorValidator",
                "Runtime packages",
                "net8.0; net10.0",
                "Blazor EditContext integration for CSteroid validation, including awaited submission and nested field paths.",
                "No project-specific compiler integration. This is a runtime adapter for Blazor forms.",
                "src/CSteroid/CSteroid.BlazorValidator/CSteroid.BlazorValidator.csproj"),
            new ProjectEntry(
                "CSteroid.Orm",
                "Runtime packages",
                "netstandard2.0",
                "OrmTarget flags and OrmTargetAttribute route a canonical model to one ORM generator.",
                "No project-specific compiler integration. The model generators consume this package's attribute and enum.",
                "src/CSteroid/CSteroid.Orm/CSteroid.Orm.csproj"),
            new ProjectEntry(
                "CSteroid.Medium",
                "Runtime packages",
                "netstandard2.0",
                "Typed mediator contracts, handlers, pipeline behaviors, and generated dispatch and registration.",
                "The package bundles MediumGenerator, MediumDiagnosticAnalyzer, and the Medium code-fix DLL. The runtime assembly itself is not an analyzer.",
                "src/CSteroid/CSteroid.Medium/CSteroid.Medium.csproj"),
            new ProjectEntry(
                "CSteroid.Nebula",
                "Runtime packages",
                "net8.0; net10.0",
                "Accessible Blazor components with selectable Plain, Bootstrap, Tailwind, and Bulma CSS adapters.",
                "The package bundles NebulaGenerator, configuration and lifecycle analyzers, and the NEB008 code fix. The uncommitted working tree also adds the NEB2006 analyzer.",
                "src/CSteroid/CSteroid.Nebula/CSteroid.Nebula.csproj"),

            new ProjectEntry(
                "CSteroid.Generator",
                "Model generators",
                "netstandard2.0",
                "Generates base classes, records, and structs from CanonicalModel interfaces and forwards DataAnnotations.",
                "CSteroidGenerator is an IIncrementalGenerator, not a DiagnosticAnalyzer. It reports CSG101 for conflicting ORM targets and uses shared CSG102, CSG103, and CSG999 diagnostics. It has no code fix.",
                "src/CSteroid/CSteroid.Generator/CSteroid.Generator.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.Mapping",
                "Model generators",
                "netstandard2.0",
                "Generates mapping extension methods, static methods, casts, mapper classes, DI registrations, and projections.",
                "CSteroidMappingGenerator is an IIncrementalGenerator, not a DiagnosticAnalyzer. It reports CSG100 and the projection form of CSG101, plus shared generator diagnostics. It has no code fix.",
                "src/CSteroid/CSteroid.Generator.Mapping/CSteroid.Generator.Mapping.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.Validation",
                "Model generators",
                "netstandard2.0",
                "Generates fluent validators from DataAnnotations, custom rules, asynchronous rules, and nested validation metadata.",
                "CSteroidValidationGenerator is an IIncrementalGenerator. It has no project-specific DiagnosticAnalyzer, diagnostic descriptor, or code fix. Shared discovery supplies configuration and generator-failure diagnostics.",
                "src/CSteroid/CSteroid.Generator.Validation/CSteroid.Generator.Validation.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.EFCore",
                "Model generators",
                "netstandard2.0",
                "Generates complete models with EF Core conventions for models selected with OrmTarget.EFCore.",
                "IIncrementalGenerator only. No project-specific DiagnosticAnalyzer, diagnostic descriptor, or code fix. Shared discovery supplies configuration and generator-failure diagnostics.",
                "src/CSteroid/CSteroid.Generator.EFCore/CSteroid.Generator.EFCore.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.Dapper",
                "Model generators",
                "netstandard2.0",
                "Generates complete models with Dapper conventions for models selected with OrmTarget.Dapper.",
                "IIncrementalGenerator only. No project-specific DiagnosticAnalyzer, diagnostic descriptor, or code fix. Shared discovery supplies configuration and generator-failure diagnostics.",
                "src/CSteroid/CSteroid.Generator.Dapper/CSteroid.Generator.Dapper.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.CosmosDB",
                "Model generators",
                "netstandard2.0",
                "Generates complete models with Cosmos DB conventions for models selected with OrmTarget.CosmosDB.",
                "IIncrementalGenerator only. No project-specific DiagnosticAnalyzer, diagnostic descriptor, or code fix. Shared discovery supplies configuration and generator-failure diagnostics.",
                "src/CSteroid/CSteroid.Generator.CosmosDB/CSteroid.Generator.CosmosDB.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.MongoDB",
                "Model generators",
                "netstandard2.0",
                "Generates complete models with MongoDB conventions for models selected with OrmTarget.MongoDB.",
                "IIncrementalGenerator only. No project-specific DiagnosticAnalyzer, diagnostic descriptor, or code fix. Shared discovery supplies configuration and generator-failure diagnostics.",
                "src/CSteroid/CSteroid.Generator.MongoDB/CSteroid.Generator.MongoDB.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.PostgreSQL",
                "Model generators",
                "netstandard2.0",
                "Generates complete models with PostgreSQL conventions for models selected with OrmTarget.PostgreSQL.",
                "IIncrementalGenerator only. No project-specific DiagnosticAnalyzer, diagnostic descriptor, or code fix. Shared discovery supplies configuration and generator-failure diagnostics.",
                "src/CSteroid/CSteroid.Generator.PostgreSQL/CSteroid.Generator.PostgreSQL.csproj"),

            new ProjectEntry(
                "CSteroid.Generator.Medium",
                "Medium & Nebula",
                "netstandard2.0",
                "Compiler payload for Medium handler discovery, static dispatch, registration, manifests, and route validation.",
                "Contains MediumGenerator and MediumDiagnosticAnalyzer. The analyzer owns all 14 current CSM rules; the generator does not report CSM diagnostics. Code fixes live in a separate project.",
                "src/CSteroid/CSteroid.Generator.Medium/CSteroid.Generator.Medium.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.Medium.CodeFixes",
                "Medium & Nebula",
                "netstandard2.0",
                "IDE code fixes that add Medium handlers and assembly declarations for eligible diagnostics.",
                "Contains two CodeFixProvider classes. Handler fixes cover CSM001, CSM018, and CSM021. Assembly fixes cover CSM019 and CSM020. Neither provider supports Fix All.",
                "src/CSteroid/CSteroid.Generator.Medium.CodeFixes/CSteroid.Generator.Medium.CodeFixes.csproj"),
            new ProjectEntry(
                "CSteroid.Nebula.Generator",
                "Medium & Nebula",
                "netstandard2.0",
                "Compiler payload for CSS adapter selection, generated registration, configuration checks, and Blazor lifecycle checks.",
                "Contains NebulaGenerator, NEB001 through NEB005 generator diagnostics, and analyzers for NEB007, NEB008, and NEB2002. The uncommitted working tree also adds NebulaDynamicComponentAnalyzer for NEB2006.",
                "src/CSteroid/CSteroid.Nebula.Generator/CSteroid.Nebula.Generator.csproj"),
            new ProjectEntry(
                "CSteroid.Nebula.CodeFixes",
                "Medium & Nebula",
                "netstandard2.0",
                "IDE code fix that aligns an eligible fluent CSS declaration with the generated Nebula profile.",
                "Contains NebulaFrameworkCodeFixProvider for eligible NEB008 diagnostics only. It has no source generator or DiagnosticAnalyzer and does not support Fix All.",
                "src/CSteroid/CSteroid.Nebula.CodeFixes/CSteroid.Nebula.CodeFixes.csproj"),

            new ProjectEntry(
                "CSteroid.Generator.Shared",
                "Build & test support",
                "netstandard2.0",
                "Shared interface discovery, model planning, source emission, naming, and configuration code for the model generators.",
                "Not a generator or DiagnosticAnalyzer itself. Shared code defines CSG102, CSG103, and CSG999 for consuming generators. It has no code fix and is bundled into generator packages.",
                "src/CSteroid/CSteroid.Generator.Shared/CSteroid.Generator.Shared.csproj"),
            new ProjectEntry(
                "CSteroid.Nebula.Build",
                "Build & test support",
                "netstandard2.0",
                "Pre-Razor MSBuild integration for Nebula adaptive rendering.",
                "MSBuild task integration only. No project-specific source generator, DiagnosticAnalyzer, or code fix.",
                "src/CSteroid/CSteroid.Nebula.Build/CSteroid.Nebula.Build.csproj"),
            new ProjectEntry(
                "CSteroid.Generator.Testing",
                "Build & test support",
                "net10.0",
                "Shared xUnit harness that runs generators against in-memory compilations and loads emitted assemblies for tests.",
                "No project-specific compiler integration. GeneratorTestHarness invokes generators inside test compilations.",
                "src/CSteroid/CSteroid.Generator.Testing/CSteroid.Generator.Testing.csproj"),

            new ProjectEntry(
                "CSteroid.Benchmarks",
                "Benchmarks",
                "net10.0",
                "BenchmarkDotNet suite for mapping, validation, Medium dispatch, MediatR and Mapperly comparisons, and generator build measurements.",
                "No project-specific compiler integration. Generator references emit the benchmark assembly's models, mappings, validators, and Medium dispatch.",
                "src/CSteroid/CSteroid.Benchmarks/CSteroid.Benchmarks.csproj"),
            new ProjectEntry(
                "Nebula.BrowserBenchmarks.Client",
                "Benchmarks",
                "net10.0",
                "Blazor WebAssembly client that renders controlled Nebula browser benchmark scenarios.",
                "No project-specific compiler integration. The project consumes Nebula's packaged compiler behavior through its project-reference setup.",
                "src/CSteroid/CSteroid.Nebula.BrowserBenchmarks/Nebula.BrowserBenchmarks.Client/Nebula.BrowserBenchmarks.Client.csproj"),
            new ProjectEntry(
                "Nebula.BrowserBenchmarks.Server",
                "Benchmarks",
                "net10.0",
                "ASP.NET Core host for the Nebula browser benchmark WebAssembly client.",
                "No project-specific compiler integration. It hosts the benchmark client and does not define generators, analyzers, or code fixes.",
                "src/CSteroid/CSteroid.Nebula.BrowserBenchmarks/Nebula.BrowserBenchmarks.Server/Nebula.BrowserBenchmarks.Server.csproj"),
            new ProjectEntry(
                "Nebula.RenderBenchmarks",
                "Benchmarks",
                "net10.0",
                "BenchmarkDotNet renderer benchmarks and render verification for Nebula buttons and navigation.",
                "No project-specific compiler integration. The project consumes Nebula and does not define generators, analyzers, or code fixes.",
                "src/CSteroid/CSteroid.Nebula.RenderBenchmarks/Nebula.RenderBenchmarks.csproj")
        };

        public static IReadOnlyList<DiagnosticEntry> Diagnostics { get; } = new[]
        {
            new DiagnosticEntry(
                "CSG101",
                "Models",
                "Error",
                "Conflicting ORM targets",
                "A generated model has more than one ORM target. The base model generator requires only one OrmTarget flag per model.",
                "Source generator",
                "Remove conflicting OrmTargetAttribute declarations or combined flags so the model has one target. Reference the matching ORM generator package.",
                "csg101-orm"),

            new DiagnosticEntry(
                "CSG100",
                "Mapping",
                "Warning",
                "Circular reference in model graph",
                "The mapping generator found a cycle in nested model types. It leaves a manual-mapping TODO at the back-edge instead of recursing forever.",
                "Source generator",
                "Remove or exclude the recursive property if it is not needed. For an intentional cycle, map the affected pair manually. When the pair has a generated mapper class, use its ConfigureMapping hook to complete the back-edge."),
            new DiagnosticEntry(
                "CSG101",
                "Mapping",
                "Warning",
                "Incompatible mapping flags with ProjectionExpression",
                "ProjectionExpression is combined with DependencyInjection or ExplicitCast on the mapping pair.",
                "Source generator",
                "Remove DependencyInjection and ExplicitCast from MappingTypes for the pair that uses ProjectionExpression.",
                "csg101-projection"),

            new DiagnosticEntry(
                "CSG102",
                "Shared generators",
                "Warning",
                "GenerateOnlyNamespaces claims an unused namespace",
                "GeneratorConfig.GenerateOnlyNamespaces lists a namespace that no discovered CanonicalModel target generates into.",
                "Source generator",
                "Correct the namespace spelling or remove the stale entry. If the target belongs in that namespace, set its CustomNamespace accordingly."),
            new DiagnosticEntry(
                "CSG103",
                "Shared generators",
                "Info",
                "Layered metadata library without a namespace filter",
                "Referenced CanonicalModel interfaces span multiple namespaces, but the consuming project has no GenerateOnlyNamespaces filter. Every referenced model can be generated again, causing CS0436 collisions in layered solutions.",
                "Source generator",
                "Add an assembly-level GeneratorConfigAttribute with GenerateOnlyNamespaces set to the model namespaces owned by the current project. Configure each consuming project separately."),
            new DiagnosticEntry(
                "CSG999",
                "Shared generators",
                "Error",
                "Generator Error",
                "The shared generator error boundary caught an unhandled exception. The diagnostic message contains the exception and stack trace.",
                "Source generator",
                "Use the exception details to correct the triggering model or configuration. If the input is valid, report a reproducible issue with the diagnostic text to the CSteroid repository."),

            new DiagnosticEntry(
                "CSM001",
                "Medium",
                "Error",
                "Medium Send use has no exact route",
                "A concrete Send call has no valid command handler route for its command and response contract.",
                "Diagnostic analyzer",
                "Provide exactly one accessible, constructible ICommandHandler<TCommand> or ICommandHandler<TCommand, TResponse> that matches the command. Resolve related route diagnostics first. Eligible cases offer the Add Medium handler code fix."),
            new DiagnosticEntry(
                "CSM002",
                "Medium",
                "Error",
                "Medium command has multiple handler routes",
                "More than one valid concrete handler declares the same command route.",
                "Diagnostic analyzer",
                "Keep one handler for the command and remove or change the competing declarations. Use Publish with IMessageHandler<TMessage> implementations when multiple subscribers are intended."),
            new DiagnosticEntry(
                "CSM006",
                "Medium",
                "Error",
                "Medium route declaration is inaccessible",
                "A handler, message, or response type is inaccessible to generated namespace-level code or to the composition root that imports it.",
                "Diagnostic analyzer",
                "Make the reported type accessible to the generated code and importing composition root. Move private or protected nested route types to an accessible declaration."),
            new DiagnosticEntry(
                "CSM011",
                "Medium",
                "Error",
                "Medium handler is invalid",
                "A handler is abstract, static, open generic, or lacks a usable public constructor for dependency injection.",
                "Diagnostic analyzer",
                "Use a non-abstract, closed, non-static handler class with a usable public constructor and DI-resolvable dependencies."),
            new DiagnosticEntry(
                "CSM012",
                "Medium",
                "Error",
                "Medium message cannot form an exact route",
                "The message or handler declaration has conflicting response contracts, an unsupported generic or abstract shape, or mismatched command and message handler contracts.",
                "Diagnostic analyzer",
                "Use a closed, concrete message type with one matching handler contract. Align response commands with response-aware handlers and publish messages with IMessageHandler<TMessage>."),
            new DiagnosticEntry(
                "CSM013",
                "Medium",
                "Error",
                "Medium lifetime value is invalid",
                "A HandlerLifetimeAttribute or MediumBehaviorAttribute contains an unsupported ServiceLifetime value.",
                "Diagnostic analyzer",
                "Use ServiceLifetime.Singleton, ServiceLifetime.Scoped, or ServiceLifetime.Transient. Remove the optional lifetime setting to use Medium's default scoped lifetime."),
            new DiagnosticEntry(
                "CSM014",
                "Medium",
                "Error",
                "Medium behavior declaration is invalid",
                "A MediumBehavior declaration has an invalid type or generic shape, or the type has no supported pipeline behavior contract.",
                "Diagnostic analyzer",
                "Declare a closed behavior type that implements a supported Medium pipeline behavior contract. Correct the typeof operand and generic arguments, or remove the invalid declaration."),
            new DiagnosticEntry(
                "CSM015",
                "Medium",
                "Error",
                "Medium behavior is declared more than once",
                "The same behavior type has duplicate assembly-level MediumBehavior declarations.",
                "Diagnostic analyzer",
                "Remove duplicate MediumBehaviorAttribute declarations so each behavior type has one assembly declaration."),
            new DiagnosticEntry(
                "CSM016",
                "Medium",
                "Error",
                "Medium selected behavior closure is invalid",
                "A behavior selected for a route is inaccessible or cannot be constructed through dependency injection.",
                "Diagnostic analyzer",
                "Make the closed behavior accessible and give it a usable constructor with DI-resolvable dependencies, or remove that behavior selection."),
            new DiagnosticEntry(
                "CSM017",
                "Medium",
                "Error",
                "Medium manifest is invalid",
                "A referenced assembly contains an unsupported or malformed Medium manifest version or payload.",
                "Diagnostic analyzer",
                "Use compatible CSteroid.Medium versions in the producer and composition root. Rebuild the producer so it emits Medium.Manifest.g.cs, then rebuild the composition root."),
            new DiagnosticEntry(
                "CSM018",
                "Medium",
                "Error",
                "Medium Publish use has no exact route",
                "A concrete Publish call has no valid message handler route. Publish requires at least one handler and does not accept command or stream command routes.",
                "Diagnostic analyzer",
                "Publish an IMessage with at least one accessible IMessageHandler<TMessage>. Eligible missing-handler cases offer the Add Medium handler code fix."),
            new DiagnosticEntry(
                "CSM019",
                "Medium",
                "Error",
                "Medium composition root is missing",
                "AddMedium() is called in a project that has no MediumCompositionRootAttribute in persistent source.",
                "Diagnostic analyzer",
                "Add [assembly: MediumCompositionRoot] to a source file in the project that calls AddMedium(). Eligible cases offer the Add Medium composition root code fix."),
            new DiagnosticEntry(
                "CSM020",
                "Medium",
                "Warning",
                "Medium behavior has no assembly declaration",
                "A behavior type has no assembly-level MediumBehavior declaration, so Medium does not register it.",
                "Diagnostic analyzer",
                "Add [assembly: MediumBehavior(typeof(YourBehavior))] to persistent source. Eligible cases offer the Declare Medium behavior code fix."),
            new DiagnosticEntry(
                "CSM021",
                "Medium",
                "Error",
                "Medium Stream use has no exact route",
                "A concrete Stream call has no valid stream command handler route. Stream requires exactly one handler.",
                "Diagnostic analyzer",
                "Provide exactly one accessible IStreamCommandHandler<TCommand, T> for the stream command. Eligible missing-handler cases offer the Add Medium handler code fix."),

            new DiagnosticEntry(
                "NEB001",
                "Nebula",
                "Info",
                "No explicit Nebula CSS framework",
                "No framework evidence or explicit selection was found, so the build selects Plain.",
                "Source generator",
                "Keep Plain, or set NebulaCssFramework and NebulaCssFrameworkVersion for Bootstrap, Tailwind, or Bulma. Register the stylesheet when the selected adapter requires it."),
            new DiagnosticEntry(
                "NEB002",
                "Nebula",
                "Warning",
                "Conflicting Nebula CSS framework evidence",
                "Project-local evidence identifies conflicting supported CSS frameworks, so the build selects Plain instead of guessing.",
                "Source generator",
                "Remove stale framework links or package markers. For an intentional mixed-framework migration, set explicit framework, version, and stylesheet properties."),
            new DiagnosticEntry(
                "NEB003",
                "Nebula",
                "Warning",
                "Insufficient Nebula CSS framework evidence",
                "Automatic detection cannot verify one supported CSS framework and major version, so the build selects Plain.",
                "Source generator",
                "Provide a supported framework stylesheet and version, or configure NebulaCssFramework, NebulaCssFrameworkVersion, and the required NebulaCssStylesheet explicitly."),
            new DiagnosticEntry(
                "NEB004",
                "Nebula",
                "Error",
                "Invalid explicit Nebula CSS selection",
                "The explicit framework or version is invalid or unsupported, conflicts with detected evidence, or lacks the required framework stylesheet. Nebula does not fall back for these cases.",
                "Source generator",
                "Correct the explicit family and major version, remove contradictory evidence, and register the real stylesheet with NebulaCssStylesheet or a registered host file."),
            new DiagnosticEntry(
                "NEB005",
                "Nebula",
                "Warning",
                "Explicit and detected Nebula CSS versions differ",
                "The explicit full version differs from detected evidence, although the selected framework major is supported. The explicit selection wins.",
                "Source generator",
                "Make the installed stylesheet and NebulaCssFrameworkVersion agree, then run a clean build and restart the host."),
            new DiagnosticEntry(
                "NEB007",
                "Nebula",
                "Warning",
                "Missing Nebula registration",
                "A selected executable host has no recognized AddNebula registration for its generated CSS profile.",
                "Diagnostic analyzer",
                "Call AddNebula() in the executable host, or use the compatibility overload with one options lambda. Keep the registration visible to the analyzer."),
            new DiagnosticEntry(
                "NEB008",
                "Nebula",
                "Error",
                "Fluent and generated Nebula profiles differ",
                "A direct fluent CSS declaration selects a different framework family from the generated Nebula profile.",
                "Diagnostic analyzer",
                "Make the fluent declaration and generated selection agree. A single direct declaration with explicit or corroborated evidence offers a code fix. Other shapes require a manual change."),
            new DiagnosticEntry(
                "NEB2002",
                "Nebula",
                "Warning",
                "Avoid async void component lifecycle methods",
                "An async void override reaches OnInitialized, OnParametersSet, or OnAfterRender through the ComponentBase override chain. Blazor cannot await its completion or observe exceptions reliably.",
                "Diagnostic analyzer",
                "Override OnInitializedAsync, OnParametersSetAsync, or OnAfterRenderAsync and return Task. Review base calls and lifecycle ordering. No code fix is offered."),
            new DiagnosticEntry(
                "NEB2006",
                "Nebula",
                "Warning",
                "Incompatible DynamicComponent parameter value",
                "A supported inline DynamicComponent dictionary contains a value that cannot be assigned to the target component's parameter type at runtime. This entry documents uncommitted working-tree content.",
                "Diagnostic analyzer",
                "Change the dictionary value to a runtime-assignable instance, or deliberately change the target parameter type or component. No code fix is offered.")
        };

        public static IReadOnlyList<SearchEntry> SearchEntries { get; } = new[]
        {
            new SearchEntry(
                "Quickstart",
                "Start here",
                "Install the all-in-one package and declare interfaces for generated models, mappings, and validation.",
                "/docs/getting-started",
                "quickstart install dotnet add package CSteroid CanonicalModel beginner"),
            new SearchEntry(
                "How generation works",
                "Start here",
                "Roslyn incremental discovery, model emission, mapping, validation, and metadata-library namespace filters.",
                "/docs/architecture",
                "architecture IIncrementalGenerator Roslyn discovery metadata library GenerateOnlyNamespaces"),
            new SearchEntry(
                "Project explorer",
                "Start here",
                "Inventory of 25 non-test runtime, generator, build-support, and benchmark projects.",
                "/docs/projects",
                "projects source inventory runtime generators Medium Nebula benchmarks"),
            new SearchEntry(
                "Models",
                "Interface-first",
                "Generate classes, records, and structs from CanonicalModel interfaces.",
                "/docs/models",
                "CanonicalModel models class record struct DataAnnotations CustomNamespace ExcludeFromGeneration"),
            new SearchEntry(
                "Mapping",
                "Interface-first",
                "Extension methods, static mapping, casts, dependency injection, nested mapping, and projection expressions.",
                "/docs/mapping",
                "mapping MappingTypes MapTo ConfigureMapping IMapper DependencyInjection ProjectionExpression casts"),
            new SearchEntry(
                "Validation",
                "Interface-first",
                "DataAnnotations defaults, custom rules, asynchronous validation, and nested object or collection validation.",
                "/docs/validation",
                "validation IValidator IAsyncValidator RuleBuilder DataAnnotations Must MustAsync ForNested ForEachNested"),
            new SearchEntry(
                "Blazor validation",
                "Interface-first",
                "EditContext and EditForm integration for synchronous and asynchronous CSteroid validation.",
                "/docs/blazor-validation",
                "Blazor EditContext EditForm validation async submit field paths"),
            new SearchEntry(
                "Medium",
                "Application building blocks",
                "Typed commands, messages, handlers, pipeline behaviors, compile-time dispatch, and registration.",
                "/docs/medium",
                "Medium mediator ICommand IMessage handler behavior AddMedium Send Publish Stream"),
            new SearchEntry(
                "MediatR migration",
                "Application building blocks",
                "Map MediatR requests, notifications, handlers, and behaviors to Medium contracts.",
                "/docs/medium/migration",
                "Medium MediatR migration IRequest INotification IRequestHandler IPipelineBehavior"),
            new SearchEntry(
                "Nebula",
                "Application building blocks",
                "Accessible Blazor components with Plain, Bootstrap, Tailwind, and Bulma CSS adapters.",
                "/docs/nebula",
                "Nebula Blazor components accessibility Plain Bootstrap Tailwind Bulma AddNebula"),
            new SearchEntry(
                "Nebula components",
                "Application building blocks",
                "Reference and examples for all 17 Nebula components.",
                "/docs/nebula/components",
                "Nebula components Alert Badge Button Card Checkbox Disclosure Modal Navigation Progress Radio Select Spinner Switch Tabs TextArea TextInput Tooltip"),
            new SearchEntry(
                "Nebula CSS configuration",
                "Application building blocks",
                "Explicit CSS framework, version, stylesheet evidence, generated profile, and AddNebula registration.",
                "/docs/nebula/configuration",
                "NebulaCssFramework NebulaCssFrameworkVersion NebulaCssStylesheet CSS configuration generated profile"),
            new SearchEntry(
                "ORM targets",
                "ORM targets",
                "Select one ORM target per model and install the matching generator package.",
                "/docs/orm",
                "ORM OrmTarget OrmTargetAttribute EFCore Dapper CosmosDB MongoDB PostgreSQL"),
            new SearchEntry(
                "EF Core models",
                "ORM targets",
                "Generate complete models with Entity Framework Core conventions using OrmTarget.EFCore.",
                "/docs/orm/efcore",
                "EF Core Entity Framework OrmTarget.EFCore CSteroid.Generator.EFCore"),
            new SearchEntry(
                "Dapper models",
                "ORM targets",
                "Generate complete models with Dapper conventions using OrmTarget.Dapper.",
                "/docs/orm/dapper",
                "Dapper OrmTarget.Dapper CSteroid.Generator.Dapper"),
            new SearchEntry(
                "Cosmos DB models",
                "ORM targets",
                "Generate complete models with Cosmos DB conventions using OrmTarget.CosmosDB.",
                "/docs/orm/cosmosdb",
                "Cosmos DB OrmTarget.CosmosDB CSteroid.Generator.CosmosDB"),
            new SearchEntry(
                "MongoDB models",
                "ORM targets",
                "Generate complete models with MongoDB conventions using OrmTarget.MongoDB.",
                "/docs/orm/mongodb",
                "MongoDB Mongo OrmTarget.MongoDB CSteroid.Generator.MongoDB"),
            new SearchEntry(
                "PostgreSQL models",
                "ORM targets",
                "Generate complete models with PostgreSQL conventions using OrmTarget.PostgreSQL.",
                "/docs/orm/postgresql",
                "PostgreSQL Postgres OrmTarget.PostgreSQL CSteroid.Generator.PostgreSQL"),
            new SearchEntry(
                "Analyzers and diagnostics",
                "Reference",
                "Diagnostic IDs, severities, origins, repairs, retired rules, and code-fix coverage.",
                "/docs/analyzers",
                "diagnostics analyzers CSG CSM NEB Roslyn DiagnosticAnalyzer code fix"),
            new SearchEntry(
                "Attributes and enums",
                "Reference",
                "CanonicalModel, GeneratorConfig, MappingTypes, ValidationType, DeclarationType, OrmTarget, and related public APIs.",
                "/docs/api",
                "API attributes enums CanonicalModel GeneratorConfig MappingTypes ValidationType DeclarationType OrmTarget FileNamingConvention"),
            new SearchEntry(
                "Package reference",
                "Reference",
                "Installation commands and package contents for runtime libraries, generators, Medium, Nebula, and ORM providers.",
                "/docs/packages",
                "NuGet packages install dotnet add package analyzer payload Core Medium Nebula ORM")
        };

        public static IReadOnlyList<NebulaComponentEntry> NebulaComponents { get; } = new[]
        {
            new NebulaComponentEntry("alert", "Alert", "Communicate success, information, or warnings without interrupting the workflow."),
            new NebulaComponentEntry("badge", "Badge", "Label status and categories with compact variants and sizes."),
            new NebulaComponentEntry("button", "Button", "Trigger actions with variants, sizes, busy state, and native button behavior."),
            new NebulaComponentEntry("card", "Card", "Group related content with optional header and footer regions."),
            new NebulaComponentEntry("checkbox", "Checkbox", "Bind a boolean choice with an associated visible label."),
            new NebulaComponentEntry("disclosure", "Disclosure", "Show and hide supporting content through an accessible trigger."),
            new NebulaComponentEntry("modal", "Modal", "Present focused dialog content with Escape and backdrop dismissal."),
            new NebulaComponentEntry("navigation-link", "Navigation link", "Style native navigation as a button without adding click handlers."),
            new NebulaComponentEntry("progress", "Progress", "Display determinate or indeterminate progress with an accessible label."),
            new NebulaComponentEntry("radio", "Radio", "Bind one option from a named radio group."),
            new NebulaComponentEntry("select", "Select", "Bind a native select with a label and optional placeholder."),
            new NebulaComponentEntry("spinner", "Spinner", "Show busy state while preserving an accessible loading label."),
            new NebulaComponentEntry("switch", "Switch", "Toggle a boolean setting with switch semantics."),
            new NebulaComponentEntry("tabs", "Tabs", "Switch between labeled panels with keyboard navigation."),
            new NebulaComponentEntry("text-area", "Text area", "Edit multiline text with two-way binding and descriptive labels."),
            new NebulaComponentEntry("text-input", "Text input", "Edit text with two-way binding, labels, and validation integration."),
            new NebulaComponentEntry("tooltip", "Tooltip", "Add contextual help to a focusable trigger.")
        };
    }
}
