# Customer Journey Map: LaneOracle

**Date:** 2026-11-27

## Objectives

1. Pinpoint where alt-tab and 30-second clock friction causes drop-off between opening LaneOracle and locking in a hero pick.
2. Ensure the live-draft flow delivers a trustworthy, explained shortlist in **under 10 seconds**—even with partial picks.
3. Turn one-off counter lookups into a repeat pre-match ritual where players learn _why_ picks work.

## Persona

- **"RankedSolo Sam" (Primary):** Herald–Ancient solo-queue Dota 2 player (~2–4 games/evening, single-monitor or second-monitor setup). Tired of alt-tabbing to ad-cluttered stat sites or paying for heavy overlays; wants calm, fast guidance tailored to their role, attribute, and playstyle.

---

## Journey Map

| Stage                   | **1. Awareness**                                                                                                                            | **2. Consideration**                                                                                                      | **3. Decision (First Live Draft)**                                                                                      | **4. Service (In-Draft Coaching)**                                                                                                 | **5. Loyalty (Repeat Sessions)**                                                                           |
| ----------------------- | ------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------- |
| **Customer Actions**    | Loses a lopsided draft; searches Reddit/Google for _"lightweight Dota 2 draft helper"_ or sees a clean Gruvbox screenshot shared in r/DotA2 | Opens LaneOracle before queuing; scans UI, tests selecting 1–2 enemy heroes and toggling role/attribute/playstyle filters | Keeps LaneOracle open in a browser tab during queue pop; enters early picks (1–4 heroes) during the 25–30s draft window | Reads top 2–3 recommendations + 1-line _"why this fits"_ explanations; filters out heroes they don't play; locks in hero in Dota 2 | Bookmarks LaneOracle; opens it every ranked session; shares draft wins or tool link with friends/stack     |
| **Touchpoints**         | Reddit / Discord / Google search / word-of-mouth                                                                                            | Landing / main draft workspace (hero picker + criteria controls)                                                          | Browser tab (alt-tab or second monitor), keyboard search / quick-pick hero slots                                        | Recommendation cards, synergy/counter badges, 1-line coaching notes                                                                | Browser bookmark / pinned tab, saved filter preferences (`localStorage`)                                   |
| **Customer Experience** | Frustrated after a 40-min draft loss; skeptical of bloated stat sites (_"Another ad-filled table?"_)                                        | Relieved by calm Gruvbox UI and instant load; curious (_"Does this actually explain why, not just throw numbers?"_)       | Time-anxious as pick timer ticks down (_"Can I enter picks fast enough before 0:00?"_)                                  | Confident and relieved when a clear pick + 1-line reason clicks; annoyed if input takes too many clicks                            | In control and proud (_"I countered their offlaner and actually understood why"_); recommends to teammates |
| **KPIs**                | Unique visitors, referral/search clicks                                                                                                     | Time-to-first-interaction (<10s), filter test rate                                                                        | Draft-started rate (≥1 hero entered), time to enter 3–4 heroes (<10s)                                                   | Recommendation-to-lock completion, zero-bounce during draft window                                                                 | Day-7 / Day-30 return rate, sessions per week, share/referral rate                                         |
| **Product Goals**       | Stand out via clean, zero-install coaching identity                                                                                         | Communicate value immediately without sign-up walls or clutter                                                            | Eliminate input friction so partial drafts return instant results                                                       | Deliver accurate, understandable coaching under a 30s clock                                                                        | Build habit & trust through consistent patch accuracy and saved preferences                                |
| **Areas / Owners**      | Community & SEO / Landing copy                                                                                                              | UI/UX & Front-end                                                                                                         | Interaction speed & Keyboard/Quick-select UX                                                                            | Draft engine, Hero data & Coaching copy                                                                                            | Persistence (local preferences), Patch updates & Feedback loop                                             |

---

## Highest-Impact Pain Points & Opportunities

1. **Biggest drop-off risk (Stage 3 — Decision):** Typing or clicking 5–9 heroes in 25 seconds causes panic.
   - _Opportunity:_ Keyboard-first hero search, 1-click draft slots, and strong recommendations starting from just 1–3 known picks.
2. **Biggest trust builder (Stage 4 — Service):** Raw win-rate numbers don't calm timer anxiety.
   - _Opportunity:_ Lead each recommendation with a concise, scannable _"why"_ (e.g., _"Punishes PA's weak early lane + adds catch your lineup lacks"_).
3. **Biggest retention hook (Stage 5 — Loyalty):** Re-selecting preferred role and playstyle every game gets tedious.
   - _Opportunity:_ Remember the player's last filters and hero pool locally (`localStorage`) with zero login required.
