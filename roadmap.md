# CSteroid.Nebula roadmap

**Status:** M0, M1, M2, M3, and M5 are complete. M2R remains paused after the browser gate rejected the current adaptive-rendering design. M4 is paused after NEB2002. M6 is active, starting with explicit performance, allocation, asset-size, and publish-size baselines.

## 1. Recommended road

Build CSteroid.Nebula as one Razor Class Library package with a consumer-side incremental generator. Components own behavior, accessibility, state, and canonical markup. A selected, source-generated style profile owns framework-specific classes, class-merge behavior, and the Nebula stylesheet path. Application-scoped dependency injection owns the immutable profile.

Deliver the idea in this order:

1. Prove a small vertical slice in a real packed application.
2. Stabilize the component, override, and adapter contracts.
3. Add stylesheet-driven generation and parameterless registration with fluent compatibility validation.
4. Keep normal components as the rendering default. Retain the static and inline renderer experiments, but do not add transparent Razor rewriting without new end-to-end evidence.
5. Verify host files and framework versions with actionable diagnostics.
6. Add targeted Blazor reliability analyzers and safe code fixes.
7. Expand components only after every launch adapter passes the rendering, behavior, and browser gates.
8. Harden browser, accessibility, performance, trimming, and release support.

The important scope decision is to support a **tested adapter catalog**, not literally any CSS framework. The built-in framework adapters are Bootstrap 5, Tailwind 4, and Bulma 1. Plain is the custom-CSS path. Add other frameworks or majors only through the same contract and verification matrix.

### Launch boundaries

| Area | v1 decision |
|---|---|
| Runtime | `net8.0` and `net10.0`, matching the existing Blazor adapter; execute tests against both. Add `net11.0` only with equivalent verification. |
| Adapters | Bootstrap 5, Tailwind 4, Bulma 1, and Plain for custom CSS. Tailwind 3 is a separate compatibility decision, not an alias. |
| Initial components | Button and Disclosure to prove the architecture; then TextInput and Modal. Expand in small batches afterward. |
| Markup | Canonical semantic DOM with stable part/state hooks. Adapters change presentation, not behavior or DOM structure. |
| Behavior | C# and minimal isolated JavaScript for browser-owned concerns. Never use framework JavaScript to mutate Blazor-owned DOM. |
| Registration | One `AddNebula()` per executable host registers the generated adapter. The fluent overload remains for compatibility and validates its declaration. No static profile registry or module initializer. |
| Styles | One generic `NebulaStyles` head integration and exactly one selected Nebula adapter asset. |
| Reflection | None in Nebula-owned discovery, registration, or class resolution. Blazor's own parameter/injection machinery remains framework-owned. |
| Large components | DataGrid and virtualization require a separate performance design and are post-v1. |

## 2. Consumer contract

### Declare the framework and verify its stylesheet

Install one package:

```bash
dotnet add package CSteroid.Nebula
```

Register the generated adapter in each executable host. Server and `.Client` programs each make the same registration in an Auto solution:

```csharp
using CSteroid.Nebula;

builder.Services.AddNebula();
```

Host evidence or explicit MSBuild properties select the adapter. Plain supplies semantic hooks for custom CSS. The CSS family is fixed for the application; runtime switching between frameworks is not supported. The fluent `AddNebula(options => ...)` overload remains for compatibility and validates `UseTailwind()`, `UseBootstrap()`, `UseBulma()`, or `UsePlain()` against the generated profile.

The application still includes its framework stylesheet. For example, a Tailwind application can link its compiled CSS in `App.razor`:

```razor
<link rel="stylesheet" href="css/app.css" />
```

The linked source CSS and package metadata provide evidence:

```css
@import "tailwindcss";
```

The generator scans `App.razor` and other explicitly registered host/CSS/package files as raw `AdditionalFiles`. It does not evaluate Razor. It verifies that the stylesheet required by the declared adapter is present and determines which supported framework major/version to emit. A declared Tailwind, Bootstrap, or Bulma adapter whose required stylesheet cannot be found is a build error by default, not a Plain fallback.

The generator does **not** execute or interpret an options lambda to select the adapter. Stylesheet evidence or an MSBuild override selects the generated profile, and `AddNebula()` registers it. The compatibility overload executes the options delegate once at startup, applies unrelated Nebula options, and verifies that its family matches the generated profile. A direct mismatch is also an analyzer error; unsupported dynamic configuration fails during registration.

### Build-time overrides and asset integration

For ambiguous markup, mixed-framework migrations, bundled assets, and Auto's separate compilations, provide deterministic build-time values in the project or `Directory.Build.props`:

```xml
<PropertyGroup>
  <NebulaCssFramework>Tailwind</NebulaCssFramework>
  <NebulaCssFrameworkVersion>4</NebulaCssFrameworkVersion>
  <NebulaCssStylesheet>wwwroot/css/app.css</NebulaCssStylesheet>
</PropertyGroup>
```

`NebulaCssFrameworkVersion` can be omitted when the version is unambiguous. `NebulaCssStylesheet` is needed only when normal host-file discovery cannot locate the real source/asset. Explicit configuration is required for Blazor Auto Server + `.Client` solutions in v1. Strict stylesheet validation remains the default; any advanced validation escape hatch must produce a diagnostic rather than silently disabling the check.

Add `@using CSteroid.Nebula` to `_Imports.razor` and add one `<NebulaStyles />` through the hosting model's supported head/`HeadOutlet` integration. Place Nebula's supplementary stylesheet after the application's framework stylesheet and before ordinary application overrides. Keep the existing framework stylesheet; Nebula does not replace it or emit a second full framework bundle.

The exact head placement must be proven and documented for Blazor Web App, standalone WebAssembly, and any older `_Host.cshtml` shape before that shape is advertised.

### Automatic detection and version selection

In a supported single-host setup, the MSBuild properties can be omitted. The generator reads bounded evidence from host markup, linked CSS, and package manifests, then emits the selected family/major's profile. A compatibility fluent declaration is checked against that result.

Detection never evaluates Razor, reads another generator's output, fetches a CDN, runs package scripts, or scans sibling projects. Without explicit MSBuild configuration, ambiguity produces Plain plus a diagnostic. Once an adapter has been explicitly configured, missing or conflicting required assets are errors rather than silently selecting another framework.

### Component usage

```razor
<NebulaButton Variant="NebulaVariant.Primary" Disabled="@_saving" OnClick="SaveAsync">
    Save changes
</NebulaButton>
```

Per-instance classes, CSS variables, named part classes, and typed content templates provide customization without changing behavior:

```razor
<NebulaDisclosure @bind-Open="_open"
                  Class="shipping"
                  TriggerClass="shipping__trigger"
                  Style="--nebula-radius: .5rem">
    <TriggerContent>Shipping and returns</TriggerContent>
    <ContentTemplate Context="panel">
        <article class="shipping-copy">
            <p>Free returns within 30 days.</p>
            <button type="button" @onclick="panel.CloseAsync">Close</button>
        </article>
    </ContentTemplate>
</NebulaDisclosure>
```

Selecting Plain preserves the same behavior and semantic hooks without a presentational framework adapter. Templates customize content inside the canonical trigger/region structure; they are not arbitrary DOM-replacement hooks.

### Setup reality

A source generator can add C# but cannot rewrite the compiled RCL or insert markup into `App.razor`; scanning `App.razor` is the intended design. `AddNebula()` registers the selected family and `NebulaStyles` emits Nebula's supplementary asset. The generator reads the host files and generates matching classes/versioned profile data; it never needs to modify the host file.

## 3. Architecture

