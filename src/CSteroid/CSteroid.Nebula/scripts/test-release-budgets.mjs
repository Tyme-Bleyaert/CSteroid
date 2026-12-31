import assert from "node:assert/strict";
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import test from "node:test";
import { checkReleaseBudgets } from "./check-release-budgets.mjs";
import { comparePublishDirectories } from "./measure-publish-size.mjs";

const benchmarkName = "Example.Benchmarks.Render(Kind: Nebula)";

function createFixture(t) {
    const root = mkdtempSync(join(tmpdir(), "nebula-release-budgets-"));
    t.after(() => rmSync(root, { recursive: true, force: true }));

    const stylesheets = { "component.css": 4 };
    const renderAllocations = { [benchmarkName]: 64 };
    const packagePath = join(root, "package.nupkg");
    const renderReportPath = join(root, "render-report.json");
    const publishReportPath = join(root, "publish-report.json");
    writeFileSync(packagePath, "1234567890");
    writeFileSync(join(root, "component.css"), "1234");
    writeFileSync(renderReportPath, JSON.stringify({
        Benchmarks: [{
            FullName: benchmarkName,
            Memory: { BytesAllocatedPerOperation: 64 }
        }]
    }));
    writeFileSync(publishReportPath, JSON.stringify({
        schemaVersion: 1,
        configuration: "Release",
        delta: { sourceBytes: 5, brotliBytes: 2 }
    }));

    return {
        root,
        options: {
            packagePath,
            renderReportPath,
            publishReportPath,
            projectDirectory: root,
            budgets: {
                packageMaxBytes: 10,
                stylesheets,
                renderAllocations,
                publishDelta: { sourceBytes: 5, brotliBytes: 2 }
            }
        }
    };
}

test("release budgets accept artifacts at their limits", t => {
    const { options } = createFixture(t);
    const results = checkReleaseBudgets(options);

    assert.equal(results.length, 5);
    assert.deepEqual(results.map(result => result.actual), [10, 4, 64, 5, 2]);
});

test("release budgets reject oversized files", t => {
    const { root, options } = createFixture(t);
    writeFileSync(join(root, "component.css"), "12345");

    assert.throws(() => checkReleaseBudgets(options), /component\.css used 5 bytes/);
});

test("release budgets reject allocation growth", t => {
    const { options } = createFixture(t);
    options.budgets.renderAllocations[benchmarkName] = 63;

    assert.throws(
        () => checkReleaseBudgets(options),
        /64 allocated bytes per operation; the budget is 63/);
});

test("release budgets reject missing benchmark rows", t => {
    const { options } = createFixture(t);
    options.budgets.renderAllocations["Missing.Benchmark"] = 64;

    assert.throws(() => checkReleaseBudgets(options), /Expected one benchmark named Missing\.Benchmark/);
});

test("release budgets reject publish-size growth", t => {
    const { options } = createFixture(t);
    options.budgets.publishDelta.sourceBytes = 4;

    assert.throws(() => checkReleaseBudgets(options), /publish sourceBytes used 5 bytes/);
});

test("publish comparison normalizes WebAssembly fingerprint hashes", () => {
    const baseline = new Map([
        ["_framework/System.Private.CoreLib.aaaaaaaaaa.wasm", 100],
        ["_framework/System.Private.CoreLib.aaaaaaaaaa.wasm.br", 40],
        ["_framework/System.Private.CoreLib.aaaaaaaaaa.wasm.gz", 50],
        ["_framework/dotnet.js", 10]
    ]);
    const nebula = new Map([
        ["_framework/System.Private.CoreLib.bbbbbbbbbb.wasm", 110],
        ["_framework/System.Private.CoreLib.bbbbbbbbbb.wasm.br", 42],
        ["_framework/System.Private.CoreLib.bbbbbbbbbb.wasm.gz", 52],
        ["_framework/dotnet.js", 10],
        ["_content/CSteroid.Nebula/css/nebula.plain.css", 5]
    ]);

    const result = comparePublishDirectories(baseline, nebula);

    assert.deepEqual(result.delta, { sourceBytes: 15, brotliBytes: 2, totalBytes: 19 });
    assert.deepEqual(result.logicalFiles, [
        {
            path: "_content/CSteroid.Nebula/css/nebula.plain.css",
            baselineBytes: 0,
            nebulaBytes: 5,
            deltaBytes: 5
        },
        {
            path: "_framework/System.Private.CoreLib.wasm",
            baselineBytes: 100,
            nebulaBytes: 110,
            deltaBytes: 10
        },
        {
            path: "_framework/System.Private.CoreLib.wasm.br",
            baselineBytes: 40,
            nebulaBytes: 42,
            deltaBytes: 2
        },
        {
            path: "_framework/System.Private.CoreLib.wasm.gz",
            baselineBytes: 50,
            nebulaBytes: 52,
            deltaBytes: 2
        }
    ]);
});
