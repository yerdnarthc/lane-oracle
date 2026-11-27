# Static Blazor WebAssembly Standalone and Precomputed Snapshot Topology

LaneOracle v1 runs as a 100% static client-side `.NET 10` Blazor WebAssembly Standalone SPA with IL trimming enabled and AOT disabled, consuming checked-in `wwwroot/data/*.json` snapshots fetched at startup and ~380 mirrored `wwwroot/assets/` images (hero portraits, minimap icons, and innate ability icons). Because Valve's `dota2.com/datafeed/*` lacks CORS headers and OpenDota `public_matches` requires 15–25 chunked queries that cannot meet a 25–30s draft clock, all external data fetching and aggregation happens offline in CI via a shared C# `.NET 10` CLI (`tools/LaneOracle.SnapshotSync`) rather than a runtime backend or serverless proxy.

## Considered Options

- **Vite + React (TypeScript) SPA:** Rejected in favor of Blazor WebAssembly Standalone so the core filtering, ranking, and snapshot-generation logic can share a single C# domain library (`src/LaneOracle.Core`) with compile-time DTO parity.
- **Serverless/edge API proxy or SSR:** Rejected to preserve zero runtime infrastructure cost, zero cold-start latency, and deterministic offline/CI testing.
- **Blazor WebAssembly AOT:** Rejected because AOT inflates WASM payload sizes near Cloudflare Pages' 25 MiB per-file limit and slows initial cold loads for marginal compute gain over ~127 heroes.
- **Steam CDN hotlinking:** Rejected in favor of mirroring only hero portraits, minimap icons, and innate ability icons (~380 files) into `wwwroot/assets/` for self-contained reliability.

## Consequences

- Solution layout uses `src/LaneOracle.Core`, `src/LaneOracle.Web`, `tests/LaneOracle.Core.Tests` (`xUnit`), and `tools/LaneOracle.SnapshotSync`, while repo-root `tests/` and `pages/` remain **Playwright with TypeScript** orchestrated via `npm`.
- Static data and image updates are diffable in git under `wwwroot/data/` and `wwwroot/assets/` and work deterministically in local dev and Playwright E2E runs without live API mocks.
