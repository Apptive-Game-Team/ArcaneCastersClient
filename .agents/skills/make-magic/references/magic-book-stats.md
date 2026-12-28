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
   Leave display_stats NULL when defaults suffice. For exceptions, preserve
   unrelated properties and use the database register-game-object skill.

## Storage and rollout

Use a new versioned Flyway migration in the database repository. The
initial seed is `V140_20261221__add_magic_book_display_stats.sql`. Each
`magics.display_stats` JSONB value is the document for **one** magic.
SQL NULL gives the default rows. Never wrap a row in its magic name.
The lobby returns the object as `displayStats` from `GET /api/data/magics`.
Unity caches the document with the magic and reads live parameter values
when rendering. There is no local layout file. Change `updated_at` on each
changed magic or versioned clients may keep old settings.

For an existing document, preserve unrelated keys. Example of replacing
one existing formula in a later migration:

```sql
WITH patch AS (
    SELECT id, jsonb_set(display_stats, '{calculations,largeFlame}',
        '["mul",["trunc","$(dragon_flame:damage)"],2]'::jsonb) AS doc
    FROM magics WHERE name = 'dragon_tower'
)
UPDATE magics AS m
SET display_stats = patch.doc, updated_at = now()
FROM patch
WHERE m.id = patch.id AND m.display_stats IS DISTINCT FROM patch.doc;
```

`jsonb_set` needs the parent object to exist. For a first document,
set the whole JSONB value. Check the intended magic exists and re-read the
result. Keep `add` ordered and merge it explicitly because JSONB concatenation
replaces arrays. Use a new migration to clear a document with SQL NULL.
Apply schema and seed before the lobby and client. Deploy new units,
localization keys or operators before using them in later DB-only changes.
Never change `indicator` or combat data to change a display row.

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

Use `$(calc:key)` to read a named expression from this magic's `calculations`
object. Names are local to one document. An expression is a JSON number,
a complete reference string, or a prefix array. For example,
`["mul","$(dragon_flame:damage)",2]` has two operands. Never use executable
code or an inline arithmetic string. Use a formatted string only in `value`.

| Operation | Arguments after the operator |
| --- | --- |
| `add`, `sub`, `mul`, `div`, `min`, `max` | Two numbers, evaluated in order. Division by zero is invalid. |
| `abs`, `floor`, `ceil`, `trunc`, `round` | One number. Round uses floor(x + 0.5), including negative ties. |
| `clamp` | Value, lower bound, upper bound. Lower must not exceed upper. |
| `fallback` | Expression, alternate expression if the first fails. Zero is valid. |

Nest arrays and refer to other calculations with `$(calc:other)`. Keep each
evaluation within 16 nesting levels below the root and 128 visited nodes,
including references. Use acyclic definitions. Unknown operations, missing
inputs, non-finite results and exhausted limits are invalid. A failed
replacement retains the default if available. An invalid added row is skipped.
A failed reference in prose appears as `—`. The Unity interpreter is
`Assets/Scripts/Data/Magic/MagicBookFormula.cs`. Keep arithmetic consistent
with server truncation, bounds and defaults. These formulas only affect text.

Examples from the seed migration follow. These names have no special meaning to Unity.

| Key | Simulation rule |
| --- | --- |
| `healLimit` | Negate integer damage and clamp at zero. Actual healing is limited by missing HP and charge. |
| `capacity`, `percent`, `charge` | Battery maximum, initial percentage and charge per second. Defaults 600, 30, 50. Minimum capacity 1, percent 0–100, charge at least 0. |
| `initial` | Integer capacity × percent / 100, truncated. |
| `lifetime` | Truncate HP × attack interval / positive damage for mana well and wind totem. |
| `groundLock` | Half tidal warhead damage rounded half up. Original lock determines damage even if another enemy is struck. |
| `largeFlame` | Twice the flame damage against a large unit. |

## Worked settings

Each example is the complete display_stats value for a single row.

### Dragon tower and its projectile

```json
{
  "replace": {
    "attack_interval": {"label":"launchInterval"}
  },
  "add": [
    {"label":"flameDamage","value":"$(dragon_flame:damage)"},
    {"label":"largeFlame","value":"$(calc:largeFlame)"},
    {"label":"flameSpeed","value":"$(dragon_flame:speed)"},
    {"label":"blastRadius","value":"1"}
  ],
  "calculations": {
    "largeFlame": ["mul",["trunc","$(dragon_flame:damage)"],2]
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
  "replace": {
    "damage": {"label":"healLimit","value":"$(calc:healLimit)"},
    "attack_interval": {"label":"healInterval"}
  },
  "add": [
    {"label":"batteryCapacity","value":"$(calc:capacity)"},
    {"label":"initialCharge","value":"$(calc:initial) ($(calc:percent)%)"},
    {"label":"chargeRate","value":"$(calc:charge)","unit":"perSecond"}
  ],
  "calculations": {
    "healLimit": ["max",0,["mul",-1,["trunc","$(self:damage)"]]],
    "capacity": ["max",1,["trunc",["fallback","$(self:battery_capacity)",600]]],
    "percent": ["clamp",["trunc",["fallback","$(self:battery_initial_percent)",30]],0,100],
    "initial": ["floor",["div",["mul","$(calc:capacity)","$(calc:percent)"],100]],
    "charge": ["max",0,["trunc",["fallback","$(self:battery_charge_per_second)",50]]]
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
  "exclude": ["damage","attack_interval"],
  "add": [
    {"label":"duration","value":"$(calc:lifetime)","unit":"seconds"},
    {"label":"pushArea","value":"$(self:push_range_x) × $(self:push_range_z)"},
    {"label":"pushInterval","value":"0.5","unit":"seconds"}
  ],
  "calculations": {
    "lifetime": ["trunc",["div",["mul","$(self:hp)","$(self:attack_interval)"],"$(self:damage)"]]
  }
}
```

`WindPushComponent` uses the full forward X and ground Z dimensions.
Y is height. X = 3, Y = 1 and Z = 6 must display `3 × 6`. Missing Z hides
the range. Keep literal values in sync with Rust constants in `Shot`,
`WindPushComponent`, `ManaWellMob`, `FireLordSpiritPrefabInitializer`,
`SpiritBombMagic` and `SpiritBombChannel`. A literal does not track balance data.

## Validate

1. Run the database migration checks and verify the lobby returns an object.
   Round-trip the response through JsonCodec and check a legacy cache.
   Parse the JSON and check duplicate keys, parameter spelling, label and unit
   IDs in both locales. Check the exact rendered names, units and row order.
   Test a magic without overrides and a magic with exclusions, replacement
   and added rows. Confirm no raw keys, partial values or duplicate mana.
2. Run all Unity Edit Mode tests in `MagicBookStatsTests`
   and `CardHoverSummaryTests.EveryMagicHasShortNumericFreeTextInBothLocales`.
   Vary linked damage, asymmetric dimensions, zero charge and fractional time.
   Refresh the parameter list between cases to exercise cache invalidation.
3. Inspect the book, both deck popups and the hand summary in Korean and
   English. Check long rows, compact wrapping and switching selection quickly.
   Distinguish standalone checks from actual Editor or WebGL runs in test notes.
