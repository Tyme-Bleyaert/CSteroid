import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { createHash } from "node:crypto";
import { once } from "node:events";
import { mkdir, rm, writeFile } from "node:fs/promises";

import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { chromium } from "playwright";

const targetFramework = "net10.0";
const runCount = Number(process.env.NEBULA_BENCHMARK_RUNS ?? "5");
const traceEnabled = process.env.NEBULA_BENCHMARK_TRACE !== "0";
const skipPublish = process.env.NEBULA_BENCHMARK_SKIP_PUBLISH === "1";
const allHosts = ["server", "wasm"];
const allRenderers = ["Component", "Inline", "Helper", "Static", "MudBlazor"];
const hosts = process.env.NEBULA_BENCHMARK_HOSTS?.split(",") ?? allHosts;
const renderers = process.env.NEBULA_BENCHMARK_RENDERERS?.split(",") ?? allRenderers;
const updateScenarios = [
    {
        name: "unchanged",
        trigger: "#measure-renders",
        target: "#benchmark-grid",
        attribute: "data-revision",
        revision: 1,
        description: "Increment the grid revision without changing any row."
    },
    {
        name: "text",
        trigger: "#change-text",
        target: "#benchmark-grid",
        attribute: "data-revision",
        revision: 2,
        description: "Change only Item 0's text."
    },
    {
        name: "disabled",
        trigger: "#toggle-disabled",
        target: "#benchmark-grid",
        attribute: "data-revision",
        revision: 3,
        description: "Flip only Item 1's Disabled state."
    },
    {
        name: "parentState",
        trigger: "#change-parent-state",
        target: "#benchmark-parent-state",
        attribute: "data-parent-revision",
        revision: 1,
        description: "Change only an output outside the grid."
    }
];
const itemCount = 1000;
const port = Number(process.env.NEBULA_BENCHMARK_PORT ?? "5186");
const url = `http://127.0.0.1:${port}`;
const executable = process.platform === "win32" ? "dotnet.exe" : "dotnet";
const projectDirectory = fileURLToPath(new URL("../", import.meta.url));
const serverProject = path.join(
    projectDirectory,
    "Nebula.BrowserBenchmarks.Server",
    "Nebula.BrowserBenchmarks.Server.csproj");
const publishDirectory = path.join(
    projectDirectory,
    "Nebula.BrowserBenchmarks.Server",
    "bin",
    "Release",
    targetFramework,
    "browser-gate-publish");
const artifactName = process.env.NEBULA_BENCHMARK_ARTIFACT ?? "nebula-browser-gate";
const artifactDirectory = fileURLToPath(new URL(
    `../../../../artifacts/${artifactName}/${targetFramework}/`,
    import.meta.url));
const fullMatrix = runCount >= 5 &&
    hosts.length === allHosts.length &&
    renderers.length === allRenderers.length;
let server;

assert.ok(Number.isInteger(runCount) && runCount >= 1, "NEBULA_BENCHMARK_RUNS must be a positive integer");
assert.ok(hosts.every(host => allHosts.includes(host)), "Unknown NEBULA_BENCHMARK_HOSTS value");
assert.ok(renderers.every(renderer => allRenderers.includes(renderer)), "Unknown NEBULA_BENCHMARK_RENDERERS value");

function delay(milliseconds) {
    return new Promise(resolve => setTimeout(resolve, milliseconds));
}

function waitFor(page, predicate, argument) {
    return page.waitForFunction(predicate, argument, { timeout: 120000 });
}

function payloadSize(payload) {
    return typeof payload === "string" ? Buffer.byteLength(payload) : payload.byteLength;
}

async function runProcess(command, args, cwd) {
    const child = spawn(command, args, { cwd, stdio: ["ignore", "pipe", "pipe"] });
    let output = "";
    child.stdout.on("data", chunk => { output += chunk; });
    child.stderr.on("data", chunk => { output += chunk; });
    const exitCode = await new Promise((resolve, reject) => {
        child.on("error", reject);
        child.on("exit", resolve);
    });
    return { exitCode, output };
}

async function publishApplication() {
    await rm(publishDirectory, { recursive: true, force: true });
    const result = await runProcess(executable, [
        "publish",
        serverProject,
        "-c",
        "Release",
        "--output",
        publishDirectory,
        "-p:ContinuousIntegrationBuild=true"
    ], projectDirectory);
    await writeFile(path.join(artifactDirectory, "publish.log"), result.output);
    assert.equal(result.exitCode, 0, `Publish failed.\n${result.output}`);
}

