# Custom Razor Components with Tailwind CSS v4 and Gruvbox Tokens

LaneOracle v1 builds its UI with **custom Razor components** styled via **Tailwind CSS v4** (`@tailwindcss/cli` installed via `npm`) backed by semantic Gruvbox CSS custom-property design tokens, with minimal JS interop restricted to `localStorage` persistence and global keyboard shortcuts.

## Considered Options

- **Blazor UI component suites (MudBlazor / FluentUI Blazor / Blazorise):** Rejected because pre-styled component suites add substantial WASM assembly/CSS payload and require fighting opinionated Material/Fluent themes to achieve calm, low-glare Gruvbox readability.
- **Plain CSS Modules / Blazor CSS isolation without Tailwind:** Rejected in favor of Tailwind v4's zero-runtime utility scanning directly over `.razor` and `.html` files wired to `@theme` Gruvbox tokens.

## Consequences

- `npm` remains part of the build toolchain solely for `@tailwindcss/cli` and Playwright E2E, keeping the browser runtime free of Node/React JS bundles.
- Custom Razor markup gives direct control over semantic ARIA roles and stable `data-testid` attributes for Playwright locators.
