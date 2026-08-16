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
| Dynasty heraldry | All 24 production charges, compact/large run-context sizes, and every shape × field-pattern pairing through `DynastyShield` |
| Resource sheets | Native `640x128` strip and five production `ResourceIndicator` states |
| Indicator focus | Default, focused, and unfocused production states for a faction and resource |
| Resource consequences | Every resource with one-third, two-thirds, and full-segment gains/losses |
| Resource debt/overcharge | All four exact persistent debt and overcharge tiers, plus previews entering, deepening, and recovering both states |
| Standalone resources | `RichTextLabel` at the production `32x32` prose size |
| Factions | Production `FactionIndicator` with Strength ring and Loyalty badge |
| Faction Power bands | Frail through Dominant with exact shared domain ranges |
| Loyalty expressions | Each qualitative face in its live faction-badge position |
| Loyalty consequences | Current face with one-, two-, and three-arrow gain and loss previews |
| Power consequences | Directional one-third, two-thirds, and full-segment gain and loss previews |
| Power debt/overcharge | All four exact persistent tiers, an all-faction color-contrast row, plus previews entering, deepening, and recovering both states |
| Decks | Catalog-authored `DeckResource.Icon` through the shared production `DeckIconBadge` |
| Change glyphs | `24x24` change beside a `32x32` resource identity |
| Input glyphs | Existing `InputGlyphs` BBCode dimensions, including wide arrow keys |

Unknown future assets remain visible under `UNCLASSIFIED ASSETS`; they do not silently disappear from coverage. Add a semantic presenter when an asset gains a production display contract.

The gallery does not reimplement HUD rendering. `GameScreen` and `AssetGallery` share `HudAssets` for faction, resource, and Loyalty paths/colors; focus-state, consequence, debt, and overcharge cards instantiate the production `FactionIndicator` or `ResourceIndicator`; deck cards consume the current content catalog. Persistent and preview cards therefore exercise the same three-tier arcs, thin red/green resource and Power overlays, Loyalty arrows, and default/focused/unfocused presentation as gameplay. Loyalty intentionally has no overflow decoration. The gallery labels all five Power and Loyalty states with the exact ranges from `FactionBands`. Reduced motion affects both contexts consistently.

Capture the complete gallery for review with:

```bash
godot --path . -- --capture-asset-gallery captures/asset-gallery
```

The command renders the real gallery at `1280x1200`, snaps focus transitions to deterministic targets, scrolls through the complete content range, and writes `asset-gallery-001.png` onward plus `asset-gallery-manifest.txt`. The manifest records dimensions, page offsets, asset coverage, and every semantic section. A complete capture is staged before existing numbered pages are replaced, and the new manifest is published last as the validity marker. A graphical renderer is required; true Godot `--headless` mode uses the dummy renderer and exits `2` with guidance to run normally or through a virtual display such as `xvfb-run`.

The header provides category jumping, dark/parchment preview grounds, and a grid overlay. Escape, controller cancel, and visible Back controls return to the developer hub.

## Boundaries

- Developer screens are presentation and authoring infrastructure, not gameplay state.
- Tools must not create, alter, save, or delete a run unless a future tool explicitly owns a tested content workflow.
- Reuse production controls and shared asset registries when previewing player-facing assets; do not recreate their paths, colors, or drawing behavior in developer code.
- Keep file discovery generic, but keep display contracts semantic.
- Do not infer runtime deck state or content state from gallery files.
