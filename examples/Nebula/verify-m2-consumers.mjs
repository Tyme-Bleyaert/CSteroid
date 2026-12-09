import assert from "node:assert/strict";
import { createHash } from "node:crypto";
import { spawn } from "node:child_process";
import { access, appendFile, mkdir, readFile, readdir, rm, writeFile } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";

const repositoryRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
const artifactRoot = path.join(repositoryRoot, "artifacts", "nebula-m2", "consumers");
const packageDirectory = path.join(repositoryRoot, "artifacts", "nebula-m2", "packages");
const nebulaProject = path.join(repositoryRoot, "src", "CSteroid", "CSteroid.Nebula", "CSteroid.Nebula.csproj");
const buildTargets = path.join(nebulaProject, "..", "CSteroid.Nebula.ProjectReference.targets");
const targetFramework = process.env.NEBULA_TFM ?? "net10.0";
const modes = ["project", "package"];
/**
 * @typedef {"Plain" | "Bootstrap" | "Tailwind" | "Bulma"} Framework
 * @typedef {"Bootstrap" | "Tailwind" | "Bulma"} DetectedFramework
 * @typedef {"server" | "wasm" | "auto" | "shared"} Layout
 * @typedef {{ kind: "explicit", framework: Framework }} ExplicitSelection
 * @typedef {{ kind: "automatic", framework: DetectedFramework }} AutomaticSelection
 * @typedef {ExplicitSelection | AutomaticSelection} Selection
 * @typedef {{ kind: "none" }} NoEvidence
 * @typedef {{ kind: "host", markup: string }} HostEvidence
 * @typedef {{ kind: "stylesheet", path: string, content: string }} StylesheetEvidence
 * @typedef {NoEvidence | HostEvidence | StylesheetEvidence} Evidence
 * @typedef {{ name: string, layout: Layout, selection: ExplicitSelection, replacement?: never }} CleanScenario
 * @typedef {{ name: string, layout: "server" | "wasm", selection: AutomaticSelection, replacement: AutomaticSelection }} DetectedScenario
 * @typedef {CleanScenario | DetectedScenario} Scenario
 * @typedef {{
 *     kind: "explicit" | "automatic",
 *     framework: Framework,
 *     asset: string,
 *     properties: { framework?: string, version?: string, stylesheet?: string },
 *     evidence: Evidence
 * }} SelectionPlan
 * @typedef {{
 *     entryProject: string,
 *     generatedProjects: string[],
 *     silentProjects: string[],
 *     incremental?: { programFile: string, replaceSelection: (next: AutomaticSelection) => Promise<void> }
 * }} Fixture
 */
const scenarios = [
    { name: "server", layout: "server", selection: { kind: "explicit", framework: "Plain" } },
    { name: "wasm", layout: "wasm", selection: { kind: "explicit", framework: "Tailwind" } },
    { name: "bulma-wasm", layout: "wasm", selection: { kind: "explicit", framework: "Bulma" } },
    { name: "auto", layout: "auto", selection: { kind: "explicit", framework: "Bootstrap" } },
    { name: "shared", layout: "shared", selection: { kind: "explicit", framework: "Plain" } },
    {
        name: "detected-server",
        layout: "server",
        selection: { kind: "automatic", framework: "Bootstrap" },
        replacement: { kind: "automatic", framework: "Bulma" }
    },
    {
        name: "detected-wasm",
        layout: "wasm",
        selection: { kind: "automatic", framework: "Tailwind" },
        replacement: { kind: "automatic", framework: "Bootstrap" }
    }
];
const stylesheetPath = "wwwroot/css/app.css";
const tailwindStylesheet = {
    kind: "stylesheet",
    path: stylesheetPath,
    content: '@import "tailwindcss";\n'
};
const bulmaStylesheet = {
    kind: "stylesheet",
    path: stylesheetPath,
    content: "/*! bulma.io v1.0.4 | MIT License */\n"
};
const frameworks = {
    Plain: {
        version: "",
        asset: "plain",
        explicitEvidence: { kind: "none" }
    },
    Bootstrap: {
        version: "5",
        asset: "bootstrap5",
        explicitEvidence: {
            kind: "host",
            markup: '<link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css">'
        },
        automaticEvidence: {
            kind: "stylesheet",
            path: stylesheetPath,
            content: "/*! Bootstrap v5.3.3 | MIT License */\n"
        }
    },
    Tailwind: {
        version: "4",
        asset: "tailwind4",
        explicitEvidence: tailwindStylesheet,
        automaticEvidence: tailwindStylesheet
    },
    Bulma: {
        version: "1",
        asset: "bulma1",
        explicitEvidence: bulmaStylesheet,
        automaticEvidence: bulmaStylesheet
    }
};
const allAssets = Object.values(frameworks).map(framework => framework.asset);
const report = [];

