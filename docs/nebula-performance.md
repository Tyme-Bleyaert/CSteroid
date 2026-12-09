# Nebula performance and release budgets

M6 uses checked-in budgets for deterministic allocation and file-size regressions. Timing remains a measured baseline rather than a cross-machine CI threshold. Browser paint timings stay in `CSteroid.Nebula.BrowserBenchmarks`; the examples are not benchmark projects.

## Current renderer baseline

Measured on 2026-12-08 with BenchmarkDotNet 0.15.8, .NET 10.0.15, an Intel i9-9900K, and the Release build. Each case used five warmups and 15 measured iterations. The workload advances 100 buttons whose child text changes on every render. The benchmark checks the updated-component count on every operation, so skipped work fails the run.

| Renderer | Mean | Accepted result range | Allocated per render |
|---|---:|---:|---:|
| NebulaButton | 60.32 us | 59.94 to 60.94 us | 6,648 bytes |
| Minimal literal component | 54.59 us | 54.27 to 54.83 us | 6,648 bytes |
| Inline markup | 27.45 us | 27.34 to 27.63 us | 8,984 bytes |

This headless renderer measures C# parameter, lifecycle, frame, and diff work. It excludes DOM updates, style, layout, paint, JavaScript interop, SignalR, and application startup. CPU-bound renderer work limits the measured path, but no profiler was used to assign time to individual stages. These numbers are therefore regression evidence, not a user-visible speed claim or a diagnosis of a hotspot.

The checked-in allocation limits equal the measured values. A runtime or framework update that changes them needs a reviewed baseline update with a new full JSON report. Do not weaken a limit to hide unexplained growth.

## Browser timing baseline

The real-browser cold and warm grid baselines are recorded under M2R in `roadmap.md`. The workload covers Server and WebAssembly, normal components and experimental renderers, initial paint, four update scenarios, SignalR payloads, and Chromium traces. The production decision uses total navigation-to-grid-paint time because that is the user-visible latency.

Absolute browser timings are not portable CI budgets. Startup, loopback SignalR, runtime download, paint, and host load all contribute to the result. Rerun the same Release workload on a controlled host after renderer or runtime changes. Compare medians and ranges, inspect traces and payloads, and review any baseline update. Do not convert the existing milliseconds into a cross-machine pass/fail limit.

## Asset and package budgets

Measured from the Release package on 2026-12-08.

| Artifact | Current bytes | Budget bytes |
|---|---:|---:|
| `nebula.plain.css` | 13,568 | 13,568 |
| `nebula.bootstrap5.css` | 4,828 | 4,828 |
| `nebula.tailwind4.css` | 23,253 | 23,253 |
| `nebula.bulma1.css` | 8,004 | 8,004 |
| `CSteroid.Nebula.1.0.0-m2.nupkg` | 155,388 | 160,000 |

The limits live in `src/CSteroid/CSteroid.Nebula/release-budgets.json`. The package limit leaves a small allowance for version metadata. Component or stylesheet growth requires an intentional budget review.

## Publish-size baseline

The publish comparison uses two generated, dedicated standalone WebAssembly consumers. Both use .NET 10.0.15, Release, trimming, invariant globalization, and the same assembly name. The baseline has no Nebula reference. The other consumer references the packed NuGet and renders all 17 catalog components. The application projects and examples are not benchmark projects.

| Logical `wwwroot` payload | Baseline bytes | Full-catalog Nebula bytes | Delta bytes | Delta budget |
|---|---:|---:|---:|---:|
| Uncompressed source assets | 4,831,892 | 5,647,759 | 815,867 | 820,000 |
| Brotli representations | 1,538,672 | 1,787,781 | 249,109 | 250,000 |

Source assets exclude `.br` and `.gz` files. The Brotli row counts only `.br` files. The report also records total directory bytes, including gzip representations, but no separate gzip budget exists yet. The publish-size fixture binds all form components and exercises button and modal state so their runtime code survives trimming. Its generated application projects are test fixtures, not examples or general-purpose benchmark hosts. A framework-major or runtime change still needs a new reviewed baseline. The publish limits include a small allowance for package metadata and SDK patch differences. The comparison normalizes .NET 10 fingerprint hashes in `.wasm` filenames before reporting per-file deltas. This prevents a renamed framework assembly from looking like a removed file plus a new file.

The largest added source assets in this run were `System.Linq.Expressions.wasm` at 357,141 bytes, `TailwindMerge.wasm` at 90,389 bytes, and `CSteroid.Nebula.wasm` at 62,741 bytes. The Plain fixture also received all four Nebula stylesheets and the TailwindMerge dependency. The report proves their presence, not which dependency caused each framework-assembly size change. Keep the current delta visible instead of weakening the budget or claiming that Plain is free of Tailwind-related payload.

## Trimmed post-publish runtime

On 2026-12-08, Chromium loaded the packed, trimmed WebAssembly output with zero browser, HTTP, or static-server errors. The smoke verified a button click, modal opening, asynchronous dialog focus, Escape dismissal, two-way modal state, the navigation link, the generated Nebula stylesheet link in `HeadContent`, and successful Nebula CSS and JavaScript asset responses. The report is `artifacts/nebula-m6/publish-size/browser-report.json`. This proves the exercised runtime path only; it is not Native AOT evidence.

