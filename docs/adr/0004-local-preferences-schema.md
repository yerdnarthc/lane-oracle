# Versioned localStorage Preferences Schema (laneoracle.prefs.v1)

LaneOracle persists player filter criteria and **Personal Hero Pool** preferences atomically in browser `localStorage` under the single key `laneoracle.prefs.v1`, using stable integer Valve `hero_id`s. The live **Draft Board** (**Allied Picks**, **Enemy Picks**, **Banned Heroes**, active capture target, and search query) stays ephemeral and resets on every page reload.

## Wire Format

Default payload:

```json
{
  "version": 1,
  "position": 0,
  "primaryAttribute": 0,
  "traits": [],
  "maxComplexity": 3,
  "noMicroOnly": false,
  "comfortPoolOnly": false,
  "excludedHeroIds": [],
  "comfortHeroIds": []
}
```

| Field              | JSON Type | Valid Values                      | C# Mapping (`LaneOracle.Core`)                                                                                                                              |
| :----------------- | :-------- | :-------------------------------- | :---------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `version`          | integer   | `1`                               | `PlayerPreferences.SchemaVersion`                                                                                                                           |
| `position`         | integer   | `0..5`                            | `0` = `null` (Any); `1..5` = `Position.Pos1`..`Position.Pos5` (`(int)Position + 1`)                                                                         |
| `primaryAttribute` | integer   | `0..4`                            | `0` = `null` (Any); `1` = `Strength`, `2` = `Agility`, `3` = `Intelligence`, `4` = `Universal` (`(int)PrimaryAttribute + 1`)                                |
| `traits`           | integer[] | `0..7` (distinct, sorted)         | `(int)PlaystyleTrait`: `0` = `Initiator`, `1` = `Frontline`, `2` = `HardCC`, `3` = `Burst`, `4` = `Waveclear`, `5` = `Save`, `6` = `Pusher`, `7` = `Escape` |
| `maxComplexity`    | integer   | `1..3`                            | `1` or `2` verbatim; `3` maps to `int.MaxValue` (uncapped) in `HeroCriteria`                                                                                |
| `noMicroOnly`      | boolean   | `true` / `false`                  | `HeroCriteria.NoMicroOnly`                                                                                                                                  |
| `comfortPoolOnly`  | boolean   | `true` / `false`                  | `PersonalHeroPool.ComfortPoolOnly`                                                                                                                          |
| `excludedHeroIds`  | integer[] | distinct, sorted Valve `hero_id`s | `PersonalHeroPool.ExcludedHeroIds`                                                                                                                          |
| `comfortHeroIds`   | integer[] | distinct, sorted Valve `hero_id`s | `PersonalHeroPool.ComfortHeroIds`                                                                                                                           |

### Recovery and Hydration

- Malformed JSON, non-object roots, unsupported `version`, missing fields, or invalid field types/ranges fall back to `PlayerPreferences.Default` without throwing.
- Unknown `hero_id`s absent from the loaded `MetaSnapshot` are silently pruned on hydration.

## Considered Options

- **Separate `localStorage` keys per filter or hero list:** Rejected because partial writes can leave criteria and pool state inconsistent and require coordinating migrations across multiple keys.
- **String enum names in `localStorage`:** Rejected in favor of compact integer codes (`0` = Any for optional filters) validated with manual `JsonDocument`/`Utf8JsonWriter` parsing so serialization stays reflection-free and IL-trim safe.
- **Persisting the live Draft Board:** Rejected because previous match picks should never leak into a new game after reloading.

## Consequences

- `src/LaneOracle.Core/Drafting/PlayerPreferences.cs` is the single codec and validation boundary for `laneoracle.prefs.v1`, tested directly by `tests/LaneOracle.Core.Tests/PlayerPreferencesTests.cs`.
- `src/LaneOracle.Web/Services/PlayerPreferencesStore.cs` handles `localStorage` JS interop and swallows storage quota or privacy-mode `JSException`s so drafting continues unaffected.
- Any breaking schema change must increment the key and `version` (e.g., `laneoracle.prefs.v2`).
