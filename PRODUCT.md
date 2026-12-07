# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

Solo-queue ranked Dota 2 players (Herald–Ancient) drafting in All Pick under a 25–30 second clock, typically on a second monitor or an alt-tabbed browser window.

## Product Purpose

LaneOracle turns partial live picks (Allied Picks, Enemy Picks, and Banned Heroes) and player criteria into a ranked Candidate Hero shortlist paired with concise, one-line Coaching Notes explaining why each pick fits the Draft Board—eliminating panic picks and 35–45 minute draft regret.

## Positioning

Unlike raw stat dashboards (Dotabuff, Stratz) and paid or heavy desktop overlays (Dota Plus, Overwolf), LaneOracle is a free, zero-install static web app that lets players steer recommendations by Position, Primary Attribute, Playstyle Traits, Complexity, and Personal Hero Pool while teaching them why a pick wins the draft.

## Operating Context

- Used live during the 25–30 second All Pick draft phase on desktop (`1280×800`, `1440×900`) and half-screen (`960×900`) viewports, plus mobile lookup.
- Operates offline-friendly from a checked-in patch meta and matchup snapshot with zero runtime backend API calls; player criteria and Personal Hero Pool persist locally in `localStorage` (`laneoracle.prefs.v1`).

## Capabilities and Constraints

- Static .NET 10 Blazor WebAssembly Standalone SPA with custom Razor components and Tailwind CSS v4.
- Preserves domain terminology defined in `GLOSSARY.md` (Draft Board, Allied Pick, Enemy Pick, Banned Hero, Position, Primary Attribute, Playstyle Trait, Complexity, Innate Ability, Personal Hero Pool, Personal Exclusion, Comfort Pool, Candidate Hero, Recommendation, Coaching Note, Coaching Hook, Edge Badge).
- Innate Ability is strictly read-only context on a Recommendation and does not affect filtering or scoring.
- Must keep semantic ARIA roles and stable `data-testid` contracts intact for Playwright E2E tests.

## Evidence on Hand

- Checked-in Dota 2 patch snapshot (`src/LaneOracle.Web/wwwroot/data/meta-snapshot.json` and `matchups-snapshot.json`) with mirrored hero portraits and innate ability icons (`src/LaneOracle.Web/wwwroot/assets/`).
- Product strategy docs in `docs/` (`positioning-statement.md`, `jobs-to-be-done.md`, `problem-framing-canvas.md`, `customer-journey-map.md`) and ADRs in `docs/adr/`.

## Product Principles

1. **Speed over exhaustiveness:** Partial draft input (1–4 known heroes) must immediately produce useful recommendations under a 25–30 second clock.
2. **Coaching over raw numbers:** Pair every Recommendation with a concise, human-readable Coaching Note rather than dumping raw win-rate spreadsheets.
3. **Calm, low-glare scannability:** Prioritize fast visual hierarchy and keyboard-first ergonomics for quick glances on a second monitor or half-screen window.
4. **Target discipline:** Optimize first for solo-queue ranked All Pick before expanding to Captain's Mode or 5-stack workflows.

## Accessibility & Inclusion

- Keyboard-first navigation (global quick-pick focus shortcut, visible focus rings, `Enter` assignment, `Escape` dismissal).
- Full `prefers-reduced-motion` support and WCAG AA contrast.