### Data and control flow

```text
MSBuild properties + bounded AdditionalFiles
                    |
                    v
       Nebula incremental generator
       - explicit selection first
       - tolerant evidence detection
       - diagnostics and Plain fallback
                    |
                    v
       GeneratedNebulaProfile + AddNebula
       only in each executable host
                    |
                    v
       application-root DI singleton
             /                  \
            v                    v
   Nebula components         NebulaStyles
   - semantic class keys     - selected adapter href
   - cached final classes    - verified head/asset handling
   - C# behavior and ARIA
            |
            v
   canonical semantic DOM + one Nebula adapter CSS asset
```

### Module map

| Location | Responsibility |
|---|---|
| `src/CSteroid/CSteroid.Nebula` | `net8.0`/`net10.0` Razor SDK RCL: public components/contracts, profile injection, class caches, `NebulaStyles`, and precompiled static assets. |
| `src/CSteroid/CSteroid.Nebula.Generator` | Non-packable `netstandard2.0` incremental generator/analyzer: configuration, detection, diagnostics, selected-profile emission, and registration emission. |
| `src/CSteroid/CSteroid.Nebula.CodeFixes` | Non-packable `netstandard2.0` C# code-fix assembly for fluent configuration mismatches and a small set of provably safe Blazor code corrections. Razor file edits require separate tooling. |
| `src/CSteroid/CSteroid.Nebula.Generator.Tests` | Roslyn driver/analyzer/code-fix tests for source, diagnostics, detection, fixes, determinism, and incrementality, with Nebula-specific `AdditionalText` and analyzer-config inputs. |
| `src/CSteroid/CSteroid.Nebula.Tests` | Multi-TFM bUnit behavior and adapter contract tests. Test-only handwritten profiles may be registered directly; this is not a second public setup path. |
| `src/CSteroid/CSteroid.Nebula.RenderBenchmarks` | Separate non-packable BenchmarkDotNet host for renderer CPU and allocation measurements. |
| `src/CSteroid/CSteroid.Nebula.BrowserBenchmarks` | Separate non-packable Server and WebAssembly host with external Playwright timing, tracing, DOM parity, and payload checks. |
| `examples/Nebula` | Real Server, standalone WASM, Auto Server + `.Client`, gallery, and packed-package consumer fixtures, included in `Examples.slnx`. |

Add the projects to the existing `src/CSteroid/CSteroid.slnx` so current build, test, and release automation includes them. Follow the `CSteroid.Medium` packaging precedent: the generator and code-fix projects are non-packable, and the normal Nebula RCL package explicitly places their DLLs and required analyzer dependencies under `analyzers/dotnet/cs`. Do not reference `CSteroid.Core` or `CSteroid.Generator.Shared`; their model-generation dependencies and packing rules do not belong to Nebula.

### Contract sketch

The public API exposes semantic component contracts, not concrete Bootstrap, Tailwind, or Bulma adapter types. Bodies below are intentionally unimplemented sketches.

```csharp
public enum NebulaFramework { Plain, Tailwind, Bootstrap, Bulma }

public sealed class NebulaOptions
{
    public NebulaCssOptions Css { get; } = new();
}

public sealed class NebulaCssOptions
{
    public NebulaFramework? Framework { get; private set; }
    internal void Use(NebulaFramework framework) => throw new NotImplementedException();
}

public static class NebulaCssOptionsExtensions
{
    public static NebulaCssOptions UsePlain(this NebulaCssOptions css)
        => throw new NotImplementedException();

    public static NebulaCssOptions UseTailwind(this NebulaCssOptions css)
        => throw new NotImplementedException();

    public static NebulaCssOptions UseBootstrap(this NebulaCssOptions css)
        => throw new NotImplementedException();

    public static NebulaCssOptions UseBulma(this NebulaCssOptions css)
        => throw new NotImplementedException();
}

public enum NebulaVariant { None, Primary, Secondary, Success, Danger, Warning, Info }
public enum NebulaSize { Default, Small, Large }

[Flags]
public enum NebulaState
{
    None = 0, Disabled = 1, Busy = 2, Expanded = 4,
    Selected = 8, Invalid = 16
}

public enum NebulaComponent { Button, Disclosure, TextInput, Modal }
public enum NebulaPart { Root, Label, Trigger, Content, Backdrop, Dialog }

public readonly record struct NebulaClassKey(
    NebulaComponent Component,
    NebulaPart Part,
    NebulaVariant Variant,
    NebulaSize Size,
    NebulaState State);

public interface INebulaProfile
{
    NebulaFramework Framework { get; }
    string StylesheetPath { get; }
    string ResolveClass(in NebulaClassKey key, string? customClass);
}

public abstract class NebulaStyledComponent : ComponentBase
{
    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Style { get; set; }
    [Inject] protected INebulaProfile Profile { get; set; } = default!;
}

public sealed partial class NebulaButton : NebulaStyledComponent
{
    [Parameter] public NebulaVariant Variant { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
}

public sealed partial class NebulaDisclosure : NebulaStyledComponent
{
    [Parameter] public bool Open { get; set; }
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    [Parameter] public string? TriggerClass { get; set; }
    [Parameter] public RenderFragment? TriggerContent { get; set; }
    [Parameter] public RenderFragment<NebulaDisclosureContext>? ContentTemplate { get; set; }
}

public sealed class NebulaDisclosureContext
{
    public bool IsOpen => throw new NotImplementedException();
    public Task CloseAsync() => throw new NotImplementedException();
}

public sealed partial class NebulaStyles : ComponentBase { }
```

The consumer compilation receives internal types shaped like these:

```csharp
internal sealed class GeneratedNebulaProfile : INebulaProfile
{
    public NebulaFramework Framework => throw new NotImplementedException();
    public string StylesheetPath => throw new NotImplementedException();

    public string ResolveClass(in NebulaClassKey key, string? customClass)
        => throw new NotImplementedException(); // Literal switches and selected merge policy.
}

internal static class NebulaServiceCollectionExtensions
{
    public static IServiceCollection AddNebula(
        this IServiceCollection services)
        => throw new NotImplementedException(); // Register the generated instance.

    public static IServiceCollection AddNebula(
        this IServiceCollection services,
        Action<NebulaOptions> configure)
        => throw new NotImplementedException(); // Compatibility validation, then the same registration guard.
}

internal struct NebulaClassCache
{
    public string Resolve(
        INebulaProfile profile,
        in NebulaClassKey key,
        string? customClass)
        => throw new NotImplementedException();
}
```

The generated registration extension is emitted into the consumer assembly under the `CSteroid.Nebula` namespace, so the quickstart's `using CSteroid.Nebula` resolves it; the generated profile itself remains internal.

The generated `AddNebula()` constructs the generated profile directly and registers it as a singleton. The compatibility overload invokes the options delegate once and verifies that the declared CSS family matches `profile.Framework` before using the same registration guard. Neither overload selects source-generator output or switches adapters at runtime. Registration must not use `TryAdd`, which would let an earlier registration silently defeat build-time selection. Repeating the generated registration leaves the existing registration intact; unsupported manual profile registrations must not silently change the selected adapter. Registration happens once at startup, not during rendering.

The application root provider owns the profile: one immutable instance shared by Server circuits, or one per WASM application/test provider. Separate applications can therefore use different adapters in one process without global conflicts. Components receive the profile through ordinary Blazor injection and cache final class strings per semantic key/custom-class pair.

### Adapter catalog: one source of truth

Maintain one internal semantic-request catalog. Each row contains a semantic key and every launch adapter's complete class string. Adapter metadata records:

- framework family, major, and tested minor range;
- stylesheet path and asset-content mode;
- class-merge policy and merge dependency;
- browser floor and allowed CSS features;
- detection markers and known limitations.

The catalog drives generated switch tables, Tailwind CSS builds, support documentation, and completeness tests. Core semantic IDs are checked against it; missing, extra, or duplicate rules fail the build. Generated files use `// <auto-generated />`, generated-code metadata, `global::` qualification, ordinal ordering, stable hint names, and no timestamps or absolute consumer paths.

Bootstrap, Bulma, Tailwind, and similar class vocabularies fit this adapter model directly. “Material Design” requires a concrete implementation decision: a Nebula-owned Material theme can be a class/CSS adapter, while MDC-style or Material Web components can require different markup and behavior. Do not advertise Material support as a class-only adapter until that contract is proven.

Only the selected adapter's class table is emitted into each executable host. Auto duplicates that small table in Server and `.Client` binaries, but there is no runtime catalog containing every adapter. Concrete generated adapter types are internal to the host, so Nebula does not acquire a permanent public `Bootstrap5Profile`/`Tailwind4Profile` ABI.

### Why generate style profiles instead of Razor components

The base components are the blank/behavioral tier: canonical markup, state, keyboard/focus behavior, ARIA, semantic hooks, and custom-CSS support. Tailwind, Bootstrap, and future adapters supply the presentation. Selecting Tailwind therefore regenerates the **versioned class profile consumed by those components**, not their behavior or markup.

A consumer-side Roslyn generator cannot rewrite components already compiled into the RCL. Generating new component classes and expecting consumer `.razor` files to consume them also crosses Razor/Roslyn generator ordering and has proven tooling failure modes. Emitting plain profile C# avoids that boundary and produces the same literal Tailwind/Bootstrap class strings without duplicating every component per framework/version.

There is no Nebula-owned runtime “on the fly” generation or reflection. Generation happens during compilation. The first parameter change resolves literal switch arms and caches final strings; unchanged renders reuse the cached result. Blazor's renderer, DOM diffing, JavaScript interop, and WebAssembly runtime are expected to dominate whole-application performance; M0 must verify that profile resolution is immaterial before the component catalog grows.

“Rust UI for Web” performance is therefore treated as a measurement target, not a claim. Compare whole-renderer CPU, allocations, DOM updates, input latency, and payload against handwritten Blazor components. If a spike proves that profile resolution is still material, investigate a **pre-Razor MSBuild generation task** as a separate architecture; do not assume a normal Roslyn generator can regenerate Razor components reliably.

### Adaptive rendering remains paused

The metadata spike generates a normal component, an inline renderer, and a cached-static renderer from one component declaration. The declaration owns parameters, defaults, canonical markup, supported adapters, and eligibility. The proposed consumer contract keeps ordinary tags such as `<NebulaButton>`, with build tooling selecting the renderer for each usage. That call-site integration has not been implemented.

| Usage | Renderer | Required conditions |
|---|---|---|
| Fixed content | Cached static | No events, child content, references, or state. All render-affecting values are constant for the cache lifetime. |
| Changing content | Inline | The template is stateless and all parameters can pass directly to the helper. |
| Interactive or stateful | Normal component | Events, lifecycle, disposal, references, cascading state, injection, or other component behavior are present. |

The selected CSS adapter changes class values, not the renderer decision. Every path uses the same semantic markup contract. Parity tests cover escaping, null attributes, boolean attributes, attribute order, content, and event behavior.

The first implementation uses compile-time constant values for the static path. Runtime markup caches need separate cold-render, invalidation, and retained-memory evidence before they become part of automatic selection. Static content must not rebuild unchanged HTML on every render.

A normal Roslyn source generator cannot rewrite Razor's generated component calls. Transparent selection therefore needs a pre-Razor transformation or another verified compiler integration. The spike must preserve breakpoints, error locations, Hot Reload, nested content, and the normal-component fallback. Explicit helper calls are benchmark scaffolding, not the final developer experience.

Nebula does not optimize third-party component libraries. MudBlazor and other libraries appear only as external baselines for feature coverage and performance.

The browser gate on 2026-12-02 did not meet either timing threshold. Do not integrate the Razor transformer or expand adaptive rendering until a new measurement shows that the whole-page benefit can clear the M2R gate.

### Stylesheet ownership

`NebulaStyles` emits exactly one selected Nebula asset:

| Adapter | Nebula asset contents | Existing application framework stylesheet |
|---|---|---|
| Plain | Semantic/base styling for the canonical markup | No framework required. |
| Bootstrap 5 | Structural and supplemental Nebula rules; component classes resolve to Bootstrap vocabulary | Required for Bootstrap's own rules and retained unchanged. No Bootstrap JavaScript is required by Nebula. |
| Tailwind 4 | Base rules plus the precompiled utility subset used by Nebula | Retained for the application. Nebula does not rely on its scanner seeing generated `obj` files. |
| Bulma 1 | Structural and supplemental Nebula rules; component classes resolve to Bulma vocabulary | Required for Bulma's own rules and retained unchanged. No Bulma JavaScript is required by Nebula. |

The browser downloads only the selected Nebula adapter asset. Unselected CSS files still exist in the NuGet/package publish output; static assets are not “trimmed.” .NET 10 fingerprinting uses the verified `Assets` mechanism where supported; .NET 8 uses the normal `_content/CSteroid.Nebula/...` static-web-asset path.

Precompiled Tailwind CSS is the reliable default because Tailwind ignores gitignored files by default, which includes normal `obj`/dependency paths unless explicitly registered with `@source`. It also means Nebula's standalone Tailwind theme is not the consumer's complete custom theme and some utilities may be duplicated. An opt-in consumer-build integration using a packaged manifest and explicit `@source` is a post-v1 feature.

### Detection and diagnostics

Detection precedence is:

1. Valid explicit `NebulaCssFramework` and `NebulaCssFrameworkVersion` values.
2. Corroborated evidence from CSS banners, `package.json`, `libman.json`, and versioned host/CDN references.
3. Weaker known filenames or directives only when they identify a supported family and major without guessing.
4. Plain with a diagnostic when evidence is absent, conflicting, or unsupported.

Scan only registered host files such as `App.razor`, `wwwroot/index.html`, supported host/layout files, linked CSS entry points, and package manifests. Bound file sizes and parsing work, normalize and deduplicate paths, ignore comments where practical, and sort evidence ordinally. Never scan all of `wwwroot` indiscriminately or read outside the project.

| ID | Severity | Condition | Result |
|---|---|---|---|
| `NEB001` | Info | No framework evidence and no explicit selection | Select Plain and explain how to configure an adapter. |
| `NEB002` | Warning | Conflicting framework evidence | Select Plain; list evidence and require explicit selection for framework styling. |
| `NEB003` | Warning | Unsupported or insufficient version evidence | Select Plain; list supported adapters or request an explicit major. |
| `NEB004` | Error | Invalid explicit family/version, unsupported explicit adapter, or a required stylesheet for an explicitly selected adapter cannot be verified | Fail the build rather than silently replacing the requested adapter. |
| `NEB005` | Warning | Explicit minor/version differs from detected evidence while the required framework family is present | Explicit selection wins; show the mismatch and evidence. |
| `NEB006` | Warning | Executable/host shape lacks reliable detection evidence, especially Auto `.Client` | Require shared explicit configuration; never claim server detection configured the client. |
| `NEB007` | Warning | Missing fluent registration/head integration when this can be checked reliably | Point to the host-specific setup. Do not promise a Razor code fix. |
| `NEB008` | Error | Fluent declaration conflicts with the generated family, or a declared adapter's required stylesheet/version evidence is missing or unsupported | Show the declared and detected values and fail before runtime. |