/**
 * @param {Selection} selection
 * @returns {SelectionPlan}
 */
function planFor(selection) {
    const framework = frameworks[selection.framework];
    const evidence = selection.kind === "explicit"
        ? framework.explicitEvidence
        : framework.automaticEvidence;
    assert.ok(evidence, `${selection.kind} selection does not support ${selection.framework}`);
    const properties = selection.kind === "explicit"
        ? { framework: selection.framework, version: framework.version }
        : {};
    if (evidence.kind === "stylesheet") {
        properties.stylesheet = evidence.path;
    }
    return {
        kind: selection.kind,
        framework: selection.framework,
        asset: framework.asset,
        properties,
        evidence
    };
}

function xml(value) {
    return value.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;").replaceAll('"', "&quot;");
}

async function write(root, relativePath, content) {
    const destination = path.join(root, relativePath);
    await mkdir(path.dirname(destination), { recursive: true });
    await writeFile(destination, content, "utf8");
}

function reference(mode) {
    return mode === "package"
        ? '    <PackageReference Include="CSteroid.Nebula" Version="1.0.0-m2" />'
        : `    <ProjectReference Include="${xml(nebulaProject)}" />`;
}

function project(sdk, body) {
    return `<Project Sdk="${sdk}">

  <PropertyGroup>
    <TargetFramework>${targetFramework}</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
${body}
  </ItemGroup>

</Project>
`;
}

function registrationSource() {
    return "builder.Services.AddNebula();";
}

function aspnetPackageVersion() {
    return targetFramework === "net8.0" ? "8.0.22" : "10.0.13";
}

function wasmReferences(mode) {
    return `${reference(mode)}\n    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="${aspnetPackageVersion()}" />`;
}

async function writeServer(root, mode, plan) {
    await write(root, "Server/Server.csproj", project("Microsoft.NET.Sdk.Web", reference(mode)));
    await write(root, "Server/Program.cs", `using CSteroid.Nebula;
using Server;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
${registrationSource(plan.framework)}
var app = builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.Run();
`);
    await write(root, "Server/App.razor", `@using CSteroid.Nebula
<!DOCTYPE html>
<html lang="en">
<head><meta charset="utf-8" /><NebulaStyles /><title>M2 Server</title></head>
<body><NebulaButton>Server consumer</NebulaButton></body>
</html>
`);
    if (plan.evidence.kind === "stylesheet") {
        await write(root, path.join("Server", plan.evidence.path), plan.evidence.content);
    }
    return {
        entryProject: "Server/Server.csproj",
        generatedProjects: ["Server"],
        silentProjects: [],
        ...incrementalFor(root, "Server", plan)
    };
}

