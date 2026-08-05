# UI Visual Language

The HUD communicates kingdom state through silhouette, scale, color, and progression art. Exact backend numbers are intentionally absent from player-facing faction and realm indicators.

## Factions

Each faction uses a distinct person-based SVG portrait:

| Faction | Visual identity | Accent |
| --- | --- | --- |
| Military | Armored soldier and shield | Red |
| Nobility | Crowned courtier | Purple |
| Church | Mitred cleric and crozier | Gold |
| Peasantry | Farmer and pitchfork | Green |
| Merchants | Trader and coin | Teal |
| Family | Royal consort and child | Rose |

Portrait source files are `128x128` SVGs under `assets/icons/factions/`.

Faction `Vector2I.X` remains `Power` in the domain model and is described as Strength in the interface. Power has no gameplay minimum or maximum. The HUD calculates `0.5 + 0.5 * tanh((Power - 50) / 50)` and interpolates that ratio from `50%` to `200%` portrait scale. Only the SVG portrait changes size. The indicator bounds, accent background, and loyalty ring remain fixed so Strength cannot distort the Loyalty channel or faction-row layout.

Faction `Vector2I.Y` remains Loyalty and also has no gameplay minimum or maximum. The fixed aura is divided into five separated blocks. Backend Loyalty selects one qualitative level and fills one through five blocks; values moving within a level do not change the HUD. Color changes only with the selected level, from crimson at hostility through gold at uncertainty to green at devotion, so neither fill nor color leaks hidden progress.

| Loyalty level | Backend range | Filled blocks |
| --- | --- | --- |
| Hostile | Below `-60` | 1 |
| Opposed | `-60` through `-21` | 2 |
| Uncertain | `-20` through `19` | 3 |
| Supportive | `20` through `59` | 4 |
| Devoted | `60` or higher | 5 |

Rules may derive Influence as `Power × Loyalty`, but Influence has no separate HUD channel because it is not stored state. The portrait and aura already expose its two source dimensions qualitatively.

Tooltips use qualitative bands:

| Strength | Loyalty |
| --- | --- |
| Frail | Hostile |
| Weak | Opposed |
| Established | Uncertain |
| Strong | Supportive |
| Dominant | Devoted |

Do not add exact values, progress bars, or numeric labels to faction indicators. Debug terminal logs may retain exact values because they are developer-facing backend diagnostics.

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
| Food | Apple core, half apple, whole apple, two apples, full basket |
| Treasury | Single coin, short stack, tall stack, multiple stacks, coin bag |
| Stability | Ruin, damaged keep, sound keep, strong castle, fortified castle |
| Prestige | Broken circlet, plain circlet, crown, jeweled crown, radiant crown |

`ResourceIndicator.CalculateFrameIndex` normalizes against `MaximumDisplayValue`, currently `100`. Five equal bands select indexes `0..4`; underflow and overflow use the outer frames. The current thresholds are `0`, `20`, `40`, `60`, and `80`, with `100` remaining on frame `4`.

Tooltips identify the resource and use Depleted, Scarce, Steady, Abundant, or Overflowing. Do not expose the underlying integer in the regular HUD.

Each resource also has a standalone `128x128` identity icon under `assets/icons/resources/`. These use the representative whole apple, coin stack, fortified castle, and radiant crown. Future menus, effect previews, editor tooling, and accessibility views should use the standalone icon instead of cropping a state frame from the sheet.

## Asset Rules

- Keep faction SVG view boxes at `128x128`.
- Keep deck SVG view boxes at `128x128` and readable at roughly `34x34` screen pixels.
- Keep standalone resource SVG view boxes at `128x128` and visually consistent with their sheets.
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

While a drag is armed, affected realm indicators and faction Power or Loyalty channels draw the appropriate glyph beside their identity art. The UI projects `ResourceEffect` and `FactionEffect` operations in authored order but never applies or stores the projected state. An absolute delta of `10` or more uses the strong double-arrow variant; a smaller nonzero delta uses one arrow; an explicit unchanged projection uses the neutral glyph.

Loyalty has a separate arrow beside the segmented ring because it is the second faction vector component. A projection that crosses a qualitative level adds gained whole blocks translucently or overlays blocks expected to disappear in crimson. A projection that remains within the current hidden level shows only its broad direction/magnitude glyph. Returning the card to its neutral zone clears arrows and projected blocks immediately.

These icons must not create or persist a second gameplay value. They communicate direction and broad magnitude only; exact deltas remain in backend rules and developer diagnostics.

## Event Card States

The event card has three presentation states while keeping one title:

| State | Card body | HUD consequences |
| --- | --- | --- |
| Neutral | `EventAbstract.Description` with BBCode | Hidden |
| Armed choice | Plain `EventChoice.PreviewText` | Arrows for resources/Power/Loyalty; projected whole aura blocks for Loyalty |
| Resolved | Plain `EventChoice.ResultText` | Hidden; actual HUD state is refreshed |

Every press begins neutral. The card enters the armed state only after pointer displacement reaches `EventCard.CommitDistance`. Moving back inside that radius restores neutral presentation, and releasing there cancels. A release while armed commits the decree; the returning card becomes the resolved card for the feedback delay instead of opening a separate per-turn result panel.

The drag must also align with the assigned direction. For one-choice acknowledgement events, the direction is Up, the neutral prompt says `SWIPE UP`, and sideways/downward movement does not arm the choice.

## Main Menu

The `Feudal Simulator` menu uses the same near-black, dark timber, and aged-gold palette as the game HUD. Continue is the largest and brightest action when a valid save exists. Without a save it is absent, allowing New Run to become the primary action rather than displaying a disabled dead end.

Options replaces the action stack in the same framed panel. Fullscreen and reduced card motion persist in `user://settings.cfg`; reduced motion removes the card's return tween.