Auto-discovery may fall back to Plain as shown above. Once the fluent API or MSBuild explicitly declares an adapter, `NEB004`/`NEB008` take precedence: missing required assets, conflicting framework identity, and unsupported versions fail the build instead of silently using Plain. Duplicate generator/analyzer reports for the same root cause must be deduplicated.

An explicit family without a version may use corroborating version evidence. Plain is the only explicit family that never needs a version. Full semantic versions may appear in evidence and diagnostics, but adapter selection is by tested family/major and supported minor range.

Only verified executable Web/BlazorWebAssembly hosts generate a profile and registration. Shared libraries generate neither. Auto Server and `.Client` each generate from identical shared explicit properties in v1. A cross-project MSBuild consistency check is allowed only for a proven direct `ProjectReference` shape; do not search `../*.Server` or other heuristic directories.

### Blazor reliability analyzers and code fixes

First inventory the analyzers already shipped by the supported .NET/Razor SDKs and enable them in the test matrix. Nebula should fill gaps rather than duplicate Microsoft diagnostics. Static analysis can identify selected high-risk patterns, but it cannot prove that an application has no render loops or races.

| Proposed ID | Diagnostic | Default | Code-fix policy |
|---|---|---|---|
| `NEB2001` | Unconditional `StateHasChanged`/equivalent re-entry from `OnAfterRender` or `OnAfterRenderAsync`, with a plausible render cycle | Warning | Offer a `firstRender` guard only for a narrowly recognized one-time initialization pattern. Never auto-fix a general render loop. |
| `NEB2002` | `async void` component helper/lifecycle code where Blazor cannot observe completion and exceptions reliably | Warning | Change to `async Task` only when the method signature and all callers permit it; verify the fix in analyzer tests. |
| `NEB2003` | Discarded/fire-and-forget tasks started from component lifecycle methods | Warning | No general automatic fix. Explain awaiting, owned background work, cancellation, and exception observation. |
| `NEB2004` | Overlapping async work or completion after disposal with a credible stale-update path | Warning | No general automatic fix. Show cancellation/generation-token and disposal patterns; Nebula's own components implement and test those patterns. |
| `NEB2005` | JavaScript interop or undisposed JS module usage with a lifecycle/prerender hazard not already covered by the SDK | Warning | Fix only a proven one-time initialization/disposal shape; otherwise provide guidance. |

For direct C# fluent calls, a separate configuration code fix can change `UseTailwind()` to the detected supported family when that is unambiguous. Every fix needs negative tests so it does not rewrite conditional or indirect user logic.

A normal C# Roslyn `CodeFixProvider` should not be presented as a reliable editor for `App.razor`/`AdditionalFiles`. Missing-stylesheet diagnostics include file/line evidence and the required snippet. A `dotnet nebula fix` command or dedicated Razor tooling can add safe markup/MSBuild fixes later, with backups/diffs and real Razor fixture tests.

Development-only instrumentation in Nebula's component base can optionally count Nebula component renders and outstanding async operations to surface likely loops/races. It must be opt-in, allocation-bounded, disabled in production, and clear that it is not application-wide renderer instrumentation. Runtime thresholds produce diagnostic telemetry, not automatic “fixes.”

### Override model

Use five sanctioned seams, from smallest to largest:

1. **Instance:** root `Class`/`Style` and named part-class parameters.
2. **HTML attributes:** unmatched attributes such as `data-*` and `title` on the canonical root. Nebula-owned attributes retain precedence, and inputs target the wrapper root rather than the native input.
3. **Theme:** CSS custom properties and stable `data-nebula-part`/`data-nebula-state` hooks for ordinary custom CSS.
4. **Content structure:** typed `RenderFragment` templates where a component's behavior contract supports them.
5. **Headless composition:** Plain plus the same semantic behavior/ARIA contract for consumer-owned visual styling.

The profile owns class merging. For Tailwind, conflicts such as `px-3` versus `px-8` use `TailwindMerge.NET` only when `customClass` is nonempty; class order in the HTML attribute is not an override mechanism. `TailwindMerge.NET` 1.5.0 currently targets .NET 8+ and supports Tailwind 4 through 4.3. Its API fit, license, thread safety, arbitrary-value behavior, trimming, and allocation cost are M1 gates.

Bootstrap, Bulma, and Plain append custom classes and use documented cascade/load-order semantics. Compatibility adapters must not rely on `@layer`, `:where()`, or another feature when their declared browser floor does not support it. Ordinary custom CSS must have a predictable order relative to Nebula's asset.

Do not add assembly-attribute style overrides, runtime `Type`-based component replacement, `DynamicComponent`, or a hand-written Tailwind prefix parser in v1.

### Performance and reflection policy

- Return complete literal class strings from generated switches; do not start with dictionaries, runtime CSS construction, or interpolated utility names.
- Cache final class strings and recompute only when a semantic key or custom class changes. Unchanged renders do no class lookup or merge.
- Resolve no services and perform no framework detection during rendering. DI supplies the immutable profile at component creation.
- Use primitive parameters where practical and restrict `CaptureUnmatchedValues` on repeated components.
- Measure composite `ShouldRender` optimizations before keeping them. Template parameters and large render trees receive realistic renderer benchmarks, not only microbenchmarks.
- Do not implement manual/generated `SetParametersAsync`, `stackalloc` mergers, interceptors, or custom IL before end-to-end measurements justify them.
- Register a constructed profile instance and use no assembly scanning, runtime attribute reading, `Activator`, or reflection-based adapter discovery.
- Run correctness checks before benchmarks and record runtime, workload, allocation, CSS-byte, and publish-size baselines. Do not turn a microbenchmark into a universal speed claim.

### Browser compatibility policy

Browser support is per adapter and is limited by both Blazor and the selected framework. Nebula must not silently raise an adapter's floor with its own CSS or JavaScript.

| Adapter | Policy |
|---|---|
| Plain/Bootstrap 5/Bulma 1 | Publish the tested browser matrix and avoid CSS features above it. Test current Chromium, Firefox, WebKit, and the documented ESR/compatibility targets. |
| Tailwind 4 | Official core floor: Chrome 111, Safari 16.4, and Firefox 128. Use progressive enhancement only with tested fallbacks. |
| Tailwind 3 | Not in v1. Older-browser aspirations do not justify shipping an unverified adapter. |

No Internet Explorer support and no runtime user-agent sniffing. Use `@supports` only where its absence does not break the component's baseline behavior. Blazor's own documentation currently supports current Chrome, Edge, Firefox, and Safari; broader claims require explicit fixtures and a support policy.

### Web-components and Fluent UI decision

| Approach | Fit for interchangeable Tailwind/Bootstrap classes | Performance and rendering implications | Decision |
|---|---|---|---|
| Native Blazor headless components + generated profiles | Global framework styles apply directly to canonical markup. | No custom-element JavaScript boundary; normal Blazor SSR/interactivity; cached class resolution. | Use for v1. |
| Fluent UI/Material-style web components | Shadow DOM shields internal markup from global framework selectors. Theming normally uses exposed tokens and `::part`, not arbitrary adapter classes. | Requires custom-element JavaScript and Blazor event/interop wrappers; SSR and hydration need separate proof. Injecting framework CSS into each shadow root adds delivery and duplication costs. | Good for an encapsulated design system, not this class-adapter goal. |
| Light-DOM custom elements | Global CSS can apply, but styling/behavior ownership still moves into JavaScript. | SSR, hydration, and generated-markup integration require another architecture. | Revisit only if reuse outside Blazor becomes a requirement. |