async function startServer() {
    const child = spawn(executable, [path.join(publishDirectory, "Nebula.BrowserBenchmarks.Server.dll")], {
        cwd: publishDirectory,
        env: {
            ...process.env,
            ASPNETCORE_ENVIRONMENT: "Production",
            ASPNETCORE_URLS: url,
            DOTNET_CLI_TELEMETRY_OPTOUT: "1"
        },
        stdio: ["ignore", "pipe", "pipe"]
    });
    server = { child, log: [] };
    child.stdout.on("data", chunk => server.log.push(chunk.toString()));
    child.stderr.on("data", chunk => server.log.push(chunk.toString()));

    for (let attempt = 0; attempt < 200; attempt++) {
        if (child.exitCode !== null) {
            throw new Error(`Server exited before startup.\n${server.log.join("")}`);
        }
        try {
            const response = await fetch(url, { signal: AbortSignal.timeout(1000) });
            if (response.ok) {
                return;
            }
        } catch {
        }
        await delay(100);
    }
    throw new Error(`Server did not become ready.\n${server.log.join("")}`);
}

async function stopServer() {
    if (!server) {
        return;
    }
    if (server.child.exitCode === null) {
        const exited = once(server.child, "exit");
        server.child.kill();
        await Promise.race([exited, delay(3000)]);
    }
    await writeFile(path.join(artifactDirectory, "server.log"), server.log.join(""));
}

function observeWebSocket(page, state) {
    page.on("websocket", socket => {
        socket.on("framereceived", frame => {
            state.receivedBytes += payloadSize(frame.payload);
            state.receivedFrames++;
        });
        socket.on("framesent", frame => {
            state.sentBytes += payloadSize(frame.payload);
            state.sentFrames++;
        });
    });
}

function webSocketDelta(before, after) {
    return {
        receivedBytes: after.receivedBytes - before.receivedBytes,
        receivedFrames: after.receivedFrames - before.receivedFrames,
        sentBytes: after.sentBytes - before.sentBytes,
        sentFrames: after.sentFrames - before.sentFrames
    };
}

async function installInitialPaintProbe(page) {
    await page.addInitScript(expectedCount => {
        const state = window.__nebulaBrowserGate = { paintedAt: null, scheduled: false };
        const observer = new MutationObserver(() => {
            if (state.scheduled) {
                return;
            }
            const grid = document.querySelector("#benchmark-grid");
            if (!grid || grid.childElementCount !== expectedCount) {
                return;
            }
            const last = grid.lastElementChild;
            if (!last?.classList.contains("benchmark-item") || last.textContent.trim() !== `Item ${expectedCount - 1}`) {
                return;
            }
            state.scheduled = true;
            requestAnimationFrame(() => requestAnimationFrame(() => {
                state.paintedAt = performance.now();
                performance.mark("nebula-grid-painted");
                observer.disconnect();
            }));
        });
        observer.observe(document, { childList: true, subtree: true });
    }, itemCount);
}

async function installRevisionProbe(page, scenario) {
    await page.evaluate(options => {
        const target = document.querySelector(options.target);
        const state = window.__nebulaRevisionProbe = {
            latencyMs: null,
            mutationRecords: 0,
            startedAt: null
        };
        const observer = new MutationObserver(records => {
            state.mutationRecords += records.length;
            if (state.startedAt === null || state.latencyMs !== null || Number(target.getAttribute(options.attribute)) !== options.revision) {
                return;
            }
            requestAnimationFrame(() => requestAnimationFrame(() => {
                state.latencyMs = performance.now() - state.startedAt;
                performance.mark("nebula-grid-revision-painted");
                observer.disconnect();
            }));
        });
        observer.observe(target, { attributes: true, attributeFilter: [options.attribute] });
        document.querySelector(options.trigger).addEventListener("click", () => {
            state.startedAt = performance.now();
        }, { capture: true, once: true });
    }, scenario);
}

