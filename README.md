# LaneOracle

LaneOracle is a static Dota 2 draft coaching assistant for solo-queue ranked players. The v1 app is a .NET 10 Blazor WebAssembly Standalone SPA that loads a checked-in meta snapshot and recommends heroes without any runtime API calls.

The current app covers the tracer bullet: the app shell, the Draft-Mirror Arena header, the empty-board meta shortlist, the core ranking engine, and the first unit and E2E test suites.

## Requirements

- .NET SDK 10.0.404 or later in the 10.0 feature band. `global.json` pins the SDK and enables the `dotnet test` Microsoft.Testing.Platform runner.
- Node.js 24 or later and npm.
- A Chromium build for Playwright (`npx playwright install chromium`).

If an older SDK lives in `C:\Program Files\dotnet`, put the .NET 10 install ahead of it for the session, or install the .NET 10 SDK machine-wide:

```powershell
$env:PATH = "$env:USERPROFILE\.dotnet;$env:PATH"
dotnet --version
```

## Layout

- `src/LaneOracle.Core` holds the domain model, snapshot contracts, and the public recommendation entry point (`RecommendationEngine.Evaluate`). The JSON contract uses a source-generated serializer context so it stays safe under IL trimming.
- `src/LaneOracle.Web` is the Blazor WebAssembly Standalone app. It is published with IL trimming enabled and AOT disabled.
- `tests/LaneOracle.Core.Tests` is the xUnit v3 suite.
- `tests/e2e` is the Playwright TypeScript suite. The shared `DraftArenaPage` page object lives in `pages/` and uses only `getByRole` and `data-testid` locators.
- `src/LaneOracle.Web/wwwroot/data/meta-snapshot.json` is the checked-in seed snapshot. `src/LaneOracle.Web/wwwroot/assets` holds the mirrored hero portraits and innate ability icons.

## Build

```powershell
npm install
npm run build:css
dotnet build LaneOracle.slnx
```

`npm run build:css` compiles `src/LaneOracle.Web/Styles/app.css` with the Tailwind CSS v4 CLI into `src/LaneOracle.Web/wwwroot/css/app.css`. That output is generated and ignored by git, so run it before `dotnet run` or `dotnet publish`.

## Run locally

Start the Tailwind watcher in one terminal and the app in another, then open the `http://127.0.0.1:<port>` URL printed by `WasmAppHost`:

```powershell
npm run watch:css
dotnet run --project src/LaneOracle.Web
```

To inspect the published Release bundle on a fixed port (`http://127.0.0.1:4173`), run:

```powershell
npm run build
npm run serve:release
```

## Test

```powershell
dotnet test --solution LaneOracle.slnx
npm run test:e2e
```

`npm run test:e2e` runs `npm run build` first, which compiles the CSS and publishes the trimmed Release bundle to `artifacts/publish`. Playwright then serves that bundle through `scripts/serve-release.mjs` and runs the tests against it.

## Snapshot data

The seed snapshot stores real Dota 2 hero names, innate abilities, and portraits. Win rates are derived from the OpenDota Herald–Ancient hero stats for patch `7.42a`, reported as the 7-day window the v1 contract expects, and captured on the `generatedAt` date. Ticket #12 replaces this hand-built seed with the offline snapshot sync CLI, which will also produce the per-patch matchup and synergy tables.

## Notes

- `AGENTS.md` documents the cloud and local agent workflow used in this repository.
- `GLOSSARY.md` defines the domain terms used by the UI, the engine, and the tests.
- ADRs under `docs/adr` record the static snapshot topology, the Cloudflare Pages deployment, and the custom Razor plus Tailwind UI decision.
