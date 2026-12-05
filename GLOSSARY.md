# LaneOracle

A lightweight Dota 2 draft coaching assistant that turns partial live picks and player criteria into a ranked hero shortlist with concise reasoning.

## Language

### Draft State

**Draft Board**:
The live match state entered by the player, holding up to four **Allied Picks**, up to five **Enemy Picks**, and any number of **Banned Heroes**.
_Avoid_: Team slots, pick board

**Allied Pick**:
A hero chosen or hovered by one of the player's four teammates on the **Draft Board**, contributing ally synergy and team-need context while removing itself from **Candidate Heroes**.
_Avoid_: Teammate slot, friendly hero

**Enemy Pick**:
A hero chosen by an opponent on the **Draft Board**, contributing counter-matchup scoring while removing itself from **Candidate Heroes**.
_Avoid_: Opponent slot, counter target

**Banned Hero**:
A hero marked unavailable on the **Draft Board** that removes itself from **Candidate Heroes** without affecting matchup or synergy scores.
_Avoid_: Ban slot, disabled hero

### Hero Criteria & Filtering

**Position**:
One of the five ranked farm-priority and lane assignments—`Pos 1 (Carry)`, `Pos 2 (Midlaner)`, `Pos 3 (Offlaner)`, `Pos 4 (Soft Support)`, and `Pos 5 (Hard Support)`—of which a hero may support one or more with primary versus flex viability.
_Avoid_: Role, utility support, lane

**Primary Attribute**:
A hero's innate Dota 2 attribute class (`Strength`, `Agility`, `Intelligence`, or `Universal`).
_Avoid_: Main stat, hero type

**Playstyle Trait**:
One of the eight functional kit capabilities (`Initiator`, `Frontline`, `Hard CC`, `Burst`, `Waveclear`, `Save`, `Pusher`, `Escape`) used as an `AND` filter on **Candidate Heroes** and to detect missing team needs.
_Avoid_: Valve role, tag, class

**Complexity**:
A hero's execution difficulty tier (`1–3`) alongside micro-management burden (`No Micro`), used to cap **Candidate Heroes**.
_Avoid_: Difficulty, skill floor

**Innate Ability**:
A hero's built-in passive ability displayed as read-only context on a **Recommendation** without affecting filtering or scoring.
_Avoid_: Facet, passive perk

**Personal Hero Pool**:
A player's locally stored hero eligibility preferences, defaulting to all heroes minus **Personal Exclusions** with an optional **Comfort Pool** mode that intersects with active filters.
_Avoid_: Roster, favorites, allowlist

**Personal Exclusion**:
A hero explicitly hidden by the player from **Candidate Heroes** across sessions.
_Avoid_: Blocklist, ignored hero

**Comfort Pool**:
A player's starred subset of familiar heroes that optionally restricts **Candidate Heroes** when Comfort Pool mode is enabled.
_Avoid_: Mains, hero pool

### Coaching Output

**Candidate Hero**:
An eligible hero remaining after removing the **Draft Board** and applying active **Position**, **Primary Attribute**, **Playstyle Trait**, **Complexity**, and **Personal Hero Pool** hard filters.
_Avoid_: Eligible pick, option

**Recommendation**:
A ranked **Candidate Hero** surfaced for the current **Draft Board** (or current-patch meta when empty), paired with a **Coaching Note** and falling back to relaxed near-matches when fewer than three candidates pass.
_Avoid_: Suggestion, tip, result

**Coaching Note**:
A concise one-line explanation attached to a **Recommendation** summarizing why the pick fits the **Draft Board**.
_Avoid_: Reason, explanation, tooltip

**Coaching Hook**:
A curated one-line piece of hero-specific guidance reused inside a **Coaching Note** when no draft edge is strong enough to cite.
_Avoid_: Slogan, tagline, description

**Edge Badge**:
A short label on a **Recommendation** highlighting its strongest measurable advantage, such as a win-rate or matchup delta.
_Avoid_: Score chip, delta pill
