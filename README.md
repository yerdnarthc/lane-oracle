<a id="readme-top"></a>

[![Contributors][contributors-shield]][contributors-url]
[![Forks][forks-shield]][forks-url]
[![Stargazers][stars-shield]][stars-url]
[![Issues][issues-shield]][issues-url]
[![MIT License][license-shield]][license-url]
[![Application CI][ci-shield]][ci-url]
[![Live Demo][demo-shield]][demo-url]

<br />
<div align="center">
  <a href="https://github.com/yerdnarthc/lane-oracle">
    <img src="src/LaneOracle.Web/wwwroot/favicon.svg" alt="LaneOracle Logo" width="80" height="80" />
  </a>

  <h3 align="center">LaneOracle</h3>

  <p align="center">
    A static Dota 2 draft coaching assistant for solo-queue ranked players, turning partial live picks and player criteria into a ranked hero shortlist with concise reasoning.
    <br />
    <a href="https://github.com/yerdnarthc/lane-oracle/tree/main/docs"><strong>Explore the docs »</strong></a>
    <br />
    <br />
    <a href="https://laneoracle.pages.dev">View Live App</a>
    &middot;
    <a href="https://github.com/yerdnarthc/lane-oracle/issues/new?labels=bug">Report Bug</a>
    &middot;
    <a href="https://github.com/yerdnarthc/lane-oracle/issues/new?labels=enhancement">Request Feature</a>
  </p>
</div>

<details>
  <summary>Table of Contents</summary>
  <ol>
    <li>
      <a href="#about-the-project">About The Project</a>
      <ul>
        <li><a href="#built-with">Built With</a></li>
      </ul>
    </li>
    <li>
      <a href="#getting-started">Getting Started</a>
      <ul>
        <li><a href="#prerequisites">Prerequisites</a></li>
        <li><a href="#installation">Installation</a></li>
      </ul>
    </li>
    <li><a href="#usage">Usage</a></li>
    <li><a href="#architecture--layout">Architecture &amp; Layout</a></li>
    <li><a href="#roadmap">Roadmap</a></li>
    <li><a href="#contributing">Contributing</a></li>
    <li><a href="#license">License</a></li>
    <li><a href="#contact">Contact</a></li>
    <li><a href="#acknowledgments">Acknowledgments</a></li>
  </ol>
</details>

## About The Project

