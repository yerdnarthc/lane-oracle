# Problem Framing Canvas: Dota 2 Draft Coach

**Date:** 2026-11-27

---

## Phase 1: Look Inward

### What is the problem? (Symptoms)

- **Timer pressure:** Players struggle to pick the right hero within a 25–30 second draft window across 120+ heroes, unsure what counters enemies or complements allies.
- **Losing before the horn:** Matches are lost in the draft due to missing team synergy, frontline/disable gaps, or hard lane counters.
- **Existing tool bloat:** Current draft tools and stat sites feel slow, cluttered, ad-heavy, and fail to filter by how a player actually wants to play (attribute, playstyle).
- **Blind or panic picking:** Players fall back on comfort heroes or generic tier lists without understanding _why_ a pick fits the match.

### Why haven't we solved it?

- **Constantly shifting meta:** Patches, facets, and balance updates rapidly make static draft advice outdated.
- **High combinatorial complexity:** Modeling 120+ heroes × 5 roles × lane matchups × team synergy × player comfort in real time is difficult.
- **UX & coaching gaps:** Existing tools often surface raw numbers without distraction-free design or clear, plain-language reasoning ("why this pick").
- **External-site clock friction:** Third-party web tools sit outside the Dota 2 client and require manual input during a tight pick clock.
- **Overlooked player segments:** Tools cater to hardcore stat-nerds and high-MMR players while neglecting casual/mid-MMR players, returning players, and playstyle-driven choices.

### How are we part of the problem? (Assumptions & biases)

- **Assuming we know player criteria (confirmation bias):** Unvalidated assumption that players filter picks primarily by primary attribute (`agi`, `int`, etc.) rather than role/position (`Pos 1–5`) or lane matchup.
- **Overlooking workflow friction (happy-path bias):** Assuming players will reliably alt-tab and manually enter up to 9 enemy/ally heroes during a 30-second pick timer.
- **Solution-first thinking (premature convergence):** Anchoring on a website with attribute/playstyle filters and a Gruvbox aesthetic before proving what makes a player trust and act on a coach's recommendation.

**Which of these might be redesigned, reframed, or removed?**

- Validate early whether attribute (`agi`/`int`/`str`/`uni`) vs. role/lane/playstyle is the primary mental model during live drafting.
- Design input speed first (e.g., minimal clicks, partial-draft tolerance rather than requiring all 9 heroes) so external-browser friction doesn't defeat the tool's purpose.
- Treat the Gruvbox aesthetic as a functional advantage (calm, low-glare, high-contrast readability under timer stress) rather than just a visual preference.

---

## Phase 2: Look Outward

### Who experiences the problem?

- **Who (Primary):** Solo-queue ranked players (Herald–Ancient / casual-to-mid MMR).
- **Who (Secondary):** New/returning players catching up after major patches, and Captain's Mode / Battle Cup / 5-stack drafters.
- **When/Where:** During the 25–30 second All Pick draft phase on a second monitor or alt-tabbed browser.
- **Consequences:** Panic-picking, getting hard-countered in lane, tilted teammates, and 35–45 minutes stuck in an uphill, losing match.
- **Lived experience varies:** Single-monitor or low-spec players experience much higher alt-tab/overlay friction than dual-monitor players; returning players face patch/facet overload, while 5-stacks struggle with team coordination and reserve time.

### Who else has this problem?

- **Who else:** Players in other draft-heavy games (League of Legends, Mobile Legends, Deadlock) and Dota players using fragmented workarounds.
- **How they deal with it:** Juggling Dotabuff/Stratz counter tabs, Overwolf overlays, Dota Plus, custom in-game hero grids, and YouTube tier-list videos.

### Who doesn't have it?

- **1–3 hero "spammers"** (muscle memory and hero mastery outweigh draft counters).
- **Immortal/pro teams** (deep game intuition or dedicated human coaches).
- **Non-draft casual players** (All Random, Ability Draft).

### Who's been left out?

- **Single-monitor and low-spec players** who can't run heavy Overwolf overlays or juggle 5 browser tabs.
- **Players with constrained hero pools or playstyles** (e.g., "no micro heroes," "support initiators only").
- **Visual-comfort / accessibility-minded users** fatigued by neon, ad-cluttered stat dashboards.

### Who benefits?

- **When the problem exists:** Paid draft assistants and overlays (Dota Plus, Overwolf subscriptions), ad-heavy stat sites profiting from frantic multi-tab lookups, clickbait tier-list creators, and smurfs/spammers punishing uncoordinated drafts.
- **When the problem is solved (who loses):** Paid draft-assistant subscriptions and ad-driven counter-lookup sites lose dependency; players who rely on enemy draft blunders lose that free edge.

---

## Phase 3: Reframe

### Stated another way, the problem is:

Solo-queue ranked Dota 2 players struggle to choose a hero that counters enemies, complements allies, and fits their own playstyle within a 25–30 second draft clock because existing tools are bloated, ad-heavy, slow to parse under time pressure, and surface raw win-rate stats without explaining _why_ a pick fits the match. This leads to panic-picking or blindly following tier lists, getting hard-countered in lane, and spending 35–45 minutes stuck in tilted, uphill games. It disproportionately affects single-monitor/low-spec and playstyle-constrained players (as well as returning players), and has been overlooked because existing tools optimize for hardcore stat-nerds and paid overlays—while our own risk is assuming players will manually input 9 heroes under clock pressure or filter primarily by attributes (`agi`/`int`) without proving what makes a recommendation fast and trustworthy.

### How Might We...

**How might we** help solo-queue Dota 2 players quickly understand and choose a hero that fits both the live draft (allies and enemies) and their personal playstyle/criteria under a 30-second clock **as we aim to** eliminate panic-picks, build real draft understanding, and start matches on even footing from minute zero?
