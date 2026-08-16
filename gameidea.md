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
- Gold

Factions:
- Military
- Nobility
- Church
- Peasantry

Family composition is not a faction. Single, Married, and Heir decks represent the ruler's broad household and succession state.

Each faction uses:

FactionState:
- Power
- Loyalty

Recommended value:

Vector2I

X = Power
Y = Loyalty

Power normal range: 0 to 100; debt below 0 and overcharge above 100 accumulate without adding new block tags
Loyalty normal range: 0 to 100; debt below 0 and overcharge above 100 accumulate without adding new block tags

The five player-facing Power bands are Frail/block `0`, Weak/block `1`, Established/block `2`, Strong/block `3`, and Dominant/block `4`. Loyalty uses the matching Hostile, Opposed, Uncertain, Supportive, and Devoted blocks. Both use boundaries below `20`, `20..39`, `40..59`, `60..79`, and `80` or higher; both start at `50`. Debt remains block `0` and overcharge remains block `4`; there are no `-1` or `5` event-facing tags. Event and choice availability uses these named tags rather than raw faction thresholds.

Derived faction Influence:

Influence = clamp(Power, 0, 100) × ((clamp(Loyalty, 0, 100) - 50) × 2)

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

FACTION POWER AND LOYALTY

Power = What the faction can do.
Loyalty = Who the faction will do it for.

Power is a faction-specific resource representing practical capacity. It may unlock an action without being consumed. Only reduce Power when real capacity is lost, such as soldiers in a battle, noble estates through confiscation, monasteries through closure, or workers through famine and harsh labor.

| Faction | Power represents | Typical use | Loyalty effect |
| --- | --- | --- | --- |
| Military | Soldiers, officers, weapons, and readiness | Wars, defense, and enforcing royal orders | Loyal forces protect the ruler; disloyal forces may refuse orders, mutiny, or stage a coup. |
| Nobility | Land, vassals, titles, and private forces | Taxation, levies, regional government, and succession | Loyal nobles support laws and succession; disloyal nobles resist, back pretenders, or rebel. |
| Church | Clergy, monasteries, land, and religious authority | Legitimacy, education, charity, and influence over the population | Loyal clergy legitimizes the ruler; disloyal clergy condemns, undermines, or excommunicates. |
| Peasantry | Population, workers, farmers, and production | Farming, construction, taxation, and recruitment | Loyal workers produce and cooperate; disloyal workers avoid taxes, riot, or revolt. |

High Power with high Loyalty is a powerful ally. High Power with low Loyalty is a serious threat. Low Power limits either support or hostility, which is why rules use derived Influence when a faction's sentiment must be weighted by its capacity.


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
- IsBankrupt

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

Bankruptcy deck active
= Crown insolvency has become an ongoing kingdom crisis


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
- Bankruptcy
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

Pair an affected identity with a change icon in authored consequence prose instead of showing exact deltas.

Live choice previews use the HUD channels directly. Affected resource and faction Power rings fill one, two, or three thirds of the targeted segment forward for gains and backward for losses. Each faction always shows an angry, sad, neutral, happy, or delighted expression for its current Loyalty band. An affected faction Loyalty keeps that current face and adds one, two, or three directional markers using the same magnitude tiers; a zero Loyalty change leaves the current face unchanged. While a choice is armed, affected indicators interpolate once from their current size to the focused 120% size, while unaffected indicators interpolate to 80% and partial transparency. Returning the held card to the neutral zone interpolates every indicator back to its default 100% state and clears every estimate without changing kingdom state. Reduced motion applies each target immediately.

Example:

- Gold +50 is displayed as Gold icon + Really positive icon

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

FoodBand == Depleted

GoldBand >= Steady

Military.PowerBand >= Strong

Peasantry.LoyaltyBand == Hostile

War deck is active

Heir deck is active

Starvation deck is inactive


RESOURCE CONDITION

ResourceCondition:

- ResourceId
- Comparison
- BandValue

Example:

ResourceId:
Food

Comparison:
LessThanOrEqual

BandValue:
Depleted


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

FoodBand <= Scarce:
- The starvation event becomes eligible

When FoodBand == Depleted:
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
- Influence is normal-range effective Power multiplied by Loyalty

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
- Change

Examples:

Food MajorGain

Gold MajorLoss


FACTION EFFECT

FactionEffect:

- FactionId
- Property
- Change

Examples:

Nobility.Loyalty ModerateLoss

Military.Power ModerateGain