Using Blazor wrappers around Fluent UI web components does not remove the underlying custom-element/Shadow DOM boundary. Web components are a valid alternative when design-token theming and cross-framework reuse matter more than dropping Tailwind/Bootstrap classes onto component internals. They are not a performance shortcut by default.

## 4. Delivery milestones

### M0 — Disposable architecture spike

**Goal:** prove the risky integration before building a catalog.

- Scaffold the RCL and solution/sample boundaries without changing existing model-generator packages.
- Implement Button and Disclosure with handwritten Plain, Bootstrap 5, and Tailwind 4 profiles behind the intended `INebulaProfile` contract.
- Use one application-scoped registration and `NebulaStyles`; do not introduce a static registry as a shortcut.
- Build the three adapter assets, including a real precompiled Tailwind subset.
- Pack a local NuGet and consume it in a real Blazor Web App; add standalone WASM if the same head strategy is expected to cover it.
- Exercise custom CSS, named parts, templates, keyboard/focus behavior, and computed styles in Chromium, Firefox, and WebKit.
- Compare cached profile resolution with handwritten literal-class components using whole-renderer CPU, allocations, DOM updates, input latency, and payload—not only a class-lookup microbenchmark.

**Exit gate:** all three adapters style the same canonical DOM without framework JavaScript; the selected Nebula asset loads; overrides have defined behavior; independent application providers can use different profiles; and package inspection shows only intended runtime/assets. If canonical markup or head integration fails, redesign now rather than adding adapter-specific branches.

### M1 — Component, override, and adapter contracts

**Goal:** make the smallest useful core reliable with handwritten profiles and explicit test registration.

- Stabilize semantic keys, profile contract, canonical part/state hooks, caches, and adapter catalog schema.
- Add completeness/duplicate-rule tests and deterministic CSS generation from the same catalog.
- Add TextInput and Modal; isolate only browser-owned focus/positioning JavaScript.
- Add root/named-part classes, arbitrary root HTML attributes, tokens, typed templates, Plain composition, and framework-specific merge behavior.
- Validate `TailwindMerge.NET` and pin its version deliberately; add the runtime package dependency only after the gates pass.
- Run bUnit behavior tests on net8 and net10, including disposal, controlled async work, parameter changes, and consumer component-test patterns.
- Add real-browser keyboard, focus, computed-style, and initial accessibility checks.

**Exit gate:** Button, Disclosure, TextInput, and Modal pass behavior and override tests for every launch adapter; unchanged renders perform no merge; no framework JavaScript or Nebula-owned reflection exists; and every adapter/key/asset pair is covered by contract tests.

### M2 — Explicit build selection and fluent registration

**Goal:** replace handwritten application profiles with selected generated profiles before implementing detection.

- Add the non-packable `netstandard2.0` incremental generator with `CompilerVisibleProperty` support for explicit family/version selection and verified host metadata.
- Emit only the selected class tables, merge policy, asset path, and fluent `AddNebula(...)` into executable hosts.
- Execute the fluent options once at startup and validate the resulting declared family against `GeneratedNebulaProfile.Framework`; diagnose missing/conflicting declarations where analyzable and fail registration when no final family matches.
- Add the minimal `buildTransitive` props/targets and explicit generator/code-fix payloads to the RCL package.
- Test duplicate registration, pre-existing registration conflicts, fluent/generated mismatch, host-only generation, deterministic output, and unrelated-edit incrementality.
- Add project-reference and clean packed-NuGet consumers for Server, standalone WASM, Auto Server + `.Client`, and an executable consuming Nebula through a shared RCL.
- Prove identical explicit selection in Auto and add the direct-reference consistency check only if it can be implemented reliably.

**Exit gate:** changing the properties changes generated source and real browser styling after rebuild; fluent registration validates the same family; class libraries emit no profile/registration; clean restore/build has no accidental CSteroid model-generator dependency; and Server/`.Client` cannot silently select different adapters in the supported Auto fixture.

### M2R. Adaptive component rendering, paused

**Goal:** keep ordinary Nebula Razor tags and select the fastest correct renderer at build time.

**Decision:** the 2026-12-02 browser gate rejected the current design. Keep the generator and benchmark code as experimental evidence. Do not wire the Razor transformer into consumer builds.

- Extend the component metadata with parameters, defaults, canonical markup, and rendering eligibility. Keep adapter class values in the existing catalog.
- Generate normal components into the Nebula assembly. Generate inline helpers and cached-static factories for consumers from the same declaration.
- Start with a fixed navigation link and a badge. Keep the event-driven button on the normal-component or inline path according to its parameters.
- Verify exact DOM parity across Plain, Bootstrap 5, Tailwind 4, and Bulma 1. Test null values, escaping, changing values, event delivery, accessibility attributes, and fallback behavior.
- Prototype the Razor call-site transformation before building the full component catalog. Verify debugging, Hot Reload, diagnostics, nested content, and an escape hatch that restores normal components.
- Measure cold and warm renders in a real browser. Include DOM work, Server render-batch bytes, steady-state allocations, cache size, and publish size.
- Keep headless performance tests in `CSteroid.Nebula.RenderBenchmarks` and browser measurements in `CSteroid.Nebula.BrowserBenchmarks`. Use MudBlazor only as an external baseline and never generate or cache MudBlazor renderers.

**Exit gate:** consumers retain `<Nebula...>` syntax while eligible usages select static or inline rendering automatically; all DOM and behavior parity tests pass; static rendering beats the helper by at least 10 percent in the browser; helper rendering beats the normal component by at least 25 percent on the fixed grid; steady-state allocations do not increase; and the escape hatch restores equivalent behavior. If transparent tooling regresses debugging or Hot Reload, stop and redesign that integration before expanding the catalog.

#### Browser gate result

The fixed workload rendered 1,000 buttons with Release builds on .NET 10 and Chromium 159. Each case had one warmup and five alternating measured runs. Every run used a fresh browser context and fresh row data with prerendering disabled. All 50 measured runs completed with zero browser or HTTP errors. The four Nebula paths produced the same DOM after removing Blazor's component-boundary comments.

Initial grid-paint times below include application startup and use navigation start as time zero. Ranges cover the five measured runs.

| Host | Renderer | Median initial paint | Range |
|---|---|---:|---:|
| Server | Component | 112.3 ms | 104.4 to 120.5 ms |
| Server | Inline | 98.4 ms | 95.0 to 103.8 ms |
| Server | Helper | 97.7 ms | 97.5 to 100.1 ms |
| Server | Static | 96.2 ms | 94.6 to 96.9 ms |
| Server | MudBlazor | 133.5 ms | 123.1 to 136.7 ms |
| WebAssembly | Component | 807.0 ms | 780.8 to 819.5 ms |
| WebAssembly | Inline | 698.5 ms | 690.8 to 716.4 ms |
| WebAssembly | Helper | 709.4 ms | 690.0 to 724.6 ms |
| WebAssembly | Static | 694.7 ms | 686.9 to 711.7 ms |
| WebAssembly | MudBlazor | 930.2 ms | 909.9 to 961.6 ms |

Helper improved on Component by 13.0 percent on Server and 12.1 percent on WebAssembly. Both results are below the 25 percent gate. Static improved on Helper by 1.5 percent on Server and 2.1 percent on WebAssembly. Both results are below the 10 percent gate, and the WebAssembly ranges overlap.