async function writeWasm(root, mode, plan) {
    await write(root, "Wasm/Wasm.csproj", project("Microsoft.NET.Sdk.BlazorWebAssembly", wasmReferences(mode)));
    await write(root, "Wasm/Program.cs", `using CSteroid.Nebula;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Wasm;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
${registrationSource(plan.framework)}
await builder.Build().RunAsync();
`);
    await write(root, "Wasm/App.razor", `@using CSteroid.Nebula
<NebulaStyles />
<NebulaButton>WASM consumer</NebulaButton>
`);
    await write(root, "Wasm/wwwroot/index.html", '<!DOCTYPE html><html lang="en"><head><meta charset="utf-8" /></head><body><div id="app"></div><script src="_framework/blazor.webassembly.js"></script></body></html>\n');
    if (plan.evidence.kind === "stylesheet") {
        await write(root, path.join("Wasm", plan.evidence.path), plan.evidence.content);
    }
    return {
        entryProject: "Wasm/Wasm.csproj",
        generatedProjects: ["Wasm"],
        silentProjects: [],
        ...incrementalFor(root, "Wasm", plan)
    };
}

async function writeAuto(root, mode, plan) {
    const hostEvidence = plan.evidence.kind === "host" ? `${plan.evidence.markup}\n` : "";
    await write(root, "Auto.Client/Auto.Client.csproj", project("Microsoft.NET.Sdk.BlazorWebAssembly", wasmReferences(mode)));
    await write(root, "Auto.Client/Program.cs", `using CSteroid.Nebula;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
${registrationSource(plan.framework)}
await builder.Build().RunAsync();
`);
    await write(root, "Auto.Client/App.razor", `@using CSteroid.Nebula
${hostEvidence}<NebulaButton>Auto client consumer</NebulaButton>
`);

    await write(root, "Auto/Auto.csproj", project(
        "Microsoft.NET.Sdk.Web",
        `${reference(mode)}\n    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly.Server" Version="${aspnetPackageVersion()}" />\n    <ProjectReference Include="../Auto.Client/Auto.Client.csproj" />`));
    await write(root, "Auto/Program.cs", `using Auto;
using CSteroid.Nebula;
using ClientApp = Auto.Client.App;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
${registrationSource(plan.framework)}
var app = builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(ClientApp).Assembly);
app.Run();
`);
    await write(root, "Auto/App.razor", `@using CSteroid.Nebula
<!DOCTYPE html>
<html lang="en">
<head><meta charset="utf-8" />${hostEvidence}<NebulaStyles /><title>M2 Auto</title></head>
<body><NebulaButton>Auto server consumer</NebulaButton><script src="_framework/blazor.web.js"></script></body>
</html>
`);
    return {
        entryProject: "Auto/Auto.csproj",
        generatedProjects: ["Auto", "Auto.Client"],
        silentProjects: []
    };
}

async function writeShared(root, mode, plan) {
    await write(root, "Shared/Shared.csproj", project("Microsoft.NET.Sdk.Razor", reference(mode)));
    await write(root, "Shared/SharedWidget.razor", `@using CSteroid.Nebula
<NebulaButton>Shared RCL consumer</NebulaButton>
`);
    await write(root, "Host/Host.csproj", project(
        "Microsoft.NET.Sdk.Web",
        '    <ProjectReference Include="../Shared/Shared.csproj" />'));
    await write(root, "Host/Program.cs", `using CSteroid.Nebula;
using Host;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
${registrationSource(plan.framework)}
var app = builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.Run();
`);
    await write(root, "Host/App.razor", `@using CSteroid.Nebula
@using Shared
<!DOCTYPE html>
<html lang="en">
<head><meta charset="utf-8" /><NebulaStyles /><title>M2 shared RCL</title></head>
<body><SharedWidget /></body>
</html>
`);
    return {
        entryProject: "Host/Host.csproj",
        generatedProjects: ["Host"],
        silentProjects: ["Shared"]
    };
}

const fixtureWriters = {
    server: writeServer,
    wasm: writeWasm,
    auto: writeAuto,
    shared: writeShared
};

/** @param {SelectionPlan} plan */
function incrementalFor(root, projectName, plan) {
    if (plan.kind !== "automatic") return {};
    return {
        incremental: {
            programFile: path.join(projectName, "Program.cs"),
            replaceSelection: next => replaceAutomaticSelection(root, projectName, plan, planFor(next))
        }
    };
}

