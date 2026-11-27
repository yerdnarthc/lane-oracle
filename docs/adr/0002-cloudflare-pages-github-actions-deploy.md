# Host on Cloudflare Pages via GitHub Actions

LaneOracle v1 hosts its compiled static `wwwroot/` output on **Cloudflare Pages**, built, unit-tested, Playwright-verified, and deployed from **GitHub Actions** (`wrangler pages deploy`) rather than Cloudflare Pages' built-in Git build integration or GitHub Pages.

## Considered Options

- **GitHub Pages (`actions/deploy-pages`):** Rejected in favor of Cloudflare Pages' root-path hosting (no `/<repo>/` subpath rewriting), unlimited free static bandwidth, and automatic PR preview environments.
- **Cloudflare Pages native Git builder:** Rejected because Cloudflare's default build image lacks the `.NET 10` SDK and cannot gate deployments on our `xUnit` + Playwright TypeScript test suite without fragile bootstrap scripts.
- **Vercel Hobby:** Rejected due to non-commercial licensing restrictions and usage caps.

## Consequences

- GitHub Actions owns the end-to-end release pipeline (`npm ci` -> Tailwind CSS v4 build -> `dotnet test` -> `dotnet publish -c Release` -> Playwright E2E against published `wwwroot` -> `wrangler pages deploy`).
- Client-side routing uses a Cloudflare Pages `wwwroot/_redirects` fallback (`/* /index.html 200`), and all static assets must remain under Cloudflare Pages' 25 MiB per-file and 20,000-file Free-tier limits.
