# UI Visual Language

The HUD communicates kingdom state through silhouette, segmented lines, color, and progression art. Exact backend numbers are intentionally absent from player-facing faction and realm indicators.

## Factions

Each faction uses a distinct person-based SVG portrait:

| Faction | Visual identity | Accent |
| --- | --- | --- |
| Military | Armored soldier and shield | Red |
| Nobility | Crowned courtier | Purple |
| Church | Mitred cleric and crozier | Gold |
| Peasantry | Farmer and pitchfork | Green |
| Merchants | Trader and coin | Teal |

Portrait source files are `128x128` SVGs under `assets/icons/factions/`.

Faction names are shown by default in small uppercase accent-colored text beneath each portrait. The named layout uses a `136`-pixel indicator row and holds the ring center near the top, leaving the lower arc gap for the label without shrinking the portrait or ring. `Show faction names` in Options can hide the labels; hidden mode restores the compact `116`-pixel row and recenters the rings.

Faction `Vector2I.X` remains `Power` in the domain model and is described as Strength in the interface. Power has no gameplay minimum or maximum. The portrait always renders at `50x50`; Strength changes the number of emphasized segments on a tighter `45`-pixel-radius four-part ring instead of changing portrait size.

| Strength level | Backend range | Emphasized segments |
| --- | --- | --- |
| Frail | Below `20` | 0 |
| Weak | `20` through `39` | 1 |
| Established | `40` through `59` | 2 |
| Strong | `60` through `79` | 3 |
| Dominant | `80` or higher | 4 |

The ring uses the same faction accent as its name. Segments above the current Strength level use a dim version of that accent; emphasized segments are thicker and brighter. This keeps faction identity stable while segment count communicates Strength.

Faction `Vector2I.Y` remains Loyalty and also has no gameplay minimum or maximum. A persistent expression badge at the ring's upper-right edge shows its five qualitative bands. Values moving within a Loyalty band do not change the HUD.

| Loyalty level | Backend range | Expression |
| --- | --- | --- |
| Hostile | Below `-60` | Angry |
| Opposed | `-60` through `-21` | Sad |
| Uncertain | `-20` through `19` | Neutral |
| Supportive | `20` through `59` | Happy |
| Devoted | `60` or higher | Delighted |

Rules may derive Influence as `Power × Loyalty`, but Influence has no separate HUD channel because it is not stored state. Ring emphasis and the Loyalty expression expose its two source dimensions qualitatively.

Tooltips use qualitative bands:

| Strength | Loyalty |
| --- | --- |
| Frail | Hostile |
| Weak | Opposed |
| Established | Uncertain |
| Strong | Supportive |
| Dominant | Devoted |

Do not add exact values, continuous progress bars, or numeric labels to faction indicators. Debug terminal logs may retain exact values because they are developer-facing backend diagnostics.

## Active Decks

Every current deck provides a `128x128` SVG through `DeckResource.Icon`:

| Deck | Symbol |
| --- | --- |
| Default / Royal Court | Crowned castle |
| Peace | Dove and olive branch |
| War | Crossed swords |
| Single | Solitary crowned figure |
| Married | Interlocked rings |
| Heir | Crowned child |
| Starvation | Empty bowl and broken wheat |

The active-deck row displays icon medallions only. `DisplayName` is available as a tooltip, but must not return as a permanent text chip. New decks must provide an SVG icon when authored.

## Realm Values

Each realm value has one horizontal `640x128` SVG texture sheet containing five `128x128` frames:

| Resource | Frame progression |
| --- | --- |
| Food | Dry bent wheat, sparse stalks, tied sheaf, full sheaf, abundant sheaf with apple accent |
| Treasury | Broken coin, worn crown-stamped coin, small stack, multiple stores, crown-stamped coin bag |
| Stability | Split broken castle, timber-braced keep, repaired keep, strong castle, fortified castle |
| Prestige | Split broken crown, riveted iron crown, simple gold crown, jeweled open crown, closed royal crown |

`ResourceIndicator.CalculateFrameIndex` normalizes against `MaximumDisplayValue`, currently `100`. Five equal bands select indexes `0..4`; underflow and overflow use the outer frames. The current thresholds are `0`, `20`, `40`, `60`, and `80`, with `100` remaining on frame `4`. A matching four-segment ring emphasizes exactly `frame index` blocks in the resource's accent color, including zero emphasized segments for the first frame. This deliberately repeats the same broad value through both the changing image and the segmented line.

Tooltips identify the resource and use Depleted, Scarce, Steady, Abundant, or Overflowing. Do not expose the underlying integer in the regular HUD.

Each resource also has a standalone `128x128` identity icon under `assets/icons/resources/`. These use the representative middle-tier tied sheaf, small coin stack, repaired keep, and simple gold crown. Future menus, effect previews, editor tooling, and accessibility views should use the standalone icon instead of cropping a state frame from the sheet.

