# CLI Testing

## Commands

Run a simulation that resolves up to 100 event cards:

```bash
godot --headless --path . -- --autoplay 100
```

Run the same deterministic simulation again:

```bash
godot --headless --path . -- --autoplay 100 --seed 42
```

Run assertion-based dynasty progression tests:

```bash
godot --headless --path . -- --run-tests
```

Print built-in help:

```bash
godot --headless --path . -- --help
```

Restore every player preference to its default value:

```bash
godot --headless --path . -- --reset-settings
```

Delete the current autosave and its temporary file:

```bash
godot --headless --path . -- --abandon-run
```

Capture every production asset-gallery section and visual state:

```bash
godot --path . -- --capture-asset-gallery captures/asset-gallery
```

The standalone `--` is required when launching through Godot. It separates engine arguments from values returned by `OS.GetCmdlineUserArgs()`.

Both `--autoplay 100` and `--autoplay=100` are accepted; the gallery option supports the same separated or `=` value forms. Counts must be between `1` and `100000`. Seeds are unsigned whole numbers and are only valid with autoplay. Help, autoplay, progression tests, gallery capture, settings reset, and run abandonment are exclusive command modes; combining or repeating them is invalid.

## Semantics

The count means resolved events, including queued follow-up events. Autoplay draws through `GameSession`, then randomly selects from `ActiveChoices`; conditions and all normal effects still apply. It never selects a filtered or unavailable choice.

The simulation stops when it reaches the requested count, reaches a legitimate game over, or cannot draw a valid event. Game over is a successful simulation outcome because dynasty loss is intended gameplay. No valid event is a test failure because it indicates broken content or an unreachable runtime state.

When no seed is supplied, the generated session seed appears in the `SESSION` and `AUTOPLAY_SUMMARY` lines. Pass that seed to reproduce the run. Reproduction assumes unchanged content ordering and random-call behavior.

`--reset-settings` writes the default fullscreen, indicator-name, reduced-motion, outcome-advance, and tutorial values. `--abandon-run` loads and validates the current autosave, awards its projected dynasty XP through the same finalizer as the GUI, then invalidates `user://autosave.json` and `user://autosave.json.tmp`. It loads content and the player profile but does not construct interactive scenes. Missing-save abandonment remains idempotent; a save/profile failure exits `2` and retains the valid autosave for retry.

`--capture-asset-gallery` loads the production gallery and current content catalog without creating a run or touching save data. It exports stable `1280x1200` PNG pages covering the complete vertical scroll range and writes a manifest containing asset coverage and section names. Run it with a graphical renderer. On display-less CI, place the command behind a virtual display such as `xvfb-run`; passing Godot's `--headless` flag intentionally fails with exit `2` because its dummy renderer cannot produce trustworthy pixels.

`--run-tests` executes deterministic assertions inside the Godot runtime. It covers the `59, 24, 40` reign example and `1,845` XP result, faction persistence through succession, heir-safe game over, level thresholds, active-save restoration, profile restoration, duplicate-award prevention, Default choice shape, crisis-transition probability, and conditional-choice styling and requirement glyphs. Tests use isolated temporary files and never touch the interactive autosave or profile.

## Exit Codes

| Code | Meaning |
| --- | --- |
| `0` | Command or all assertions completed, event limit reached, valid game over reached, or help printed |
| `2` | Runtime simulation, maintenance filesystem operation, or gallery rendering/export failed |
| `64` | Invalid command-line arguments |

These codes make autoplay and maintenance actions suitable for scripts and CI smoke tests.

## Log Categories

| Category | Content |
| --- | --- |
| `SESSION` | Run start and event RNG seed |
| `DRAW` | Turn draw and follow-up priority |
| `DECKS` | Active, suppressed, and selectable deck sets |
| `CONDITION`, `FILTER` | Evaluated conditions and rejection reasons |
| `CANDIDATE`, `WEIGHT`, `SELECT` | Candidate weights and random roll outcomes |
| `PRESENT`, `CHOICES`, `CHOICE` | Presented event and currently valid choices |
| `EFFECT` | Effect type before application |
| `RESOURCE`, `FACTION`, `DECK`, `QUEUE` | Exact state mutation deltas |
| `TURN`, `RESULT`, `STATE` | Turn progression, narrative result, and complete snapshot |
| `REIGN`, `SUCCESSION`, `GAME_OVER`, `PROFILE` | Dynasty lifecycle and progression changes |
| `AUTOPLAY`, `AUTOPLAY_SUMMARY` | Random choice steps and final machine-readable-style result |

Example terminal trace:

```text
[GAME][SELECT] pool=event selected=guild-charter weight=7 roll=9.885/15
[GAME][AUTOPLAY] step=1/5 event=guild-charter randomChoice=0 preview="Grant the charter"
[GAME][RESOURCE] Gold: 50 -> 62 (+12)
[GAME][FACTION] Nobility.Loyalty: 0 -> -6 (-6)
[GAME][TURN] Advanced to 2
[GAME][AUTOPLAY_SUMMARY] outcome=LimitReached requested=5 resolved=5 turn=6 reign=1 seed=42 rulers=1 dynastyXp=25 reason="<empty>"
```
