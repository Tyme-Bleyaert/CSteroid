# Nebula Gallery

A .NET 10 Interactive Server documentation site for all 17 Nebula components. Each page contains a live example and a parameter table generated from the component's public parameter metadata.

The framework selector supports Plain, Bootstrap 5, Tailwind 4, and Bulma 1. Selection is scoped to the current circuit. Changing the framework recreates the example preview so component state and cached classes do not cross adapters.

This runtime selector is gallery-only. Normal Nebula applications select one framework at build time and call `AddNebula()`.

## Run locally

From the repository root:

```powershell
dotnet run --project examples/Nebula/Nebula.Gallery/Nebula.Gallery.csproj
```

Open `http://localhost:5780`.

## Publish and host

```powershell
dotnet publish examples/Nebula/Nebula.Gallery/Nebula.Gallery.csproj `
  -c Release -o artifacts/nebula-gallery
```

Host the published output with the .NET 10 ASP.NET Core runtime:

```powershell
dotnet artifacts/nebula-gallery/Nebula.Gallery.dll
```

Set `ASPNETCORE_URLS` or use your host's normal ASP.NET Core configuration to choose the listening address. The published application needs no Node.js runtime, package installation, database, or external CSS CDN.

The project references the local Nebula projects. `npm run build:css` in `src/CSteroid/CSteroid.Nebula` regenerates its four profile maps from the canonical catalog. Do not edit files under `Profiles/Generated` directly.

## Browser verification

The verification script reuses the Spike example's existing Playwright installation. From the repository root, run `npm ci` in `examples/Nebula/Nebula.Spike` if its dependencies are not installed, then run:

```powershell
node examples/Nebula/Nebula.Gallery/browser/verify.mjs
```

The check publishes the app, launches it on an isolated local port, visits every component under every framework, checks stylesheet responses and parameter tables, exercises interactions, verifies circuit isolation, and captures screenshots. Node.js and Playwright are not needed to host the published app.
