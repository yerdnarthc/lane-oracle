---
name: LaneOracle — The Draft Desk
description: Dota 2 broadcast HUD and hero dossier architecture adapted into a calm, low-glare Gruvbox Dark system.
colors:
  abyss: "#1d2021"
  stone: "#282828"
  slate: "#32302f"
  hover: "#3c3836"
  hairline: "#504945"
  hairline-strong: "#665c54"
  parchment: "#ebdbb2"
  parchment-dim: "#d5c4a1"
  lore: "#a89984"
  dim: "#928374"
  forge-gold: "#fabd2f"
  forge-gold-muted: "#d79921"
  forge-ember: "#d65d0e"
  radiant-sage: "#8ec07c"
  radiant-deep: "#689d6a"
  synergy-lime: "#b8bb26"
  dire-crimson: "#fb4934"
  dire-deep: "#cc241d"
  warning-amber: "#fe8019"
  arcane-teal: "#83a598"
  arcane-deep: "#458588"
  universal-plum: "#d3869b"
typography:
  display:
    fontFamily: "Cinzel, Trajan Pro, Georgia, serif"
    fontSize: "2.25rem"
    fontWeight: 700
    lineHeight: 1.05
    letterSpacing: "0.06em"
  headline:
    fontFamily: "Cinzel, Trajan Pro, Georgia, serif"
    fontSize: "1.125rem"
    fontWeight: 700
    lineHeight: 1.2
    letterSpacing: "0.08em"
  title:
    fontFamily: "Jost, ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.9375rem"
    fontWeight: 700
    lineHeight: 1.3
    letterSpacing: "0.02em"
  body:
    fontFamily: "Jost, ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.9375rem"
    fontWeight: 400
    lineHeight: 1.45
    letterSpacing: "0em"
  label:
    fontFamily: "Jost, ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.6875rem"
    fontWeight: 600
    lineHeight: 1.2
    letterSpacing: "0.12em"
  metric:
    fontFamily: "JetBrains Mono, ui-monospace, monospace"
    fontSize: "1.125rem"
    fontWeight: 700
    lineHeight: 1.2
    letterSpacing: "0em"
rounded:
  none: "0px"
  pip: "1px"
spacing:
  xs: "4px"
  sm: "8px"
  md: "12px"
  lg: "16px"
  xl: "24px"
components:
  tab-position:
    backgroundColor: "transparent"
    textColor: "{colors.lore}"
    rounded: "{rounded.none}"
    padding: "6px 12px"
  tab-position-active:
    backgroundColor: "transparent"
    textColor: "{colors.parchment}"
    rounded: "{rounded.none}"
    padding: "6px 12px"
  tab-attribute:
    backgroundColor: "{colors.stone}"
    textColor: "{colors.lore}"
    rounded: "{rounded.none}"
    padding: "4px 10px"
  slot-empty:
    backgroundColor: "{colors.abyss}"
    textColor: "{colors.dim}"
    rounded: "{rounded.none}"
    height: "84px"
  slot-active-ally:
    backgroundColor: "{colors.stone}"
    textColor: "{colors.radiant-sage}"
    rounded: "{rounded.none}"
    height: "84px"
  slot-active-enemy:
    backgroundColor: "{colors.stone}"
    textColor: "{colors.dire-crimson}"
    rounded: "{rounded.none}"
    height: "84px"
  button-flat-action:
    backgroundColor: "{colors.abyss}"
    textColor: "{colors.parchment-dim}"
    rounded: "{rounded.none}"
    padding: "6px 12px"
  button-primary:
    backgroundColor: "{colors.forge-gold-muted}"
    textColor: "{colors.abyss}"
    rounded: "{rounded.none}"
    padding: "6px 12px"
  input-quick-pick:
    backgroundColor: "{colors.abyss}"
    textColor: "{colors.parchment}"
    rounded: "{rounded.none}"
    padding: "8px 36px 8px 12px"
  dossier-band:
    backgroundColor: "{colors.stone}"
    textColor: "{colors.parchment}"
    rounded: "{rounded.none}"
    padding: "14px 16px"