function attachDiagnostics(page) {
    const diagnostics = {
        errors: [],
        failedResponses: [],
        webSocket: { receivedBytes: 0, receivedFrames: 0, sentBytes: 0, sentFrames: 0 }
    };
    page.on("pageerror", error => diagnostics.errors.push(error.message));
    page.on("console", message => {
        if (message.type() === "error") {
            diagnostics.errors.push(`${message.text()} ${JSON.stringify(message.location())}`);
        }
    });
    page.on("response", response => {
        if (response.status() >= 400) {
            diagnostics.failedResponses.push(`${response.status()} ${response.url()}`);
        }
    });
    observeWebSocket(page, diagnostics.webSocket);
    return diagnostics;
}

async function readPayload(page) {
    return page.evaluate(() => {
        const navigation = performance.getEntriesByType("navigation")[0];
        const resources = performance.getEntriesByType("resource");
        return {
            httpEncodedBodyBytes: navigation.encodedBodySize + resources.reduce((sum, entry) => sum + entry.encodedBodySize, 0),
            httpTransferBytes: navigation.transferSize + resources.reduce((sum, entry) => sum + entry.transferSize, 0),
            resourceCount: resources.length
        };
    });
}

async function verifyGrid(page, host, renderer) {
    assert.equal(await page.locator("main").getAttribute("data-renderer"), renderer);
    assert.equal(await page.locator("main").getAttribute("data-nebula-framework"), "Plain");
    assert.equal(await page.locator("#benchmark-grid > .benchmark-item").count(), itemCount);
    assert.equal((await page.locator("#benchmark-grid > .benchmark-item").last().textContent()).trim(), `Item ${itemCount - 1}`);
    const markup = await page.locator("#benchmark-grid").evaluate(grid => grid.innerHTML);
    // Component boundary markers are renderer metadata, not user-visible DOM.
    const canonicalMarkup = markup.replaceAll("<!--!-->", "");
    return {
        gridSha256: createHash("sha256").update(canonicalMarkup).digest("hex"),
        gridMarkupBytes: Buffer.byteLength(markup),
        canonicalGridMarkupBytes: Buffer.byteLength(canonicalMarkup),
        host,
        renderer
    };
}

async function measureRun(browser, host, renderer, run) {
    const context = await browser.newContext({
        viewport: { width: 1280, height: 900 },
        reducedMotion: "reduce"
    });
    context.setDefaultTimeout(120000);
    const page = await context.newPage();
    const diagnostics = attachDiagnostics(page);
    await installInitialPaintProbe(page);

    try {
        const response = await page.goto(`${url}/${host}/${renderer}`, { waitUntil: "domcontentloaded" });
        assert.equal(response.status(), 200);
        const responseHtml = await response.text();
        assert.ok(!responseHtml.includes(`Item ${itemCount - 1}`), "The gate must not prerender the grid");
        await waitFor(page, () => typeof window.__nebulaBrowserGate?.paintedAt === "number");
        const initialPaintMs = await page.evaluate(() => window.__nebulaBrowserGate.paintedAt);
        const dom = await verifyGrid(page, host, renderer);
        const payload = await readPayload(page);
        payload.webSocket = { ...diagnostics.webSocket };

        if (run === 1) {
            await mkdir(path.join(artifactDirectory, "screenshots"), { recursive: true });
            await page.screenshot({ path: path.join(artifactDirectory, "screenshots", `${host}-${renderer}.png`) });
        }

        const updates = {};
        for (const scenario of updateScenarios) {
            await installRevisionProbe(page, scenario);
            const bytesBefore = { ...diagnostics.webSocket };
            await page.locator(scenario.trigger).click();
            await waitFor(page, () => typeof window.__nebulaRevisionProbe?.latencyMs === "number");
            const update = await page.evaluate(() => window.__nebulaRevisionProbe);
            assert.equal(Number(await page.locator(scenario.target).getAttribute(scenario.attribute)), scenario.revision);
            assert.equal(await page.locator("#benchmark-grid > .benchmark-item").count(), itemCount);

            if (scenario.name === "text") {
                const first = page.locator("#benchmark-grid > .benchmark-item").first();
                assert.equal((await first.textContent()).trim(), "Item 0 updated");
                update.affectedItemMarkup = await first.evaluate(item => item.outerHTML);
            } else if (scenario.name === "disabled") {
                const second = page.locator("#benchmark-grid > .benchmark-item").nth(1);
                assert.equal(await second.isDisabled(), true);
                if (renderer !== "MudBlazor") {
                    assert.equal(await second.getAttribute("data-nebula-state"), "disabled");
                }
                update.affectedItemMarkup = await second.evaluate(item => item.outerHTML);
            } else if (scenario.name === "parentState") {
                assert.equal(Number(await page.locator("#benchmark-grid").getAttribute("data-revision")), 3);
            }

            update.webSocket = webSocketDelta(bytesBefore, diagnostics.webSocket);
            update.dom = await verifyGrid(page, host, renderer);
            updates[scenario.name] = update;
        }

        assert.equal((await page.locator("#benchmark-revision").textContent()).trim(), "3");
        assert.equal((await page.locator("#benchmark-parent-state").textContent()).trim(), "1");

        assert.deepEqual(diagnostics.failedResponses, []);
        assert.deepEqual(diagnostics.errors, []);
        return {
            host,
            renderer,
            run,
            initialPaintMs,
            rerender: updates.unchanged,
            updates,
            dom,
            payload,
            errors: diagnostics.errors,
            failedResponses: diagnostics.failedResponses
        };
    } finally {
        await context.close();
    }
}

