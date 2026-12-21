# MagicBook display settings

Paths are relative to the Unity client unless they start with `../game/`.
Use this for a new magic, balance review or display-only change.

## Trace the value first

1. Identify the snake_case `serverName`, cast kind, effective description key
   (`magic.text` when present, otherwise snake_case), and exact game object names.
   Read `Assets/Scripts/Data/Magic/LocalCombinedMagicData.cs` and `MagicCastKind.cs`.
2. Trace the cast, prefab initializer and hit or effect component in
   `../game/crates/sim/src/game/domain/`. Check whether the owner passes damage
   to the child or the child reads its own value. Distinguish target selection,
   collider size, blast size, per-hit damage, cooldown and time to expire.
   Use the relevant current parameter data. Record the source and version of
   example numbers. Old fixtures can differ from the client cache.
3. Start with the output of `Assets/Scripts/Data/Magic/MagicBookStats.cs`.
   If the default already says what the player needs, omit the magic from
   `Assets/Resources/MagicBookStats.json`. For exceptions, edit just that
   server name. Preserve other overrides in the same entry.

## Default rows and exceptions

The default order is HP, damage, explosion radius, duration, attack range,
attack interval, unit speed, summon quantity. A default value must be positive.
Radius is specific to Explosion, speed to Unit, and quantity to Unit or Building
with a count above one. Damage uses `attackDamage` for units and buildings.
Keep mana separate. `CardManaCost.Of` supplies the book chip and one deck row.
Do not expose internal fields such as mass or magic_id.

- `exclude` lists default parameter names. It wins over `replace`.
- `replace` is keyed by default parameter name. It preserves the row position
  and inherits omitted label, value and unit. A label-only change keeps the
  default value filter. An explicit value can display zero, negative numbers
  or data from another object. A replacement only runs for a visited row.
- `add` appends rows in order. Each requires `label` and a string `value`.
  Use it for additional sources, derived values or a parameter outside the
  default cast kind. Avoid repeating a default. To move a row, exclude and add.
- `label` and `unit` are suffixes of `stat.<label>` and `unit.<unit>` in
  MagicBook. Reuse keys where the meaning matches. For new keys, follow
  [localization.md](../../../docs/localization.md) and add one shared ID and
  both translations. Duration and attack interval inherit `seconds`. Set
  `unit` to `""` to clear an inherited suffix. Added rows need explicit units.
  `seconds` displays `60초` / `60s` and `perSecond` displays `50/초` / `50/s`.
  Keep units out of labels. Labels must not contain the row separator `: `.
- Keep strings single-line. `MagicInfo` splits rows on newlines and on the
  first `: `. Deck popups consume the same values, sometimes two per line.

## Templates and calculations

`MagicBookDetailText.Expand` resolves every `$(target:parameter)` in a value
or detailed description. Use ASCII identifiers with underscores. `self`
looks up the exact server name first, then linked game objects via
`GameParameterResolver`. `$(self:mana_cost)` uses the card cost. A named object
such as `$(vine:damage)` always reads that object directly. Choose an explicit
name when several objects share a magic_id. A missing reference produces
`—` in prose and hides the whole stat row, including partial dimensions.
Values use invariant decimals with up to three fractional digits.

Detailed descriptions can use `$(self:attack_interval)초` in Korean and
`$(self:attack_interval)s` in English. Units in prose belong to the localized
sentence. Keep `summary.*` short and free of numbers and tokens per the
localization guide. Never copy unexpanded placeholders into bot text.

`$(calc:key)` invokes `MagicBookStats.TryCalculate`. Templates do not evaluate
arithmetic. Use a server parameter whenever possible. Add a tested calculation
only when the simulation derives a value. Match defaults, rounding and bounds.

