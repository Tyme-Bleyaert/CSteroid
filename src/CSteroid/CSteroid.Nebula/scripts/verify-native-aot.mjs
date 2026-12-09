import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { mkdir, rm, writeFile } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";

const repositoryRoot = fileURLToPath(new URL("../../../../", import.meta.url));
const artifactRoot = path.join(repositoryRoot, "artifacts", "nebula-m6", "native-aot");
const targetFramework = "net10.0";

function defaultRuntimeIdentifier() {
    const platform = { win32: "win", linux: "linux", darwin: "osx" }[process.platform];
    const architecture = { x64: "x64", arm64: "arm64" }[process.arch];
    if (!platform || !architecture) {
        throw new Error("Pass --rid explicitly for this platform.");
    }
    return `${platform}-${architecture}`;
}

function parseArgs(args) {
    const options = {};
    for (let index = 0; index < args.length; index += 2) {
        const name = args[index];
        const value = args[index + 1];
        if (!value || !["--package", "--package-version", "--rid"].includes(name)) {
            throw new Error("Usage: node scripts/verify-native-aot.mjs --package <nupkg> --package-version <version> [--rid <RID>]");
        }
        options[name] = value;
    }
    if (!options["--package"] || !options["--package-version"]) {
        throw new Error("Both --package and --package-version are required.");
    }
    return {
        packagePath: path.resolve(options["--package"]),
        packageVersion: options["--package-version"],
        runtimeIdentifier: options["--rid"] ?? defaultRuntimeIdentifier()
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

function trimAndAotWarnings(output) {
    return output.split(/\r?\n/).filter(line => /\bwarning (?:IL\d{4}|AOT\d{4})\b/i.test(line));
}

async function writeFixture(root, packagePath, packageVersion, runtimeIdentifier, framework) {
    const version = framework === "Plain" ? "0" : "4";
    const stylesheet = framework === "Tailwind"
        ? "    <NebulaCssStylesheet>wwwroot/app.css</NebulaCssStylesheet>\n"
        : "";
    await write(root, "NativeAotSmoke.csproj", `<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>${targetFramework}</TargetFramework>
    <OutputType>Exe</OutputType>
    <AssemblyName>NativeAotSmoke</AssemblyName>
    <RootNamespace>NativeAotSmoke</RootNamespace>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <PublishAot>true</PublishAot>
    <RuntimeIdentifier>${xml(runtimeIdentifier)}</RuntimeIdentifier>
    <InvariantGlobalization>true</InvariantGlobalization>
    <TrimmerSingleWarn>false</TrimmerSingleWarn>
    <NebulaCssFramework>${framework}</NebulaCssFramework>
    <NebulaCssFrameworkVersion>${version}</NebulaCssFrameworkVersion>
${stylesheet}  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="CSteroid.Nebula" Version="${xml(packageVersion)}" />
  </ItemGroup>
</Project>
`);
    await write(root, "Program.cs", `using CSteroid.Nebula;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddNebula();
var app = builder.Build();
app.MapGet("/", (INebulaProfile profile) =>
{
    var key = new NebulaClassKey(
        NebulaComponent.Button,
        NebulaPart.Root,
        NebulaVariant.Primary,
        NebulaSize.Default,
        NebulaState.None);
    var classes = profile.ResolveClass(in key, "aot-custom px-8 text-gray-950");
    return Results.Text($"{profile.Framework}\\n{profile.StylesheetPath}\\n{classes}");
});
app.Run("http://127.0.0.1:0");
`);
    await write(root, "NuGet.Config", `<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="NebulaM6" value="${xml(path.dirname(packagePath))}" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
`);
    await write(root, "Directory.Build.props", "<Project />\n");
    await write(root, "Directory.Build.targets", "<Project />\n");
    if (framework === "Tailwind") {
        await write(root, "wwwroot/app.css", "@import \"tailwindcss\";\n");
    }
}

async function requestPublishedApplication(executable, cwd) {
    const child = spawn(executable, [], {
        cwd,
        shell: false,
        env: { ...process.env, ASPNETCORE_ENVIRONMENT: "Production" }
    });
    let output = "";
    child.stdout.on("data", chunk => { output += chunk; });
    child.stderr.on("data", chunk => { output += chunk; });
    const exited = new Promise(resolve => child.once("exit", code => resolve(code)));
    try {
        const url = await new Promise((resolve, reject) => {
            const timer = setTimeout(() => reject(new Error(`Native AOT startup timed out.\n${output}`)), 30000);
            child.stdout.on("data", () => {
                const match = output.match(/Now listening on:\s+(http:\/\/127\.0\.0\.1:\d+)/);
                if (match) {
                    clearTimeout(timer);
                    resolve(match[1]);
                }
            });
            child.once("error", error => {
                clearTimeout(timer);
                reject(error);
            });
            child.once("exit", code => {
                clearTimeout(timer);
                reject(new Error(`Native AOT application exited with code ${code}.\n${output}`));
            });
        });
        const response = await fetch(url, { signal: AbortSignal.timeout(10000) });
        assert.equal(response.status, 200);
        return { body: await response.text(), output };
    }
    finally {
        if (child.exitCode === null && child.signalCode === null) {
            child.kill();
        }
        await exited;
        await writeFile(path.join(cwd, "runtime.log"), output, "utf8");
    }
}

function assertProfileResponse(framework, body) {
    const [family, stylesheetPath, classes] = body.split("\n");
    assert.equal(family, framework);
    assert.equal(stylesheetPath, `_content/CSteroid.Nebula/css/nebula.${framework === "Plain" ? "plain" : "tailwind4"}.css`);
    assert.ok(classes.includes("aot-custom"));
    assert.ok(classes.includes("px-8"));
    assert.ok(classes.includes("text-gray-950"));
    if (framework === "Plain") {
        assert.ok(classes.startsWith("nebula-button nebula-button--primary "));
    }
    else {
        assert.ok(classes.startsWith("inline-flex "));
        assert.ok(!classes.includes("text-white"));
        assert.equal(classes.split(" ").filter(value => value === "px-8").length, 1);
    }
}

async function main() {
    const { packagePath, packageVersion, runtimeIdentifier } = parseArgs(process.argv.slice(2));
    await rm(artifactRoot, { recursive: true, force: true });
    await mkdir(artifactRoot, { recursive: true });
    const scenarios = [];
    for (const framework of ["Plain", "Tailwind"]) {
        const root = path.join(artifactRoot, framework.toLowerCase());
        await writeFixture(root, packagePath, packageVersion, runtimeIdentifier, framework);
        const project = path.join(root, "NativeAotSmoke.csproj");
        await run("dotnet", ["restore", project, "--nologo", "-r", runtimeIdentifier], root, "restore.log");
        const publishOutput = await run("dotnet", [
            "publish", project, "-c", "Release", "--no-restore", "--nologo",
            "-p:ContinuousIntegrationBuild=true", "-o", path.join(root, "publish")
        ], root, "publish.log");
        const warnings = trimAndAotWarnings(publishOutput);
        assert.deepEqual(warnings, [], `${framework} Native AOT publish emitted trim or AOT warnings.`);
        const executable = path.join(root, "publish", process.platform === "win32" ? "NativeAotSmoke.exe" : "NativeAotSmoke");
        const runtime = await requestPublishedApplication(executable, path.join(root, "publish"));
        assertProfileResponse(framework, runtime.body);
        scenarios.push({ framework, result: "PASS", warnings, response: runtime.body });
    }

    const report = {
        schemaVersion: 1,
        targetFramework,
        runtimeIdentifier,
        packageVersion,
        scenarios
    };
    const reportPath = path.join(artifactRoot, "report.json");
    await writeFile(reportPath, JSON.stringify(report, null, 2) + "\n", "utf8");
    console.log(JSON.stringify({ reportPath, scenarios }, null, 2));
}

main().catch(error => {
    console.error(error.message);
    process.exitCode = 1;
});