function summarize(values) {
    const ordered = [...values].sort((left, right) => left - right);
    const middle = Math.floor(ordered.length / 2);
    return {
        median: ordered.length % 2 === 0 ? (ordered[middle - 1] + ordered[middle]) / 2 : ordered[middle],
        min: ordered[0],
        max: ordered[ordered.length - 1]
    };
}

function summarizeRuns(runs, cases) {
    const metrics = {
        initialPaintMs: run => run.initialPaintMs,
        rerenderPaintMs: run => run.rerender.latencyMs,
        rerenderWebSocketReceivedBytes: run => run.rerender.webSocket.receivedBytes,
        rerenderWebSocketSentBytes: run => run.rerender.webSocket.sentBytes,
        textUpdatePaintMs: run => run.updates.text.latencyMs,
        textUpdateWebSocketReceivedBytes: run => run.updates.text.webSocket.receivedBytes,
        disabledUpdatePaintMs: run => run.updates.disabled.latencyMs,
        disabledUpdateWebSocketReceivedBytes: run => run.updates.disabled.webSocket.receivedBytes,
        parentStatePaintMs: run => run.updates.parentState.latencyMs,
        parentStateWebSocketReceivedBytes: run => run.updates.parentState.webSocket.receivedBytes,
        initialHttpEncodedBodyBytes: run => run.payload.httpEncodedBodyBytes,
        initialHttpTransferBytes: run => run.payload.httpTransferBytes,
        initialWebSocketReceivedBytes: run => run.payload.webSocket.receivedBytes,
        initialWebSocketSentBytes: run => run.payload.webSocket.sentBytes
    };
    return Object.fromEntries(cases.map(testCase => {
        const selected = runs.filter(run => run.host === testCase.host && run.renderer === testCase.renderer);
        return [
            `${testCase.host}/${testCase.renderer}`,
            Object.fromEntries(Object.entries(metrics).map(([name, select]) => [name, summarize(selected.map(select))]))
        ];
    }));
}

function compareGate(baseline, candidate, threshold) {
    const improvement = (baseline.median - candidate.median) / baseline.median;
    const separated = candidate.max < baseline.min;
    let verdict = "BELOW_GATE";
    if (!separated) {
        verdict = "INCONCLUSIVE";
    } else if (improvement >= threshold) {
        verdict = "PASS";
    } else if (improvement < 0) {
        verdict = "SLOWER";
    }
    return {
        baselineMedianMs: baseline.median,
        candidateMedianMs: candidate.median,
        improvementFraction: improvement,
        requiredImprovementFraction: threshold,
        baselineRangeMs: [baseline.min, baseline.max],
        candidateRangeMs: [candidate.min, candidate.max],
        verdict
    };
}

function buildGates(summary) {
    return Object.fromEntries(hosts.map(host => {
        const component = summary[`${host}/Component`]?.initialPaintMs;
        const helper = summary[`${host}/Helper`]?.initialPaintMs;
        const staticResult = summary[`${host}/Static`]?.initialPaintMs;
        if (!component || !helper || !staticResult) {
            return [host, null];
        }
        return [host, {
            helperVsComponent: compareGate(component, helper, 0.25),
            staticVsHelper: compareGate(helper, staticResult, 0.10)
        }];
    }));
}

