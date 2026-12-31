import { spawn } from "node:child_process";
import { mkdir, readdir, rm, stat, writeFile } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const repositoryRoot = fileURLToPath(new URL("../../../../", import.meta.url));
const artifactRoot = path.join(repositoryRoot, "artifacts", "nebula-m6", "publish-size");
const targetFramework = "net10.0";

export function comparePublishDirectories(baselineFiles, nebulaFiles) {
    const baselineSummary = summarize(baselineFiles);
    const nebulaSummary = summarize(nebulaFiles);
    const paths = [...new Set([...baselineFiles.keys(), ...nebulaFiles.keys()])]
        .sort((left, right) => left < right ? -1 : left > right ? 1 : 0);
    const files = paths.map(relativePath => {
        const comparisonPath = logicalAssetPath(relativePath);
        const baselineBytes = baselineFiles.get(relativePath) ?? 0;
        const nebulaBytes = nebulaFiles.get(relativePath) ?? 0;
        return {
            path: relativePath,
            comparisonPath,
            baselineBytes,
            nebulaBytes,
            deltaBytes: nebulaBytes - baselineBytes
        };
    }).filter(file => file.deltaBytes !== 0);
    const logicalFiles = new Map();
    for (const file of files) {
        const current = logicalFiles.get(file.comparisonPath) ?? {
            path: file.comparisonPath,
            baselineBytes: 0,
            nebulaBytes: 0
        };
        current.baselineBytes += file.baselineBytes;
        current.nebulaBytes += file.nebulaBytes;
        logicalFiles.set(file.comparisonPath, current);
    }
    for (const file of logicalFiles.values()) {
        file.deltaBytes = file.nebulaBytes - file.baselineBytes;
    }
    const logicalFileComparison = [...logicalFiles.values()]
        .filter(file => file.deltaBytes !== 0)
        .sort((left, right) => left.path < right.path ? -1 : left.path > right.path ? 1 : 0);

    return {
        baseline: baselineSummary,
        nebula: nebulaSummary,
        delta: {
            sourceBytes: nebulaSummary.sourceBytes - baselineSummary.sourceBytes,
            brotliBytes: nebulaSummary.brotliBytes - baselineSummary.brotliBytes,
            totalBytes: nebulaSummary.totalBytes - baselineSummary.totalBytes
        },
        files,
        logicalFiles: logicalFileComparison
    };
}

function logicalAssetPath(relativePath) {
    return relativePath.replace(/\.[a-z0-9]{10}\.wasm(?=\.(?:br|gz)$|$)/, ".wasm");
}

function summarize(files) {
    let sourceBytes = 0;
    let brotliBytes = 0;
    let totalBytes = 0;
    for (const [relativePath, bytes] of files) {
        totalBytes += bytes;
        if (relativePath.endsWith(".br")) {
            brotliBytes += bytes;
        }
        else if (!relativePath.endsWith(".gz")) {
            sourceBytes += bytes;
        }
    }

    return { fileCount: files.size, sourceBytes, brotliBytes, totalBytes };
}

async function readDirectory(root) {
    const files = new Map();
    await visit(root, root, files);
    return files;
}

async function visit(root, directory, files) {
    const entries = await readdir(directory, { withFileTypes: true });
    for (const entry of entries) {
        const absolutePath = path.join(directory, entry.name);
        if (entry.isDirectory()) {
            await visit(root, absolutePath, files);
        }
        else if (entry.isFile()) {
            const relativePath = path.relative(root, absolutePath).split(path.sep).join("/");
            files.set(relativePath, (await stat(absolutePath)).size);
        }
    }
}

async function write(root, relativePath, content) {
    const destination = path.join(root, relativePath);
    await mkdir(path.dirname(destination), { recursive: true });
    await writeFile(destination, content, "utf8");
}

function xml(value) {
    return value.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;").replaceAll('"', "&quot;");
}

async function writeFixture(root, packagePath, packageVersion, includeNebula) {
    const nebulaReference = includeNebula
        ? `    <PackageReference Include="CSteroid.Nebula" Version="${xml(packageVersion)}" />\n`
        : "";
    await write(root, "PublishSize.csproj", `<Project Sdk="Microsoft.NET.Sdk.BlazorWebAssembly">
  <PropertyGroup>
    <TargetFramework>${targetFramework}</TargetFramework>
    <AssemblyName>PublishSize</AssemblyName>
    <RootNamespace>PublishSize</RootNamespace>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <PublishTrimmed>true</PublishTrimmed>
    <InvariantGlobalization>true</InvariantGlobalization>
    <NebulaCssFramework>Plain</NebulaCssFramework>
    <NebulaCssFrameworkVersion>0</NebulaCssFrameworkVersion>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="10.0.13" />
${nebulaReference}  </ItemGroup>
</Project>
`);

    const nebulaUsing = includeNebula ? "using CSteroid.Nebula;\n" : "";
    const registration = includeNebula
        ? "builder.Services.AddNebula();\n"
        : "";
    await write(root, "Program.cs", `${nebulaUsing}using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PublishSize;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
${registration}await builder.Build().RunAsync();
`);
    await write(root, "App.razor", includeNebula ? fullCatalog : "<h1>Publish-size baseline</h1>\n");
    await write(root, "wwwroot/index.html", "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>Publish size</title></head><body><div id=\"app\"></div><script src=\"_framework/blazor.webassembly.js\"></script></body></html>\n");
    await write(root, "wwwroot/app.css", "html { font-family: sans-serif; }\n");
}

