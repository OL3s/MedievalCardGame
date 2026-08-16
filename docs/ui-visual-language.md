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

Portrait source files are `128x128` SVGs under `assets/icons/factions/`.

Faction names are shown by default in small uppercase accent-colored text beneath each portrait. The named layout uses a `136`-pixel indicator row and holds the ring center near the top, leaving the lower arc gap for the label without shrinking the portrait or ring. `Show indicator names` in Options controls both faction and resource labels; hidden mode restores the compact faction row and recenters the rings.

Faction `Vector2I.X` remains `Power` in the domain model and is described as Strength in the interface. Power is unbounded, while its five event-facing blocks remain clamped conceptually to `0..4`. The portrait always renders at `50x50`; normal Strength changes the number of emphasized segments on a tighter `45`-pixel-radius four-part ring instead of changing portrait size.

| Strength level | Backend range | Emphasized segments |
| --- | --- | --- |
| Frail / block 0 | Below `20`, including debt | 0 |
| Weak | `20` through `39` | 1 |
| Established | `40` through `59` | 2 |
| Strong | `60` through `79` | 3 |
| Dominant / block 4 | `80` or higher, including overcharge | 4 |

The ring uses the same faction accent as its name. Segments above the current Strength level use a dim version of that accent; emphasized segments are thicker and brighter. This keeps faction identity stable while segment count communicates Strength.

Faction `Vector2I.Y` remains Loyalty. Like Power, it starts at `50`, uses a normal `0..100` scale, and accumulates debt or overcharge beyond that range. A persistent expression badge sits in the ring's open lower center and shows its five qualitative blocks. Loyalty overflow has no additional visual cue because decoration around the small badge reduces readability.

| Loyalty level | Backend range | Expression |
| --- | --- | --- |
| Hostile / block 0 | Below `20`, including debt | Angry |
| Opposed / block 1 | `20` through `39` | Sad |
| Uncertain / block 2 | `40` through `59` | Neutral |
| Supportive / block 3 | `60` through `79` | Happy |
| Devoted / block 4 | `80` or higher, including overcharge | Delighted |

Rules derive signed Influence from normal-range Power and Loyalty sentiment centered on `50`. Influence has no separate HUD channel because it is not stored state.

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
| Plague | Afflicted face and warning marks |
| Bankruptcy | Crossed-out debt ledger |

The shared state row displays active-deck rounded square tiles from the left and compact Food/Gold indicators at the right edge. Both icons use the same `54x54` footprint, with a `16`-pixel tile corner radius and a `36x36` deck icon area. When indicator names are visible, one uppercase `ACTIVE DECKS` label sits beneath the deck tiles, aligned with the first tile, while Food and Gold retain their individual labels. The deck and resource sections are each `70` pixels tall and the row expands to accommodate focused previews. `DisplayName` remains available as a tooltip when the heading is hidden. New decks must provide an SVG icon when authored.

## Realm Values

Each realm value has one horizontal `640x128` SVG texture sheet containing five `128x128` frames:

| Resource | Frame progression |
| --- | --- |
| Food | Dry bent wheat, sparse ear, tied pair, full sheaf, broad sheaf |
| Gold | Split coin, single coin, two coins, three coins, coin bag |

`ResourceBands` owns the shared boundaries at `20`, `40`, `60`, and `80`; `ResourceIndicator` maps its derived tag directly to frame indexes `0..4`. Debt and overcharge retain the outer frame and block tag. A matching four-segment ring emphasizes exactly `frame index` blocks in the resource's accent color. A separate thin concentric ring sits inside those normal blocks with a dark gap between them. Values from `-100..0` fill complete `25`-point tiers backward in rust red on the inner ring, while values from `100..200` fill complete tiers forward in green. Any overflow displays tier I; each crossed `25`-point boundary adds the next complete block. Separation keeps semantic state readable when an identity accent resembles red or green. Values beyond either visual range retain a full semantic ring while the backend integer continues accumulating. The compact control is `54x54`, matching a deck tile.

Tooltips identify the resource and use Depleted, Scarce, Steady, Abundant, or Overflowing, adding qualitative Debt or Overcharged context outside the normal range. Do not expose the underlying integer in the regular HUD.

Each resource also has a standalone `128x128` identity icon under `assets/icons/resources/`. These use the representative middle-tier tied sheaf and two coins. Future menus, effect previews, editor tooling, and accessibility views should use the standalone icon instead of cropping a state frame from the sheet.

Resource sheets and standalone identities use broad dark contours, flat midtones, and coarse silhouettes that survive a `30x30` HUD render. Each progression keeps a persistent visual anchor across all five frames: a jagged wheat ear or a round coin. The broken coin uses two substantial halves with a bold center gap; thin crack lines are not sufficient for the depleted state. Small crown stamps, individual kernels, fruit accents, and other inset detail are omitted from the compact family. The standalone identity shares its geometry and palette with frame two rather than becoming a separate interpretation.

## Asset Rules