These percentages use total navigation-to-grid-paint time, not isolated rendering time. Helper's absolute median savings were 14.6 ms on Server and 97.6 ms on WebAssembly. The timed path includes page and runtime loading, DOM updates, and two animation-frame waits. Server also includes circuit startup and loopback SignalR delivery. Shared overhead dilutes the renderer-only percentage. No isolated render-and-paint denominator was measured. Future .NET 11 or 12 reruns must retain the same timing boundaries and composition for comparability. The existing decision remains based on total time because that is the grid-paint latency a user experiences.

The `Component` baseline uses the Phase 2 API shape. Text passes through `Text`, with no `ChildContent` and no event handlers. Inlining therefore had to beat the improved component shape, making the gate conservative. The 13.0 and 12.1 percent results must not be cited against a `ChildContent` baseline.

Server WebSocket receive bytes fell from 444,258 for Component to 284,325 for Helper and 228,242 for Static. These counts include SignalR framing. The smaller payloads did not produce the required whole-page improvement. Unchanged re-render medians were 46.5 to 47.3 ms on Server and 29.6 to 31.1 ms on WebAssembly across the Nebula paths.

Separate diagnostic traces found about 17 to 21 ms of layout time per Nebula case. Static also spent 7.9 ms on Server and 6.3 ms on WebAssembly parsing markup frames, compared with at most 0.8 ms for the other Nebula paths. Fixed runtime startup and browser work bound the whole-page result. Trace event durations can overlap, so they explain the limiter but do not replace the untraced timing runs.

The browser run did not measure .NET allocations. No allocation-neutrality claim follows from this gate. The raw report, screenshots, and traces are under `artifacts/nebula-browser-gate/net10.0`.

#### Warm-update follow-up

The follow-up retained the Release, .NET 10, Chromium, fresh-context, one-warmup, five-alternating-run matrix. Each page measured an unchanged render, a text change to only Item 0, a `Disabled` flip on only Item 1, and a parent-only state change outside the grid. All 50 measured runs completed with zero browser or HTTP errors. The four Nebula paths produced the same canonical DOM initially and after every update. Median update-paint times are below.

| Host | Update | Component | Inline | Helper | Static |
|---|---|---:|---:|---:|---:|
| Server | One text changes | 47.1 ms | 47.2 ms | 47.0 ms | 47.3 ms |
| Server | One `Disabled` flips | 47.5 ms | 47.4 ms | 47.1 ms | 47.4 ms |
| Server | Parent state only | 47.1 ms | 47.3 ms | 46.9 ms | 47.6 ms |
| WebAssembly | One text changes | 30.7 ms | 30.2 ms | 30.5 ms | 30.8 ms |
| WebAssembly | One `Disabled` flips | 31.3 ms | 30.7 ms | 31.0 ms | 31.1 ms |
| WebAssembly | Parent state only | 30.4 ms | 30.4 ms | 30.4 ms | 30.4 ms |

All four ranges overlap in each targeted scenario. The largest median spread is 0.7 ms. These results do not support the prediction that components would lose cold rendering but win warm updates at user-visible timing. Server's Component path did send smaller median payloads than Inline and Helper for the text update, 404 bytes versus 424, and the `Disabled` update, 556 bytes versus 576. Static sent 602 and 599 bytes respectively. Every Nebula path sent 311 bytes for the parent-only update. Those payload differences did not produce a faster paint.

Warm timing starts at click capture and includes event delivery, rendering, DOM updates, and two animation-frame waits. It does not isolate C# render and diff time. A future claim that components win renderer work needs separate instrumentation for that work. The raw follow-up report is under `artifacts/nebula-browser-warm-gate/net10.0`.

**Next action:** proceed to M3. Do not build the virtualized tooltip workload as an adaptive-rendering gate. The first DataGrid design constraint is to avoid materializing 1,000 off-screen rows at all. Virtualization comes before cell-renderer specialization. DataGrid and virtualization remain a separate post-v1 performance track.

### M3 — Host detection and diagnostics

**Goal:** add the requested automation as a safe convenience over the working explicit path.

- Register bounded host/CSS/package evidence as `AdditionalFiles` without broad globs.
- Implement pure, tolerant, deterministic detectors for launch adapters and the diagnostic precedence table.
- Add source and diagnostic tests for CDN/local links, CSS directives/banners, package manifests, missing/conflicting evidence, unsupported versions, explicit overrides, and fluent/generated family mismatches.
- Escalate missing required stylesheets and unsupported versions to errors when the fluent API or MSBuild explicitly declares an adapter; retain Plain fallback only for undecided automatic discovery.
- Add the safe C# code fix that changes a direct fluent declaration to an unambiguous detected family, with negative tests for conditional/indirect configuration.
- Add tracked incremental-generator tests proving unrelated C# edits remain cached and relevant file changes invalidate detection.
- Verify clean and incremental real builds for each advertised single-host shape. Keep Auto explicit-only unless cross-project propagation is independently proven.
- Document Hot Reload limits and make a clean `dotnet build` authoritative after changing head links or framework configuration.

**Exit gate:** supported markers select the correct adapter/version on clean and incremental builds; a declared adapter with a missing required stylesheet fails clearly; fluent/generated mismatches have correct diagnostics and only safe fixes; undecided conflicts never guess; unsupported explicit config never falls back silently; generated output is deterministic; and no detector uses network, arbitrary file traversal, Razor generator output, or consumer-code execution.

**Completion evidence (2026-12-03):** 85 focused generator tests and 421 solution tests passed. The packed consumer matrix passed ten clean scenarios and four incremental builds across project references, NuGet consumers, Server, standalone WASM, explicit Auto, and shared-RCL hosts. Automatic Server and WASM fixtures switched Bootstrap 5 to Tailwind 4 and Tailwind 4 to Bootstrap 5 after bounded stylesheet and fluent changes. Unrelated C# edits preserved byte-identical generated output. Package inspection confirmed the detection props, analyzer payloads, static assets, and absence of CSteroid model-generator dependencies.

### M4 — Blazor reliability analyzers and safe fixes, paused

**Goal:** help developers diagnose framework edge cases without pretending static analysis can repair arbitrary state machines.

**Current progress (2026-12-06):** M4 is paused after NEB2002. The .NET 8 and .NET 10 SDK inventory and baseline fixtures found no built-in diagnostic for the sampled NEB2001/NEB2002 patterns. NEB2002 detects direct and indirect `async void` overrides of `OnInitialized`, `OnParametersSet`, and `OnAfterRender`, including Razor `@code` with mapped source locations. No code fix is offered because the safe lifecycle transformation is not mechanical. See `docs/nebula-reliability.md`.

- Inventory Microsoft/Razor SDK diagnostics across supported TFMs and suppress only demonstrated duplicates, with fixture evidence.
- Implement `NEB2001`–`NEB2005` incrementally, starting with the highest-confidence/lowest-false-positive rules.
- Add analyzer positive/negative tests for render re-entry, `async void`, discarded tasks, overlapping/stale async completions, disposal, and prerender/JS-interop hazards.
- Ship only code fixes proven to preserve behavior: direct fluent mismatch correction and narrowly safe `async Task` or one-time initialization transformations.
- Harden Nebula-owned asynchronous components with cancellation, stale-result suppression, and deterministic disposal tests.
- Prototype opt-in development telemetry for Nebula component render frequency/outstanding operations; measure its overhead and disable it completely in production.
- Specify a later `dotnet nebula fix`/Razor tooling boundary for markup fixes rather than implementing unsafe C# document workarounds.