const fullCatalog = `@using CSteroid.Nebula
@using Microsoft.AspNetCore.Components.Web
<HeadContent>
<NebulaStyles />
</HeadContent>
<NebulaAlert Text="Alert" />
<NebulaBadge Text="Badge" />
<NebulaButton Text="Press me" OnClick="RegisterClick" />
<output id="click-count">@_clickCount</output>
<NebulaButton Text="Open modal" OnClick="() => _modalOpen = true" />
<NebulaCard><ChildContent>Card</ChildContent></NebulaCard>
<NebulaCheckbox @bind-Value="_booleanValue" Label="Checkbox" />
<NebulaDisclosure>
    <TriggerContent>Disclosure</TriggerContent>
    <ContentTemplate Context="panel">Details</ContentTemplate>
</NebulaDisclosure>
<NebulaModal @bind-Open="_modalOpen" AccessibleName="Modal">
    <ChildContent Context="dialog">Modal</ChildContent>
</NebulaModal>
<output id="modal-state">@_modalOpen</output>
<NebulaNavigationLink Href="/" Text="Home" />
<NebulaProgress Value="50" Label="Progress" />
<NebulaRadio @bind-Value="_stringValue" Name="choice" Option="one" Label="One" />
<NebulaSelect @bind-Value="_stringValue" Label="Select"><option value="one">One</option></NebulaSelect>
<NebulaSpinner Label="Loading" />
<NebulaSwitch @bind-Value="_booleanValue" Label="Switch" />
<NebulaTabs Label="Tabs" />
<NebulaTextArea @bind-Value="_stringValue" Label="Notes" />
<NebulaTextInput @bind-Value="_stringValue" Label="Name" />
<NebulaTooltip Text="Help"><span>Hover</span></NebulaTooltip>

@code {
    private int _clickCount;
    private bool _modalOpen;
    private bool _booleanValue;
    private string? _stringValue;

    private void RegisterClick()
    {
        _clickCount++;
    }
}
`;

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
}

function parseArgs(args) {
    const options = {};
    for (let index = 0; index < args.length; index += 2) {
        const name = args[index];
        const value = args[index + 1];
        if (!value || !["--package", "--package-version"].includes(name)) {
            throw new Error("Usage: node scripts/measure-publish-size.mjs --package <nupkg> --package-version <version>");
        }
        options[name] = value;
    }
    if (!options["--package"] || !options["--package-version"]) {
        throw new Error("Both --package and --package-version are required.");
    }
    return {
        packagePath: path.resolve(options["--package"]),
        packageVersion: options["--package-version"]
    };
}

async function main() {
    const { packagePath, packageVersion } = parseArgs(process.argv.slice(2));
    await rm(artifactRoot, { recursive: true, force: true });
    await mkdir(artifactRoot, { recursive: true });
    await write(artifactRoot, "Directory.Build.props", "<Project />\n");
    await write(artifactRoot, "Directory.Build.targets", "<Project />\n");
    await write(artifactRoot, "NuGet.Config", `<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="globalPackagesFolder" value="${xml(path.join(artifactRoot, "nuget-packages"))}" />
  </config>
  <packageSources>
    <clear />
    <add key="NebulaM6" value="${xml(path.dirname(packagePath))}" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
`);

    for (const name of ["baseline", "nebula"]) {
        const root = path.join(artifactRoot, name);
        await writeFixture(root, packagePath, packageVersion, name === "nebula");
        const project = path.join(root, "PublishSize.csproj");
        await run("dotnet", ["restore", project, "--nologo"], root, "restore.log");
        await run("dotnet", [
            "publish", project, "-c", "Release", "--no-restore", "--nologo",
            "-p:ContinuousIntegrationBuild=true", "-o", path.join(root, "publish")
        ], root, "publish.log");
    }

    const comparison = comparePublishDirectories(
        await readDirectory(path.join(artifactRoot, "baseline", "publish", "wwwroot")),
        await readDirectory(path.join(artifactRoot, "nebula", "publish", "wwwroot")));
    const report = {
        schemaVersion: 1,
        configuration: "Release",
        targetFramework,
        packageVersion,
        ...comparison
    };
    const reportPath = path.join(artifactRoot, "report.json");
    await writeFile(reportPath, JSON.stringify(report, null, 2) + "\n", "utf8");
    console.log(JSON.stringify({ reportPath, ...report.delta }, null, 2));
}

if (process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href) {
    main().catch(error => {
        console.error(error.message);
        process.exitCode = 1;
    });
}