- Keep faction SVG view boxes at `128x128`.
- Keep deck SVG view boxes at `128x128` and readable at roughly `36x36` screen pixels.
- Keep standalone resource SVG view boxes at `128x128` and visually consistent with their sheets.
- Keep Loyalty expression SVG view boxes at `128x128` and readable at roughly `30x30` screen pixels.
- Keep resource sheets horizontal with exactly five `128x128` frames.
- Preserve transparent backgrounds so controls can provide hover and state auras.
- Keep compact resource frames readable at roughly `30x30` screen pixels.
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

Use faction and deck identities where they identify the event more clearly than a resource, and pair a `24x24` change glyph with prose only when it communicates a qualitative threat or consequence. `border-invasion` leads with the Military portrait and includes the negative glyph beside the duke's silver demand; the sentence remains understandable without either image.

## Change Glyphs

Five standalone SVGs under `assets/icons/changes/` describe qualitative direction and magnitude:

| Meaning | File | Symbol |
| --- | --- | --- |
| Really negative | `really-negative.svg` | Double crimson down arrow |
| Negative | `negative.svg` | Rust down arrow |
| Neutral | `neutral.svg` | Muted equal sign |
| Positive | `positive.svg` | Green up arrow |
| Really positive | `really-positive.svg` | Double green up arrow |

Pair a change glyph with a resource, faction, or deck identity icon. A substantial Gold gain can be rendered as:

```text
[img=32x32]res://assets/icons/resources/gold.svg[/img][img=24x24]res://assets/icons/changes/positive.svg[/img]
```

The arrow set remains available for concise authored consequence prose, but the live HUD uses the indicator channels directly. While a drag is armed, the UI projects tagged `ResourceEffect` and `FactionEffect` changes in authored order without applying or storing projected state. Resource, Power, and Loyalty projections remain unbounded. Minor, Moderate, and Major tags map directly to one-, two-, and three-tier previews. Gains retain the thicker neutral-light directional segment and losses retain the neutral-dark segment. At block zero, the dark loss segment receives a slim warm-gray keyline so entering or deepening debt remains visible; recovery remains a brighter solid light segment filling in the opposite direction. If a projected resource or Power result is below zero or above `100`, the control also draws its thin red debt or green overcharge inner ring. Committing preserves that semantic ring as current state; recovering toward the normal range reduces it.

Five expression SVGs live under `assets/icons/loyalty/`: angry, sad, neutral, happy, and delighted. The persistent badge uses them for Hostile through Devoted. During a live preview, the badge keeps its current face and adds one through three directional arrows. Loyalty remains unbounded in state, but neither its badge nor tooltip distinguishes debt or overcharge.

Realm indicators have three presentation states. Default is full opacity at scale `1.0`. While a choice is armed, every indicator with a nonzero expected result interpolates once toward focused scale `1.2`; all unaffected faction and resource indicators interpolate toward unfocused scale `0.8` and `0.62` opacity. Focused indicators render above unfocused neighbors. Returning to neutral interpolates back to the default state. There is no looping pulse, and each indicator stops processing when it reaches its target. Reduced motion applies targets immediately while retaining every static direction and magnitude cue.

These icons and animations must not create or persist a second gameplay value. They communicate affected identity, direction, and broad magnitude only; exact deltas remain in backend rules and developer diagnostics.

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

Choice panels communicate authored availability. Unconditional choices retain the near-black parchment panel, muted brown border, and warm text. Any visible choice with one or more conditions uses a cool-teal panel, brighter teal text, and a thicker teal border in both neutral and selected states. A compact rail at its left explains why it is available: faction/resource/deck identity sits above a Power or resource direction arrow, a Loyalty face, or a deck active/inactive mark. Two authored requirements place those vertical pairs side by side, and pointer tooltips name the exact comparison. The rail is derived from already-met choice conditions after filtering and never changes choice order, direction, or behavior.

The small drag/swipe instruction sits directly beneath the main card prompt with a compact gap and a larger bottom inset, keeping it away from the card border on portrait layouts.

The event card and radial choice-hint layout share the same event-area center. Hint distance accounts for both the card and panel rectangles, so diagonal layouts from three through nine choices clear the card while remaining within the event area. At the `675x1200` portrait reference, the card narrows to `364` pixels and decree panels to `175` pixels. Left/Right panels can extend `22` pixels into the SafeArea margin and tuck about `20` pixels beneath the card; the card remains above them while most of each panel stays readable. Wider event areas interpolate toward the previous `460`-pixel card and `205`-pixel panels. Desktop opens at `1280x720`, while expanded canvas stretching retains the portrait reference for phone-shaped displays. Authors must keep `PreviewText` concise enough to fit.

The existing ornament line shows card provenance without adding another row. Normal draws place the selected deck's existing icon beside `ROYAL DECREE`, and results retain it beside `DECREE SEALED`; the deck name is not printed on the card. Immediate queued continuations have no source icon and read `FOLLOW-UP`, even if the same event is also registered in a deck, because the ornament describes how this presentation was reached rather than static catalog membership.