| Key | Simulation rule |
| --- | --- |
| `healLimit` | Negate integer damage and clamp at zero. Actual healing is limited by missing HP and charge. |
| `capacity`, `percent`, `charge` | Battery maximum, initial percentage and charge per second. Defaults 600, 30, 50. Minimum capacity 1, percent 0–100, charge at least 0. |
| `initial` | Integer capacity × percent / 100, truncated. |
| `lifetime` | Truncate HP × attack interval / positive damage for mana well and wind totem. |
| `groundLock` | Half tidal warhead damage rounded half up. Original lock determines damage even if another enemy is struck. |
| `largeFlame` | Twice the flame damage against a large unit. |

## Worked settings

The examples below are independent extracts of the same top-level JSON object.

### Dragon tower and its projectile

```json
{
  "dragon_tower": {
    "replace": {
      "attack_interval": {"label": "launchInterval"}
    },
    "add": [
      {"label": "flameDamage", "value": "$(dragon_flame:damage)"},
      {"label": "largeFlame", "value": "$(calc:largeFlame)"},
      {"label": "flameSpeed", "value": "$(dragon_flame:speed)"},
      {"label": "blastRadius", "value": "1"}
    ]
  }
}
```

Keep HP, duration and attack range. Relabel the firing interval. Follow
`DragonTowerPrefabInitializer` to `FlameLauncher`, then `DragonFlamePrefabInitializer`
and `Shot::on_collision_with_enemy`. The tower sets flight distance. The flame
sets base damage and speed. `dragon_flame.radius` is the collision radius.
`Shot::IMPACT_EXPLOSION_RADIUS` sets blast radius. With flame damage 30, the
large-unit hit is 60. Change the input to 37 and expect 74 without editing JSON.

### Healing and battery

```json
{
  "healing_totem": {
    "replace": {
      "damage": {"label": "healLimit", "value": "$(calc:healLimit)"},
      "attack_interval": {"label": "healInterval"}
    },
    "add": [
      {"label": "batteryCapacity", "value": "$(calc:capacity)"},
      {"label": "initialCharge", "value": "$(calc:initial) ($(calc:percent)%)"},
      {"label": "chargeRate", "value": "$(calc:charge)", "unit": "perSecond"}
    ]
  }
}
```

`HealingTotem` checks its carrier on a timer and pauses recharge during combat.
The life tree starts its cooldown after healing, recharges in combat and
selects an ally in range. Use `healCooldown` and `healRadius` for the tree.
Both consume only HP actually restored. Capacity 600 at 30% starts at 180.

### Wind totem and compound values

```json
{
  "wind_totem": {
    "exclude": [
      "damage",
      "attack_interval"
    ],
    "add": [
      {"label": "duration", "value": "$(calc:lifetime)", "unit": "seconds"},
      {"label": "pushArea", "value": "$(self:push_range_x) × $(self:push_range_z)"},
      {"label": "pushInterval", "value": "0.5", "unit": "seconds"}
    ]
  }
}
```

`WindPushComponent` uses the full forward X and ground Z dimensions.
Y is height. X = 3, Y = 1 and Z = 6 must display `3 × 6`. Missing Z hides
the range. Keep literal values in sync with Rust constants in `Shot`,
`WindPushComponent`, `ManaWellMob`, `FireLordSpiritPrefabInitializer`,
`SpiritBombMagic` and `SpiritBombChannel`. A literal does not track balance data.

## Validate

1. Parse the JSON and check duplicate keys, parameter spelling, label and unit
   IDs in both locales. Check the exact rendered names, units and row order.
   Test a magic without overrides and a magic with exclusions, replacement
   and added rows. Confirm no raw keys, partial values or duplicate mana.
2. Run Unity Edit Mode `MagicBookStatsTests.DefaultsAndOverridesFollowCurrentParameters`
   and `CardHoverSummaryTests.EveryMagicHasShortNumericFreeTextInBothLocales`.
   Vary linked damage, asymmetric dimensions, zero charge and fractional time.
   Refresh the parameter list between cases to exercise cache invalidation.
3. Inspect the book, both deck popups and the hand summary in Korean and
   English. Check long rows, compact wrapping and switching selection quickly.
   Distinguish standalone checks from actual Editor or WebGL runs in test notes.