**Exit gate:** analyzer fixtures demonstrate actionable diagnostics with acceptable false-positive rates; code-fix tests cover both applicable and rejected cases; controlled race/render-loop tests pass for Nebula components; production builds carry no telemetry overhead; and documentation states which loops/races remain outside static/runtime detection.

### M5 — Controlled component expansion

**Goal:** grow only within the proven architecture.

**Completion evidence (2026-12-08):** the launch catalog contains 17 components: Alert, Badge, Button, Card, Checkbox, Disclosure, Modal, NavigationLink, Progress, Radio, Select, Spinner, Switch, Tabs, TextArea, TextInput, and Tooltip. All components share canonical DOM across Plain, Bootstrap 5, and Tailwind 4. The generated catalog contains 271 entries per adapter and 813 entries overall. All 586 solution tests pass, including 130 Nebula component tests and 130 Nebula generator tests. The seven catalog tests pass. The browser suite passed 54 checks across all three adapters, including modal focus restoration, keyboard tabs, form reset, disabled controls, anchors, and gallery overflow. Initial Axe scans reported zero violations. The packed Server consumer passed ten scenarios, the standalone WASM consumer passed four scenarios, and `examples/Examples.slnx` builds successfully. The release package is 148,709 bytes. M6 owns the remaining visual-regression, manual overlay, performance/publish-budget, trimming/AOT, documentation, and public-API gates.

Add components in small batches—for example Alert, Card, Checkbox, Select, Tabs, and Tooltip. Every batch includes:

- all launch adapters or an explicit documented unsupported matrix entry;
- bUnit behavior and adapter completeness tests;
- keyboard/accessibility checks and minimal JavaScript ownership;
- custom-class, token, template, and Plain examples;
- real-browser computed-style and interaction smoke tests;
- allocation/render coverage appropriate to the component's expected scale.

**Exit gate:** no adapter-specific markup or framework JavaScript has leaked into the core; the public support matrix matches tested behavior; and each batch passes the same host/browser gates. If a component needs different DOM per framework, stop and reopen the architecture instead of adding conditional wrappers. DataGrid remains outside this phase.

### M6 — v1 hardening and release

**Goal:** turn working previews into a supportable package.

**Current progress (2026-12-08):**

- `docs/nebula-performance.md` records the .NET 10 renderer baseline and its measurement limits. Exact allocation and CSS budgets, a 160,000-byte package limit, and publish-delta limits are checked locally and in CI. The current package is 155,388 bytes. The full-catalog publish adds 815,867 source bytes and 249,109 Brotli bytes over an otherwise identical baseline.
- The packed, trimmed WebAssembly consumer passes Chromium runtime smoke. It verifies form binding, a button click, modal focus and Escape dismissal, the navigation link, Nebula JavaScript, and the generated stylesheet link in `HeadContent`. CI installs the isolated browser dependencies and runs this post-publish check.
- Packed .NET 10 `win-x64` Native AOT Minimal API consumers pass for Plain and Tailwind with zero trim or AOT warnings. They prove generated registration, DI, profile selection, class resolution, and Tailwind merging. They do not claim Blazor component rendering under Native AOT. CI runs the same profile checks on `linux-x64`.
- The packed-NuGet consumer matrix passes 12 clean scenarios and four incremental builds after adding explicit Bulma WASM and a detected Bootstrap-to-Bulma switch. The paused Razor transformer is internal, the packaged targets use their fixed analyzer path, and a reflection test locks the reviewed runtime type surface on `net8.0` and `net10.0`.
- Twelve reviewed .NET 10 Chromium visual baselines cover Plain, Bootstrap 5, Tailwind 4, and Bulma 1 at desktop, mobile, and open-modal states. Local comparison runs matched all twelve exactly. The browser gallery also passed all 12 framework/engine combinations on both .NET 8 and .NET 10. Bulma contributes 271 catalog entries, bringing the generated total to 1,084. The Windows visual CI job is configured but has not yet been verified on a hosted runner.
- Installation, detection, reliability, performance, support, and accessibility documentation is present. `docs/nebula-accessibility.md` contains the manual release checklist and records that screen-reader review is not signed off. Browser timing remains a reviewed controlled-machine baseline rather than a portable absolute CI threshold. Manual overlay and screen-reader sign-off plus hosted visual CI validation remain open.
- The hostable .NET 10 documentation gallery in `examples/Nebula/Nebula.Gallery` covers all 17 components with live examples, reflected parameter tables, and a circuit-scoped Plain/Bootstrap/Tailwind/Bulma selector. Its runtime switching is gallery-only; keyed previews resolve the selected immutable profile without changing the normal build-time registration contract. On 2026-12-09, the Release-published gallery passed Playwright verification across all 68 component/framework pages, live interactions, stylesheet isolation, circuit isolation, and mobile overflow. Catalog determinism and CSS freshness checks passed.

#### Detection-first registration

**Decision:** before v1, make automatic build-time selection the normal consumer path:

```csharp
builder.Services.AddNebula();
```

The detector remains the only CSS selector. The generated parameterless registration registers the selected profile through application-root DI; it does not inspect the browser DOM or choose an adapter at runtime. Keep application-scoped ownership, and do not introduce a static registry or module initializer.

Keep `NebulaCssFramework`, `NebulaCssFrameworkVersion`, and `NebulaCssStylesheet` as the strict explicit path for ambiguous evidence, bundled assets, intentional framework requirements, and Auto Server + `.Client` solutions. Explicit selections retain build-time validation rather than falling back to Plain.

The fluent family declaration remains a compatibility surface. Intentional selections belong in MSBuild rather than a required runtime declaration. Registration diagnostics, code fixes, generator tests, packed-host fixtures, and consumer documentation cover both the parameterless path and compatibility validation. `<NebulaStyles />` and the application's own framework stylesheet remain required; this change simplifies profile selection, not head integration.

- Establish BenchmarkDotNet and browser-render baselines, allocation budgets, CSS-byte budgets, and package/publish-size comparisons.
- Add trimmed WASM and supported Native AOT publish/runtime smoke tests; eliminate Nebula-owned warnings rather than adding suppression attributes blindly.
- Run the full Chromium/Firefox/WebKit matrix, visual regression galleries, automated accessibility checks, and manual overlay keyboard/screen-reader checks.
- Verify net8 and net10 runtime behavior and every advertised hosting/detection shape from a clean packed NuGet.
- Document installation, detection precedence/troubleshooting, asset ordering, override semantics, browser floors, accessibility, support lifecycle, and adapter update policy.
- Document every analyzer/code fix, its false-positive boundaries, available manual repairs, and the limits of development telemetry.
- Review the public API and remove temporary registration, configuration, or test hooks before v1.

**Exit gate:** all required CI layers pass; the package installs and renders correctly from a clean consumer; documented limitations match actual behavior; there are no Nebula-owned trim/AOT warnings; and measured regressions stay within agreed budgets.

## 5. Verification matrix

No single test layer is sufficient for this architecture.