/** @param {SelectionPlan} currentPlan @param {SelectionPlan} nextPlan */
async function replaceAutomaticSelection(root, projectName, currentPlan, nextPlan) {
    assert.equal(currentPlan.kind, "automatic");
    assert.equal(nextPlan.kind, "automatic");
    assert.equal(currentPlan.evidence.kind, "stylesheet");
    assert.equal(nextPlan.evidence.kind, "stylesheet");
    assert.equal(currentPlan.evidence.path, nextPlan.evidence.path);
    await replaceOne(
        root,
        path.join(projectName, currentPlan.evidence.path),
        currentPlan.evidence.content,
        nextPlan.evidence.content);
}

async function replaceOne(root, relativePath, previous, replacement) {
    const file = path.join(root, relativePath);
    const content = await readFile(file, "utf8");
    const previousCount = content.split(previous).length - 1;
    const replacementCount = content.split(replacement).length - 1;
    if (previousCount === 0 && replacementCount === 1) return;
    assert.equal(previousCount, 1, `${file} must contain exactly one previous value`);
    assert.equal(replacementCount, 0, `${file} already contains an unexpected replacement value`);
    await writeFile(file, content.replace(previous, replacement), "utf8");
}

/**
 * @param {string} root
 * @param {"project" | "package"} mode
 * @param {Layout} layout
 * @param {SelectionPlan} plan
 * @returns {Promise<Fixture>}
 */
async function writeFixture(root, mode, layout, plan) {
    const family = plan.properties.framework
        ? `    <NebulaCssFramework>${plan.properties.framework}</NebulaCssFramework>\n`
        : "";
    const version = plan.properties.version
        ? `    <NebulaCssFrameworkVersion>${plan.properties.version}</NebulaCssFrameworkVersion>\n`
        : "";
    const stylesheet = plan.properties.stylesheet
        ? `    <NebulaCssStylesheet>${plan.properties.stylesheet}</NebulaCssStylesheet>\n`
        : "";
    await write(root, "Directory.Build.props", `<Project>
  <PropertyGroup>
${family}${version}${stylesheet}    <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
    <CompilerGeneratedFilesOutputPath>$(MSBuildProjectDirectory)/obj/generated</CompilerGeneratedFilesOutputPath>
  </PropertyGroup>
</Project>
`);
    if (mode === "project") {
        await write(root, "Directory.Build.targets", `<Project>\n  <Import Project="${xml(buildTargets)}" />\n</Project>\n`);
    }

    const localSource = mode === "package"
        ? `    <add key="NebulaM2" value="${xml(packageDirectory)}" />\n`
        : "";
    await write(root, "NuGet.Config", `<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="globalPackagesFolder" value="${xml(path.join(artifactRoot, "nuget-packages"))}" />
  </config>
  <packageSources>
    <clear />
${localSource}    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
`);

    return fixtureWriters[layout](root, mode, plan);
}

async function run(command, args, cwd, logName) {
    const result = await new Promise((resolve, reject) => {
        const child = spawn(command, args, { cwd, shell: false });
        let output = "";
        child.stdout.on("data", chunk => { output += chunk; });
        child.stderr.on("data", chunk => { output += chunk; });
        child.on("error", reject);
        child.on("exit", code => resolve({ code, output }));
    });
    await writeFile(path.join(cwd, logName), result.output, "utf8");
    if (result.code !== 0) {
        throw new Error(`${command} ${args.join(" ")} failed in ${cwd}.\n${result.output}`);
    }
    return result.output;
}

/** @param {Fixture} fixture */
async function buildFixture(root, fixture, logName) {
    const output = await run(
        "dotnet",
        ["build", fixture.entryProject, "-c", "Release", "--no-restore", "-p:ContinuousIntegrationBuild=true"],
        root,
        logName);
    assert.ok(!/CS8032|CS9057|NEB007|NEB008/.test(output), output);
    return output;
}

