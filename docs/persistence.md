# Persistence

## Save Boundary

Interactive runs autosave only between events: after a choice applies effects, queues follow-ups, clears the current card, and advances the turn, but before the next draw. This keeps card input and presentation out of persistence while preserving every gameplay mutation.

New Run writes the initial between-turn state before drawing its first event. Because the event RNG state is included, Continue reproduces the pending draw and its on-draw effects rather than rerolling or applying them twice.

CLI autoplay never probes, writes, or deletes the interactive autosave. The explicit `--abandon-run` maintenance action is the only CLI path that deletes it.

## Stored Data

`user://autosave.json` contains versioned primitives:

- Current turn and reign.
- Event RNG seed and exact RNG state.
- Every resource ID and integer value.
- Every current faction ID with Power and Loyalty integers.
- Ordered active deck IDs.
- Ordered queued event IDs, including duplicates.
- Last appearance turn by event ID for cooldown calculations.
- Appearance count by event ID for maximum-appearance rules.

The save does not contain live `Resource` objects, current event/choices, choice directions, drag/result UI state, game-over presentation, derived faction Influence, or duplicate broad-state booleans.

## Validation

Continue appears only when the file parses and passes validation. `SaveManager` rejects:

- Missing or unsupported versions.
- Invalid turn/reign values.
- Incomplete resource or faction sets.
- Faction Power outside `0..100` or Loyalty outside `-100..100`.
- Unknown or duplicate active deck IDs.
- Missing Default, conflicting Peace/War, or conflicting Single/Married base decks.
- Unknown queued event IDs.
- Unknown event-tracking IDs, negative counts, or impossible appearance turns.

An invalid save is reported on the menu. Beginning a New Run atomically replaces it only after the fresh save has been written successfully. Game over and content-stalled runs first replace valid state with a terminal tombstone, then delete it. If deletion alone fails, the invalid tombstone remains and Continue still cannot revive the dynasty.

Options exposes Abandon Run only for a valid autosave and requires confirmation before routing deletion through `Main`. `--abandon-run` performs the same primary and temporary autosave deletion without interactive confirmation. Both paths are idempotent when no save exists.

## Write Strategy

`SaveManager` serializes to `autosave.json.tmp`, then atomically replaces the primary file. Content IDs resolve through the same `ContentCatalog` resource graph used to create a new run; placeholder deck or event resources are never reconstructed from IDs.

The current format version is `3`. Version `1` saves are intentionally invalid because the realm stores only Food/Gold and four factions. Version `2` saves remain valid: their `Treasury` resource key is restored as `Gold` and the next between-turn autosave writes version `3`. Future schema or stable-ID changes require an explicit migration decision before the roadmap's migration-test item can be completed.