---

# Design System: LaneOracle — The Draft Desk

## Overview

**Creative North Star: "The Draft Desk"**

LaneOracle blends **The International broadcast HUD and Dota 2 hero dossier architecture** with a calm, low-glare **Gruvbox Dark** darkroom palette. The interface is built for solo-queue ranked players making live hero decisions under a 25–30 second draft clock on a second monitor or half-screen browser window.

The system rejects floating "card soup," bubbly SaaS pills, `1px` outlined button clutter, and gold-on-every-heading noise. Instead, it organizes the screen into **razor-sharp `0px` architectural strata** (`#1d2021` abyss → `#282828` stone → `#32302f` slate) separated by structural `1px` hairlines, stark `#ebdbb2` parchment display typography, flat borderless interactive controls, and **scarce, surgical accents** that guide the eye from the sticky Draft-Mirror Arena to the `#1 Top Pick` Hero Dossier.

**Key Characteristics:**

- Razor-sharp `0px` broadcast strata with tonal depth over heavy shadows.
- Flat, borderless secondary buttons and glyph-first pool actions (`border-0`) contrasted against `1px` structural slot frames and section dividers.
- Zero external UI or CSS-in-JS dependencies; pure Blazor components, Tailwind v4 tokens, CSS Scroll-Driven Animations, and a custom WebGL backdrop.

## Colors

Accents are strictly rationed so every colored pixel carries operational meaning.

### Primary & Surgical Accents

- **Forge Gold (`#fabd2f` / `#d79921`) & Ember (`#d65d0e`):** Reserved for active Position tab underlines, the `#1 Top Pick` top rule and rank tag, the `YOU` keystone, starred Comfort Pool toggles, active slot numerals, and keyboard focus rings.
- **Radiant Sage (`#8ec07c` / `#689d6a`):** Allied Picks flank, positive Edge metrics, `Strong vs` and `Synergizes with` callouts, Agility attribute emblem, and active Allied capture target.
- **Dire Crimson (`#fb4934` / `#cc241d`):** Enemy Picks flank, active Enemy capture target, Strength attribute emblem, Personal Exclusions, and destructive or clear hover states.
- **Arcane Teal (`#83a598` / `#458588`):** Intelligence attribute emblem, Playstyle Traits (`AND`) filter toggles, secondary drawer active state, and `Fills missing` tactical callouts.
- **Universal Plum (`#d3869b`):** Universal attribute emblem (`UNI`).
- **Warning Amber (`#fe8019`):** Inline Position overlap warnings and `<3` near-match fallback strips.

### Neutral Strata

- **Abyss (`#1d2021`):** Main viewport canvas, recessed inputs, empty pick slots, and resting flat action buttons.
- **Stone (`#282828`):** Primary bands, Draft-Mirror Arena dock, and runner-up strata.
- **Slate (`#32302f`):** Elevated headers, quick-pick listbox, and diagonal dossier stage origin.
- **Hover (`#3c3836`):** Interactive hover and keyboard selection surface.
- **Hairline (`#504945`) & Hairline Strong (`#665c54`):** Structural `1px` dividers, slot frames, and table row hairlines.
- **Parchment (`#ebdbb2`) & Parchment Dim (`#d5c4a1`):** Major titles, active tabs, Coaching Notes, and primary table copy.
- **Lore (`#a89984`) & Dim (`#928374`):** **Lore (`#a89984`)** carries wide-tracked uppercase labels, metadata, rank cells, and input placeholders at WCAG AA (`4.72:1`–`5.90:1` across all dark strata); **Dim (`#928374`)** is reserved strictly for non-essential muted accents.

### Named Rules

**The Rationed Accent Rule.** Neutral strata occupy roughly 90% of the viewport; Forge Gold, Radiant Sage, Dire Crimson, and Arcane Teal appear only where state, polarity, or tactical action requires immediate recognition.

## Typography