Church.Loyalty MinorGain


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


DYNASTY PROGRESSION

A dynasty run contains one or more ruler reigns.

Each ruler's lifespan is the number of decrees resolved during that reign. A succession finalizes the dead ruler's lifespan and begins the heir's reign. Faction Power, faction Loyalty, resources, and relevant kingdom decks survive succession. The Heir deck is consumed, ruler-specific decks are removed, and the succession event may apply explicit faction changes. Succession never resets faction Loyalty automatically.

When the ruler dies:

- Heir deck active: continue as the heir.
- Heir deck inactive: end the dynasty and award the completed run.

Dynasty XP is:

Total resolved decrees x 5 XP x number of rulers in the dynasty

Example:

- Ruler 1: 59 decrees
- Ruler 2: 24 decrees
- Ruler 3: 40 decrees
- Total: 123 decrees
- Decree value: 5 XP
- Multiplier: x3
- Dynasty XP: 1,845

Finished dynasty runs are stored in a player profile with their ordered ruler lifespans and awarded XP. Lifetime XP is the sum of finished dynasty awards. An active run grants no permanent XP until it ends through a no-heir death or confirmed abandonment. Abandonment finalizes the current partial reign and awards the projected dynasty XP already shown during play.

Player level is derived from lifetime XP and is never stored separately. Level 1 begins at 0 XP. The first level costs 100 XP and each later level costs 35 percent more than the previous level:

LevelCost(level) = round(100 x 1.35^(level - 1))

The player GUI shows the level number and progress toward the next threshold. During a run it previews lifetime progression using the current projected dynasty award. XP becomes permanent when the dynasty ends through a ruler death without an heir or confirmed abandonment.

DYNASTY HERALDRY

Each dynasty receives one generated shield when its run is created. The shield is part of the dynasty's persistent identity and never changes during succession or after entering history.

The version-1 generator combines:

- 8 shield shapes
- 8 field patterns
- 12 field colors
- 24 bold medieval charges
- A contrasting charge color selected from 64 readable field/charge pairs

Shape x Pattern x Field Color x Charge x Charge Color produces 98,304 readable combinations. Charges use crowns, beasts, weapons, towers, celestial, religious, maritime, and agrarian symbols that remain recognizable in the compact gameplay header.

The generated design appears with Continue, in the gameplay header, on the run-end chronicle, and beside the completed dynasty in History. Heraldry is presentation identity only: it does not affect event selection, kingdom state, scoring, or gameplay RNG.


DEATH AND SUCCESSION EVENTS

Death is represented by a normal event with conditional choices.

Example event:

“The starving peasants storm the castle and kill the king.”

Event conditions:

- Starvation deck active
- Peasantry.Influence < -1000
- FoodBand == Depleted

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
- Nobility.Loyalty +10

NextEvent:
“The nobles gather to swear loyalty to the heir.”

The Heir deck stores the broad fact that a successor exists.

NextEvent stores the specific immediate narrative.


DRAW PRESENTATION

Drawing and presenting an event never changes kingdom state.

All resource, faction, deck, queue, succession, and game-over effects belong to choices and execute only after player commitment.

An unavoidable occurrence uses one unconditional choice carrying the occurrence's effects. It does not require a separate event class.


CHOICE SYSTEM

Every event uses one dynamic Choices[] list.

Unavailable choices are hidden. A Border Invasion can therefore show Attack only when Military PowerBand is at least Weak, Hire mercenaries only when GoldBand is at least Scarce, and its unconditional Accept their demands fallback in every state. Capable and wealthy rulers see all three choices; frail and depleted rulers see only the fallback.

Every event must retain at least one valid choice in every state where it can appear. Prefer an unconditional fallback. When one choice replaces another, use opposite conditions so both cannot appear together.

The supported authored range is one through nine choices. Content validation rejects larger lists before a run starts.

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
- Pay with Gold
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

The MVP uses one automatic layout. Choice panels are placed along their calculated directions far enough to clear the centered card, then kept within the event area.

One active choice always receives the Up direction. This is used for acknowledgement events: the player swipes up to accept that the event happened. Off-axis drags remain neutral.