Resource sheets and standalone identities follow the faction portraits' illustrative treatment: broad dark contours establish one connected silhouette, flat midtones establish material, and sparse bright inset strokes preserve depth at HUD scale. Each progression keeps a persistent visual anchor across all five frames: wheat stalks, crown-stamped coin, central gatehouse, or crown band. The broken coin, castle, and crown use two substantial outward-tilted halves with a bold zigzag center gap; thin crack lines are not sufficient for the depleted state. Coin rims, timber braces, masonry courses, crown gems, and wheat kernels may add identity, but each frame must remain recognizable before those details are visible. The standalone identity shares its geometry and palette with frame two rather than becoming a separate interpretation.

## Asset Rules

- Keep faction SVG view boxes at `128x128`.
- Keep deck SVG view boxes at `128x128` and readable at roughly `34x34` screen pixels.
- Keep standalone resource SVG view boxes at `128x128` and visually consistent with their sheets.
- Keep Loyalty expression SVG view boxes at `128x128` and readable at roughly `30x30` screen pixels.
- Keep resource sheets horizontal with exactly five `128x128` frames.
- Preserve transparent backgrounds so controls can provide hover and state auras.
- Use strong silhouettes and dark outlines that survive mobile scaling.
- Never encode gameplay state into filenames or separate UI booleans.
- Update this document and `ResourceIndicator` together if frame count or display range changes.

## Event Prose

Event descriptions use Godot BBCode. Bold the sentence that carries the immediate problem and use a small standalone SVG as a pictographic lead when it improves scanning. A typical description is:

```text
[img=32x32]res://assets/icons/resources/food.svg[/img]
[b]Rain flattened the southern fields.[/b]
Villagers gather beneath the keep, waiting to learn who will eat.
```

`EventCard` centers the complete description. Do not add `[center]` in authored content, do not use remote image URLs, and do not substitute decorative icons for information that must remain accessible in prose.

## Change Glyphs

Five standalone SVGs under `assets/icons/changes/` describe qualitative direction and magnitude:

| Meaning | File | Symbol |
| --- | --- | --- |
| Really negative | `really-negative.svg` | Double crimson down arrow |
| Negative | `negative.svg` | Rust down arrow |
| Neutral | `neutral.svg` | Muted equal sign |
| Positive | `positive.svg` | Green up arrow |
| Really positive | `really-positive.svg` | Double green up arrow |

Pair a change glyph with a resource, faction, or deck identity icon. A substantial Treasury gain can be rendered as:

```text
[img=32x32]res://assets/icons/resources/treasury.svg[/img][img=24x24]res://assets/icons/changes/positive.svg[/img]
```

The arrow set remains available for concise authored consequence prose, but the live HUD uses the indicator channels directly. While a drag is armed, the UI projects `ResourceEffect` and `FactionEffect` operations in authored order without applying or storing projected state. Resource and faction Power gains cover the next ring segment with a thicker neutral-light overlay; losses cover the current emphasized segment with a thicker neutral-dark overlay. At maximum, a gain reuses the final segment and adds a light continuation stroke after the ring end. At zero, a loss reuses the first dim segment and adds a dark continuation stroke with a neutral outline before the ring start. The extra strokes sit in the open bottom gap and make continued overflow/underflow visible. Absolute deltas below `10` use weaker segment opacity, deltas of `10` or more use stronger opacity, and zero draws no overlay. Neutral brightness preserves the faction accent beneath each Power estimate.

Five expression SVGs live under `assets/icons/loyalty/`: angry, sad, neutral, happy, and delighted. The persistent badge uses them for Hostile, Opposed, Uncertain, Supportive, and Devoted state. During a live preview, the badge keeps that current-state face and overlays a dark inset marker with one up/down arrow for a weak change or two for a strong change. Gains use the change palette's `#68ad78` green and losses use its `#d06a4f` rust. No projected face is shown, keeping the preview limited to direction and broad magnitude. A zero delta shows no arrows. Returning the card to its neutral zone clears previews immediately.

These icons must not create or persist a second gameplay value. They communicate direction and broad magnitude only; exact deltas remain in backend rules and developer diagnostics.

## Input Glyphs

Control prompts pair short text with SVG glyphs from `assets/icons/input/`. The set covers pointer drag, touch drag, left stick, keyboard arrow keys, gamepad directional controls, number keys, Enter, Escape, and the physical south/east gamepad face-button positions. Keyboard arrows use an inverted-T keycap cluster with Up above Left, Down, and Right; the gamepad keeps a separate generic directional-pad glyph. The face-button glyphs highlight position rather than printing `A`, `B`, Cross, or Circle, so one visual contract works across common controller layouts.

