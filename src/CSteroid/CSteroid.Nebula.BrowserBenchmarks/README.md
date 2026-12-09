# Nebula.BrowserBenchmarks

Browser gate for the Nebula rendering decision. This is isolated benchmark
code, not production library code. Keep it to rerun the decision against future
renderer changes.

It compares one fixed workload of 1,000 buttons across five renderers in real
interactive Blazor Server and WebAssembly, with no prerendering:

- `Component`: one `NebulaButton` per row, text passed through the `Text` parameter.
- `Inline`: literal button markup per row.
- `Helper`: a static `Render(RenderTreeBuilder, row)` helper per row.
- `Static`: one `AddMarkupContent` frame per row from markup precomputed once.
- `MudBlazor`: external baseline, one `MudButton` per row.

Initially, all four Nebula paths emit the same canonical attributes as an
enabled, nonbusy `NebulaButton` with no click handler. The 1,000 items carry no
event handlers. The grid is a plain CSS grid with all rows materialized, not
virtualized.

## Routes

- `/` lists every gate URL.
- `/server/{Renderer}` renders with `InteractiveServerRenderMode(prerender: false)`.
- `/wasm/{Renderer}` renders with `InteractiveWebAssemblyRenderMode(prerender: false)`.

`Renderer` is one of `Component`, `Inline`, `Helper`, `Static`, `MudBlazor`.

The measurement contract for the external browser harness: `main` carries
`data-renderer` and `data-nebula-framework`. `#measure-renders` increments
`Revision`, `#benchmark-revision` shows it, and `#benchmark-grid` carries
`data-benchmark-grid` and `data-revision`. The grid has exactly 1,000 direct
`.benchmark-item` children whose last text is `Item 999`. The gate emits no
C# timing or allocation numbers; all timings are captured outside the app.

Each measured page applies four updates in order:

1. `#measure-renders` changes the grid revision without changing a row.
2. `#change-text` changes only Item 0's text.
3. `#toggle-disabled` flips only Item 1's `Disabled` state.
4. `#change-parent-state` changes only an output outside the grid.

The harness checks DOM parity after each update. Update timing starts at click
capture and ends after the expected mutation and two `requestAnimationFrame`
calls. It includes event delivery, rendering, DOM updates, and paint. It does
not isolate C# rendering or diffing. The parent-only probe observes
`#benchmark-parent-state`; the other probes observe the grid revision.

`Component` means one `<NebulaButton>` per row. Server `initialPaintMs` runs from browser navigation to the two-`requestAnimationFrame` grid-paint probe, including page and runtime loading, circuit startup, server render generation, loopback SignalR delivery, DOM updates, and paint. It is not an in-process render measurement, so loopback timing noise can affect the comparison.

## Publish

From the repository root:

```
dotnet publish src/CSteroid/CSteroid.Nebula.BrowserBenchmarks/Nebula.BrowserBenchmarks.Server/Nebula.BrowserBenchmarks.Server.csproj -c Release
```

Run the published server and drive the routes above from the external
harness.

## Run

Install the local Node dependencies from this directory, then run the full gate.

```
npm install --no-audit --no-fund
npm run benchmark:gate
```

The script publishes the Server project, starts it in Production mode, and runs
one warmup plus five alternating measured rounds per case. It writes the report,
screenshots, and separate CDP traces to
`artifacts/nebula-browser-gate/net10.0`.

For a single smoke round without traces, run:

```
NEBULA_BENCHMARK_RUNS=1 NEBULA_BENCHMARK_TRACE=0 npm run benchmark:gate
```

Set `NEBULA_BENCHMARK_ARTIFACT` to keep a follow-up report separate from the
original gate. The warm-update follow-up used:

```
NEBULA_BENCHMARK_ARTIFACT=nebula-browser-warm-gate NEBULA_BENCHMARK_TRACE=0 npm run benchmark:gate
```

## Trimmed publish smoke

After generating the publish-size report from the repository root, run the packed output in a real browser:

```
node src/CSteroid/CSteroid.Nebula/scripts/measure-publish-size.mjs --package artifacts/nebula-m2/packages/CSteroid.Nebula.1.0.0-m2.nupkg --package-version 1.0.0-m2
cd src/CSteroid/CSteroid.Nebula.BrowserBenchmarks
npm ci --no-audit --no-fund
npx playwright install chromium
npm run verify:publish
```

The smoke serves `artifacts/nebula-m6/publish-size/nebula/publish/wwwroot` without the .NET host. It checks that the trimmed WebAssembly application starts, handles a button click, opens and closes the modal with Escape, loads Nebula static assets, and produces no browser or HTTP errors. It writes `browser-report.json` beside the size report. Run `measure-publish-size` again whenever the package or fixture changes; the smoke intentionally consumes the existing report output instead of publishing it again.

## Decision

The 2026-12-02 run completed all 50 measured runs with zero browser or HTTP
errors. Helper improved initial grid paint over Component by 13.0 percent on
Server and 12.1 percent on WebAssembly, below the 25 percent gate. Static
improved over Helper by 1.5 percent on Server and 2.1 percent on WebAssembly,
below the 10 percent gate. Adaptive rendering is paused. The roadmap records
the medians, ranges, payload counts, and trace findings.

The warm-update follow-up also completed all 50 measured runs with zero errors
and full Nebula DOM parity. One-text, one-`Disabled`, and parent-only updates
had overlapping ranges across the four Nebula paths. The largest median spread
was 0.7 ms. These results do not show a user-visible warm-update win for normal
components. Raw results are in `artifacts/nebula-browser-warm-gate/net10.0`.

The virtualized tooltip workload was not built because this controlled gate did
not pass. DataGrid starts with virtualization to avoid materializing off-screen
rows. Cell-renderer specialization is secondary.
