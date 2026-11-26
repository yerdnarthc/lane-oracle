# Dota 2 Hero, Matchup, Synergy, and Patch Data Sources Survey

**Research ticket:** [yerdnarthc/lane-oracle#2](https://github.com/yerdnarthc/lane-oracle/issues/2)  
**Parent map:** [yerdnarthc/lane-oracle#1](https://github.com/yerdnarthc/lane-oracle/issues/1)  
**Verified date:** 2026-11-26 UTC (Dota 2 live patch: **7.42a**, released `2026-11-24T08:00:00Z`)

---

## Executive Summary & Recommendation

Under LaneOracle v1's standing constraints—**static-friendly / free-tier hosting, zero runtime API/LLM spend, Herald–Ancient primary audience, partial-draft responsiveness under a 25–30s clock, and plain-language coaching explanations**—no single external API supplies everything directly in browser JavaScript. However, a **build-time / scheduled GitHub Actions static JSON snapshot** combining three free primary/open sources satisfies every v1 data requirement at **$0 operating cost** and **zero runtime API failures or exposed secrets**:

1. **`odota/dotaconstants`** (`MIT` license, `raw.githubusercontent.com` with `Access-Control-Allow-Origin: *`): Base hero catalog (`127` heroes), localized names, aliases, primary attributes, legacy roles, Steam CDN asset paths, ability mechanics (`abilities.json`), and Aghanim's Scepter/Shard upgrades (`aghs_desc.json`).
2. **Valve first-party `dota2.com/datafeed/*`** (no auth/key, no CORS headers → server/CI-only): Authoritative hero **`complexity` (`1–3`)**, numeric **`role_levels` (`0–3`)**, active **Innate abilities (`ability_is_innate`)**, and real-time **major + letter patch detection** (`patchnoteslist`, e.g., `7.42` and `7.42a`).
3. **OpenDota API (`api.opendota.com/api`)** (`MIT` codebase, `60 req/min` & `3,000 req/day` free without a key, permissive CORS):
   - Use **`GET /api/heroStats`** for 7-day rolling bracket pick/win counts (`1_pick`–`6_pick` covering Herald through Ancient).
   - **Avoid `GET /api/heroes/{hero_id}/matchups`** as a primary matchup source: OpenDota's source code (`odota/core`) shows it queries only parsed/pro matches in `matches` across 365 days unfiltered by rank or patch (yielding tiny samples like `74` games for Anti-Mage vs. Storm Spirit).
   - Instead, run **chunked `GET /api/explorer` SQL queries against `public_matches`** in CI (~12–25 calls per snapshot, ~3.4s per 1M `match_id` chunk) filtered to `lobby_type = 7` (Ranked All Pick), `avg_rank_tier >= 10 AND avg_rank_tier < 70` (Herald–Ancient), and `start_time >= <current_patch_timestamp>` to compute **both full 127×127 enemy counter (`vs`) and ally synergy (`with`) matrices** tailored specifically to LaneOracle's target audience and current patch.
   - Optionally ingest **`GET /api/scenarios/laneRoles`** (`78 KB` total) as a noisy parsed-match lane distribution baseline, paired with LaneOracle-curated `Pos 1–5` role tags and coaching attributes.

### Critical Meta Discovery: Facets Were Removed in Patch 7.41

Live verification against Valve's official patch feed proves that **Valve removed Facets from Dota 2 in Patch 7.41 (`2026-03-24T07:00:00Z` in Valve `patchnoteslist`)**:

- `https://www.dota2.com/datafeed/patchnotes?version=7.41&language=english` explicitly records under `Global Changes`: `"Facets removed from the game"`.
- `https://www.dota2.com/datafeed/patchnotes?version=7.42&language=english` and `7.42a` contain `0` facet references, and live `https://www.dota2.com/datafeed/herodata?language=english&hero_id=<id>` returns `facets: []` and `facet_abilities: []` across tested heroes (`1`, `2`, `5`, `14`, `60`, `66`, `69`, `78`, `105`, `108`, `111`, `112`, `138`, `145`), while **Innate abilities** remain active (`ability_is_innate: true`).
- **Pitfall in `odota/dotaconstants`:** `build/hero_abilities.json` still emits `339` legacy facet entries parsed from `dotabuff/d2vpkr` VPK files—`321` marked `"deprecated": "true"` and `18` across `8` heroes (`night_stalker`, `chen`, `doom_bringer`, `brewmaster`, `oracle`, `techies`, `winter_wyvern`, `abyssal_underlord`) lacking the `"deprecated"` property in the JSON even though `dota2.com/datafeed/herodata` returns `facets: []` for all `8` of them (and `d2vpkr`'s current `npc_dota_hero_night_stalker.txt` already carries `"Deprecated" "True"`). **LaneOracle v1 should not build per-hero Facet selection.**

---

## Primary Data Sources Evaluated

### 1. Valve Official `dota2.com/datafeed/*` & Steam CDN

- **Primary endpoints probed live (`2026-11-26` UTC):**
  - `https://www.dota2.com/datafeed/herolist?language=english` (`16,425` bytes; `127` heroes)
  - `https://www.dota2.com/datafeed/herodata?language=english&hero_id=<id>` (`23,217` bytes for `hero_id=1`)
  - `https://www.dota2.com/datafeed/patchnoteslist?language=english`
  - `https://www.dota2.com/datafeed/patchnotes?version=<ver>&language=english` (`7.42` = `206,505` bytes)
  - Hero images/icons CDN (paths from `dotaconstants` `heroes.json`): `https://cdn.steamstatic.com/apps/dota2/images/dota_react/heroes/<slug>.png` and `https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/heroes/<slug>.png`
  - *(Note: `abilitydata` and `itemdata` returned `{"result":{"status":8}}`.)*
- **Data shape & capabilities:**
  - `herolist`: `id`, `name` (`npc_dota_hero_antimage`), `name_loc`, `name_english_loc`, `primary_attr` (`0`=Strength [`36` heroes], `1`=Agility [`34`], `2`=Intelligence [`34`], `3`=Universal [`23`]), `complexity` (`1`, `2`, or `3`).
  - `herodata`: Adds `bio_loc`, `hype_loc`, `npe_desc_loc`, `facets` (`[]`), `facet_abilities` (`[]`), `role_levels` (9-integer intensity array `0–3`), `attack_capability`, base stats, `talents`, and `abilities` (each with `name`, `name_loc`, `ability_is_innate` boolean, `ability_has_scepter`, `ability_has_shard`).
  - Cross-checking `herodata` `role_levels` against `dotabuff/d2vpkr` `Role` / `Rolelevels` across Anti-Mage, Axe, Crystal Maiden, Pudge, Chen, Doom, Enigma, and Enchantress confirms the fixed 9-slot ordering: `[0] Carry`, `[1] Support`, `[2] Nuker`, `[3] Disabler`, `[4] unused/0` (legacy Jungler slot), `[5] Durable`, `[6] Escape`, `[7] Pusher`, `[8] Initiator`.
  - **Missing:** Zero match, win-rate, counter, synergy, bracket, or Pos 1–5 role statistics.
- **Access, auth, CORS & headers (verified live):**
  - Free, unauthenticated, no API key required (`HTTP 200`, `Cache-Control: public,max-age=60`).
  - **No `Access-Control-Allow-Origin` header** on `www.dota2.com/datafeed/*` → **browser `fetch()` is blocked by CORS**; must be fetched in CI/server build scripts.
  - Steam CDN image headers (`cdn.cloudflare.steamstatic.com` and `cdn.steamstatic.com`) return `HTTP 200` with `Access-Control-Allow-Origin: https://www.dota2.com`. Standard HTML `<img>` tags render cross-origin normally, while `fetch()`/`<canvas>` pixel readback from another origin is blocked.
- **Freshness:** Official first-party source—updates immediately with Valve releases, including **letter patches** (`7.41a`–`7.41f`, `7.42`, `7.42a`).

### 2. `odota/dotaconstants` (GitHub / npm)

- **Primary sources inspected:**
  - Repository: `https://github.com/odota/dotaconstants` (`MIT` license; `package.json` `v10.9.0`, npm package `dotaconstants`)
  - Build script: [`tasks/updateconstants.ts`](https://github.com/odota/dotaconstants/blob/master/tasks/updateconstants.ts) and [`tasks/newpatch.ts`](https://github.com/odota/dotaconstants/blob/master/tasks/newpatch.ts)
  - Generated files (`build/`):
    - `heroes.json` (`128,700` bytes): `127` heroes with `id`, `name`, `localized_name`, `primary_attr` (`str`/`agi`/`int`/`all`), `attack_type`, `roles` (string list without `Rolelevels`), `img`, `icon`, `aliases` (e.g. `["am", "wei"]`), `cm_enabled`, `legs`, base stats. **Omits `complexity` and `role_levels`.**
    - `hero_abilities.json` (`249,722` bytes): Ability list, talents, and stale/deprecated `facets` arrays (see warning above).
    - `abilities.json` (`2,009,284` bytes): Structured `behavior` (`Passive`, `Unit Target`, `Point Target`, `AOE`, `Channeled`), `dmg_type` (`Physical`, `Magical`, `Pure`), `bkbpierce`, `dispellable`, `desc`, and `attrib` arrays (`STUN DURATION`, `RADIUS`, `DAMAGE`, `DURATION`).
    - `aghs_desc.json` (`80,024` bytes): Structured `has_scepter`, `scepter_desc`, `scepter_skill_name`, `has_shard`, `shard_desc` for all `127` heroes.
    - `patch.json`, `lobby_type.json`, `game_mode.json`.
- **Access, auth, CORS & terms:**
  - `MIT` license (`https://github.com/odota/dotaconstants/blob/master/LICENSE`); free, no key.
  - `https://raw.githubusercontent.com/odota/dotaconstants/master/build/heroes.json` returned `HTTP 200` with **`Access-Control-Allow-Origin: *`**; also importable directly at build time as the `dotaconstants` npm dependency.
- **Freshness & upstream dependency:**
  - `tasks/updateconstants.ts` pulls VDF/localization files from `https://raw.githubusercontent.com/dotabuff/d2vpkr/master/dota/...`.
  - Git commit history (`json/patch.json` and `build/` commits): Patch `7.42` (`2026-11-18T21:28:07Z`) had its `npm run patch 7.42` commit at `2026-11-18T21:38:05Z` and `PR #191` / `v10.9.0` merged at `2026-11-19T02:48:09Z` (~5 hours lag).
  - **Gap:** `patch.json` only records **numbered patches** (`7.40`, `7.41`, `7.42`) via `tasks/newpatch.ts`—**letter patches (`7.42a`) are not added to `patch.json`**.

### 3. OpenDota API (`api.opendota.com` + `odota/core` + `odota/web`)

- **Primary sources inspected:**
  - Live OpenAPI spec: `https://api.opendota.com/api` (`v31.1.1`) and `https://api.opendota.com/api/metadata`
  - Source implementation: [`svc/web.ts`](https://github.com/odota/core/blob/master/svc/web.ts), [`svc/api/spec.ts`](https://github.com/odota/core/blob/master/svc/api/spec.ts), [`svc/counts.ts`](https://github.com/odota/core/blob/master/svc/counts.ts), [`svc/scanner.ts`](https://github.com/odota/core/blob/master/svc/scanner.ts), [`svc/util/insert.ts`](https://github.com/odota/core/blob/master/svc/util/insert.ts), [`svc/util/scenariosUtil.ts`](https://github.com/odota/core/blob/master/svc/util/scenariosUtil.ts), [`sql/create_tables.sql`](https://github.com/odota/core/blob/master/sql/create_tables.sql), [`config.ts`](https://github.com/odota/core/blob/master/config.ts), [`LICENSE`](https://github.com/odota/core/blob/master/LICENSE) (`MIT`)
  - API key UI/pricing: [`odota/web` `Api.tsx`](https://github.com/odota/web/blob/master/src/components/Api/Api.tsx) and [`en-US.json`](https://github.com/odota/web/blob/master/src/lang/en-US.json)
- **Capabilities & subtle caveats verified in code:**
  - **`GET /api/heroStats`** (`167,876` bytes): Merges `dotaconstants` hero fields with 7-day rolling Redis counters (`counts.ts` → `rank = Math.floor(avg / 10)`), cached `60s`:
    - `1_pick`/`1_win` (**Herald**), `2_pick`/`2_win` (**Guardian**), `3_pick`/`3_win` (**Crusader**), `4_pick`/`4_win` (**Archon**), `5_pick`/`5_win` (**Legend**), `6_pick`/`6_win` (**Ancient**), `7_pick`/`7_win` (**Divine**), `8_pick`/`8_win` (**Immortal**), plus `pub_pick`/`pub_win`, `pub_pick_trend`/`pub_win_trend` (7 daily buckets), `turbo_picks`/`turbo_wins`, `pro_pick`/`pro_win`/`pro_ban`.
    - **Why `8_pick` & `8_win` are `0`:** Confirmed live (`"8_pick": 0, "8_win": 0` for Anti-Mage vs. `488,766` `pub_pick`) and in [`svc/scanner.ts`](https://github.com/odota/core/blob/master/svc/scanner.ts) (`"since Valve is hiding high MMR matches"`). Valve's `2025-03-19` update ([Steam News announcement](https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1794102528280807)) moved 8,500+ MMR matches into private Immortal Draft excluded from Web APIs. This does **not** impact LaneOracle's **Herald–Ancient (`1_pick`–`6_pick`)** primary segment.
    - **Limitation:** No role/lane split (`Pos 1–5`).
  - **`GET /api/heroes/{hero_id}/matchups`** (`7,248` bytes for `hero_id=1`):
    - **Critical finding from `spec.ts` & `insert.ts`:** Queries `matches JOIN player_matches` for opposing teams (`(player_matches.player_slot < 128) != (pm2.player_slot < 128)`) over the **past `365` days** (`start_time > now - 365*86400`). Because `upsertMatchPostgres` in `insert.ts` only persists **pro-tier (`premium`/`professional`) or parsed** matches into `matches`, live `/api/heroes/1/matchups` returned only `74` games for Anti-Mage vs. Storm Spirit—unfiltered by patch or rank bracket. **Unsuitable as LaneOracle's primary counter source.**
  - **Ally synergy (`with` teammates):** **No dedicated REST endpoint exists.**
  - **`GET /api/explorer?sql=...` against `public_matches` (verified live!):**
    - `public_matches` stores scanned public matches with `match_id` (PK), `start_time` (indexed), `lobby_type`, `game_mode`, `avg_rank_tier`, `radiant_win`, `radiant_team integer[]`, `dire_team integer[]`.
    - Direct unindexed `WHERE start_time > ...` scans hit OpenDota's `15,000 ms` `statement_timeout` (`HTTP 400 {"err":"Error: Query read timeout"}`), and `scenarios` returned `permission denied`.
    - **Chunked primary-key queries succeed fast:** Looking up the patch's starting `match_id` (`SELECT match_id, start_time FROM public_matches WHERE start_time >= 1794988800 ORDER BY start_time ASC LIMIT 1` → `0.51s`, `match_id = 9095067352`) and aggregating **1M `match_id` chunks** filtered to `lobby_type = 7` (Ranked All Pick) and `avg_rank_tier BETWEEN 10 AND 65` completed in **`3.38s`** live, returning rich Herald–Ancient ally pair samples (`44,557` Anti-Mage + Pudge games over a 5M slice). Running ~12–25 chunked CI queries yields **both** current-patch Herald–Ancient **enemy counters (`vs`)** and **ally synergies (`with`)** across all `127` heroes using `<1%` of the free daily quota. *(Note: `avg_rank_tier < 70` covers all Herald 1 through Ancient 5 `61–65` matches.)*
  - **`GET /api/scenarios/laneRoles`** (`78,185` bytes for all heroes): Queries `scenarios` (`MAXIMUM_AGE_SCENARIOS_ROWS: "4"` weeks of parsed matches) by `lane_role` `1–4` (`Safe`, `Mid`, `Off`, `Jungle`) and game duration bucket. Useful only as a **secondary/noisy lane signal**—not split by bracket, and `lane_role=1` lumps Pos 1 Carry with Pos 5 Hard Support while `lane_role=3` lumps Pos 3 Offlaner with Pos 4 Soft Support.
- **Access, rate limits, auth & CORS (verified live & in code):**
  - **Free tier (no key):** **`60` calls/minute**, **`3,000` calls/day** per client IP (`cf-connecting-ip`), verified via live `GET /api/heroStats` headers (`X-Rate-Limit-Remaining-Minute: 59`, `X-Rate-Limit-Remaining-Day: 2999`) and `/api/metadata`.
  - **Paid key tier:** Requires Stripe billing (`$0.01 per 100 calls` / `$0.0001` per call rounded up to nearest cent after the first `3,000` daily calls; `3,000` calls/min live `premRateLimit` vs. `300` default in `config.ts`). **Never expose an OpenDota paid key in client browsers** because Stripe usage is metered directly to the key owner.
  - **CORS (verified live):** `OPTIONS` (`204`) and `GET` (`200`) both return `Access-Control-Allow-Origin: https://laneoracle.example` and `Access-Control-Allow-Credentials: true` (`cors({ origin: true, credentials: true })` in `svc/web.ts`). Note that `HEAD` requests (`curl -I`) returned `403`.
  - **Licensing / attribution:** `odota/core` and `odota/dotaconstants` are `MIT`-licensed; OpenDota does not enforce strict attribution gates on unauthenticated endpoints, though crediting OpenDota in LaneOracle's footer/about panel is good practice.
- **Patch freshness:** `public_matches` and `heroStats` ingest Valve matches continuously in near real time (`scanner.ts`), allowing snapshots within hours/days of any patch or letter patch once `start_time` matches `dota2.com/datafeed/patchnoteslist`.

### 4. STRATZ GraphQL API (`api.stratz.com/graphql` & `stratz.com/api`)

- **Live probing outcome (`2026-11-26` UTC):** Probing `https://api.stratz.com/graphql` (`OPTIONS`), `https://stratz.com/api`, and `https://docs.stratz.com` with `curl` returned **`HTTP 403 Forbidden` with `Cf-Mitigated: challenge`** (Cloudflare challenge). Per research rules, the challenge was not bypassed; capabilities and limits below come from `stratz.com/api` documentation summaries and schema queries while flagging the Cloudflare block directly.
- **Capabilities & data shape (`stratz.com/api`):**
  - Strongest single analytics schema on paper: GraphQL `heroStats.matchUp` natively exposes both **`vs` (enemy counters)** and **`with` (ally synergies)** with `heroId2`, `winCount`, and `matchCount`, filterable by **`bracketBasicIds`** (e.g., `HERALD_GUARDIAN`, `CRUSADER_ARCHON`, `LEGEND_ANCIENT`, `DIVINE_IMMORTAL`), **`bracketIds`**, **`positionIds`** (`POSITION_1` through `POSITION_5`), and patch/game version.
  - Unlike OpenDota `scenarios/laneRoles`, STRATZ infers **Position 1–5** per match, making role-specific pick/win rates clean.
  - Still **lacks** subjective coaching tags (`frontline`, `waveclear`, `save`, plain-English explanations).
- **Access, rate limits, auth, CORS & terms (`stratz.com/api`):**
  - **Mandatory auth & header:** Every request requires `Authorization: Bearer <TOKEN>` (free Default Token via Steam login) **and** `User-Agent: STRATZ_API`.
  - **Rate limits (Default Token):** `20` calls/sec, `250` calls/min, `2,000` calls/hr, `10,000` calls/day. Higher-rate **Individual Tokens** / **Multi-Tokens** require application and monthly organic **referral traffic quotas** (linking users back to STRATZ match/hero pages). Default Tokens require a visible attribution link/badge back to STRATZ.
  - **Browser impossibility:**
    1. Exposing a Bearer JWT token in client-side JS leaks your developer quota.
    2. `User-Agent` is a **forbidden header name** in the browser Fetch standard—browsers silently strip or reject attempts to set `User-Agent: STRATZ_API`, and `api.stratz.com/graphql` is not suitable for direct browser CORS calls.
  - **Unattended CI risk:** Because `api.stratz.com/graphql` returned **`403 Cf-Mitigated: challenge`** to non-browser HTTP requests, unattended GitHub Actions cron jobs fetching from `api.stratz.com` risk getting blocked by Cloudflare unless an explicit exemption/allowlist is arranged with STRATZ.
- **Verdict for LaneOracle v1:** Attractive future enrichment if behind a whitelisted server/proxy, but **unsuitable as LaneOracle's primary automated v1 dependency** due to Cloudflare `403` bot mitigation, mandatory secret token + `User-Agent: STRATZ_API`, and referral-quota governance on scaled tokens.

### 5. Official Steam Web API (`api.steampowered.com`)

- **Primary sources inspected:**
  - `https://api.steampowered.com/ISteamWebAPIUtil/GetSupportedAPIList/v1/` (unauthenticated calls hide keyed interfaces like `IEconDOTA2_570` / `IDOTA2Match_570`)
  - [`https://partner.steamgames.com/doc/webapi/IEconDOTA2_570`](https://partner.steamgames.com/doc/webapi/IEconDOTA2_570)
  - [`https://steamcommunity.com/dev/apiterms`](https://steamcommunity.com/dev/apiterms) (`Steam Web API Terms of Use`)
- **Capabilities:** Only raw primitives—`IEconDOTA2_570/GetHeroes` (hero IDs & localized names), `IDOTA2Match_570/GetMatchHistoryBySequenceNum` / `GetMatchDetails` (individual raw match records). Provides **no** roles, complexity, innates, matchups, synergies, bracket splits, or lane stats.
- **Access, terms & CORS:**
  - Requires a Steam Web API key; **Terms of Use §2 explicitly forbid sharing the key** (*"keep your Steam Web API key confidential, and not to share it with any third party"*) → **illegal to use in client-side JS**.
  - `100,000` calls/day limit; `api.steampowered.com` returns **no `Access-Control-Allow-Origin` header**.
  - Additionally, Valve disabled public WebAPI exposure of 8,500+ MMR Immortal Draft matches on `2025-03-19`.
- **Verdict:** Redundant for LaneOracle v1 (`dota2.com/datafeed` + `dotaconstants` + OpenDota already expose Valve's constants and aggregated public match records without key-management or raw match ingestion infrastructure).

### 6. Excluded Alternatives: Dotabuff & Dota2ProTracker

- **Dotabuff (`dotabuff.com`):** Has no free public API. `https://www.dotabuff.com/robots.txt` explicitly restricts automated AI/content ingestion (`Content-Signal` reservations and crawl constraints). Excluded on legal/terms and access grounds.
- **Dota2ProTracker (`dota2protracker.com`):** Live `HEAD` probe returned `HTTP 403` behind Cloudflare. Tracks `8,500+` MMR / pro tournament replays rather than **Herald–Ancient** solo-queue pubs (a completely different meta, e.g., hero execution complexity and game pacing differ starkly between Guardian/Archon and 9k MMR), and offers no free open public API. Excluded for both access and target-audience mismatch.

---

## Comparison Matrices

### Matrix 1: Capabilities & Data Shape

| Capability / Field | Valve `dota2.com/datafeed` | `odota/dotaconstants` | OpenDota REST (`heroStats` / `scenarios`) | OpenDota `/explorer` (`public_matches`) | STRATZ GraphQL | Steam Web API |
|---|---|---|---|---|---|---|
| Primary attribute (`str`/`agi`/`int`/`uni`) | Yes (`0–3` enum) | Yes (`str`/`agi`/`int`/`all`) | Yes (via `dotaconstants`) | Join `dotaconstants` | Yes | No |
| Localized names & aliases | `name_loc` (no aliases) | `localized_name` + `aliases` | Yes | Join `dotaconstants` | Yes | `GetHeroes` (names only) |
| Complexity (`1–3`) | **Yes (`complexity`)** | **No** | **No** | No | Yes | No |
| Role levels (`0–3` across 9 roles) | **Yes (`role_levels`)** | Roles array only (no levels) | Roles array only | No | No | No |
| Hero portraits & icons | Infer from `name` | Exact `img` / `icon` CDN paths | Yes | Join `dotaconstants` | CDN | No |
| **Facets** *(removed in 7.41)* | `[]` (accurate) | Stale (`321` deprecated, `18` unflagged) | Mirrors `dotaconstants` | N/A | Deprecated post-7.41 | No |
| **Innate abilities** | **Yes (`ability_is_innate`)** | Partial (`abilities` list, no explicit innate flag) | No | No | Yes | No |
| Enemy counter / matchup stats | No | No | `/heroes/{id}/matchups` (**365d pro/parsed only — biased**) | **Yes (custom SQL by patch & bracket)** | **Yes (`matchUp.vs`)** | Raw matches only |
| Ally synergy stats | No | No | **No endpoint** | **Yes (custom SQL by patch & bracket)** | **Yes (`matchUp.with`)** | Raw matches only |
| Herald–Ancient bracket split | No | No | **`1_pick`–`6_pick` (7d, no role split)** | **`avg_rank_tier 10–69`** | **`bracketBasicIds` / `bracketIds`** | No |
| Role / lane win rates | No | No | `scenarios/laneRoles` (Safe/Mid/Off/Jg only, 4w, all MMRs) | No lane/pos columns in `public_matches` | **Yes (`POSITION_1`–`5`)** | No |
| Coaching tags (`frontline`, `waveclear`, `save`) | **No** | **No** (raw `abilities.json` effects only) | **No** | **No** | **No** | **No** |

### Matrix 2: Access, Rate Limits, Auth, CORS & Terms

| Dimension | Valve `dota2.com/datafeed` | `odota/dotaconstants` | OpenDota API (`api.opendota.com`) | STRATZ GraphQL (`api.stratz.com`) | Steam Web API (`api.steampowered.com`) |
|---|---|---|---|---|---|
| **Free tier** | Unlimited (public CDN/nginx) | Free (`MIT` + GitHub/npm) | Free: `60/min`, `3,000/day` (`api/metadata`) | Free Default Token: `20/s`, `250/m`, `2k/h`, `10k/d` | Free: `100,000/day` |
| **Paid tier** | None | None | Optional Stripe key: `$0.01 / 100 calls` after `3k/d`, `3,000/min` | None (higher tiers require referral traffic quotas) | None |
| **Auth / Key required** | **No** | **No** | **No** (for free tier) | **Yes** (`Bearer` token + `User-Agent: STRATZ_API`) | **Yes** (`?key=...`) |
| **Client browser key policy** | N/A | N/A | Paid key must stay server-side | Token + `User-Agent` unusable in browser | **Strictly forbidden in browser** (`apiterms` §2) |
| **Live CORS (`GET` / `OPTIONS`)** | **Blocked** (no `Access-Control-Allow-Origin`) | **Allowed** (`*` on `raw.githubusercontent.com`) | **Allowed** (`Access-Control-Allow-Origin: <origin>`, `HEAD` returns `403`) | **Blocked** (`HTTP 403 Cf-Mitigated: challenge` + forbidden `User-Agent`) | **Blocked** (no `Access-Control-Allow-Origin`) |
| **License / Attribution** | Valve game data; avoid implying endorsement | `MIT` license | `MIT` codebase; attribution recommended | Mandatory attribution link/badge; referral quota on higher tiers | `apiterms`: "as is" disclaimers, no endorsement claim, no unfair competitive advantage |

### Matrix 3: Patch Freshness & Snapshot Feasibility

| Source | Major Patch Update Lag | Tracks Letter Patches (`7.42a`)? | Payload / Call Budget for Full Snapshot | Unattended CI Snapshot Viability |
|---|---|---|---|---|
| **Valve `dota2.com/datafeed`** | Immediate (`0` lag) | **Yes** (`patchnoteslist`) | `1` `herolist` (`16 KB`) + `127` `herodata` (`~3 MB` raw) + `1` `patchnoteslist` | **High** (`HTTP 200`, no auth, fast) |
| **`odota/dotaconstants`** | ~5 hours (`7.42` merged `2026-11-19T02:48Z`) | **No** (`patch.json` omits `7.42a`) | `~2.47 MB` raw across 4 JSONs (or npm package import) | **High** (zero API calls if installed/raw-fetched) |
| **OpenDota `heroStats` + `explorer`** | Continuous match ingestion (`scanner.ts`) | **Yes** (filter `public_matches.start_time >= patch_timestamp`) | `1` `/heroStats` + `1` `/scenarios/laneRoles` + `~12–25` `/explorer` chunk queries (`~3.4s` each) | **High** (`<1%` of `3,000/day` free limit, zero auth) |
| **STRATZ GraphQL** | Near real-time | Yes | ~1–10 GraphQL calls | **Low/Fragile** (`HTTP 403 Cf-Mitigated: challenge` on automated probe) |

---

## Coaching Attributes & "Why This Fits" Data Gap

Issue #2 specifically asks whether coaching tags (`disable`, `frontline`, `burst`, `waveclear`, `push`, etc.) exist upstream or must be derived/curated. **Primary-source inspection confirms they do not exist as ready-made draft coaching labels anywhere:**

1. **What can be deterministically derived at build time:**
   - **Valve `role_levels` (`0–3`)** from `dota2.com/datafeed/herodata` gives baseline intensity for `Disabler`, `Nuker`, `Durable`, `Initiator`, `Pusher`, `Escape`, `Carry`, `Support` (plus `complexity` `1–3`).
   - **OpenDota `dotaconstants/build/abilities.json` + `aghs_desc.json`** provides structured skill fields: `bkbpierce: "Yes"` (BKB-piercing lockdown/damage), `behavior` (`"AOE"`, `"Point Target"`, `"Channeled"`), `dmg_type` (`"Magical"`, `"Physical"`, `"Pure"`), `dispellable`, and `attrib` keys like `STUN DURATION`, `RADIUS`, `DURATION`.
2. **What must be lightly curated in-repo (~127 records):**
   - **True `Pos 1–5` role viability** (since OpenDota `scenarios/laneRoles` collapses Pos 1+5 into Safe Lane and Pos 3+4 into Offlane, and Valve `roles` lacks Pos 4/5 distinction).
   - **Modern coaching tags** where Valve's legacy `role_levels` mislead players: e.g., `frontline` (initiator/space-maker vs. passive tank), `waveclear` (depush/flash-farm), `save` (Oracle/Dazzle/Shadow Demon/Abaddon), `hard_cc` (instant hex/stun vs. soft slow), `no_micro` / execution tags for playstyle filtering (`docs/jobs-to-be-done.md`).
   - **Concise 1-line coaching hooks** (*"why this fits"* templates combining the statistical edge from `vs`/`with` data + the hero's curated/derived role tag, e.g., *"Strong vs. Anti-Mage (+4.2% Herald–Ancient) · Adds instant BKB-piercing lockdown your draft lacks"*).

---

## Recommended Snapshot Pipeline for LaneOracle v1

Because all runtime lookups must finish instantaneously under a **25–30 second draft clock** with **$0 backend cost**, LaneOracle v1 should run **100% on precomputed static JSON bundled or served from `public/data/`**, refreshed automatically by a scheduled GitHub Actions workflow (e.g., daily at `04:00 UTC` + manual `workflow_dispatch` + patch watcher):

1. **Detect current patch:** Fetch `https://www.dota2.com/datafeed/patchnoteslist?language=english` to get the latest patch (`patch_number`, `patch_timestamp`, e.g., `7.42` or `7.42a`).
2. **Sync Hero & Ability Constants:**
   - Fetch `https://www.dota2.com/datafeed/herolist` + `herodata` (`127` heroes) for `complexity`, `role_levels`, `primary_attr`, and `ability_is_innate`.
   - Combine with `odota/dotaconstants` (`heroes.json`, `abilities.json`, `aghs_desc.json`) for `aliases`, `img`/`icon` CDN paths, and ability `bkbpierce`/`STUN DURATION`/`AOE` hints. *(Ignore `hero_abilities.json`'s legacy `facets`.)*
3. **Compute Herald–Ancient Current-Patch Stats (`api.opendota.com`):**
   - Fetch `/api/heroStats` (`1` call) for 7-day bracket pick/win counts (`1_pick`–`6_win` for Herald–Ancient, plus `7_pick`/`7_win` Divine if shown as optional reference).
   - Fetch `/api/scenarios/laneRoles` (`1` call) as a fallback lane prior.
   - Run chunked `/api/explorer` queries on `public_matches` (`lobby_type = 7`, `avg_rank_tier >= 10 AND avg_rank_tier < 70`, `match_id >= <patch_start_match_id>`, `1M` `match_id` windows with `~1.5s` pacing) to aggregate full `127×127` **enemy matchup (`vs`)** and **ally synergy (`with`)** counts + Wilson/Bayesian-smoothed deltas for **Herald–Ancient Ranked All Pick** on the active patch (`~15–25` calls total, well within the `60/min`, `3,000/day` free tier). *(If a brand-new patch is `<48h` old and sample counts are thin, fall back gracefully to a trailing 14-day window until sample sizes stabilize.)*
4. **Merge with Repo-Curated Coaching Metadata:** Validate with TypeScript/Zod (`Pos 1–5`, coaching tags, 1-line hooks), compact into minified static JSON (`~150–300 KB` gzipped), and commit/deploy statically.

---

## Impact on Open Questions in Map Issue #1

- **Dota 2 patch, facet, and ban mechanics depth:** Per-hero **Facet selection should be dropped for v1** because Valve removed Facets in Patch 7.41 (`2026-03-24`). Keep **Innate abilities** (`ability_is_innate`) as read-only hero context/coaching enrichment.
- **Patch & meta freshness workflow:** Relying on `dotaconstants` alone misses **letter patches** (`7.42a`) and `complexity`/`role_levels`. Polling Valve's `dota2.com/datafeed/patchnoteslist` in a daily GitHub Action catches both major and letter patches on day 0 and triggers fresh OpenDota `public_matches` aggregation for the new `patch_timestamp`.
- **Recommendation scoring & coaching copy model:** Enemy counters and ally synergies (`vs` / `with`) for Herald–Ancient should be aggregated from OpenDota `public_matches` via `/api/explorer` (not `/heroes/{id}/matchups`), while `Pos 1–5` viability and coaching traits (`frontline`, `waveclear`, `hard_cc`, `save`, `burst`) must combine deterministic derivation (`role_levels` + `abilities.json`) with a lightweight curated hero metadata file.
- **Attribution & compliance:** Include MIT attribution for `odota/dotaconstants` / OpenDota and a clear non-affiliation notice for Valve/Dota 2 data and CDN assets (`dota2.com`, `cdn.steamstatic.com`).
