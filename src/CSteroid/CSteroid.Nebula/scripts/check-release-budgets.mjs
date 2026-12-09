import { readFileSync, statSync } from "node:fs";
import { isAbsolute, resolve } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const defaultProjectDirectory = fileURLToPath(new URL("../", import.meta.url));

export function loadBudgets() {
    return JSON.parse(readFileSync(
        new URL("../release-budgets.json", import.meta.url),
        "utf8"));
}

export function checkReleaseBudgets({
    packagePath,
    renderReportPath,
    publishReportPath,
    budgets = loadBudgets(),
    projectDirectory = defaultProjectDirectory
}) {
    const results = [checkFile("package", packagePath, budgets.packageMaxBytes)];

    for (const [relativePath, maxBytes] of Object.entries(budgets.stylesheets)) {
        results.push(checkFile(
            relativePath,
            resolve(projectDirectory, relativePath),
            maxBytes));
    }

    if (renderReportPath) {
        results.push(...checkRenderAllocations(renderReportPath, budgets.renderAllocations));
    }

    if (publishReportPath) {
        results.push(...checkPublishDelta(publishReportPath, budgets.publishDelta));
    }

    return results;
}

function checkFile(name, path, maxBytes) {
    const actualBytes = statSync(path).size;
    assertWithinBudget(name, actualBytes, maxBytes, "bytes");
    return { name, actual: actualBytes, maximum: maxBytes, unit: "bytes" };
}

function checkRenderAllocations(reportPath, allocationBudgets) {
    const report = JSON.parse(readFileSync(reportPath, "utf8"));
    if (!Array.isArray(report.Benchmarks)) {
        throw new Error("The BenchmarkDotNet report has no Benchmarks array. Use the fulljson exporter.");
    }

    return Object.entries(allocationBudgets).map(([fullName, maxBytes]) => {
        const matches = report.Benchmarks.filter(benchmark => benchmark.FullName === fullName);
        if (matches.length !== 1) {
            throw new Error(`Expected one benchmark named ${fullName}, found ${matches.length}.`);
        }

        const actualBytes = matches[0].Memory?.BytesAllocatedPerOperation;
        if (!Number.isFinite(actualBytes)) {
            throw new Error(`Benchmark ${fullName} has no allocation measurement.`);
        }

        assertWithinBudget(fullName, actualBytes, maxBytes, "allocated bytes per operation");
        return {
            name: fullName,
            actual: actualBytes,
            maximum: maxBytes,
            unit: "allocated bytes per operation"
        };
    });
}

function checkPublishDelta(reportPath, publishBudgets) {
    const report = JSON.parse(readFileSync(reportPath, "utf8"));
    if (report.schemaVersion !== 1 || report.configuration !== "Release" || !report.delta) {
        throw new Error("The publish report must use schema version 1 and contain a Release delta.");
    }

    return Object.entries(publishBudgets).map(([name, maxBytes]) => {
        const actualBytes = report.delta[name];
        if (!Number.isFinite(actualBytes)) {
            throw new Error(`The publish report has no numeric ${name} delta.`);
        }

        assertWithinBudget(`publish ${name}`, actualBytes, maxBytes, "bytes");
        return { name: `publish ${name}`, actual: actualBytes, maximum: maxBytes, unit: "bytes" };
    });
}

function assertWithinBudget(name, actual, maximum, unit) {
    if (actual > maximum) {
        throw new Error(`${name} used ${actual} ${unit}; the budget is ${maximum}.`);
    }
}

function parseArgs(args) {
    const options = {};
    for (let index = 0; index < args.length; index += 2) {
        const name = args[index];
        const value = args[index + 1];
        if (!value || !["--package", "--render-report", "--publish-report"].includes(name)) {
            throw new Error("Usage: node scripts/check-release-budgets.mjs --package <nupkg> [--render-report <full.json>] [--publish-report <report.json>]");
        }

        options[name] = value;
    }

    if (!options["--package"]) {
        throw new Error("The --package argument is required.");
    }

    return {
        packagePath: absolutePath(options["--package"]),
        renderReportPath: options["--render-report"]
            ? absolutePath(options["--render-report"])
            : undefined,
        publishReportPath: options["--publish-report"]
            ? absolutePath(options["--publish-report"])
            : undefined
    };
}

function absolutePath(path) {
    return isAbsolute(path) ? path : resolve(process.cwd(), path);
}

function main() {
    const results = checkReleaseBudgets(parseArgs(process.argv.slice(2)));
    for (const result of results) {
        console.log(`PASS ${result.name}: ${result.actual}/${result.maximum} ${result.unit}`);
    }
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
    try {
        main();
    }
    catch (error) {
        console.error(`FAIL ${error.message}`);
        process.exitCode = 1;
    }
}