On desktop, one through four active choices use arrow keys. The first arrow acts as a virtual cardinal drag, finds the closest aligned runtime choice, and holds the card toward that choice's exact radial direction so its preview remains visible. Repeating that arrow resolves the held decree; pressing the opposite arrow returns the card to neutral and clears its preview. Five through nine choices instead show clockwise numbers starting from Up. A number-row or numpad key holds that exact choice, the same number resolves it, another number switches the preview, and Backspace returns to neutral. Reduced-motion mode skips these movements. Pointer dragging remains available for every radial layout. The left gamepad stick directly represents card drag, the south face button releases the held card, and the east face button cancels an active drag. Input mappings are runtime presentation and are never stored in EventChoice.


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
12. By default, fill a circular timer line during the feedback delay and draw the next event when it completes.
13. If Tap to Continue Outcomes is enabled, hide the timer and wait for a deliberate tap, Enter, or Space before drawing the next event.

Desktop arrow input for one through four choices uses the same alignment and commit path as a pointer drag. The first non-repeating key press holds the closest aligned decree during a short outward card animation and shows its projected effects. Repeating the same arrow resolves exactly once; the opposite arrow returns to neutral without mutation. Five through nine choices use their displayed numbers with the same hold-then-confirm contract; another number changes the held preview and Backspace cancels it. Key releases and operating-system repeats do not resolve choices. Analog stick movement uses the pointer path's card offset, threshold, and alignment rules; the south face button acts as release, while the east face button or returning the stick to center cancels. Enter, Space, and the south face button are reserved for advancing outcomes when tap-to-continue mode is enabled; timed outcomes ignore them and wait normally.


GUI STRUCTURE

The portrait reference canvas is 675 x 1200. Desktop opens in a 1280 x 720 window while expanded canvas stretching preserves that portrait contract on phone-shaped displays. The event card, decree panels, and faction spacing compress at narrow widths and interpolate back toward the roomier desktop geometry. Side decree panels may extend into the horizontal safe margin and sit no more than a small edge beneath the centered card; their readable content must remain exposed.

Control prompts pair concise text with reusable SVG input glyphs and show only the last meaningfully used touch, pointer, keyboard, or gamepad category. Mobile defaults to touch; desktop defaults to gamepad when a controller is connected and keyboard otherwise. They switch immediately when another category is used or a controller is connected, and fall back when the active controller disconnects. Keyboard directions use the familiar Up-over-Left/Down/Right PC key cluster, while gamepad directions use a separate generic pad. Icons supplement text rather than replacing action names, and gamepad glyphs avoid assuming one controller brand.

MAIN MENU

Before an interactive run:

- Show a large Continue button and Abandon Run only when a valid autosave exists
- Show New Run only when no valid autosave exists
- Show Options
- Show Exit Game
- New Run replaces the old autosave
- Exit Game closes the application without changing the autosave
- Options include tutorial enablement, fullscreen, indicator-name visibility, reduced motion, and tap-to-continue outcomes
- Tutorial enablement defaults on, but does not alter gameplay until the tutorial is implemented
- Options can reset every preference to its default value
- Abandon Run finalizes a valid saved run after confirmation, awards its projected dynasty XP, and opens the run-end screen
- CLI actions can reset settings or finalize and abandon the autosave without opening the GUI
- A CLI action can capture the complete production asset gallery as paginated PNGs for visual review
- Escape returns from gameplay to the main menu; at the top-level main menu it exits the game
- Escape closes the abandon confirmation or Options before exiting from the main menu
- Timed outcome advancement is the default
- Main menu, Options, and confirmations expose visible keyboard/gamepad focus and directional navigation

TOP FACTION BAR

A centered HBoxContainer displays:

- Military
- Nobility
- Church
- Peasantry

Each faction indicator shows:

- A unique SVG portrait of a person representing the faction
- Faction color
- A fixed 50x50 portrait inside a tighter 45-pixel-radius Strength aura
- Strength represented by zero through four emphasized segments on a faction-colored four-part ring
- Loyalty represented by a persistent expression badge centered below the portrait and above the faction name
- An optional small faction name beneath the upward-offset ring
- Qualitative tooltip text only

FactionState.X remains the backend Power value and is presented as Strength. FactionState.Y remains Loyalty. Both use the normal `0..100` range, start at `50`, and accumulate debt or overcharge beyond it.

Power maps to Frail, Weak, Established, Strong, or Dominant at backend thresholds `20`, `40`, `60`, and `80`. Those levels emphasize zero through four ring segments. Values below zero remain Frail/block 0 and values above 100 remain Dominant/block 4.

The HUD maps Loyalty to Hostile, Opposed, Uncertain, Supportive, or Devoted. Those bands show angry, sad, neutral, happy, or delighted expression badges. The ring instead uses the faction accent that also colors its name, and segments above the current Strength level retain a dim version of that accent. Values within one band look identical, preventing the player from reading exact progress.