function summarizeTrace(events) {
    const byName = new Map();
    for (const event of events) {
        if (event.ph !== "X" || !Number.isFinite(event.dur) || event.dur <= 0) {
            continue;
        }
        const current = byName.get(event.name) ?? { count: 0, totalMs: 0 };
        current.count++;
        current.totalMs += event.dur / 1000;
        byName.set(event.name, current);
    }
    const names = {
        scripting: ["FunctionCall", "EvaluateScript", "V8.CompileCode", "V8.CompileModule", "RunMicrotasks"],
        htmlParsing: ["ParseHTML"],
        style: ["UpdateLayoutTree", "ScheduleStyleRecalculation"],
        layout: ["Layout"],
        paint: ["Paint", "RasterTask"]
    };
    const categories = Object.fromEntries(Object.entries(names).map(([category, selectedNames]) => [
        category,
        Object.fromEntries(selectedNames.map(name => [name, byName.get(name) ?? { count: 0, totalMs: 0 }]))
    ]));
    const topEvents = [...byName.entries()]
        .map(([name, value]) => ({ name, ...value }))
        .sort((left, right) => right.totalMs - left.totalMs || left.name.localeCompare(right.name))
        .slice(0, 25);
    return { categories, topEvents, traceEventCount: events.length };
}

async function captureTrace(browser, host, renderer) {
    const context = await browser.newContext({
        viewport: { width: 1280, height: 900 },
        reducedMotion: "reduce"
    });
    context.setDefaultTimeout(120000);
    const page = await context.newPage();
    const diagnostics = attachDiagnostics(page);
    await installInitialPaintProbe(page);
    const client = await context.newCDPSession(page);
    const events = [];
    client.on("Tracing.dataCollected", event => events.push(...event.value));

    try {
        await client.send("Tracing.start", {
            transferMode: "ReportEvents",
            traceConfig: {
                includedCategories: [
                    "devtools.timeline",
                    "blink.user_timing",
                    "disabled-by-default-devtools.timeline"
                ]
            }
        });
        await page.goto(`${url}/${host}/${renderer}`, { waitUntil: "domcontentloaded" });
        await waitFor(page, () => typeof window.__nebulaBrowserGate?.paintedAt === "number");
        const tracedInitialPaintMs = await page.evaluate(() => window.__nebulaBrowserGate.paintedAt);
        await verifyGrid(page, host, renderer);
        const completed = once(client, "Tracing.tracingComplete");
        await client.send("Tracing.end");
        await Promise.race([completed, delay(30000).then(() => { throw new Error("Trace completion timed out"); })]);
        assert.deepEqual(diagnostics.failedResponses, []);
        assert.deepEqual(diagnostics.errors, []);
        const traceDirectory = path.join(artifactDirectory, "traces");
        await mkdir(traceDirectory, { recursive: true });
        const tracePath = path.join(traceDirectory, `${host}-${renderer}.json`);
        await writeFile(tracePath, JSON.stringify({ traceEvents: events }));
        return {
            host,
            renderer,
            tracedInitialPaintMs,
            tracePath,
            summary: summarizeTrace(events)
        };
    } finally {
        await context.close();
    }
}