[![LaneOracle Draft-Mirror Arena][product-screenshot]](https://laneoracle.pages.dev)

Solo-queue ranked All Pick gives you 25–30 seconds per pick phase, too short to cross-reference win-rate tables, counter matchups, and team synergies across multiple tabs. **LaneOracle** is a zero-install static web app that turns 1–4 partial picks on the **Draft Board** into a ranked shortlist of up to nine **Candidate Heroes**, each paired with a one-line **Coaching Note** explaining why the pick fits.

Key capabilities:

- **Draft-Mirror Arena:** Capture up to 4 **Allied Picks**, 5 **Enemy Picks**, and any number of **Banned Heroes** with 1-click slot targets and keyboard-first `/` quick-pick search.
- **Hero Criteria & Filtering:** Narrow **Candidate Heroes** by **Position** (`Pos 1`–`Pos 5`), **Primary Attribute** (`STR`/`AGI`/`INT`/`UNI`), **Playstyle Traits** (`AND` filter), **Complexity** (`1–3`), and `No Micro`.
- **Personal Hero Pool:** Star **Comfort Pool** heroes or hide **Personal Exclusions** across sessions in browser `localStorage` (`laneoracle.prefs.v1`), while keeping the live **Draft Board** ephemeral.
- **Zero Runtime API Calls:** Consumes precomputed patch snapshots (`manifest.json` with `no-cache` revalidation and `?v=<snapshotHash>` cache-busting) synced every 6 hours from Valve datafeeds, dotaconstants, and OpenDota Herald–Ancient match data.
- **Gruvbox Dark Broadcast UI:** Low-glare `#1d2021` / `#282828` surfaces designed for second-monitor and half-screen (`960×900`) play, with full `prefers-reduced-motion` support and WCAG AA contrast.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

### Built With

- [![.NET 10][dotnet-shield]][dotnet-url]
- [![Blazor WebAssembly][blazor-shield]][blazor-url]
- [![Tailwind CSS v4][tailwind-shield]][tailwind-url]
- [![TypeScript][typescript-shield]][typescript-url]
- [![Playwright][playwright-shield]][playwright-url]
- [![xUnit][xunit-shield]][xunit-url]
- [![Cloudflare Pages][cloudflare-shield]][cloudflare-url]
- [![GitHub Actions][actions-shield]][actions-url]

<p align="right">(<a href="#readme-top">back to top</a>)</p>

## Getting Started

Run LaneOracle locally with the `.NET 10` SDK and `Node.js 24+`. No API keys or backend services are required for local development.

### Prerequisites

- **.NET SDK `10.0.404` or later** in the `10.0` feature band ([`global.json`](global.json) pins the SDK and enables the `dotnet test` Microsoft.Testing.Platform runner).
- **Node.js `24` or later** and `npm`.
- **Playwright Chromium** for end-to-end browser tests:
  ```sh
  npx playwright install chromium
  ```

> [!TIP]
> On Windows, if an older .NET SDK is installed under `C:\Program Files\dotnet`, prepend your `.NET 10` install directory to `PATH` for the session:
>
> ```powershell
> $env:PATH = "$env:USERPROFILE\.dotnet;$env:PATH"
> dotnet --version
> ```

### Installation

1. Clone the repository:
   ```sh
   git clone https://github.com/yerdnarthc/lane-oracle.git
   cd lane-oracle
   ```
2. Install npm dependencies (Tailwind CSS v4 CLI, Playwright, Prettier, TypeScript):
   ```sh
   npm install
   ```
3. Build CSS and compile the .NET solution:
   ```sh
   npm run build:css
   dotnet build LaneOracle.slnx
   ```

<p align="right">(<a href="#readme-top">back to top</a>)</p>

## Usage

[![LaneOracle Live Draft Board][live-draft-screenshot]](https://laneoracle.pages.dev)

### Run Locally (Hot Development)

Start the Tailwind v4 CSS watcher in one terminal and the Blazor WebAssembly host in another, then open the `http://127.0.0.1:<port>` URL printed by `WasmAppHost`:

```sh
npm run watch:css
dotnet run --project src/LaneOracle.Web
```

### Preview the Published Release Bundle

Build the minified CSS and IL-trimmed Release bundle (`artifacts/publish/wwwroot`) and serve it on `http://127.0.0.1:4173`:

```sh
npm run build
npm run serve:release
```

### Run Tests & Checks

```sh
npm run verify:dotnet   # Builds solution, runs xUnit v3 tests, and validates curated-heroes.json
npm run typecheck       # Type-checks Playwright page objects and specs
npm run format:check    # Verifies Prettier formatting
npm run test:e2e        # Builds Release bundle and runs all Playwright E2E suites
```

### Sync Snapshot Data

Refresh the offline hero metadata, matchup/synergy tables, and mirrored assets from upstream Valve, dotaconstants, and OpenDota feeds:

```sh
dotnet run --project tools/LaneOracle.SnapshotSync/LaneOracle.SnapshotSync.csproj -c Release
```

Pass `-- --validate-only` to validate [`tools/LaneOracle.SnapshotSync/Data/curated-heroes.json`](tools/LaneOracle.SnapshotSync/Data/curated-heroes.json) without network calls, or `-- --force` to bypass the 24-hour smart-skip check.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

## Architecture & Layout

```text
├── src/
│   ├── LaneOracle.Core/           # Domain model, snapshot contracts, and RecommendationEngine.Evaluate
│   └── LaneOracle.Web/            # .NET 10 Blazor WebAssembly Standalone SPA + Tailwind CSS v4 + wwwroot assets
├── tools/
│   └── LaneOracle.SnapshotSync/   # Offline CLI for Valve/OpenDota snapshot generation and asset mirroring
├── tests/
│   ├── LaneOracle.Core.Tests/     # xUnit v3 unit & snapshot pipeline tests
│   └── e2e/                       # Playwright TypeScript specs (with page objects in pages/)
├── docs/
│   ├── adr/                       # Architecture Decision Records (0001–0004)
│   └── agents/                    # Issue tracker, triage labels, and domain workflow guides
├── GLOSSARY.md                    # Canonical domain terminology
├── DESIGN.md                      # Gruvbox Dark broadcast HUD design tokens & invariants
├── PRODUCT.md                     # Product positioning, constraints, and principles
├── CODING_STANDARDS.md            # Judgement-call review standards
└── AGENTS.md                      # Cloud & local agent workflow rules
```

<p align="right">(<a href="#readme-top">back to top</a>)</p>

## Roadmap

- [x] Core recommendation engine (`RecommendationEngine.Evaluate`) with empirical-Bayes smoothed matchup/synergy deltas
- [x] Offline snapshot sync CLI (`LaneOracle.SnapshotSync`) covering all 127 Dota 2 heroes and mirrored assets
- [x] Live **Draft-Mirror Arena** with 1-click capture targets, `/` quick-pick combobox, and `<3` near-match fallback
- [x] Persisted **Personal Hero Pool** (**Comfort Pool** & **Personal Exclusions**) via `laneoracle.prefs.v1`
- [x] Gruvbox Dark broadcast HUD polish, motion tokens, and mobile/half-screen responsiveness
- [x] Automated 6-hour snapshot sync and Cloudflare Pages CI/CD pipeline (`manifest.json` + `?v=<snapshotHash>` cache-busting)

See the [open issues](https://github.com/yerdnarthc/lane-oracle/issues) for upcoming ideas and known issues.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

## Contributing

Contributions are welcome. Please keep domain terms aligned with [`GLOSSARY.md`](GLOSSARY.md), UI changes aligned with [`DESIGN.md`](DESIGN.md), and run the local CI checks (`npm run verify:dotnet`, `npm run typecheck`, `npm run format:check`, `npm run test:e2e`) before opening a Pull Request.

1. Fork the Project
2. Create your Feature Branch (`git checkout -b feat/my-feature`)
3. Commit your Changes (`git commit -m 'feat: add my feature'`)
4. Push to the Branch (`git push origin feat/my-feature`)
5. Open a Pull Request

### Top Contributors

<a href="https://github.com/yerdnarthc/lane-oracle/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=yerdnarthc/lane-oracle" alt="Top contributors" />
</a>

<p align="right">(<a href="#readme-top">back to top</a>)</p>

## License

Distributed under the MIT License. See [`LICENSE`](LICENSE) for more information.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

## Contact

Arth Andrey C. Endrina ([@yerdnarthc](https://github.com/yerdnarthc))

Project Link: [https://github.com/yerdnarthc/lane-oracle](https://github.com/yerdnarthc/lane-oracle)

Live App: [https://laneoracle.pages.dev](https://laneoracle.pages.dev)

<p align="right">(<a href="#readme-top">back to top</a>)</p>

## Acknowledgments

- [OpenDota API](https://docs.opendota.com/) & [dotaconstants](https://github.com/odota/dotaconstants) for hero metadata and Herald–Ancient match statistics
- [Valve Dota 2 Datafeed](https://www.dota2.com/) for official patch notes, hero attributes, innate abilities, and Steam CDN art assets
- [Gruvbox](https://github.com/morhetz/gruvbox) for the darkroom color palette
- [Best-README-Template](https://github.com/othneildrew/Best-README-Template) for the README layout
- [Img Shields](https://shields.io) for README badges

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- MARKDOWN LINKS & IMAGES -->

[contributors-shield]: https://img.shields.io/github/contributors/yerdnarthc/lane-oracle?style=for-the-badge
[contributors-url]: https://github.com/yerdnarthc/lane-oracle/graphs/contributors
[forks-shield]: https://img.shields.io/github/forks/yerdnarthc/lane-oracle?style=for-the-badge
[forks-url]: https://github.com/yerdnarthc/lane-oracle/network/members
[stars-shield]: https://img.shields.io/github/stars/yerdnarthc/lane-oracle?style=for-the-badge
[stars-url]: https://github.com/yerdnarthc/lane-oracle/stargazers
[issues-shield]: https://img.shields.io/github/issues/yerdnarthc/lane-oracle?style=for-the-badge
[issues-url]: https://github.com/yerdnarthc/lane-oracle/issues
[license-shield]: https://img.shields.io/github/license/yerdnarthc/lane-oracle?style=for-the-badge
[license-url]: https://github.com/yerdnarthc/lane-oracle/blob/main/LICENSE
[ci-shield]: https://github.com/yerdnarthc/lane-oracle/actions/workflows/application-ci.yml/badge.svg?branch=main
[ci-url]: https://github.com/yerdnarthc/lane-oracle/actions/workflows/application-ci.yml
[demo-shield]: https://img.shields.io/badge/Live_App-laneoracle.pages.dev-fabd2f?style=for-the-badge&logo=cloudflarepages&logoColor=1d2021
[demo-url]: https://laneoracle.pages.dev
[product-screenshot]: docs/images/laneoracle-hero.png
[live-draft-screenshot]: docs/images/laneoracle-live-draft.png
[dotnet-shield]: https://img.shields.io/badge/.NET_10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white
[dotnet-url]: https://dotnet.microsoft.com/
[blazor-shield]: https://img.shields.io/badge/Blazor_WASM-512BD4?style=for-the-badge&logo=blazor&logoColor=white
[blazor-url]: https://dotnet.microsoft.com/apps/aspnet/web-apps/client
[tailwind-shield]: https://img.shields.io/badge/Tailwind_CSS_v4-06B6D4?style=for-the-badge&logo=tailwindcss&logoColor=white
[tailwind-url]: https://tailwindcss.com/
[typescript-shield]: https://img.shields.io/badge/TypeScript-3178C6?style=for-the-badge&logo=typescript&logoColor=white
[typescript-url]: https://www.typescriptlang.org/
[playwright-shield]: https://img.shields.io/badge/Playwright-2EAD33?style=for-the-badge&logo=playwright&logoColor=white
[playwright-url]: https://playwright.dev/
[xunit-shield]: https://img.shields.io/badge/xUnit_v3-512BD4?style=for-the-badge&logo=dotnet&logoColor=white
[xunit-url]: https://xunit.net/
[cloudflare-shield]: https://img.shields.io/badge/Cloudflare_Pages-F38020?style=for-the-badge&logo=cloudflarepages&logoColor=white
[cloudflare-url]: https://pages.cloudflare.com/
[actions-shield]: https://img.shields.io/badge/GitHub_Actions-2088FF?style=for-the-badge&logo=githubactions&logoColor=white
[actions-url]: https://github.com/features/actions