**Display Font:** Cinzel (with Trajan Pro, Georgia, serif)
**Body Font:** Jost (with ui-sans-serif, system-ui, sans-serif)
**Label/Mono Font:** JetBrains Mono (with ui-monospace, SFMono-Regular, Menlo, monospace)

**Character:** Chiseled classical serif authority (`Cinzel`) for draft titles paired with crisp humanist-geometric sans (`Jost`) for fast coaching reads and tabular `JetBrains Mono` for exact counters and win-rate deltas.

### Hierarchy

- **Display** (`700`, `2.25rem`, `1.05`): Masthead (`LaneOracle`) and `#1 Top Pick` hero name.
- **Headline** (`700`, `1.125rem`, `1.2`): Broadcast flank headers (`Allied picks`, `Enemy picks`), `YOU` keystone, and shortlist heading.
- **Title** (`700`, `0.9375rem`, `1.3`): Runner-up hero names and candidate table hero titles.
- **Body** (`400`, `0.9375rem`, `1.45`): Coaching Notes and innate descriptions (65–75ch measure).
- **Label** (`600`, `0.6875rem` / `11px`, `0.12em`–`0.16em` uppercase): Micro-labels, slot `Empty` status, attribute tags, and filter controls.
- **Metric** (`700`, `1.125rem`–`1.5rem`, `tabular-nums`): Slot numerals (`1`–`5`), ranks (`#1`–`#9`), win-rate deltas, match counts, and slot tallies (`0 of 4 + YOU`, `0 of 5`).

### Named Rules

**The Constant Weight Tab Rule.** Interactive tabs and ribbon buttons keep constant font-weight across active and inactive states so toggling filters never shifts horizontal layout.

## Layout

- **Full-Width Architectural Rhythm:** Major regions span `w-full` inside `px-4 sm:px-6 lg:px-10 xl:px-12 2xl:px-16` so the masthead, sticky **Draft-Mirror Arena**, **Criteria Filter Ribbon**, and **`#1 Top Pick` Hero Dossier** fit cleanly above the fold on `1280×800` and `960×900` viewports.
- **Stable Filter Ribbon:** `Reset filters` remains mounted (`disabled` when idle) and control labels stay concise (`whitespace-nowrap`) so toggling `STR`, `AGI`, `INT`, `UNI`, Position, or Comfort never wraps or shifts adjacent controls.
- **3-Tier Portrait & Scale Contrast:** `#1 Top Pick` dominates `#2–#3` Runner-Up cards and `#4–#9` compact table rows (`overflow-x-auto md:overflow-x-clip`).
- **Semantic Landmarks & Touch Ergonomics:** [MainLayout.razor](src/LaneOracle.Web/Layout/MainLayout.razor) wraps page content in `<main>`. Primary arena buttons, `+ Ban`, hero pool actions, and collapsible `Traits & Complexity` drawer controls enforce `min-h-[44px] md:min-h-0` touch targets on mobile.
- **Responsive Breakpoints:**
  - `md` (`768px`, covering `960×900` half-screen): Draft-Mirror Arena switches to a sticky 3-column broadcast desk (`md:sticky md:top-0 md:z-40`) with `scroll-padding-top: 12.5rem`.
  - Mobile (`< md`, `375×812`): Arena flanks stack unpinned; `#4–#9` table scrolls horizontally inside its wrapper with zero page-level overflow.

## Elevation & Depth

Depth comes from **tonal stepping, scroll-driven perspective compression, and `1px` hairlines**, not decorative drop shadows.