await mkdir(artifactDirectory, { recursive: true });
const cases = hosts.flatMap(host => renderers.map(renderer => ({ host, renderer })));
try {
    if (!skipPublish) {
        await publishApplication();
    }
    await startServer();
    const browser = await chromium.launch({ headless: true });
    try {
        const warmupRuns = [];
        const measuredRuns = [];
        for (const testCase of cases) {
            console.log(`Warming ${testCase.host}/${testCase.renderer}`);
            warmupRuns.push(await measureRun(browser, testCase.host, testCase.renderer, 0));
        }

        const componentHashes = new Map();
        for (const host of hosts) {
            if (renderers.includes("Component")) {
                const component = warmupRuns.find(run => run.host === host && run.renderer === "Component");
                componentHashes.set(`${host}/initial`, component.dom.gridSha256);
                for (const scenario of updateScenarios) {
                    componentHashes.set(`${host}/${scenario.name}`, component.updates[scenario.name].dom.gridSha256);
                }
            }
        }
        for (const run of warmupRuns) {
            if (run.renderer !== "MudBlazor" && componentHashes.has(`${run.host}/initial`)) {
                assert.equal(run.dom.gridSha256, componentHashes.get(`${run.host}/initial`), `${run.host}/${run.renderer} diverged from Component initially`);
                for (const scenario of updateScenarios) {
                    const component = warmupRuns.find(candidate => candidate.host === run.host && candidate.renderer === "Component");
                    assert.equal(
                        run.updates[scenario.name].dom.gridSha256,
                        componentHashes.get(`${run.host}/${scenario.name}`),
                        `${run.host}/${run.renderer} diverged from Component after ${scenario.name}.\nComponent item: ${component.updates[scenario.name].affectedItemMarkup}\nActual item: ${run.updates[scenario.name].affectedItemMarkup}`);
                }
            }
        }

        for (let run = 1; run <= runCount; run++) {
            const order = run % 2 === 1 ? cases : [...cases].reverse();
            for (const testCase of order) {
                console.log(`Measuring ${testCase.host}/${testCase.renderer}, run ${run} of ${runCount}`);
                measuredRuns.push(await measureRun(browser, testCase.host, testCase.renderer, run));
            }
        }

        for (const run of measuredRuns) {
            if (run.renderer !== "MudBlazor" && componentHashes.has(`${run.host}/initial`)) {
                assert.equal(run.dom.gridSha256, componentHashes.get(`${run.host}/initial`), `${run.host}/${run.renderer} diverged from Component initially`);
                for (const scenario of updateScenarios) {
                    assert.equal(run.updates[scenario.name].dom.gridSha256, componentHashes.get(`${run.host}/${scenario.name}`), `${run.host}/${run.renderer} diverged from Component after ${scenario.name}`);
                }
            }
        }

        const summary = summarizeRuns(measuredRuns, cases);
        const gates = buildGates(summary);
        const errorCount = measuredRuns.reduce((sum, run) => sum + run.errors.length + run.failedResponses.length, 0);
        const reportName = fullMatrix ? "results.json" : `results-smoke-${runCount}.json`;
        const reportPath = path.join(artifactDirectory, reportName);
        const report = {
            timestamp: new Date().toISOString(),
            verdict: fullMatrix && errorCount === 0 ? "MEASURED" : "SMOKE_ONLY",
            limitation: "MudBlazor is an external feature-level baseline, not a DOM-equivalent Nebula variant. WebSocket byte counts include SignalR framing. CDP traces run separately and do not supply timing verdicts. This harness does not measure .NET allocations.",
            environment: {
                architecture: process.arch,
                browserVersion: browser.version(),
                cpus: os.cpus().map(cpu => ({ model: cpu.model, speedMHz: cpu.speed })),
                loadAverage: os.loadavg(),
                logicalCoreCount: os.cpus().length,
                node: process.version,
                platform: process.platform,
                targetFramework,
                totalMemoryBytes: os.totalmem()
            },
            workload: {
                buttonsPerGrid: itemCount,
                coldBrowserContextPerRun: true,
                freshRowDataPerPage: true,
                interactivePrerendering: false,
                order: "Declared order on odd runs and reverse order on even runs",
                runCount,
                updateScenarios: updateScenarios.map(({ name, description }) => ({ name, description })),
                warmupsPerCase: 1
            },
            warmupRuns,
            measuredRuns,
            summary,
            gates,
            errorCount
        };
        await writeFile(reportPath, JSON.stringify(report, null, 2));

        if (traceEnabled) {
            const traces = [];
            for (const testCase of cases) {
                console.log(`Tracing ${testCase.host}/${testCase.renderer}`);
                traces.push(await captureTrace(browser, testCase.host, testCase.renderer));
            }
            report.traces = traces;
            await writeFile(reportPath, JSON.stringify(report, null, 2));
        }

        console.log(JSON.stringify({
            verdict: report.verdict,
            errorCount,
            results: reportPath,
            gates,
            initialPaintMs: Object.fromEntries(Object.entries(summary).map(([name, value]) => [name, value.initialPaintMs])),
            rerenderPaintMs: Object.fromEntries(Object.entries(summary).map(([name, value]) => [name, value.rerenderPaintMs])),
            textUpdatePaintMs: Object.fromEntries(Object.entries(summary).map(([name, value]) => [name, value.textUpdatePaintMs])),
            disabledUpdatePaintMs: Object.fromEntries(Object.entries(summary).map(([name, value]) => [name, value.disabledUpdatePaintMs])),
            parentStatePaintMs: Object.fromEntries(Object.entries(summary).map(([name, value]) => [name, value.parentStatePaintMs]))
        }, null, 2));
    } finally {
        await browser.close();
    }
} finally {
    await stopServer();
}
