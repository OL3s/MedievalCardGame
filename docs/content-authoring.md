# Content Authoring Workflow

[`../EVENT.md`](../EVENT.md) is the canonical event and choice contract. It defines lifecycle rules, state ownership, fields, conditions, effects, presentation, templates, validation boundaries, and the review checklist. Do not restate those rules here.

## Current Pipeline

Prototype decks and events are assembled in [`../src/Content/DemoContent.cs`](../src/Content/DemoContent.cs). This keeps object references explicit while the data model changes. Do not turn that file into a production-scale content library; Roadmap Phase 2 moves stable content into Godot `.tres` resources behind the same `ContentCatalog` boundary.

To add current prototype content:

1. Complete the design record in `EVENT.md`.
2. Create referenced follow-up resources before choices that point to them.
3. Construct each `SingleEvent` and its ordered `EventChoice` resources.
4. Add normal events to their owning `DeckResource.Events` collection.
5. Add follow-up-only resources to `ContentCatalog`'s `additionalEvents` collection when the catalog cannot discover them through `NextEvent`.
6. Keep stable IDs lowercase kebab-case and treat any rename as a save-format decision.
7. Run the definition-of-done checks from `EVENT.md`.

The local `Event(...)` convenience helper currently accepts up to three choices and exposes only cooldown among optional event fields. The `Resource(...)` and `Faction(...)` helpers always produce additive effects, and `Deck(...)` assumes `assets/icons/decks/{id}.svg`. Runtime and catalog support is broader. Construct resources directly, as shown in `EVENT.md`, or mutate explicit fields after construction when a helper does not express the authored design.

## Catalog Boundary

`ContentCatalog` owns the one resource graph used by new runs, restored saves, and autoplay. A content reference is safe for persistence only when its stable ID resolves through that catalog.

The catalog discovers:

- events attached to registered decks;
- events passed through `additionalEvents`;
- `NextEvent` references recursively.

It does not currently traverse `QueueEventEffect.Event` or `SuccessionEffect.IntroductionEvent`. Register a resource reached only through those fields explicitly.

The catalog also does not discover `DeckEffect.Deck` or `SuccessionEffect.NewRelationshipDeck`. Every referenced deck must be one of the canonical instances passed to the catalog's deck collection. String deck references are not validated, so review `DeckCondition.DeckId`, suppression IDs, and replaced/removed IDs against the registered catalog.

## Future `.tres` Workflow

The planned editor-authored pipeline must preserve the `EVENT.md` contract and stable IDs. Resource paths are an asset-loading concern, not a new gameplay-memory channel. Moving an event from C# to `.tres` must not change selection, filtering, effect order, follow-up behavior, or saves without an explicit migration.