async function exists(filePath) {
    try {
        await access(filePath);
        return true;
    } catch {
        return false;
    }
}

function expectedGeneratedPath(root, projectName) {
    return path.join(
        root,
        projectName,
        "obj",
        "generated",
        "CSteroid.Nebula.Generator",
        "CSteroid.Nebula.Generator.NebulaGenerator",
        "Nebula.g.cs");
}

async function generatedPath(root, projectName) {
    const generatedRoot = path.join(root, projectName, "obj", "generated");
    const matches = [];
    if (await exists(generatedRoot)) {
        const pending = [generatedRoot];
        while (pending.length > 0) {
            const directory = pending.pop();
            for (const entry of await readdir(directory, { withFileTypes: true })) {
                const item = path.join(directory, entry.name);
                if (entry.isDirectory()) pending.push(item);
                if (entry.isFile() && entry.name === "Nebula.g.cs") matches.push(item);
            }
        }
    }
    assert.equal(matches.length, 1, `Expected one generated Nebula file below ${generatedRoot}. Found ${matches.join(", ")}`);
    return matches[0];
}

/** @param {SelectionPlan} plan */
async function assertGenerated(root, projectName, plan) {
    const file = await generatedPath(root, projectName);
    const source = await readFile(file, "utf8");
    assert.match(source, /internal sealed class GeneratedNebulaProfile/);
    assert.match(source, /IServiceCollection AddNebula\(/);
    assert.ok(source.includes(`NebulaFramework.${plan.framework}`), `${projectName} did not select ${plan.framework}`);
    for (const framework of Object.keys(frameworks).filter(item => item !== plan.framework)) {
        assert.ok(!source.includes(`NebulaFramework.${framework}`), `${projectName} emitted an unselected ${framework} framework`);
    }
    assert.ok(source.includes(`_content/CSteroid.Nebula/css/nebula.${plan.asset}.css`));
    for (const asset of allAssets.filter(item => item !== plan.asset)) {
        assert.ok(!source.includes(`nebula.${asset}.css`), `${projectName} emitted an unselected ${asset} asset`);
    }
    return { file: path.relative(root, file), sha256: createHash("sha256").update(source).digest("hex") };
}

async function assertAnalyzerCount(root, entryProject) {
    const result = await run(
        "dotnet",
        ["msbuild", entryProject, "-nologo", "-getItem:Analyzer", "-p:Configuration=Release"],
        root,
        "analyzers.json");
    const items = JSON.parse(result).Items.Analyzer;
    const generatorItems = items.filter(item => item.Identity.endsWith("CSteroid.Nebula.Generator.dll"));
    assert.equal(generatorItems.length, 1, `${entryProject} must load exactly one Nebula generator`);
}

async function assertNoModelGeneratorDependency(root, projectName) {
    const assets = JSON.parse(await readFile(path.join(root, projectName, "obj", "project.assets.json"), "utf8"));
    const unexpected = Object.keys(assets.libraries).filter(name =>
        name.startsWith("CSteroid.Generator") || name.startsWith("CSteroid.Core/"));
    assert.deepEqual(unexpected, []);
}

/**
 * @param {string} root
 * @param {Fixture} fixture
 * @param {SelectionPlan} plan
 */
async function assertGeneratedProjects(root, fixture, plan) {
    const generated = [];
    for (const projectName of fixture.generatedProjects) {
        generated.push(await assertGenerated(root, projectName, plan));
    }
    for (const record of generated.slice(1)) {
        assert.equal(record.sha256, generated[0].sha256, "Generated projects emitted different adapters");
    }
    for (const projectName of fixture.silentProjects) {
        assert.ok(!(await exists(expectedGeneratedPath(root, projectName))), `${projectName} emitted a host profile`);
    }
    return generated;
}

/**
 * @param {"project" | "package"} mode
 * @param {Scenario} scenario
 */
async function verifyScenario(mode, scenario) {
    const automatic = scenario.selection.kind === "automatic";
    if (automatic && mode !== "package") return null;
    const root = path.join(artifactRoot, mode, scenario.name);
    const plan = planFor(scenario.selection);
    console.log(`Verifying ${mode}/${scenario.name}`);
    const fixture = await writeFixture(root, mode, scenario.layout, plan);
    if (automatic) {
        const props = await readFile(path.join(root, "Directory.Build.props"), "utf8");
        assert.ok(props.includes("<NebulaCssStylesheet>"), "Automatic detection needs declared stylesheet evidence");
        assert.ok(!props.includes("<NebulaCssFramework>"), "Automatic detection must not declare a framework");
        assert.ok(!props.includes("<NebulaCssFrameworkVersion>"), "Automatic detection must not declare a framework version");
    }
    await run(
        "dotnet",
        ["restore", fixture.entryProject, "--force", "--no-cache", "-p:ContinuousIntegrationBuild=true"],
        root,
        "restore.log");
    const cleanOutput = await buildFixture(root, fixture, "build.log");
    if (automatic) assert.ok(!/NEB00[1-5]/.test(cleanOutput), cleanOutput);

    const generated = await assertGeneratedProjects(root, fixture, plan);
    await assertAnalyzerCount(root, fixture.entryProject);
    if (mode === "package") {
        await assertNoModelGeneratorDependency(root, path.dirname(fixture.entryProject));
    }
    const result = { mode, scenario: scenario.name, framework: plan.framework, generated };
    if (!automatic) return result;

    const incremental = fixture.incremental;
    const replacement = scenario.replacement;
    assert.ok(incremental, `${scenario.name} needs layout-owned incremental support`);
    assert.ok(replacement, `${scenario.name} needs a replacement selection`);
    await appendFile(
        path.join(root, incremental.programFile),
        "\ninternal sealed class NebulaUnrelatedEdit { }\n",
        "utf8");
    const unrelatedOutput = await buildFixture(root, fixture, "build-unrelated.log");
    assert.ok(!/NEB00[1-5]/.test(unrelatedOutput), unrelatedOutput);
    const unrelatedGenerated = await assertGeneratedProjects(root, fixture, plan);
    assert.deepEqual(unrelatedGenerated, generated, "An unrelated C# edit changed the generated adapter");

    await incremental.replaceSelection(replacement);
    const switchOutput = await buildFixture(root, fixture, "build-switch.log");
    assert.ok(!/NEB00[1-5]/.test(switchOutput), switchOutput);
    const replacementGenerated = await assertGeneratedProjects(root, fixture, planFor(replacement));
    assert.deepEqual(
        replacementGenerated.map(record => record.file),
        generated.map(record => record.file),
        "Evidence replacement changed the generated file layout");
    for (let index = 0; index < generated.length; index++) {
        assert.notEqual(replacementGenerated[index].sha256, generated[index].sha256, "Evidence replacement did not change the adapter");
    }
    result.incremental = {
        unrelatedEdit: unrelatedGenerated,
        evidenceSwitch: replacementGenerated
    };
    return result;
}

await rm(artifactRoot, { recursive: true, force: true });
await mkdir(artifactRoot, { recursive: true });

for (const mode of modes) {
    for (const scenario of scenarios) {
        const result = await verifyScenario(mode, scenario);
        if (result) report.push(result);
    }
}

const incrementalBuilds = report.reduce((count, entry) => count + (entry.incremental ? 2 : 0), 0);
assert.equal(report.length, 12, "Unexpected clean consumer scenario count");
assert.equal(incrementalBuilds, 4, "Unexpected incremental build count");
await writeFile(path.join(artifactRoot, "results.json"), JSON.stringify(report, null, 2));
console.log(`Verified ${report.length} clean consumer scenarios and ${incrementalBuilds} incremental builds. Results: ${path.join(artifactRoot, "results.json")}`);