Input glyphs use the existing dark timber, aged-gold, positive green, and negative rust palette. They are supporting recognition cues rather than replacements for text: armed controller prompts still say `Release this decree` and `Cancel`, and the menu legend still says `Navigate`, `Select`, and `Back`. Menu action names remain plain text. Hints show only the last meaningfully used Pointer, Touch, Keyboard, or Gamepad category and switch in place when another category is used. Mobile defaults to Touch; desktop defaults to Gamepad when one is connected and Keyboard otherwise. Controller hot-plugging updates the category, while passive cursor movement does not.

## Event Card States

The event card has three presentation states while keeping one title:

| State | Card body | HUD consequences |
| --- | --- | --- |
| Neutral | `EventAbstract.Description` with BBCode | Current qualitative state only |
| Armed choice | Plain `EventChoice.PreviewText` | Segment overlays for resources/Power; arrow-marked current face for affected Loyalty |
| Resolved | Plain `EventChoice.ResultText` | Actual qualitative state; timed mode shows circular progress |

Every pointer press begins neutral. The card enters the armed state only after pointer displacement reaches `EventCard.CommitDistance`. Moving back inside that radius restores neutral presentation, and releasing there cancels. A release while armed commits the decree; the returning card becomes the resolved card instead of opening a separate per-turn result panel. By default, a circular aged-gold line fills clockwise over the outcome delay and reaches a complete ring when the next event is due. Tap-to-continue mode hides this timer, changes the footer prompt, and holds the result until the player taps the card or presses Enter/Space.

Card prompts expose the active input category through text-plus-glyph rows. Keyboard uses arrows for one through four choices: the first press holds the card toward the selected panel's exact radial direction, the same arrow commits, and the opposite arrow returns to neutral. Five through nine choices replace approximate direction headings with numbers ordered clockwise from Up. A number-row or numpad key holds that choice, the same number commits, another number switches the preview, and Backspace returns to neutral. Gamepad uses the left stick for any radial choice; `A`/Cross releases an armed card and `B`/Circle cancels it. Pointer and touch each show their own drag vocabulary. Reduced motion removes keyboard tweens. Enter, Space, or the south face button advance only a waiting tap-to-continue result. Escape or controller cancel leaves gameplay for the main menu when no drag is active.

The small drag/swipe instruction sits directly beneath the main card prompt with a compact gap and a larger bottom inset, keeping it away from the card border on portrait layouts.

The event card and radial choice-hint layout share the same event-area center. Hint distance accounts for both the card and panel rectangles, so diagonal layouts from three through nine choices clear the card while remaining within the event area. At the `675x1200` portrait reference, the card narrows to `364` pixels and decree panels to `175` pixels. Left/Right panels can extend `22` pixels into the SafeArea margin and tuck about `20` pixels beneath the card; the card remains above them while most of each panel stays readable. Wider event areas interpolate toward the previous `460`-pixel card and `205`-pixel panels. Desktop opens at `1280x720`, while expanded canvas stretching retains the portrait reference for phone-shaped displays. Authors must keep `PreviewText` concise enough to fit.

The five faction indicators keep full-size portraits, rings, and Loyalty badges at narrow widths. Like resources, they remain equal `ExpandFill` controls and naturally share the available row width above a `116`-pixel minimum; only their responsive gap may become slightly negative when required. The four resource indicators similarly retain their ring geometry while using a `126`-pixel minimum and responsive gaps.

The drag must also align with the assigned direction. For one-choice acknowledgement events, the direction is Up, the neutral prompt says `SWIPE UP`, and sideways/downward movement does not arm the choice.

## Main Menu

The `Feudal Simulator` menu uses the same near-black, dark timber, and aged-gold palette as the game HUD. Continue is the largest and brightest action when a valid save exists. Without a save it is absent, allowing New Run to become the primary action rather than displaying a disabled dead end. Exit Game remains the final muted action and closes the application without changing the autosave.

The initial primary action receives a visible gold focus outline. An auto-switching text-plus-glyph legend identifies the current pointer/touch selection action or keyboard/gamepad navigation, select, and back controls beneath the action panel. Arrow keys or D-pad move through the main actions and Options; opening Options or the abandonment overlay transfers focus into that layer, and closing it restores focus to its opener. Escape/controller cancel closes the abandonment overlay first, then Options, and exits only from the top-level menu. Gameplay cancel returns to this menu through the same path as the header Menu button when no card drag is active.

Options replaces the action stack in the same framed panel. Tutorial enablement, fullscreen, faction-name visibility, reduced card motion, and tap-to-continue outcomes persist in `user://settings.cfg`; tutorial enablement is visible and defaults on but has no behavior yet. Reset Settings to Defaults updates every toggle immediately and writes one default configuration. Abandon Run appears only when Continue is available and opens a dark, blocking confirmation overlay before deletion. Faction names default to visible. Reduced motion removes card return and keyboard-choice tweens. Timed outcomes remain the default; enabling tap-to-continue removes the automatic result delay and requires a deliberate card tap, Enter, or Space.