The four faction indicators keep full-size portraits, rings, and Loyalty badges at narrow widths. They remain equal `ExpandFill` controls and naturally share the available row width above a `116`-pixel minimum. Food and Gold instead retain fixed `54x54` icon controls at the right edge of the shared state row, adding a label beneath when indicator names are enabled and leaving the expanding active-deck container to absorb width changes. Active decks no longer spend horizontal space on a permanent heading; their rounded square tiles can therefore fill more of the row before reaching the resources.

The drag must also align with the assigned direction. For any single active choice, the direction is Up, the neutral prompt says `SWIPE UP`, and sideways/downward movement does not arm the choice. The choice panel itself distinguishes an acknowledgement from a mandatory decree or outcome.

## Main Menu

The `Feudal Simulator` menu uses the same near-black, dark timber, and aged-gold palette as the game HUD. Its crowned ruler and two-line title are repeated on the portrait boot splash. The Android launcher icon derives its legacy, adaptive, and monochrome layers from the same ruler vector. A flat royal-burgundy `#552c38` rounded tile supports the colored king without an additional emblem, ring, or decorative frame. The legacy PNG carries transparent outer corners for launchers that ignore adaptive icons, while the adaptive foreground keeps the complete king inside Android's `264px` safe zone. The adaptive background also carries transparent rounded corners because the tested Huawei/Honor launcher consumes adaptive layers but applies a square mask; launchers with their own circle or squircle mask can still clip the same tile further. An aged-gold level bar beneath the title shows permanent lifetime XP progress and ends in the derived level number. Continue is the largest and brightest action when a valid save exists, with the active dynasty's shield, turn, and reign directly above it. Without a save it is absent, allowing New Run to become the primary action rather than displaying a disabled dead end. Dynasty History is disabled until one completed run exists; its scrollable shield-bearing cards list each run's ending, date, ruler lifespans, total decrees, multiplier, and XP. Exit Game remains the final muted action and closes the application without changing the autosave or profile.

The initial primary action receives a visible gold focus outline. When a valid save exists, Continue and Abandon Run replace New Run in the main action stack; without a save, New Run is the primary action. An auto-switching text-plus-glyph legend identifies the current pointer/touch selection action or keyboard/gamepad navigation, select, and back controls beneath the action panel. Arrow keys or D-pad move through the main actions and Options; opening Options, History, or the abandonment overlay transfers focus into that layer, and closing it restores focus to its opener. Escape, controller cancel, and Android Back close the abandonment overlay first, then Options or History, and exit only from the top-level menu. Gameplay cancel returns to this menu when no card drag is active. The equivalent header Menu button remains implemented but hidden so the title and run-progress groups occupy approximately equal widths around the clear center.

Options replaces the action stack in the same framed panel. Tutorial enablement, fullscreen, indicator-name visibility, reduced motion, and tap-to-continue outcomes persist in `user://settings.cfg`; tutorial enablement is visible and defaults on but has no behavior yet. Reset Settings to Defaults updates every toggle immediately and writes one default configuration. Abandon Run opens a dark, blocking confirmation that explains the current projected award before finalization. Faction and resource names default to visible. Reduced motion removes card return, keyboard-choice tweens, focus-state interpolation, and terminal XP interpolation while retaining each final state. Timed outcomes remain the default; enabling tap-to-continue removes the automatic result delay and requires a deliberate card tap, Enter, or Space.

## Dynasty Progression

The game header shows current turn and reign above a compact projected lifetime level bar. Projected dynasty XP is centered inside the bar, with the derived level beside it; the ruler multiplier remains in the terminal scoring breakdown rather than the live header. This is the one player-facing system where exact XP is intentional; it is meta progression rather than hidden kingdom state. Projected XP is not persisted during the run.

At no-heir game over, the final decree retains its normal result feedback before the game transitions to a dedicated run-end scene. Confirmed abandonment enters the same scene directly. The run-end chronicle lists every ruler's decree lifespan, total decrees, ruler multiplier, awarded XP, lifetime XP, and resulting level. Its large level bar animates from the previously earned lifetime XP to the awarded total, resetting its fill and updating the level number whenever a threshold is crossed. Reduced motion snaps directly to the final value. Profile write failure is shown in the terminal summary and leaves the prior autosave available for retry.

## Dynasty Heraldry

Every run owns one immutable generated shield. Version 1 combines eight silhouettes, eight field treatments, twelve tinctures, twenty-four bold charges, and sixty-four field/charge color pairs for `98,304` readable designs. Light fields always receive a dark charge and dark fields receive a light charge; the palette guarantees at least `3:1` contrast against both the base field and its pattern shade. A dark outer contour and thin aged-gold inner keyline preserve the silhouette at compact sizes.

The production `DynastyShield` appears at `50x50` in the gameplay header, `62x62` beside Continue, `64x64` in History, and `116x116` at run end. Shapes, patterns, and charges use coarse vector geometry rather than small ornament so the same identity remains legible in every context. The shield passes pointer input through so it cannot interrupt menu or history scrolling.
