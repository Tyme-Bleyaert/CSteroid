# Nebula reliability diagnostics

M4 adds targeted diagnostics for Blazor lifecycle, component parameter assignment, and asynchronous correctness. Static analysis cannot prove that an application has no render loops or races. Nebula reports only patterns with a clear framework contract and leaves broader state-machine decisions to the developer.

## Shipped scope

`NEB2002` and `NEB2006` are the implemented reliability diagnostics. `NEB2001` and `NEB2003` through `NEB2005` remain unimplemented. Nebula does not currently ship render-frequency telemetry, outstanding-operation telemetry, or a production instrumentation switch. Do not treat a clean build as proof that arbitrary asynchronous helpers, event handlers, stale completions, disposal races, or render loops are safe.

Configuration diagnostics `NEB001` through `NEB005`, `NEB007`, and `NEB008` are documented in `nebula-detection.md`. `NEB006` is not implemented.

## SDK diagnostic inventory

The first inventory used .NET SDK 8.0.412 and 10.0.404 with .NET analyzers, `latest-all`, and extended analyzer rules enabled.

| SDK | Existing component diagnostics | Relevance |
|---|---|---|
| .NET 8 | `BL0001` through `BL0007` cover component parameters and direct `RenderTreeBuilder` usage | No lifecycle `async void` or after-render re-entry diagnostic |
| .NET 10 | `BL0001` through `BL0009` add form-supplied and persistent-state property initializer checks | No lifecycle `async void` or after-render re-entry diagnostic |

Compiler diagnostics remain complementary. `CS1998` reports an async method without `await`, and `CS4014` reports an unawaited call. Neither detects an awaited `async void` lifecycle override. Neither establishes ownership, cancellation, or exception observation for background component work.

The baseline fixture in `artifacts/nebula-m4/sdk-inventory/Baseline` contained awaited `async void` overrides of all three synchronous lifecycle methods and an unconditional `StateHasChanged` call from `OnAfterRender`. The .NET 8 and .NET 10 SDK builds both completed with zero warnings. This fixture is local verification evidence, not a shipped example.

Source inventories:

- [.NET 8 component diagnostic descriptors](https://github.com/dotnet/aspnetcore/blob/release/8.0/src/Components/Analyzers/src/DiagnosticDescriptors.cs)
- [.NET 10 component diagnostic descriptors](https://github.com/dotnet/aspnetcore/blob/release/10.0/src/Components/Analyzers/src/DiagnosticDescriptors.cs)
- [.NET 10 Razor component lifecycle guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/lifecycle?view=aspnetcore-10.0)

No SDK diagnostic is suppressed or reclassified by Nebula.

## NEB2002: async void lifecycle overrides

`NEB2002` is a warning for an `async void` method whose semantic override chain reaches one of these `ComponentBase` methods.

| Invalid override | Lifecycle-aware replacement |
|---|---|
| `OnInitialized()` | `OnInitializedAsync()` |
| `OnParametersSet()` | `OnParametersSetAsync()` |
| `OnAfterRender(bool firstRender)` | `OnAfterRenderAsync(bool firstRender)` |

Blazor cannot await a void-returning lifecycle override. The corresponding `Task`-returning lifecycle method lets the framework observe completion and propagate exceptions through normal component lifecycle handling.

Detection includes indirect overrides through custom component base classes. It does not depend on the method body or on the presence of `await`.

The analyzer does not report:

- valid synchronous overrides or `async Task` lifecycle counterparts;
- component helpers and event handlers;
- hidden methods with lifecycle-like names;
- overrides from unrelated base classes;
- lambdas or local functions.

Excluding helpers and event handlers limits false positives in this first slice. It does not mean every `async void` helper is safe.

### Razor components

Razor source generation already exposes `@code` methods as C# symbols. The analyzer enables generated-code analysis and uses Razor's source mapping, so diagnostics point to the original `.razor` file and line. Nebula does not parse Razor text or duplicate Razor's generated output.

A real packed-NuGet fixture compiled the three invalid overrides on `net8.0` and `net10.0`. Each target reported three `NEB2002` warnings at the original `BadLifecycle.razor` locations. A second Razor component containing all six valid synchronous and `Task`-returning overrides produced no diagnostic.

### No automatic fix

Changing only `void` to `Task` breaks the override. A correct transformation must also select the corresponding async lifecycle method and review base calls, indirect overrides, and lifecycle ordering. The analyzer therefore offers no code fix. Suppress the warning only when the fire-and-forget behavior is intentional and its completion and exception handling are owned elsewhere.

## NEB2006: incompatible DynamicComponent parameter values

`NEB2006` is a warning for an inline `DynamicComponent` dictionary value that cannot be assigned to the target component's `[Parameter]` property at runtime. The message names the dictionary key, source type, target component, and target parameter type.

### Supported inline shapes

The analyzer recognizes `OpenComponent<DynamicComponent>` followed by sibling `AddComponentParameter` calls on the same `RenderTreeBuilder`. The frame must end with `CloseComponent`. Direct `AddAttribute` calls with the same argument shape are also supported.

The `Type` value must be `typeof(TargetComponent)`. The `Parameters` value must be a parameterless dictionary object creation that is assignable to `DynamicComponent.Parameters` and has an initializer. The analyzer unwraps Razor's `RuntimeHelpers.TypeCheck` wrappers and implicit conversions around these values.

Both collection initializer entries such as `{ "Text", value }` and index initializer entries such as `["Text"] = value` are supported. Keys must be constant strings, but `nameof(TargetComponent.Text)` is valid. Parameter lookup includes inherited public `[Parameter]` properties and ignores name casing.

Nested frames, duplicate frame parameters or dictionary keys, indirect component types or dictionaries, unrecognized sibling operations, and unrecognized entry shapes suppress analysis for the whole frame. A nonconstant key also suppresses the whole frame. The analyzer does not guess from partial dictionary contents.

### Runtime assignment rules

Identity conversions, implicit reference conversions, boxing, implemented interfaces, and exact-compatible nullable conversions are compatible. Null is compatible with every tested parameter kind because Blazor assigns null or the value type's default value. Numeric and user-defined conversions are not runtime assignment conversions, even when C# marks them implicit.

Explicit-only reference and unboxing conversions remain unknown because the runtime object may have the target type. `object`, `dynamic`, interfaces, type parameters, error types, and other subtype-dependent cases do not produce warnings. A nullable source with an incompatible non-null branch also remains unknown because its null branch succeeds. Value types, sealed reference types, and unrelated classes can produce warnings when their possible runtime types cannot satisfy the target.

### Razor locations and fixes

Generated-code analysis is enabled. Razor `#line` directives map the diagnostic to the offending value expression in the original `.razor` file. No code fix is offered because changing the value, target parameter type, or component selection depends on application intent.

A Razor fixture built with the analyzer on `net8.0` and `net10.0`. Each target reported one `NEB2006` at the `MarkupString` value. A compatible `string` entry using `nameof` remained silent.
