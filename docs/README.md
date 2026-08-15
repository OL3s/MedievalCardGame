# Documentation Index

The original concept in [`../gameidea.md`](../gameidea.md) remains the product source of truth. The documents here are living engineering notes and must describe the repository as it actually exists.

## Reading Order

| Document | Use |
| --- | --- |
| [`../README.md`](../README.md) | Project pitch, setup, controls, and current scope |
| [`../EVENT.md`](../EVENT.md) | Canonical event/choice rules, templates, and review contract |
| [`../ROADMAP.md`](../ROADMAP.md) | Priorities, completed work, and MVP exit criteria |
| [`architecture.md`](architecture.md) | Runtime layers, state ownership, and event flow |
| [`content-authoring.md`](content-authoring.md) | Onboarding manual for decks, events, choices, tags, manifest registration, and `.tres` authoring |
| [`planned-events.md`](planned-events.md) | Foundation and long-term event portfolio, faction programs, revolt slots, and migrated prototype review |
| [`persistence.md`](persistence.md) | Autosave boundary, schema, validation, and resume behavior |
| [`cli-testing.md`](cli-testing.md) | Headless autoplay, deterministic seeds, logs, and exit codes |
| [`ui-visual-language.md`](ui-visual-language.md) | Segmented indicators, resource sheets, preview glyphs, and asset conventions |
| [`developer-tools.md`](developer-tools.md) | Debug developer hub, asset-gallery contracts, and future tool boundaries |
| [`agent-workflow.md`](agent-workflow.md) | Safe workflow and validation checklist for future agents |
| [`development-log.md`](development-log.md) | Chronological implementation record and handoff notes |

## Documentation Policy

- Update docs in the same change as behavior.
- Describe implemented behavior in the present tense.
- Label planned behavior explicitly; do not document roadmap work as complete.
- Record architectural decisions and known limitations in `architecture.md`.
- Append a dated entry to `development-log.md` after a meaningful milestone.
- Keep commands runnable from the repository root.