While previewing effects:

- A faction Power gain fills the next Strength segment forward by one, two, or three thirds with a thicker neutral-light overlay.
- A faction Power loss fills the current emphasized Strength segment backward by one, two, or three thirds with a thicker neutral-dark overlay; at block zero, a slim pale keyline keeps that dark loss visible while debt deepens.
- A faction Loyalty change keeps its current state face and adds one, two, or three directional markers according to broad magnitude; no change leaves the current face unmarked.
- A resource change uses the same one-third, two-thirds, or full-segment directional overlay and depleted-endpoint loss keyline as faction Power.
- Resource and faction Power debt from `-100..0` fills complete `25`-point blocks backward in red on a separate thin ring inside the normal ring, while overcharge from `100..200` fills complete blocks forward in green on that same inner ring. A dark gap keeps semantic state separate from the original blocks. Larger absolute values retain a full semantic ring. Loyalty has no debt/overcharge decoration.
- Faction Power segment length and Loyalty arrow count use the same three broad magnitude tiers.
- Affected faction and resource indicators use the focused state; every unaffected realm indicator uses the smaller, partially transparent unfocused state.

Do not show exact Power or Loyalty numbers in the player GUI.

Higher Power emphasizes more ring segments; lower Power emphasizes fewer. The portrait, indicator bounds, background, and 45-pixel ring radius remain fixed.

Faction and resource names are visible by default. Hiding them in Options restores the original compact faction row, removes the resource labels, and recenters the same ring geometry.


COMBINED STATE BAR

Directly below the factions:

- Left-to-right HBoxContainer
- Displays every active deck from the left
- Includes Default
- Places Food and Gold at the right edge of the same row
- Uses one compact visual footprint for deck and resource indicators
- Icons only

Example:

[Default] [Peace] [Married] [Heir] [Starvation]

When a deck is added:
- Its icon appears

When a deck is removed:
- Its icon disappears

Each deck must provide an SVG icon through DeckResource.Icon.

The active deck bar shows icons rather than permanent text labels. DisplayName may appear as a qualitative tooltip.

Food and Gold remain numeric resources rather than decks. Their position in the same presentation row does not change state ownership.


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
- Show qualitative expected effects on affected faction and resource indicators, plus transparent added/removed deck tiles
- Restore the event body and clear effects when returned to neutral

After release:

- Apply effects
- Transform the same card body to ResultText during the feedback delay
- Fill a circular line from empty to complete over the default delay
- When enabled in Options, wait for a tap instead of running the timer
- Continue to NextEvent or normal selection


COMPACT RESOURCE INDICATORS

The right side of the active-deck row displays:

- Food
- Gold

Each resource displays:

- One simplified frame from a five-frame SVG texture sheet
- A thick four-segment ring matching the image's qualitative value level, including zero emphasized segments
- The same 54x54 footprint as an active-deck tile
- A qualitative tooltip when useful

When indicator names are enabled, one `ACTIVE DECKS` label appears in uppercase beneath the deck tiles, aligned with the first tile and using the same named height as Food and Gold.

Each resource also has a dedicated standalone SVG icon for menus, effects, editor tooling and other future UI contexts.

The frame index is calculated from the resource's percentage of its normal display maximum. The same index emphasizes zero through four ring segments. Resource debt and overcharge use the same thin persistent red/green overlays as faction Power, and choice previews include the projected overlay alongside the existing neutral direction cue.

Examples:

- Food progresses from dry bent wheat to a broad golden sheaf
- Gold progresses from a broken coin to a coin bag

Do not show exact resource numbers or continuous progress bars in the player GUI.


GODOT SCENE STRUCTURE

GameScreen
└── SafeArea
    └── MainVBox
        ├── FactionHBox
        ├── DeckRow
        │   ├── ActiveDeckHBox
        │   └── ResourceHBox
        └── EventArea
            └── EventCard

Persistent GUI bars render above EventArea. The dragged event card must pass beneath the header, faction bar, combined state bar, and run-end panel so state UI is always visible.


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
- Gold

Factions:

- Military Vector2I
- Nobility Vector2I
- Church Vector2I
- Peasantry Vector2I

Decks:

- Active deck IDs

Other:

- Follow-up event queue
- Current turn
- Current reign
- Stable dynasty run ID
- Generated dynasty shield shape, field pattern/color, and charge/color
- Completed ruler lifespans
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
