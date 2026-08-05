# Developer Tools

Debug builds expose `DEV TOOLS` on the main menu. Release builds hide the entry point. `Main` owns transitions between the player menu, developer hub, and individual tools, using the same screen-replacement boundary as gameplay without creating or mutating a `GameSession`.

## Tool Structure

```text
Main Menu
└── Developer Tools
    ├── Asset Gallery
    └── Event Editor (reserved)
```

Developer scenes live under `scenes/dev/` and their C# presentation code lives under `src/Dev/`. The hub emits tool-selection intent; `Main` instantiates tools and wires their Back events. Future authoring tools should follow this pattern rather than adding more panels to `MainMenu`.

## Asset Gallery

The asset gallery recursively discovers SVG, PNG, JPEG, and WebP files under `res://assets`. It reports presented versus discovered files in its fixed header. Known categories use semantic presenters:

| Category | Gallery presentation |
| --- | --- |
| Resource sheets | Native `640x128` strip and five production `ResourceIndicator` states |
| Standalone resources | `RichTextLabel` at the production `32x32` prose size |
| Factions | Production `FactionIndicator` with Strength ring and Loyalty badge |
| Loyalty expressions | Each qualitative face in its live faction-badge position |
| Decks | Shared production `DeckIconBadge` at `34x34` |
| Change glyphs | `24x24` change beside a `32x32` resource identity |
| Input glyphs | Existing `InputGlyphs` BBCode dimensions, including wide arrow keys |

Unknown future assets remain visible under `UNCLASSIFIED ASSETS`; they do not silently disappear from coverage. Add a semantic presenter when an asset gains a production display contract.

The header provides category jumping, dark/parchment preview grounds, and a grid overlay. Escape, controller cancel, and visible Back controls return to the developer hub.

## Boundaries

- Developer screens are presentation and authoring infrastructure, not gameplay state.
- Tools must not create, alter, save, or delete a run unless a future tool explicitly owns a tested content workflow.
- Reuse production controls or shared factories when previewing player-facing assets.
- Keep file discovery generic, but keep display contracts semantic.
- Do not infer runtime deck state or content state from gallery files.
