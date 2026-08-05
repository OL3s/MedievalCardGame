```
FEUDAL SIMULATOR
GODOT C# – MEDIEVAL KING GAME
MVP SETUP

PROJECT

A mobile event-card game where the player rules a medieval kingdom.

Events contain a dynamic list of choices.

The player drags the event card toward one of the automatically calculated choice directions.

The game continues across generations:

King dies + Heir deck active
→ Continue as the heir

King dies + no Heir deck
→ Dynasty ends and the playthrough is lost


CORE MEMORY

The game stores long-term consequences through:

- Resources
- Faction values
- Active decks

Specific immediate story continuity uses:

- EventChoice.NextEvent

Avoid large collections of:
- History flags
- Previous-choice values
- Duplicate state booleans


KINGDOM STATE

Resources:
- Food
- Treasury
- Stability
- Prestige

Factions:
- Military
- Nobility
- Church
- Peasantry
- Merchants
- Family

Each faction uses:

FactionState:
- Power
- Loyalty

Recommended value:

Vector2I

X = Power
Y = Loyalty

Derived faction Influence:

Influence = Power × Loyalty

Influence is calculated when rules need support or hostility weighted by faction size. It is never stored as a third value.

Power represents:
- Size
- Strength
- Reach
- Control

Loyalty represents:
- Support
- Trust
- Obedience
- Hostility risk


MINIMAL KINGDOM STATE

KingdomState:
- Resources
- Factions
- ActiveDecks[]
- FollowUpEventQueue
- CurrentTurn

Do not separately store:

- IsAtWar
- IsMarried
- HasHeir
- IsStarving
- IsPlagued

The corresponding active deck represents the state.


DECKS AS STATE

Examples:

War deck active
= The kingdom is at war

Peace deck active
= The kingdom is at peace

Married deck active
= The ruler is married

Heir deck active
= A valid successor exists

Starvation deck active
= The kingdom is suffering starvation


BASE DECKS

Always active:

Default

Kingdom state:

Peace | War

Relationship state:

Single | Married

Exactly one deck from each pair is active.

Possible base combinations:

Default + Peace + Single
Default + Peace + Married
Default + War + Single
Default + War + Married


TEMPORARY AND SITUATION DECKS

Examples:

- Heir
- Starvation
- Plague
- Rebellion
- Siege
- Succession
- Royal Ball
- Noble Intrigue
- Romance

Avoid one generic Crisis deck.

A situation deck may:

- Join normal event selection
- Receive increased deck weight
- Suppress other decks
- Be removed when the situation ends

For the MVP, decks do not store:

- Severity
- Progress
- Stage

The deck either exists or does not exist.

Situation changes are represented by:

- Resources
- Faction values
- Event chaining
- Adding or removing decks


DECK RESOURCE

DeckResource : Resource

Data:

- Id
- DisplayName
- Icon
- Events[]
- BaseWeight
- SuppressedDeckIds[]

Every active deck is shown in the GUI.

The deck does not need:

- Active boolean
- DisplayOnHotbar
- HotbarValueType
- Severity
- Progress
- Stage

Being present in ActiveDecks means the deck is active.


EVENT RESOURCE ARCHITECTURE

Use an abstract base for future expansion:

EventAbstract : Resource

Shared data:

- Id
- Title
- Description
- Image
- BaseWeight
- Conditions[]
- WeightModifiers[]
- OnDrawEffects[]
- Choices[]
- Cooldown
- MaximumAppearances

Description supports Godot BBCode through a RichTextLabel, including bold emphasis and inline local SVG icons.

QUALITATIVE CHANGE ICONS

Player-facing consequence descriptions use five reusable SVG change icons:

- Really negative: double down arrow
- Negative: down arrow
- Neutral: equal sign
- Positive: up arrow
- Really positive: double up arrow

Pair the affected identity icon with a change icon instead of showing exact deltas.

While previewing a choice, affected faction and resource indicators show these icon pairs. Returning the held card to the neutral zone clears them without changing kingdom state.

Example:

- Treasury +50 is displayed as Treasury icon + Really positive icon

Exact values remain available only to backend rules and developer diagnostics.

MVP concrete event:

SingleEvent : EventAbstract

A separate ChainEvent class is not needed for the MVP.

Specific event sequences use:

EventChoice.NextEvent


EVENT CHOICE RESOURCE

EventChoice : Resource

Data:

- PreviewText
- ResultText
- Conditions[]
- Effects[]
- NextEvent

PreviewText:
- Replaces the event body only while dragging beyond the commit threshold toward the choice

ResultText:
- Replaces the body of the same card after selecting the choice and remains until the next event

Conditions:
- Decide whether the choice is currently available

Effects:
- Apply the selected consequence

NextEvent:
- Optional reference to another EventAbstract
- Creates an immediate narrative continuation


GENERAL AND SPECIFIC CONSEQUENCES

General long-term consequences use:

- Resource changes
- Faction changes
- Adding or removing decks

Specific immediate consequences use:

- NextEvent

Example:

Event:
“A noble insults the king.”

Choice:
“Arrest him.”

Effects:
- Nobility.Loyalty -10

NextEvent:
“The noble is brought before the royal court.”


FOLLOW-UP EVENT QUEUE

NextEvent is added to FollowUpEventQueue.

Before normal selection:

1. Check FollowUpEventQueue.
2. Display the next queued event when one exists.
3. Otherwise draw from active decks.


EVENT CONDITIONS

ConditionAbstract : Resource

MVP implementations:

- ResourceCondition
- FactionCondition
- DeckCondition

Conditions answer:

“Can this event or choice currently happen?”

Examples:

Food < 20

Treasury >= 50

Military.Power > 60

Peasantry.Loyalty < -50

War deck is active

Heir deck is active

Starvation deck is inactive


RESOURCE CONDITION

ResourceCondition:

- ResourceId
- Comparison
- Value

Example:

ResourceId:
Food

Comparison:
LessThanOrEqual

Value:
0


FACTION CONDITION

FactionCondition:

- FactionId
- Metric
- Comparison
- Value

Metric:

- Power
- Loyalty
- Influence

Example:

FactionId:
Peasantry

Metric:
Influence

Comparison:
LessThan

Value:
-4000


DECK CONDITION

DeckCondition:

- DeckId
- MustBeActive

Examples:

War must be active

Heir must be inactive

Starvation must be active


WEIGHT MODIFIERS

WeightModifierAbstract : Resource

MVP implementations:

- ResourceWeightModifier
- FactionWeightModifier
- DeckWeightModifier
- RandomWeightModifier

Weight modifiers answer:

“How likely is this event compared with other valid events?”

EventWeight =

BaseWeight
+ ResourceModifiers
+ FactionModifiers
+ DeckModifiers
+ RandomVariation


RESOURCE WEIGHT EXAMPLE

Starvation trigger:

BaseWeight:
5

Food below 30:
- Weight increases as Food decreases

When Food approaches zero:
- The event receives extremely high weight

Example:

Other valid event weights:
100

Starvation trigger weight:
900

Probability:

900 / 1000 = 90%


FACTION WEIGHT EXAMPLE

Noble rebellion trigger:

- Negative Nobility Influence increases weight
- Influence is Power multiplied by Loyalty

A powerful hostile faction therefore creates a higher threat than an equally hostile weak faction without storing another stat.


DECK WEIGHT EXAMPLE

War deck active:

- Increase weights of military supply events
- Increase weights of battle events
- Increase weights of peace negotiation events

No separate War state value is required.


EVENT EFFECTS

EffectAbstract : Resource

MVP implementations:

- ResourceEffect
- FactionEffect
- DeckEffect
- SuccessionEffect
- GameOverEffect
- QueueEventEffect


RESOURCE EFFECT

ResourceEffect:

- ResourceId
- Operation
- Value

Examples:

Food +20

Treasury -30

Stability -10

Prestige +5


FACTION EFFECT

FactionEffect:

- FactionId
- Property
- Operation
- Value

Examples:

Nobility.Loyalty -15

Military.Power +10

Family.Loyalty +5


DECK EFFECT

DeckEffect:

- Operation
- Deck

Operations:

- Add
- Remove
- Replace

Examples:

Begin war:

- Remove Peace
- Add War

Marriage:

- Remove Single
- Add Married

Child is born:

- Add Heir

Heir dies:

- Remove Heir

Starvation begins:

- Add Starvation

Starvation ends:

- Remove Starvation


SUCCESSION EFFECT

SuccessionEffect continues the same playthrough as the next ruler.

It should:

- Replace the current ruler
- Preserve resources
- Preserve faction values
- Preserve relevant kingdom decks
- Remove Heir
- Remove ruler-specific temporary decks
- Add the appropriate Single or Married deck for the new ruler
- Queue a succession introduction event

The exact ruler details can be expanded later.


GAME OVER EFFECT

GameOverEffect ends the playthrough.

It is used when:

- The ruler dies
- No valid heir exists

There is no victory state.

The objective is to continue the dynasty for as long as possible.


DEATH AND SUCCESSION EVENTS

Death is represented by a normal event with conditional choices.

Example event:

“The starving peasants storm the castle and kill the king.”

Event conditions:

- Starvation deck active
- Peasantry.Influence < -1000
- Food <= 0

Choice 1:

PreviewText:
“Continue as the heir”

Conditions:
- Heir deck active

Effects:
- SuccessionEffect

Choice 2:

PreviewText:
“The dynasty ends”

Conditions:
- Heir deck inactive

Effects:
- GameOverEffect

Only one of these choices should be active.


ANOTHER DEATH EXAMPLE

Event:

“The king dies from the plague.”

Conditions:

- Plague deck active

Weight modifiers:

- Low Stability increases weight
- Low Food increases weight
- Low Church Loyalty may increase weight

Choices depend on whether the Heir deck exists.


EVENT CHAINING

Specific event sequences use NextEvent.

Example:

Event:
“The queen gives birth.”

Choice:
“Present the child to the court.”

Effects:
- Add Heir deck
- Family.Loyalty +10
- Prestige +5

NextEvent:
“The nobles gather to swear loyalty to the heir.”

The Heir deck stores the broad fact that a successor exists.

NextEvent stores the specific immediate narrative.


ON-DRAW EFFECTS

OnDrawEffects[] happen when the event appears.

Most effects should remain inside choices.

Use OnDrawEffects only when the event appearing itself must change the state.

An event that simply happens uses OnDrawEffects and one unconditional acknowledgement choice. It does not require a separate event class.


CHOICE SYSTEM

Every event uses one dynamic Choices[] list.

Do not create separate event types for:

- Yes or No
- Three choices
- Four choices
- Informational events
- Events that simply happen
- Death events

Examples:

Two choices:
- Refuse
- Accept

Three choices:
- Refuse
- Negotiate
- Accept

Four choices:
- Ask the Church
- Send the Military
- Pay from Treasury
- Ignore the issue

The meaning is defined through:

- PreviewText
- ResultText
- Conditions
- Effects
- NextEvent


AUTOMATIC CHOICE DIRECTIONS

Directions are not stored in EventChoice.

At runtime:

1. Filter choices whose conditions pass.
2. Store them as ActiveChoices[].
3. Count them as n.
4. Distribute n directions evenly around the card.
5. Assign directions using choice order.
6. Require the drag to cross both the distance and direction-alignment thresholds.
7. Select the closest aligned direction when released.

Calculation:

AngleStep = 360° / n

For each choice index i:

Angle = StartAngle + AngleStep × i

Direction = Vector2(cos(Angle), sin(Angle))

The MVP uses one automatic layout.

One active choice always receives the Up direction. This is used for acknowledgement events: the player swipes up to accept that the event happened. Off-axis drags remain neutral.


ZERO ACTIVE CHOICES

An event with zero valid choices cannot be selected.

Informational events still use one choice:

- Continue
- Acknowledge
- Proceed

A death event must always produce either:

- Succession choice
- Game-over choice


DECK SELECTION

Deck and event selection are separate.

This prevents large decks from becoming more likely only because they contain more events.

Process:

1. Find active decks.
2. Apply suppression rules.
3. Calculate each deck’s weight.
4. Select one deck using weighted random.
5. Filter invalid events inside the deck.
6. Remove events with zero valid choices.
7. Calculate event weights.
8. Select one event using weighted random.


DECK WEIGHT

DeckWeight may use:

- BaseWeight
- Resource values
- Faction values
- Presence of other decks
- Time since the deck was selected

Example:

Starvation deck active
+ Food very low
→ Starvation deck receives high weight


EVENT DRAW ORDER

1. Check FollowUpEventQueue.
2. Display the next queued event when one exists.
3. Otherwise read ActiveDecks.
4. Apply deck suppression.
5. Calculate deck weights.
6. Select one deck.
7. Filter valid events.
8. Remove events with zero active choices.
9. Calculate event weights.
10. Select one event.
11. Calculate its choice directions.
12. Display the card.


CHOICE RESOLUTION ORDER

1. Player presses the centered card in a neutral state.
2. Player drags the card while the event body remains unchanged inside the commit threshold.
3. Crossing the threshold highlights the closest active choice, replaces the card body with PreviewText, and shows qualitative expected effects on affected faction/resource indicators.
4. Returning inside the threshold restores the event body and clears the expected effects.
5. Releasing inside the threshold cancels; releasing beyond it resolves the highlighted EventChoice.
6. Apply Effects[].
7. Queue NextEvent when present.
8. Update active decks and the GUI from actual state.
9. Increase CurrentTurn.
10. Transform the same card into its result state and show ResultText in the body while retaining the title.
11. Save the game.
12. Draw the next event after the feedback delay.


GUI STRUCTURE

MAIN MENU

Before an interactive run:

- Show a large Continue button only when a valid autosave exists
- Show New Run
- Show Options
- New Run replaces the old autosave
- Options include fullscreen and reduced card motion

TOP FACTION BAR

A centered HBoxContainer displays:

- Military
- Nobility
- Church
- Peasantry
- Merchants
- Family

Each faction indicator shows:

- A unique SVG portrait of a person representing the faction
- Faction color
- Strength represented by portrait size
- Loyalty represented by a color-and-completion aura
- Qualitative tooltip text only

FactionState.X remains the backend Power value and is presented as Strength.

Power and Loyalty have no gameplay minimum or maximum.

Portrait size uses a sigmoid mapping centered on 50 Power. It approaches 50% scale for very low Power and 200% scale for very high Power without treating either visual boundary as a gameplay limit.

Loyalty uses a five-block aura. Backend Loyalty remains unbounded, but the HUD maps it to Hostile, Opposed, Uncertain, Supportive, or Devoted and fills one through five blocks. Values within one band look identical, preventing the player from reading exact progress. Aura color changes discretely from hostile crimson through uncertain gold to devoted green, so loyalty does not rely on color alone.

While previewing effects:

- A faction Power change shows an arrow over the portrait.
- A faction Loyalty change shows a qualitative arrow beside the aura.
- A gain crossing a Loyalty band adds projected whole blocks translucently.
- A loss crossing a Loyalty band marks whole blocks expected to disappear in translucent crimson.
- A resource change shows an arrow over the one-dimensional resource indicator.

Do not show exact Power or Loyalty numbers in the player GUI.

Higher Power:
- Larger SVG portrait inside the fixed faction indicator

Lower Power:
- Smaller SVG portrait inside the fixed faction indicator

The indicator bounds, background and loyalty-ring radius do not scale with Power.


ACTIVE DECK BAR

Directly below the factions:

- Left-to-right HBoxContainer
- Displays every active deck
- Includes Default
- Icons only

Example:

[Default] [Peace] [Married] [Heir] [Starvation]

When a deck is added:
- Its icon appears

When a deck is removed:
- Its icon disappears

Each deck must provide an SVG icon through DeckResource.Icon.

The active deck bar shows icons rather than permanent text labels. DisplayName may appear as a qualitative tooltip.


CENTRE EVENT AREA

Contains:

- Event image
- Event title
- Event description
- Draggable card

While dragging:

- Move or rotate the card
- Remain neutral until the commit threshold is crossed
- Highlight the closest choice only beyond the threshold
- Replace the card body with PreviewText
- Show qualitative expected effects on affected faction and resource indicators
- Restore the event body and clear effects when returned to neutral

After release:

- Apply effects
- Transform the same card body to ResultText during the feedback delay
- Continue to NextEvent or normal selection


BOTTOM RESOURCE BAR

A bottom HBoxContainer displays:

- Food
- Treasury
- Stability
- Prestige

Each resource displays:

- One frame from a five-frame SVG texture sheet
- A qualitative tooltip when useful

Each resource also has a dedicated standalone SVG icon for menus, effects, editor tooling and other future UI contexts.

The frame index is calculated from the resource's percentage of its display maximum.

Examples:

- Food progresses from an eaten apple core to a full basket
- Treasury progresses from a single coin to a large coin bag
- Stability progresses from a ruined tower to a fortified castle
- Prestige progresses from a broken circlet to a radiant crown

Do not show exact resource numbers or progress bars in the player GUI.


GODOT SCENE STRUCTURE

GameScreen
└── MainVBox
    ├── FactionBarCenter
    │   └── FactionHBox
    ├── ActiveDeckBar
    │   └── ActiveDeckHBox
    ├── EventArea
    │   └── EventCard
    └── ResourceBar
        └── ResourceHBox

Persistent GUI bars render above EventArea. The dragged event card must pass beneath the header, faction bar, active deck bar, run-end panel and resource bar so state UI is always visible.


RUNTIME SYSTEMS

KingdomState:
- Resources
- Factions
- Active decks
- Current turn

DeckManager:
- Add decks
- Remove decks
- Replace decks
- Apply suppression
- Supply deck icons

EventSelector:
- Calculate deck weights
- Select a deck
- Validate events
- Calculate event weights
- Select an event

EventResolver:
- Filter choices
- Apply effects
- Handle succession
- Handle game over
- Queue follow-up events

ChoiceLayoutResolver:
- Calculate choice directions
- Find the closest choice
- Confirm distance and directional alignment

FollowUpEventQueue:
- Store immediate event continuations

SaveManager:
- Validate and load minimal runtime state by stable content ID
- Autosave only between events
- Delete terminal runs


MINIMAL SAVE DATA

Resources:

- Food
- Treasury
- Stability
- Prestige

Factions:

- Military Vector2I
- Nobility Vector2I
- Church Vector2I
- Peasantry Vector2I
- Merchants Vector2I
- Family Vector2I

Decks:

- Active deck IDs

Other:

- Follow-up event queue
- Current turn
- Current reign
- Event RNG seed and state
- Last event appearance turns for cooldowns
- Event appearance counts

Do not save:

- Duplicate state booleans
- Generic choice history
- Current event and active choices
- Choice directions and drag state
- Derived faction Influence
- Live Godot resources
- Large narrative flag collections
- Deck severity
- Deck progress
- Deck stage


MVP IMPLEMENTATION ORDER

1. FactionState
2. KingdomState
3. DeckResource
4. EventAbstract
5. SingleEvent
6. EventChoice
7. Conditions
8. Weight modifiers
9. Effects
10. SuccessionEffect
11. GameOverEffect
12. DeckManager
13. EventSelector
14. EventResolver
15. FollowUpEventQueue
16. ChoiceLayoutResolver
17. Event card drag UI
18. Faction bar
19. Active deck bar
20. Resource bar
21. SaveManager
```
