# Persistence

## Save Boundary

Interactive runs autosave only between events: after a choice applies effects, queues follow-ups, clears the current card, and advances the turn, but before the next draw. This keeps card input and presentation out of persistence while preserving every gameplay mutation.

New Run writes the initial between-turn state before drawing its first event. Because the event RNG state is included, Continue reproduces the pending draw rather than rerolling it. Drawing and presenting an event never mutates kingdom state; choice effects are persisted at the next between-turn save after commitment.

CLI autoplay never probes, writes, or deletes the interactive autosave. The explicit `--abandon-run` maintenance action is the only CLI path that deletes it.

## Stored Data

`user://autosave.json` contains versioned primitives:

- Current turn and reign.
- Stable dynasty run ID.
- Immutable generated dynasty shield design: shape, field pattern/color, and charge/color.
- Ordered completed ruler lifespans; the current ruler remains implicit until succession or game over.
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
- Invalid run IDs, non-positive reign lifespans, or history inconsistent with turn/reign.
- Missing, out-of-range, or insufficiently contrasting dynasty shield components.
- Incomplete resource or faction sets.
- Invalid integer structure; resource, Power, and Loyalty debt/overcharge are all valid persisted state.
- Unknown or duplicate active deck IDs.
- Missing Default, conflicting Peace/War, or conflicting Single/Married base decks.
- Unknown queued event IDs.
- Unknown event-tracking IDs, negative counts, or impossible appearance turns.

An invalid save is reported on the menu. Beginning a New Run atomically replaces it only after the fresh save has been written successfully. Content-stalled runs first replace valid state with a terminal tombstone, then delete it. On no-heir game over, the completed profile award is written first. Only then is the autosave invalidated. If the profile write fails, the prior autosave remains so the terminal decree can be replayed; stable run IDs make a later successful award idempotent. If deletion alone fails, the invalid tombstone remains and Continue still cannot revive the dynasty.

The active-run menu exposes Abandon Run only for a valid autosave and requires confirmation before routing finalization through `Main`. `--abandon-run` is the non-interactive form of the same scored operation. Both load and validate the saved session, award its current projected dynasty XP by stable run ID, and only then invalidate the primary and temporary autosaves. Missing-save CLI abandonment remains idempotent.

## Write Strategy

`SaveManager` serializes to `autosave.json.tmp`, then atomically replaces the primary file. Content IDs resolve through the same `ContentCatalog` resource graph used to create a new run; placeholder deck or event resources are never reconstructed from IDs.

The current autosave format version is `6`. Version `5` saves remain supported and deterministically receive their original run ID's version-1 shield during restoration. Version `4` and earlier saves remain unsupported because Loyalty moved from a signed `-100..100` scale to the shared unbounded `0..100` normal scale.

## Player Profile

`user://profile.json` is independent from the active autosave and `user://settings.cfg`. Version `3` stores one record per finished dynasty. Versions `1` and `2` derive the same frozen version-1 shield from their stable run IDs during migration, and version `1` records remain no-heir game-over endings:

- Stable run ID.
- Immutable generated dynasty shield design.
- UTC completion time.
- Typed game-over or abandonment ending.
- Ordered ruler lifespans; completed reigns are positive and only an abandoned current reign may be zero.
- Scoring formula version.
- Awarded XP, validated as five XP per recorded decree multiplied by the number of rulers.

`ProfileManager` writes through `profile.json.tmp` and atomically replaces the primary file. Duplicate run IDs are rejected during validation and ignored during awarding. Scoring version `2` applies five XP per decree; a development profile containing only obsolete version-1 awards loads as empty and is atomically replaced when the next dynasty is awarded rather than silently reinterpreting old XP. Other invalid profile data remains an error. Lifetime XP, current level, and progress within that level are derived rather than persisted. `RunFinalizer` writes this profile award before invalidating either a no-heir or abandoned autosave; profile failure retains the save for retry. Reset Settings, content stalls, and autoplay never alter this file.