- **Recessed Wells (`#1d2021` + `--shadow-recessed`):** Interactive quick-pick input and empty pick slots.
- **Hero Dossier Stage (`.lo-dossier-stage`):** Subtle `115deg` diagonal Gruvbox split (`#32302f` → `#282828` → `#1d2021`).
- **Global Semantic Motion System (`src/LaneOracle.Web/Styles/app.css`):**
  - _Timing & Easing Tokens:_ `--motion-fast: 130ms` (exits & tactile press), `--motion-base: 220ms` (routine state & panels), `--motion-panel: 340ms` (staged onboarding & spotlight updates), `--motion-ambient: 2.6s` (telemetry breathing); paired with `--ease-in`, `--ease-out`, and `--ease-active`.
  - _Guided Onboarding (`.lo-onboard-stage`):_ 5-stage entrance (`0ms–220ms` stagger via `--lo-stage`) along the tactical reading path (Masthead → Draft-Mirror Arena → Criteria Filter Ribbon → Meta Shortlist & `#1 Top Pick` → Runner-Ups & Table).
  - _In, Active & Out Primitives:_ `.lo-drawer-enter` and `.lo-strip-enter` for directional entrances; `.lo-active-pip`, `.lo-rank-badge-live`, and `.lo-target-active` for continuous live telemetry; `.lo-motion-control` (`:active` press + `.lo-motion-glyph` hover scale + `130ms` return) and `.lo-surface-exit` for snappy exits.
  - _Reduced Motion & GPU Layer Hygiene:_ `@media (prefers-reduced-motion: reduce)` zeroes spatial keyframes and transform transitions (`0.01ms`) while keeping `120ms` non-spatial color and opacity state transitions; `.lo-gate-half` promotes `will-change: transform` only during `.is-exiting`.
- **4-Chapter CSS Scroll-Driven Motion (`src/LaneOracle.Web/Styles/app.css`):**
  - _Chapter 0 (`.lo-scroll-top-veil`):_ Top abyss shadow veil (`0px 140px`) + WebGL `uScroll` depth parallax.
  - _Chapter 1 (`.lo-draft-dock`):_ Sticky broadcast dock elevation (`48px 160px`, no `backdrop-filter`).
  - _Chapter 2 (`.lo-dossier-depth`, `.lo-dossier-portrait`, `.lo-runner-up-rise`):_ Pixel-based `scroll(root block)` compression (`0px 280px` / `0px 220px`) so short filtered lists never prematurely dim `#1 Top Pick`.
  - _Chapter 3 (`.lo-table-row-reveal`):_ Staggered `animation-timeline: view()` row reveals (`entry 0% entry 50%`, alternating `entry 4% entry 56%`).
- **Interactive River & Aegis Forge Backdrop (`src/LaneOracle.Web/wwwroot/index.html` & `src/LaneOracle.Web/wwwroot/js/draft-shader.js`):** Zero-dependency WebGL2/WebGL1 GLSL fragment shader using 2D Simplex Gradient Noise, cursor-wake vapor advection, 2 pinpoint Forge Gold ember parallax layers, hover polarity (`uZone`), thermal click updrafts (`uGust`), and `uScroll` parallax, with automatic `prefers-reduced-motion` static framing and CSS fallback.

### Named Rules

**The Zero-Readback Rule.** Sticky overlays above the WebGL backdrop never use `backdrop-filter` blur, avoiding full-frame GPU readback stalls while preserving crisp readability via opaque Gruvbox surfaces.

## Shapes

- **Razor `0px` Geometry (`rounded-none`):** All strata, portraits, slots, buttons, inputs, tabs, and dropdowns use crisp `0px` corners.
- **Broadcast Slash Accents:** Double `-skew-x-12` Radiant/Dire slashes frame the Allied and Enemy headers.
- **Left-Accented `2px` Callout Strips:** Inline warnings, `Near-match` banners, and tactical `Strong vs` / `Fills missing` notes use `border-l-2` strips instead of boxed badges.
- **Underline Tabs:** Position tabs use a `2px` bottom Forge Gold bar rather than filled pill backgrounds.

## Components

### Draft-Mirror Arena Header (`src/LaneOracle.Web/Components/DraftMirrorHeader.razor`)

3-column Radiant-vs-Dire broadcast desk with fading `1px` top-edge polarity hairlines and atmospheric corner washes, 4 Allied slots + borderless top-ruled `YOU` keystone, center target selector + quick-pick input (`/` shortcut) + Banned Heroes strip, and 5 Enemy slots.