## Native AOT profile runtime

On 2026-12-08, two .NET 10 `win-x64` Native AOT Minimal API consumers published and ran from the packed NuGet with zero trim or AOT warnings. The Plain scenario resolved the generated profile and semantic button classes. The Tailwind scenario additionally executed `TailwindMerge.NET` and verified that custom utilities replaced conflicting adapter utilities. Reports and publish logs are under `artifacts/nebula-m6/native-aot/`.

This uses the supported ASP.NET Core Minimal API Native AOT host. It proves generated registration, dependency injection, profile selection, and class resolution only. It does not claim Blazor component rendering, interactivity, JavaScript, or static-asset hosting under Native AOT. Blazor WebAssembly AOT is a separate Mono/WebAssembly feature and is not covered by this test.

## Visual regression

The .NET 10 Chromium gallery has twelve reviewed Windows baselines. Plain, Bootstrap 5, Tailwind 4, and Bulma 1 each cover desktop, mobile, and an open modal. Screenshots disable animations, wait for fonts and two animation frames, and require zero changed pixels. Baselines live in `examples/Nebula/Nebula.Spike/baselines/win32/net10.0/`; failure screenshots and diffs are written under `artifacts/nebula-m2-browser/`.

Local baseline captures and separate exact comparisons passed for all four profiles. The Windows CI job runs the same comparison, but its hosted-runner result is not yet verified. These baselines detect rendering changes within one browser and operating system. They do not replace cross-browser functional checks or manual accessibility review.

Run the comparison from `examples/Nebula/Nebula.Spike`.

```
npm ci --no-audit --no-fund
npx playwright install chromium
npm run verify:browser -- --visual
```

After an intentional and reviewed visual change, update the baselines with `npm run verify:browser -- --visual --update-visual`. Review every changed image before accepting it.

## Reproduce

Run from the repository root.

```
dotnet pack src/CSteroid/CSteroid.Nebula/CSteroid.Nebula.csproj -c Release --no-restore -p:packable=true -p:Version=1.0.0-m2 -o artifacts/nebula-m2/packages
node src/CSteroid/CSteroid.Nebula/scripts/check-release-budgets.mjs --package artifacts/nebula-m2/packages/CSteroid.Nebula.1.0.0-m2.nupkg
```

Measure the packed full-catalog publish delta and check it together with the package and CSS budgets.

```
node src/CSteroid/CSteroid.Nebula/scripts/measure-publish-size.mjs --package artifacts/nebula-m2/packages/CSteroid.Nebula.1.0.0-m2.nupkg --package-version 1.0.0-m2
node src/CSteroid/CSteroid.Nebula/scripts/check-release-budgets.mjs --package artifacts/nebula-m2/packages/CSteroid.Nebula.1.0.0-m2.nupkg --publish-report artifacts/nebula-m6/publish-size/report.json
```

The script writes `artifacts/nebula-m6/publish-size/report.json`, both publish logs, and both fixture outputs. Restore uses the local package directory, nuget.org, and a fresh artifact-local global packages folder so rebuilding the same package version cannot reuse stale code. The checker rejects missing or malformed reports and any source or Brotli delta above the manifest.

Run the published output in Chromium after measuring it. From the browser benchmark directory:

```
npm ci --no-audit --no-fund
npx playwright install chromium
npm run verify:publish
```

The smoke reads the existing `artifacts/nebula-m6/publish-size` output and writes `browser-report.json` there. It does not republish the fixtures.

Run the Native AOT profile smoke from the repository root. Use `linux-x64` on the CI host or pass another supported RID explicitly.

```
node src/CSteroid/CSteroid.Nebula/scripts/verify-native-aot.mjs --package artifacts/nebula-m2/packages/CSteroid.Nebula.1.0.0-m2.nupkg --package-version 1.0.0-m2 --rid win-x64
```

Native AOT compilation requires the platform toolchain documented by Microsoft. The script publishes and runs both Plain and Tailwind Minimal API fixtures, rejects trim/AOT warnings, and writes `artifacts/nebula-m6/native-aot/report.json`.

Run the allocation check with the full JSON exporter.

```
dotnet run --project src/CSteroid/CSteroid.Nebula.RenderBenchmarks/Nebula.RenderBenchmarks.csproj -c Release --no-restore -- --filter "Nebula.RenderBenchmarks.RenderingBenchmarks*" --artifacts artifacts/nebula-m6/render --exporters fulljson
node src/CSteroid/CSteroid.Nebula/scripts/check-release-budgets.mjs --package artifacts/nebula-m2/packages/CSteroid.Nebula.1.0.0-m2.nupkg --render-report artifacts/nebula-m6/render/results/Nebula.RenderBenchmarks.RenderingBenchmarks-report-full.json
```

Run the checker's behavior tests from the Nebula project.

```
npm run test:release
```

The publish comparison and Chromium smoke complete the initial trimmed WebAssembly size and runtime baseline. Plain and Tailwind Native AOT profile resolution also have publish/runtime evidence. Browser interaction timing remains M6 work. Neither publish log reports a trim or AOT warning.