| Layer | Evidence required |
|---|---|
| Adapter contracts | Complete semantic coverage, no duplicate/stale rules, deterministic catalog output, existing asset paths. |
| Generator-driver tests | Selection precedence, exact diagnostics, generated source, deterministic output, and incremental caching with `AdditionalText`/analyzer-config inputs. |
| Reliability analyzers/code fixes | Positive and negative component fixtures, SDK duplicate checks, rejected unsafe fixes, direct fluent correction tests, and explicit Razor-tooling boundaries. |
| Runtime reliability | Controlled render-loop/race fixtures, cancellation/stale-result/disposal tests, opt-in telemetry behavior, and zero production instrumentation overhead. |
| bUnit | Component behavior, events, focus-related state, parameters, templates, caches, disposal, and test-provider isolation on each supported TFM. |
| Real MSBuild fixtures | SDK/host classification, property/item flow, class-library suppression, duplicate behavior, and Auto Server + `.Client` consistency. |
| Packed-NuGet consumers | Clean restore, runtime/analyzer/buildTransitive/static-asset layout, no accidental dependencies, generated-source compilation, and package-content assertions. |
| Real browsers | Stylesheet response, computed styles, cascade/overrides, keyboard/focus, SSR/interactive parity, and net8/net10 asset behavior. |
| Visual/accessibility | Stable states/themes/viewports, animation-disabled screenshots, automated accessibility scans, and manual checks for overlays. |
| Performance/publish | Lookup/merge and realistic render benchmarks, browser responsiveness, CSS/publish size, trimmed WASM, supported AOT, and post-publish runtime smoke. |

Generator-driver tests cannot prove NuGet analyzer loading or MSBuild/static-asset behavior. bUnit cannot prove browser CSS, JavaScript interop, focus, or accessibility. Project-reference samples cannot prove the final NuGet layout. Keep the applicable generator, component, package-consumer, and real-browser layers in CI for the scenarios they cover.

## 6. Architecture rationale

### Synthesis decision

Use application-root DI as the base architecture and graft in selected-only consumer emission. This keeps independent applications and tests isolated while ensuring that only one adapter's class table reaches each host compilation. It deliberately rejects both a process-wide module-initializer registry and public RCL-contained adapter implementations.

The two candidate designs were compared on consumer experience, platform correctness, runtime quality, interface depth, delivery feasibility, and maintenance. The DI candidate provided the safer lifetime; the static candidate provided the better selected-map and host-only emission design. The synthesis keeps the former's ownership and the latter's data plane.

The detection-first API preserves that synthesis. `AddNebula()` registers the selected generated profile. The compatibility `UseTailwind()` declaration is not executed by Roslyn and does not choose from a runtime provider catalog; it only validates the declared family against host assets or MSBuild selection. This retains desired-versus-actual validation for existing callers while keeping one generated runtime profile.

### Tradeoffs accepted

- Accept one generated `AddNebula()` registration per host in exchange for selected-only generation and no runtime provider catalog. Retain fluent consistency validation for compatibility.
- Accept one generic head integration in exchange for respecting Razor's additive-only generator boundary.
- Accept selected tables duplicated in Auto's two binaries in exchange for no runtime adapter catalog and no public concrete adapter ABI.
- Accept all adapter CSS files in package output in exchange for one simple package; only the selected Nebula asset is requested by the browser.
- Accept standalone Tailwind theme isolation and possible utility duplication in exchange for zero consumer Node/Tailwind configuration.
- Accept explicit shared Auto configuration and Plain fallback diagnostics in exchange for never guessing across projects or ambiguous evidence.
- Accept different visual expressions across frameworks in exchange for the same component API and behavior; pixel identity across design systems is not a goal.

### Alternatives rejected

| Alternative | Why it loses |
|---|---|
| Module initializer + static registry | Fewer setup lines, but process/ALC-global state, public generated-registration ABI, initializer timing, multi-host, and test-isolation risks. |
| Public adapters compiled into the RCL + DI | Simpler generator, but a larger permanent public ABI and every adapter map in the runtime assembly. Selected consumer emission hides more behind fewer public types. |
| Runtime provider catalog selected by fluent options | `UseTailwind()` alone can choose the runtime provider, but every adapter must be available to runtime selection and stylesheet/profile mismatches remain runtime concerns. The refined design instead treats the fluent call as a declaration checked against selected generated output. |
| Neutral semantic-only CSS | Smallest maintenance matrix, but it imitates rather than adopts the chosen CSS framework. |
| Per-framework launch packages | Isolates adapters but turns framework switching into package changes and weakens the single-install detection experience. |
| Consumer-generated Razor components | Duplicates every component across adapters and depends on Razor/Roslyn generator ordering. Cached generated profiles provide the literal classes without that boundary; a pre-Razor task requires separate proof. |
| Adapter-specific markup/dynamic replacement | Expands visual freedom at the cost of behavioral/ARIA coordination, extra component layers, and a leaky common API. |

## 7. Post-v1 roadmap

- Opt-in Tailwind consumer-build integration with a packaged class manifest and explicit `@source`, for applications that require their exact custom Tailwind theme.
- Public adapter SDK and contribution kit after at least one external adapter validates the contract; then add a proven Material CSS implementation, Pico.css, or others one at a time. Material Web or another markup-owning implementation requires a separate architecture decision.
- Tailwind 3 only after resolving its separate `TailwindMerge.NET` 0.3.0 dependency line and support/browser policy, potentially as a separate compatibility package.
- Structural adapter templates only if a required component proves canonical DOM insufficient. That is an architecture revision, not a local patch.
- Generated `SetParametersAsync` or custom IL only after meaningful end-to-end measurements. Adaptive static, inline, and component rendering belongs to M2R.
- DataGrid, virtualization, and high-volume cell rendering as a dedicated architecture and performance track.
- `dotnet nebula fix` or dedicated Razor code actions for stylesheet/MSBuild repairs, with real Razor fixtures and reviewable diffs.
- Broader runtime loop/race instrumentation only where supported renderer hooks exist; do not claim application-wide detection from Nebula component-base telemetry alone.
- `net11.0` support when its target, APIs, and test matrix are explicitly added and verified.

## 8. Immediate next step

Finish M6 with manual overlay keyboard and screen-reader sign-off plus verification of the Windows visual baselines on hosted CI. Do not claim accessibility sign-off from automated checks alone. The packed trimmed WebAssembly smoke, Native AOT profile checks, visual comparisons, and public-API guard are implemented. Browser timing uses the existing controlled-machine baseline because absolute navigation-to-paint thresholds are not portable across CI hosts. Rerun the same workload after renderer or runtime changes and review medians, ranges, traces, and payloads before accepting a new baseline. Review the measured TailwindMerge payload before considering a packaging or merger redesign. Keep benchmarks out of the examples. Keep M4 paused after NEB2002 and keep normal components as the production rendering path. Reopen M2R only with new whole-page evidence that can clear its browser gates.

## Reference sources

- Roslyn source generators and `AdditionalFiles`: https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/source-generators-overview and https://github.com/dotnet/roslyn/blob/main/docs/features/source-generators.cookbook.md
- Blazor static assets and `@Assets`: https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/static-files?view=aspnetcore-10.0
- Blazor supported browsers: https://learn.microsoft.com/en-us/aspnet/core/blazor/supported-platforms?view=aspnetcore-10.0
- Blazor rendering performance: https://learn.microsoft.com/en-us/aspnet/core/blazor/performance/rendering?view=aspnetcore-10.0
- Tailwind source detection and `@source`: https://tailwindcss.com/docs/detecting-classes-in-source-files
- Tailwind browser compatibility: https://tailwindcss.com/docs/compatibility
- TailwindMerge.NET: https://www.nuget.org/packages/TailwindMerge.NET
- Roslyn analyzer/code-fix testing and implementation: https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/tutorials/how-to-write-csharp-analyzer-code-fix
- Shadow DOM styling boundary: https://developer.mozilla.org/en-US/docs/Web/API/Web_components/Using_shadow_DOM
- Fluent UI web components: https://github.com/microsoft/fluentui/tree/master/packages/web-components
- Existing repository constraints and packaging: `AGENTS.md`, `docs/architecture.md`, `Directory.Build.targets`, and `src/CSteroid/CSteroid.Medium/CSteroid.Medium.csproj`.