### Draft Pick Slot (`src/LaneOracle.Web/Components/DraftPickSlot.razor`)

- **Empty State:** Large `font-mono` slot numeral (`text-lg sm:text-xl lg:text-2xl`) above `11px` wide-tracked `Empty` label (`tracking-[0.16em]`), dashed `1px` border at rest.
- **Active Target State:** Borderless `border-0 border-t-[3px]` team polarity rule with a top-down team spotlight gradient and soft inset pulse (`lo-target-pulse`), switching cleanly with zero `border-color` interpolation flash.
- **Assigned State:** Full-bleed hero portrait, bottom dark gradient scrim, `11px` `×` clear affordance, and `12px–14px` bold parchment hero name.

### Criteria Filter Ribbon & Attribute Icons (`src/LaneOracle.Web/Components/CriteriaFilterRibbon.razor`, `src/LaneOracle.Web/Components/AttributeIcon.razor`)

- Underline Position tabs (`Any`, `Pos 1`–`Pos 5`).
- Flat `border-0` `STR`/`AGI`/`INT`/`UNI` buttons paired with custom faceted `14×14` Dota 2 attribute SVGs (Strength fist, Agility winged boot, Intelligence arcane crystal, Universal tri-node prism) in their signature Gruvbox hues.
- Flat Comfort toggle, collapsible `Traits & Complexity` drawer with custom `0px` recessed `No Micro` checkbox (Forge Gold fill + mitered `#1d2021` SVG checkmark when checked), always-mounted `Reset filters` button, and `2px` left-accented overlap warning.

### Flat Pool Actions (`src/LaneOracle.Web/Components/HeroPoolActions.razor`)

Glyph-first, borderless (`border-0`) Comfort (`☆`/`★`) and Exclude (`×`) controls (55% abyss surface at rest, 18% Forge Gold tint when starred, 15% Dire Crimson tint on exclude hover).

### `#1 Top Pick`, `#2–#3` Runner-Ups & `#4–#9` Table (`TopPickSpotlight.razor`, `RunnerUpCard.razor`, `RecommendationTable.razor`, `CoachingNoteView.razor`)

Quiet `1px` dossier stage (`lo-dossier-stage`) with borderless recessed portrait, Forge Gold & Ember diagonal foil glimmer sweep + stage beam on hover, unwrapped multi-line read-only `Innate Ability` stat strip, structured `CoachingNoteView` callouts, 2-column Runner-Up cards, and staggered `#4–#9` candidate table.

## Do's and Don'ts

### Do:

- **Do** use stark `#ebdbb2` parchment for major headings and reserve `#fabd2f` / `#d79921` gold for surgical highlights and active underlines.
- **Do** keep secondary buttons and filter chips flat and borderless (`border-0`), reserving `1px` borders for structural dividers, inputs, and pick slots.
- **Do** keep every domain label aligned with `GLOSSARY.md` (_Allied Picks_, _Enemy Picks_, _Banned Heroes_, _Candidate Hero_, _Coaching Note_, _Innate Ability_).
- **Do** keep normal-sized metadata, placeholders, and rank numbers on `#a89984` (`text-gb-muted`) or brighter for WCAG AA contrast (`>= 4.5:1`), and keep `Innate Ability` strictly read-only (zero interactive elements or redundant `tabindex="0"` inside `top-pick-innate`).
- **Do** respect `prefers-reduced-motion: reduce` across all CSS animations, Scroll-Driven timelines, and WebGL rendering while keeping subtle `120ms` non-spatial color and opacity feedback, and preserve all `getByRole` and `data-testid` Playwright locators.

### Don't:

- **Don't** wrap every section in floating rounded cards (`rounded-lg` / `rounded-xl`) or use filled pills for Position tabs.
- **Don't** introduce generic SaaS fonts (`Inter`, `Roboto`), external UI libraries (ADR-0003), or high-glare neon glows.
- **Don't** use percentage ranges on `scroll(root block)` timelines that break on short filtered shortlists, or `backdrop-filter` blur over the WebGL canvas.
