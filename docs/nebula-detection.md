# Nebula detection and diagnostics

Nebula selects one CSS adapter per compiled host. Explicit configuration wins. Detection runs only when the family is absent. Plain is the fallback only for undecided automatic detection.

## Inputs and ownership

The build supplies explicit configuration and bounded evidence files to the detector. Detection returns a family, version, confidence, and ordered diagnostics. Confidence is `Explicit`, `Corroborated`, `SingleMarker`, or `None`; `None` means fallback or failure. The detector performs no I/O, network access, Razor evaluation, package execution, or consumer-code execution.

The RCL's `buildTransitive` props register only these project-local inputs:

- `Components/App.razor`, `App.razor`, `wwwroot/index.html`, and `Pages/_Host.cshtml`.
- The project-relative file named by `NebulaCssStylesheet`.
- Root `package.json` and `libman.json` files.
- Root Tailwind, PostCSS, Vite, and Webpack configuration files.

The detector normalizes paths, removes duplicates, and sorts evidence ordinally. It reads at most 32 files, 2 MiB per file, and 4 MiB in total. Skipped or oversized evidence cannot select an adapter by itself. The [adapter catalog](../src/CSteroid/CSteroid.Nebula/catalog/nebula.catalog.json) owns the detection patterns. The catalog build emits the detector's marker table and validates every marker. Documentation links to that table instead of maintaining a second pattern list.

## Selection precedence

| Order | Input state | Selection | Diagnostic |
|---|---|---|---|
| 1 | Explicit family or version is invalid or unsupported | None | `NEB004` error. Never fall back. |
| 2 | Explicit Plain | Plain | No stylesheet or version is required. An omitted version or version `0` is accepted for compatibility with existing projects. |
| 3 | Explicit Bootstrap, Tailwind, or Bulma lacks required stylesheet evidence | None | `NEB004` error. Never fall back. |
| 4 | Explicit non-Plain family conflicts with unambiguous evidence for another family | None | `NEB004` error. Never fall back. |
| 5 | Explicit supported family and major have matching stylesheet evidence | Explicit family and major | `NEB005` warning when an explicit full version differs from detected evidence. |
| 6 | No explicit family, and evidence identifies one supported family and major | Detected family and major | No selection diagnostic. |
| 7 | No explicit family, and no framework evidence exists | Plain | `NEB001` info. |
| 8 | No explicit family, and supported families conflict | Plain | `NEB002` warning. Never guess. |
| 9 | No explicit family, and evidence has an unsupported or missing version | Plain | `NEB003` warning. Never guess. |

A single versioned host, CSS, or package marker can identify a supported adapter. Corroboration from independent marker kinds raises confidence. A known filename without a version cannot select an adapter by itself. Tailwind's `@import "tailwindcss"` and `@theme` identify major 4. `@tailwind base` identifies major 3 and is unsupported.

Explicit configuration never rewrites evidence. It either selects a verified adapter or fails. The fluent options lambda never selects generator output.

## Explicit configuration

Set all three properties when host links are ambiguous, assets are bundled, or the application uses Auto Server and `.Client` projects.

```xml
<PropertyGroup>
  <NebulaCssFramework>Tailwind</NebulaCssFramework>
  <NebulaCssFrameworkVersion>4</NebulaCssFrameworkVersion>
  <NebulaCssStylesheet>wwwroot/css/app.css</NebulaCssStylesheet>
</PropertyGroup>
```

Use `Bootstrap` with major `5`, `Bulma` with major `1`, or `Plain` with version `0`. The stylesheet path must be project-relative and must identify the application's actual Bootstrap, Tailwind, or Bulma source CSS. Plain does not require `NebulaCssStylesheet`. Supported launch ranges are Bootstrap 5.3, Tailwind 4.0 through 4.3, and Bulma 1.0.

Auto requires identical explicit properties in the Server and `.Client` compilations. Nebula does not infer one project's selection from another project.

## Diagnostic repairs

| Diagnostic | Meaning | Repair |
|---|---|---|
| `NEB001` info | No evidence or explicit family was found, so the build selected Plain. | Keep Plain, or set the explicit properties for Bootstrap, Tailwind, or Bulma. |
| `NEB002` warning | Evidence names conflicting supported families, so the build selected Plain rather than guessing. | Remove stale framework links or package markers. Set explicit properties during an intentional mixed-framework migration. |
| `NEB003` warning | A version is missing or unsupported, so automatic detection selected Plain. | Supply a supported framework stylesheet and version, or set explicit properties. Tailwind 3 and other unlisted majors are not aliases for supported adapters. |
| `NEB004` error | Explicit configuration is invalid, unsupported, conflicts with evidence, or lacks its required stylesheet. | Correct the family and major. Register the real stylesheet with `NebulaCssStylesheet`, or fix the host link. Remove contradictory evidence. This case never falls back. |
| `NEB005` warning | The explicit full version differs from detected evidence, although the selected major is supported. | Make the installed stylesheet and explicit version agree. Explicit configuration wins, but Nebula cannot verify the mismatch for you. |
| `NEB007` warning | A selected executable host contains no recognized Nebula registration. | Call `AddNebula()` in that host. The compatibility overload with one options lambda is also recognized. |
| `NEB008` error | A direct fluent declaration and the generated profile select different families. | Make the fluent call and generated selection agree. The safe fix is offered only for the narrow case described below. |

After changing properties, host links, CSS evidence, or package manifests, run a clean `dotnet build` and restart the host. Check every Auto compilation for the same selection.

`NEB007` registration discovery is syntactic. It recognizes an invocation named `AddNebula` with no arguments or exactly one lambda argument. A helper can hide registration flow from analysis, and differently shaped overloads are not recognized. Keep one visible generated registration per executable host. The startup registration check remains authoritative.

`NEB006` is not an implemented diagnostic.

## Generated registration and fluent compatibility

Executable Web and Blazor WebAssembly hosts generate `GeneratedNebulaProfile` and `AddNebula`. Class libraries generate neither.

Call `AddNebula()` to register the selected generated profile as a singleton. It does not use `TryAdd`. Repeating registration is idempotent, while a conflicting or unsupported manual registration fails.

The compatibility overload invokes the options delegate once, validates the final family against `profile.Framework`, and uses the same registration guard. A direct fluent mismatch reports `NEB008`. The code fix is available only for explicit and corroborated direct mismatches: one direct declaration contradicted by unambiguous generated evidence. A single-marker mismatch reports `NEB008` but has no code fix. Conditional, indirect, or multi-declaration configuration receives no fix. Dynamic configuration still fails during registration when its final family differs. The code-fix provider does not offer Fix All.

## Incremental builds and Hot Reload

Analyzer-config properties and bounded `AdditionalFiles` feed a tracked detection node. An unrelated C# edit leaves that node cached. A change to `App.razor`, a declared CSS file, or package evidence invalidates detection.

Hot Reload does not reevaluate MSBuild items or replace a profile already registered in a running host. After changing head links, CSS entry files, package manifests, or Nebula MSBuild properties, run a clean `dotnet build` and restart the application. The clean build is authoritative.

Auto Server and `.Client` require identical explicit properties in v1. Nebula does not propagate detection across projects.
