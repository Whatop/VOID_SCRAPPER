# VOID SCRAPPER backlog reconciliation

Current local working tree review, 6 October 2026. This is a design audit and proposal record, not approval to change gameplay. The production tree already implements most of the requested foundations. The remaining work is primarily validation, clearer presentation, and a small number of explicit decisions about progression and operation selection.

The root AGENTS.md was read. Existing uncommitted code, scene, prefab, localization, presentation and design-document work was included as evidence and preserved. No production code, scenes, prefabs, balance assets, saves or approved documents were edited. No Unity process, Test Runner, gameplay probe, commit or push was started for this audit. Source extraction and retained-evidence inspection are distinguished from executed gameplay below.

**Status vocabulary:** Established means supported by current implementation and applicable design records; it does not mean final balance acceptance. Validation means the intended contract is known but execution, tuning or readability remains unproven. Decision means changing or completing a player-facing rule requires approval. Every recommendation under Unapproved proposals remains a proposal.

The [passive equipment catalog][catalog] contains every current definition, maximum level, serialized price and per-level effect; the [Active Reinforcement catalog][activecatalog] records the separate charge-based system. The [developer and artist handoff][handoff] contains processing contracts and acceptance criteria, and the [reward ledger][rewards] records all 20 serialized reward tables. Evidence links identify current files and relevant entry points rather than assuming Git HEAD is the baseline.

## Current state

| Area | Established current behavior | Validation or genuine decision still needed | Evidence |
|---|---|---|---|
| Passive equipment catalog | 72 catalog-bound definitions: 48 board, 17 legacy Shared, 3 research Special, 3 hidden boss protocols, 1 story Curse. | Do not use older 32/48 or 66-definition counts. Natural payoff and offer dilution still need validation. | [Catalog extraction][catalog]; [roster][roster]; [catalog owner][trait] |
| Levels and effects | Three structural modules are Max1; Piercing Amplifier Max2; Pixel Curse Max1; other 67 definitions Max3. Effects are incremental or staged according to consumers. | No authorization to normalize maxima. Current structural profiles and some combat values remain provisional tuning. | [All levels and effects][catalog]; [runtime store][store]; [frame profiles][frames] |
| Settlement equipment | Analysis unlocks blueprints; pay once to manufacture; fit freely; new runs deploy eligible items at Lv1. | Permanent paid equipment levels would be a new progression decision. | [Approved loop][loop]; [transactions][equipment]; [old-action guard][oldguard] |
| Active Reinforcement | Separate 41-definition catalog: 23 ActiveEquipment and 18 RechargeableConsumable definitions. Charges/recharge replace trait levels. | Validate runtime eligibility, replacement and recharge; do not merge into the passive progression ladder. | [Active catalog][activecatalog]; [Reinforcement owner][reinforcement] |
| Economy | Scrap/Core pay manufacturing. Alloy pays five permanent Ship Reinforcement technologies. Current 48 recipes total 1364 Scrap / 34 Core. | Desired equipment versus cargo spending competition is established; target trip counts, allocation ratios and revised prices are not. | [Economy record][economydoc]; [technology catalog][technology] |
| Cargo | Base capacity 100; equipment/frame changes; weighted acceptance and overload penalties. No independent permanent cargo expansion ladder was found. | Decide whether the backlog means existing cargo equipment or proposes a new ladder. Preserve current prices until decided. | [Cargo owner][cargo]; [run cargo rules][context]; [catalog][catalog] |
| Return | Safe/FinalVictory keep carried cargo; Emergency uses a capacity budget; Death retains half Scrap and Alloy; ordinary Core is lost. | Natural banked-income distributions and return-choice comprehension need validation. | [Result calculation][return]; [return flow][returnflow] |
| Raider Base | Security shutdown opens access to harvest and rescue; rescue can create a local portal to a shop. A/B layouts already exist. | Validate motivation, power routing and exit readability before proposing new geometry or rewards. | [Base authority][base]; [roster/base audit][baseaudit] |
| Shop Station | Repair, Reinforcement stock, maintenance storage and neutral-zone behavior exist, with global run hostility. | Ordinary trait upgrade stock has an eligibility discrepancy; approach readability and hostility comprehension need validation. | [Shop][shop]; [stock filter][shopfilter]; [saved shop][shopprefab] |
| Operations | Generated target selection, search/identification, Operator briefing, run completion latch and one Region A Alloy bonus exist. | Explicit regional weights, repeat policy, resource quotas and expanded reward schedules do not exist. | [operations][operations]; [briefing][briefing]; [recent contract][recent] |
| Route Core | Authored Settlement deck, restoration, activation, component defense, Purple exposure and final-launch bridge exist. | Natural three-weapon play and restoration/interaction comprehension remain; no area redesign is required to establish purpose. | [Deck record][deck]; [Route Core owner][routecore] |
| Shotgun recoil | Presentation-only ship kick plus short camera shake on successful volley; no gameplay knockback from recoil. | Whether a directional camera kick is desired remains undefined. Existing feel needs physical-input review. | [fire feedback][feedback]; [Shotgun][shotgun] |
| Cursor | Eight types, loading lock, local hover/pressed/disabled behavior and modal visibility owners exist. | No complete overlap-priority contract; semantics of Upgrade/Select/Launch need explicit scope. | [cursor manager][cursor]; [cursor targets][cursortarget] |
| Shotgun range information | Actual range, spread, aim choke, pellet distribution and optional distance-based Overpressure exist. | Confirmed direction: communicate close-range effectiveness through actual distance/spread. Exact display form still requires approval. | [weapon definition][shotgundef]; [projectile range][shotgunprojectile]; [Shotgun][shotgun] |
| Melee and Charging Enemy | Common melee has committed dash/recovery. Ordinary Charging is ranged, with prediction now zero. | A further “pattern fix” needs a reproducible fault or a concrete changed behavior target. | [melee][melee]; [Charging definition][charging]; [current-position approach][chargingapproach] |

## Equipment and progression

### Catalog and level ownership

[Current equipment catalog][catalog] is the complete item-level audit, including legacy and hidden definitions. The 48 board positions are 12 per branch. Manufacturing subtotals are Shared 322/6, Sweeper 350/9, Breacher 344/9, Lancer 348/10, expressed as Scrap/Core. A relevant Shared-plus-ship path costs 672/15, 666/15 or 670/16 respectively, before research Special purchases. This is purchase arithmetic, not a required completion target.

Research Special equipment is outside those 48 positions: Stabilized Return Module 24/1, Matter Compression Module 32/2, Phase Navigation Module 40/3. Each requires its corresponding completed component analysis, is Shared-compatible, deploys at Lv1 and has Max3. Their respective increments at each level are HP +1/healing +5%/Emergency capacity ratio +5 percentage points; cargo +6/yield +3%/pickup +0.2; and Radar radius +1/range +5%/spread reduction +3%. The three hidden boss protocols are separate rewards, not these blueprints. Pixel Curse is persistent story state, not paid equipment.

The 17 legacy Shared items retain IDs, GUIDs, existing manufacture/fitting ownership and effects. They have no normal new-player blueprint purchase path. A serialized legacy price is not an available sale. Existing saves and analysis-grandfather/migration handling remain with PermanentProgress and SaveData. Do not refund, replace, compact IDs or migrate levels again as part of this backlog.

The maximum-level exceptions are intentional. In particular, structural modules have empty individual LevelEffects and resolve one fused profile from the immutable deployment snapshot. Stacking their single profiles would be incorrect. Piercing Amplifier's two levels include its existing falloff-removal payoff. Pixel Curse's trait Max1 is distinct from the campaign's separate Curse-level state. Percentage effects must retain their actual multiplicative/divisive semantics; a staged mode value is not a percentage and cannot be summed into generic stat text.

### Unlock to deployment sequence

1. PermanentProgress derives completed analysis count from existing story-part/depth authorization and the final-analysis flag. Raw pickup is insufficient. With 0/1/2/3 analyses, Shared and Sweeper expose 3/6/9/12 positions; Breacher opens at the first analysis with 6, then 9/12; Lancer opens at the second with 9, then 12. All current ship purchase prices are 0/0; analysis/flags gate them.
2. Manufacturing validates known definition, active blueprint, completed research, branch/ship eligibility, valid nonzero recipe, funds and safe Settlement state. It saves a deducted snapshot first, commits memory on save success, then emits Changed. A duplicate purchase or failed save cannot charge again. Manufacture does not auto-fit.
3. Fit/unfit is free, does not consume equipment, has no global socket cap and preserves other branches' preferences. Current Equipment Development shows Shared plus the selected ship branch; inspection does not switch the ship.
4. Accepted new-run creation snapshots usable Shared plus compatible fitted equipment. Runtime reset precedes once-per-run Lv1 seeding. Terminal Guidance is the exception: it requires prepared Guidance Control at runtime Lv3 before normal acquisition; fitting it does not grant it immediately.
5. Rewards, eligible drops, shops and Technician tuning use RunTraitAcquisitionService, immutable fitting, prerequisites and MaxLevel. Empty/maxed pools stay empty; they do not reopen the catalog. Runtime effects are applied by existing player/store owners.
6. Region travel retains run upgrades and depleted vitals/active charges. A new run returns ordinary equipment to Lv1. Deployment levels are nonrefundable; earned upgrade levels retain existing field-drop/dismantle behavior. Removing a structural runtime level cannot reopen a wasted frame upgrade.

**Settlement equipment upgrading is not an established permanent purchase feature.** SYSTEM_DESIGN explicitly says there is no Settlement equipment Upgrade action, the saved scene uses equipmentDevelopmentMode, and the legacy purchase guard rejects ordinary random-drop equipment. This audit interprets the backlog as evaluation of the existing manufacture/deploy/in-run upgrade loop. Adding permanent paid levels remains decision D1, not an inferred requirement. Existing Alloy-funded Ship Reinforcement is a separate permanent system.

In-run opportunity costs differ: reward choices/pickups spend an opportunity; Technician tuning spends one Tuning Chip on successful selection; eligible shop traits cost 45 Credits. A spent tuning chip is refunded if acquisition fails. Credits and chips are run resources, not additional Scrap/Core manufacturing costs. Shop offers need validation: the saved production shop has excludeAlreadyOwnedRunTraits=1, which rejects ordinary Lv1 deployments even when CanUpgrade is true. The preparation/MaxLevel contract alone does not prove those offers appear. Do not price a campaign on guaranteed shop upgrades until this discrepancy is resolved.

## Economy cargo and return

### Resource identity

No authoritative mapping of the user's resource A/B/C shorthand was found in the inspected local design records. This report therefore uses actual identifiers throughout; it does not guess that alphabetical order maps to currency order. A legacy A/B/C specification must establish its mapping before implementation.

| Player term | Actual currency ID and numeric value | Cargo weight | Lifetime and owner |
|---|---|---:|---|
| Scrap | ScrapParts = 2 | 2 | Pending RunWallet; committed to PermanentProgress at result |
| Core | CoreShards = 3 | 12 | Same, with the specific protected-boss exception below |
| Stabilized Alloy | StabilizedAlloy = 5 | 2 | Same; ordinary world drops only in Normal/Region A |
| Credits | Credits = 1 | 0 | RunWallet; purchases and services; not banked manufacturing funds |
| Tuning Chips | TuningChips = 4 | 0 | RunWallet; tuning; not banked manufacturing funds |
| Experience | Experience = 0 | 0 | Legacy currency enum; do not invent XP income from unused tables |

Region A/B/C correspond to ExpeditionDepth.Normal/DeepZone1/DeepZone2. These region labels do not establish resource aliases. SeaRegionType is the separate DenseDebris/ElectromagneticStorm/RaiderOccupied variation. [Identifiers][types]

### Current source paths

Amounts below are authored base rewards before accepted-cargo limits and applicable pickup modifiers. Generated counts and successful completion are not guaranteed collection. Target loot and an operation bonus are distinct paths, counted once each.

| Production path | Region availability | Scrap / Core / Alloy | Other reward or limitation |
|---|---|---|---|
| Supply container → HarvestObjectHealth → RewardDropper(Container) | Ordinary A/B/C exploration; sparse first-C arrangement | 0–1 / 0 / 0 | 2–4 Credits |
| Destroyed hull → DestroyedHull reward | Same | 1–2 / 0 / 0 | 4–6 Credits; includes the separate hull objects inside bases |
| High-value wreck → HighValueWreck reward | Same; one in first-C foundation | 2–3 / 0 / 1 in A only | 6–9 Credits; not automatically a Core reward |
| Basic / Shotgun / ranged Charging / common melee | Generated encounters | 0 / 0 / 0 | Credits 1/2/3/1 respectively; killing basics is not permanent Scrap income |
| Elite EnemyHealth definition reward | Generated elites | 1 / 0 / 0 | 6 Credits, 1 chip; definition overrides stale prefab reward fields |
| Field-base CoinBox destruction → MidBossReward | Generated bases, after storage becomes vulnerable | 3 / 0 / 2 in A only | 12 Credits, 1 chip before stored-cargo multiplier. Despite the asset name, this is the authored CoinBox, not a separate midboss or security-completion payout. |
| Rescue Signal / Black Box / Unstable Reactor completion | Generated event mix | 2 / reactor 0–1, others 0 / 1 in A only | Credits 8/12/10, chip 1. Failure does not earn success loot. Spawned event enemies suppress ordinary rewards. |
| Unknown Device outcome | Generated event mix | Safe 1 or combat 2 / 0 / 1 in A only | Credits 6 or 10; combat chip 1. Mutually exclusive outcomes, not two payouts. |
| Current marked operation / fallback | Active run; bonus only if completion occurs in A | 0 / 0 / up to 1 accepted | Run completion latch consumed before cargo acceptance; no guaranteed later claim for rejected cargo |
| Region A and repeat Raider CoreObject path | Relevant completed Core path | 0 / 1 / 0 | Physical pickup; can be missed or rejected by full cargo; ordinary, unprotected Core |
| First Region B SYSTEM reward | Salvage Devourer reward service | 0 / 2 / 0 | Exact once per run, direct capacity-bypass award; protected on Emergency/Death; not a renewable repeat stipend |
| First Region C foundation | Boss-focused sparse layout | No ordinary boss currency path established | Two containers, two hulls, one wreck in historical capture; no CoreObject. Use actual route, not unused BossReward. |
| Hostile shop destruction | Optional, destructive choice within a run | 10–12 base Scrap / 0 / 0 | Saved ShopStructure reward contributes 6 Scrap and 10–31 Credits; GiveDeathRewards additionally contributes 4–6 Scrap and 10–25 Credits plus floor(50% of that shop's spent Credits). Total base Credits 20–56 before refund/modifiers; 25% component-shield path can give 3 extra Scrap if already owned. Both paths run, not a fallback choice. Excluded from baseline income. |
| Dismantling earned field equipment | Conditional field interaction | Trait pickup default 4 Scrap; Reinforcement definition/rarity formula | Deployment-grant trait level refunds zero. No ownership refund; accept only what cargo permits. Not baseline guaranteed income. |
| Starter allowance | First eligible natural Settlement introduction, with old-save recovery path | 86 / 0 / 0, once | Save-first receipt; no auto-manufacture or auto-fit; initial six cost 74, leaving 12. Tutorial earnings are additional. |

[Reward assets][rewards], [world drop filtering][dropper], [campaign reward authority][bossreward], [generation configuration][mapconfig] and [economy path audit][economydoc] support these paths. Stockpiled stolen cargo is not a second copy of the player's guaranteed earnings; Rival/Scavenger competition and storage growth need separate accounting. The current CoinBox has storage capacity 40 and a maximum reward multiplier of 2; RewardDropper excludes Alloy from that multiplier. Chest storage uses its own weights, not the player's cargo formula. Older economy wording calling its MidBossReward a midboss reward must not add a nonexistent separate kill reward.

The ordinary map configuration requests 16 containers, 8 hulls, 3 high-value wrecks, 2 bases, 2 shops and 4 events. Weather, region routes, placement failure and first-C generation alter that inventory. The saved special-container arrays and single fallbacks are unassigned. Do not add unused EnemyContainer, special-container or BossReward currencies to a budget. GetScrapRewardMultiplier's depth values are not evidence that reward pickup applies a regional Scrap multiplier; no production caller was found in that path.

### Spending and permanent growth

| Sink or gate | Current price / processing | Competes for which resource |
|---|---|---|
| Blueprint research and ship access | Completed analysis/flags; no currency research price; ship assets 0 Scrap / 0 Core | Progression gate, not a priced sink |
| Equipment manufacture | Per-definition Scrap/Core; all 48 = 1364/34; research Special add 96/6 | Main shared manufacturing budget |
| Fit, unfit, deployment | Free; no equipment consumption; no permanent level fee | Upgrade-pool opportunity and frame tradeoffs, not socket scarcity |
| Cargo equipment | Cargo Bay 12/0; structural modules 20/0, 18/0, 18/1; Matter Compression 32/2 | Same manufacturing wallet as combat equipment |
| Ship Reinforcement | Five technologies, each Max3, Alloy costs 2 → 3 → 5; total 10 each, 50 all | Alloy budget, currently separate from Scrap/Core equipment |
| Technology effects per level | HP +2; starting Armor +2; healing +10%; damage +5%; Scrap gain +5% | No cargo technology among the five |
| Facilities and Route Core | Story/restoration prerequisites and existing transactions | No current repair/level/cargo currency ladder; obsolete repair/upgrade costs are not active spending |
| Shop passive item | 45 Credits on successful eligible purchase | In-run Credits; stock discrepancy noted above |
| Shop repair | 25 Credits for up to 8 HP; rejects full HP/dead/no funds | Same run Credits as equipment offers |
| Active Reinforcement | Rounded base cost × effective rarity multiplier × region multiplier; definition override takes precedence | Same run Credits; [all 41 definitions][activecatalog] |
| Technician / Converter / Black Market | Existing service fields: 1 chip / 25 Credits / 45 Credits, gated by service and stock | Conditional run services, not recurring permanent taxes |
| Return loss, death, jettison and uncollected loot | Outcome-dependent loss or physical discard | Shrinks realized banked resources; not a listed shop price |

### Cargo growth stages and their prices

There is no independent saved “Cargo Stage 1/2/3” purchase track. Do not convert the following choices into an approved permanent ladder.

| Existing choice | Price and access | Capacity effect |
|---|---|---|
| Fresh ship | No cargo purchase | 100 base on all three ships |
| Cargo Bay | Manufacture 12 Scrap; initial Shared row | Lv1 +8, Lv2 adds 10, Lv3 adds 14; totals +8/+18/+32. Later levels are earned in-run, not repurchased in Settlement. |
| Lightweight / Standard / Heavy module | After first analysis; 20/0, 18/0, 18/1 | Alone −20 / +10 / +30; each Max1 |
| Lightweight + Standard | Both recipes, total 38/0 | Fused cargo −5, replacing singles |
| Lightweight + Heavy | Both recipes, total 38/1 | Fused cargo +10 |
| Standard + Heavy | Both recipes, total 36/1 | Fused cargo +25 |
| All three frames | Total 56/1 | Fused cargo +15, not +20 or +30 |
| Matter Compression | After its analysis; 32/2 | +6 per level, +18 at Max3 |
| Hidden Matter Reconstructor | Existing boss passive path, no manufacture | +20/+10/+10 level increments; conditional reward, not a priced cargo stage |
| Legacy cargo equipment | Only existing owners' usable fitting | Preserve actual per-item effects; do not include in a new-player budget |

Structural profiles also change movement, dash, HP and sometimes damage/yield. Their full established implementation is in [StructuralFrameProfile][frames] and the [roster][roster]; values remain provisional balance. Unlimited fitting means ordinary modules do not compete for slots. The meaningful conflicts are the purchase wallet, upgrade-choice dilution, and the explicit fused-frame tradeoff. Do not sell a nonexistent equipment-cap penalty as the cargo decision.

At 80% load, current cargo penalties are movement ×0.95 and dash cooldown ×1.1; at 95%, ×0.92 and ×1.2. Higher capacity can delay those thresholds even when a map supplies little extra material. Re-evaluation after stat changes and cargo removal belongs to PlayerCargoController. Full cargo may partially accept a shard; inventory jettison and per-resource auto-pickup remain the player's existing controls.

### Return processing and protected rewards

RunManager owns result arithmetic and run-end deduplication; PermanentProgress owns committed balances, and SaveManager persists them. Operation, dialogue, HUD and art code must not separately bank resources.

| Outcome | Current cargo rule | Relevant exceptions |
|---|---|---|
| Safe Return / FinalVictory | Commit all carried Scrap/Core/Alloy | This says nothing about uncollected world drops. Credits/chips are reported but not banked. |
| Emergency Return | Budget = floor(max capacity × EmergencyReturnCapacityRatio), normally 70%. If overloaded relative to that budget, proportionally floor all quantities, then spend remaining weight on Core, Alloy, Scrap, in that order. | This is not flat 30% loss per resource, nor the unused legacy 20% loss field. Return equipment can increase the ratio. |
| Death | floor(50% Scrap), floor(50% Alloy), ordinary Core zero | Current bound balance field is 0.5; protected Core floor is applied afterward. |
| DebugAbort | All collected cargo lost | Debug behavior, not a player-selected economy strategy |
| Protected first-B Core | Emergency/Death committed Core is at least min(current carried Core, protected amount already granted this run) | May exceed Emergency's normal cargo budget. Ordinary repeat Core and Alloy do not inherit protection. |

Story parts, analysis and route progression have separate campaign authorities; they are not loose cargo entries. Preserve the existing first-clear recovery/analysis sequence. Do not infer that every boss reward, dropped passive or operation reward is protected because story recovery is protected.

Emergency return uses the existing active Reinforcement/input owner, preparation, out-of-combat checks and movement cancellation; normal preparation is two seconds and hold mode completes on release after full gauge. Boss battle and pause gates remain. Safe return uses the Beacon/confirmation flow after the existing reward/exit coordinator. Region continuation is only available where the current campaign route allows it; a first-clear analysis gate is not bypassed by the player's wish to continue exploring.

### Trip economics without invented income

The retained economy record generated 12 real maps but then simulated optional visits and successful reward resolution. It used 40/65/90% optional-source visitation, 512 trials per scenario and explicit Core-first cargo triage. Its Standard Normal-safe means were approximately A 32.65 Scrap/1.21 Core, B first 33.71/2.32, B repeat sensitivity 33.71/1.32, C first 4.23/0, C repeat 34.25/1.33. These are **historical outcome-conditional simulation**, not observed player trip income. They used the superseded count-based frame assumptions; current enemies, routes and fused frames require a fresh capture and simulation. Do not reuse its old 7–12-return estimate as a current pacing commitment.

That record separately reports one controlled real pickup/transaction smoke with 22 Scrap/1 Core and Safe Return. It demonstrates a transaction path, not a typical trip. The later PlayAcceptance normal-input driver died in Region A before a Core Signal; its assisted campaign traversed the progression path. Neither gives a player win rate, guaranteed income or expected run duration.

Useful current arithmetic, explicitly conditional rather than a forecast:

- After buying the six starter items, the allowance leaves 12 Scrap. One **illustrative** safe trip carrying 22 Scrap/1 Core would bank 34/1. If first analysis is complete, Heavy (18/1) leaves 16/0; Choke Barrel plus Breaching Drive (24/0) leaves 10/1. Both are real purchase choices, with different cargo/combat benefits. This does not imply that one trip reaches first analysis or always yields a Core.
- A carried wallet of 30 Scrap, 2 Core and 1 Alloy weighs 86. With Cargo Bay Lv1 and no frame, capacity is 108: Safe keeps 30/2/1; Emergency's 75-weight budget keeps 30/1/1; Death keeps 15/0/0. With Heavy plus the same Cargo Bay, capacity is 138 and the 96-weight Emergency budget keeps the full wallet. These are hand-calculated examples of current formulas, without protected Core or other modifiers, not a Unity simulation.
- Manufacturing Cargo Bay competes with one 12-Scrap basic combat item immediately. Higher cargo only produces extra banked income when the player encounters and retains otherwise-lost cargo, crosses overload/return thresholds, or continues with carried resources. A sparse or early-failed trip may realize no extra income.
- Boss-clear-and-return secures collected ordinary Core and cargo on successful Safe Return. Continued exploration can add loot, signals and upgrades where the route permits, but also risks the entire carried ordinary Core balance, partial Emergency retention and overload penalties. First-B protected Core reduces only one part of that risk. Leaving more loot behind can be rational; it is not a balance failure by itself.

For validation, record region/first-or-repeat/sea variant, generated and visited sources, actual acquired/accepted/discarded cargo, starting/ending wallet, frame and equipment levels, spend, return reason and failure reason. Compare distributions conditional on outcome and then an observed outcome mix; never assign a success probability or duration to fill a missing sample. Quote number of runs and assistance used. Cargo-first and Scrap-first triage need separate scenarios. No new income simulation or normal run was executed in this audit.

## Raider Base functional requirements

The existing reason to seek a base is concentrated optional reward access, disabling a local defense network, rescue and an onward local portal. Rival/Scavenger deliveries can grow storage rewards. It is not currently a mandatory “kill every enemy” arena or a new currency farm. Keep function ahead of an art redesign.

| Phase | Existing condition and processing | UI and exceptions |
|---|---|---|
| Approach | Generated base/radar discovery; existing guards, turrets, walls and gates defend a security target. A has 4 guards/3 turrets; B 3 guards/4 turrets. | Power links identify dependencies. Do not expose an undiscovered operation target solely for an art cue. |
| Engagement | Disable the security node by its existing one-second hold interaction or permitted damage; AllSecurityNodesDisabled makes FieldBaseController resolve once. | Releasing the hold or taking damage cancels the hold. Security-offline is the objective, even with surviving guards. Avoid text claiming full clearance. |
| Shutdown | Set resolved latch → open configured gates → turn off powered defenses → enable storage/prison damage → notify objective completion. | Distinguish now-vulnerable prison/storage from still-dangerous mobile Defenders. |
| Harvest | Destroy accessible chests through HarvestObjectHealth/RewardDropper; existing cargo-growth multiplier and player cargo acceptance apply. | Larger stored reward is opportunity, not guaranteed player collection. Do not count guard/chest rewards again in an operation award. |
| Rescue | Destroy vulnerable prison machine; existing captive rescue and timed move/interaction produce the portal. | NPC sequence may briefly own movement/input; missing bindings are authoring failures, not new rescue rules. |
| Exit | Retreat through opened route or interact with FieldBaseTransferPortal; destination resolves to authored shop arrival outside solid body. | Portal is local travel, not Safe Return or automatic banking. Current portal does not guarantee destination trade eligibility after global hostility. |

**Unapproved proposal:** retain this loop and first improve the distinction between security, storage and prison plus legibility of safe entry/exit. That costs less than replacing walls, AI or rewards and preserves existing player choices. New base-specific payout, kill-all completion, reinforcements or forced escape timers are not approved. If new geometry is requested later, validate current-sized ships, dash/collision, guard leashes, cargo routes and portal arrival before art production.

## Trading and Shop Station functional requirements

The visit purpose is to convert run Credits into repair/equipment, manage the existing active maintenance bay and obtain neutral-area respite. The maintenance bay is run-scoped shared storage with capacity six, not persistent cargo banking. A field-base portal can deliver the player to its arrival point. The Mini Trader is an existing distinct shop interface; it does not imply another economy.

Approach uses PlayerInteractor's saved 1.5-world-unit overlap radius. The test is collider overlap, then CanInteract and nearest candidate by collider-transform distance; it is not a 1.5-unit distance to the station root or artwork edge. The interaction prompt and binding-aware action must become available from a reachable exterior position. Station, neutral-zone, damage and body colliders are distinct. Do not resize interaction to match an illustration without a separate decision and collision check.

Existing module roles are a central body/trade point, an exterior portal arrival, a neutral zone, two defense power groups, turret anchors/links and security-drone support. The saved turret attack-definition array is empty: production uses the existing turret prefab, not three hypothetical new turret patterns.

| State or trigger | Current rule | Required information |
|---|---|---|
| Neutral | 24 shield, 42 body HP; trade permitted; neutral safe zone active | Visit/repair/stock affordance, no hostile styling |
| Shield hit above zero | Warning; each hit restarts wait; after 3 seconds without another restart, refill over 3 seconds | Warning must communicate that stopping fire can recover; trade remains permitted by CanTrade. |
| Shield reaches zero | Stop recovery → shield-break burst → global hostility | This hit does not pass surplus damage through to body. Show lasting loss of neutral status. |
| Defense sabotage | Disabling a shop power node forces hostility; accumulated turret damage reaches 3 within its 2.5-second memory window, otherwise warning | Neutral shield alone is not the only hostility trigger. |
| Global hostile | All shops adopt hostile state for current run; trade closes/is denied; safe zones deactivate | Farther than 18 units becomes HostileIdle, not neutral. Reapproach can resume Combat. |
| Dead | Disable configured colliders/renderers and resolve existing death reward once | Never keep a usable shop interaction after death. |

ShopStructure/ShopDefenseController2D/ShopNeutralZone2D remain owners. Verify stock and maintenance behavior against current eligibility before assigning new modules. **Unapproved proposal:** arrange the same service body and arrival at a visibly accessible perimeter, with paired defense modules and explicit shield/power links. Keep current distances, hostility and economy first; a redesigned distance, local-only hostility, forgiveness after shield break or independently priced modules would be new decisions.

## Operations

### Assignment and selection actually implemented

On map generation the controller clears local subscriptions and selects a target. First Region C uses the generator's resolved Phase Gatekeeper foundation predicate and binds that encounter, already Identified. Region C repeats use the ordinary pool. Other ordinary maps gather live high-value wrecks, unresolved events and bases whose security objective is incomplete; candidates need visible/map-enabled radar, undiscovered status and an in-bounds position. Selection tries a 24-unit minimum start distance, then 20, then 0 only if earlier sets are empty.

One candidate is uniformly sampled from the surviving combined list. Thus each instance has weight 1; a type's effective share is its eligible instance count divided by total count. There is no authored regional type-weight table, successful-run selection target, history-based exclusion or consecutive-repeat cap. Nominal 3 wrecks/4 events/2 bases is not a guaranteed 3:4:2 selection weight after eligibility and generation.

The saved Expedition controller enables run briefing. It establishes operation.recovery.field once per run. Nonserialized assignment/briefing/completion latches survive PrepareNextRegion and reset on Begin. The existing DialogueStoryEntryPoint starts a two-line Operator conversation after scene loading, other dialogue and pause owners permit; it does not grant currency or story state. Tutorial retains its own flow.

### Candidate contracts

| Candidate | Eligibility and assignment | Completion and local failure | Reward and regional policy |
|---|---|---|---|
| Recovery, currently HighValueSalvage | Eligible generated high-value wreck in ordinary pool | Bound wreck dies; scan identifies it but is not a prerequisite to completion. Invalid/despawned unresolved target cancels locally. | Existing wreck loot plus at most the run's existing A completion bonus. Ordinary A/B/C repeat pools; first C special route overrides. |
| Resource acquisition quota | **Not implemented as a distinct operation type or counter.** Existing salvage is related, not proof of a quota system. | Decision required: accepted pickups, retained cargo or banked amount; target resource/amount, jettison/re-pick and failure semantics are undefined. | No approved quota, reward, weights or eligibility stage. Recommendation is to use existing salvage first. |
| Enemy-base clearance, currently DefenseNetworkSabotage | Eligible generated base with security objective incomplete | Security offline; surviving guards do not prevent completion. Full extermination is not the current objective. | Base's own loot/rescue plus existing A bonus if this is first run completion. Same ordinary pools. |
| Event investigation, SignalInvestigation | Eligible live event not Completed/Failed | Bound event resolves Completed → complete; Failed → local Failed. Identification alone does not complete. | Existing outcome reward plus eligible A bonus; no added event payout. |
| First-C investigation exception | UsesRegion3PhaseGatekeeperFoundation with active generated encounter | Completes on EncounterStarted, not boss death; then local operation becomes Inactive and boss presentation takes over. Missing expected encounter is an authoring/generation error. | No Alloy award from this exception; existing campaign/boss rewards are separate. |
| Recovery fallback | Local Inactive/Failed/Cancelled while assigned run remains incomplete | Next real ExpeditionObjectiveDirector.ObjectiveCompleted event completes recovery; it does not count old signal totals retroactively. | Same once-per-run completion/Region A bonus guard; no new recoverable object. |

### Completion ownership and exceptions

1. Production target owner resolves its own event; it retains its own loot/progression authority.
2. OperationController rejects resolved local state and, with briefing enabled, missing/inactive/completing runs. It marks local completion and asks RunContext.CompleteRecoveryOperation to consume the once-per-run latch.
3. Only a newly consumed latch awards the existing sectorOneStabilizedAlloyBonus, currently 1 and only in Normal depth. AddCurrencyRespectingCargo attempts acceptance. Insufficient space shows cargo feedback; completion remains true and there is no queued retry or permanent claim receipt.
4. Unsubscribe the target, refresh objective/communication, emit local OperationCompleted and hide the resolved card after the configured 2.5 seconds. The run-level completed label remains separate. Region-C investigation uses its explicit completion path without the Alloy grant.
5. Return/death use RunManager cargo retention and clear the local operation. An ended incomplete run cannot later complete. Reward becomes permanent only if it survives result settlement; there is no separate “pay this contract at Settlement” mechanism.

Region transition rebuilds the local operation while the run latch survives. An already-completed run may therefore display a newly selected local target with no second run bonus or Operator briefing. Local failure/cancellation does not permanently fail the run recovery assignment: fallback can still complete it. Repeated completion communication across later regions and the relation between local objective versus run contract need normal-play validation. Replacing this with one paid mission per region or making failure terminal is decision D4.

HUD already contains operation title, Search/Identified/completed/failed detail, directional approximate search region, identified target/map information and the separate run recovery line. Search radius is 8–12 with a 2–5 offset; it is not exact target disclosure. Core Signal progression is a different HUD/owner: 2 reveals Core, 3 improves boss rarity, 4 adds a choice. Boss presentation and dialogue suppress/defer competing text. Some local operation labels are still hard-coded Korean while the new recovery lines use localization; English/Korean consistency is a validation/implementation gap. Do not add a second objective panel to fix wording.

The final read also includes a concurrent local edit: RefreshRunOperationLabel now hides the run recovery label while FrigateTriadBossController.ActiveDefenseEncounter exists. The existing Region B encounter triggers refresh on entry/release. This is current source evidence, not an executed result from this audit or approval to reopen that boss. Revalidate language refresh, local completion and restoration after the encounter against this latest version.

## Other design dependencies

### Route Core area

The approved experience is already a physical Settlement progression area, not an undefined new room. Recovery Processor owns assembly; the world core shows MissingParts, ReadyToAssemble, Assembled and Activated, then activation/defense/final-launch interactions. Completed parts and analysis remain separate from manufacturing.

The deck's core is at (0, 0.375); Sector station (−3.5, 1.25), Phase (3.5, 1.5), Matter (2, −1.875), and player entry (−3.75, −2.375). At the authored 480×270 deck framing, 32 pixels per world unit gives a 15×8.4375 view. Decorations have no new collision authority; existing viewport constraints define movement. Stations form a readable triangle with Orange Sector, Blue Phase, Green Matter and central Purple identity.

Existing defense is Orange Shotgun → Blue charged Sniper → Green Machine Gun, with explicit reactivation/fusion after each, then Purple Radar exposure. Hidden Purple rejects damage; an active scan opens the existing four-second window. Failure retries from Orange. Completion restores the clean deck and existing navigation/final-launch authority. These are established contracts, not requests to reopen boss or deck design. Remaining acceptance is natural weapon feel, interaction comprehension, cleanup and native readability. [Deck requirements and evidence][deck]

### Shotgun recoil and range information

Current successful-volley feedback moves only the visual root backward by 0.11 units, rotates 2 degrees, kicks over 0.035 seconds and restores over 0.085 seconds. It requests camera shake amplitude 0.07 for 0.1 seconds through GungeonStyleCamera2D. Overpressure can multiply presentation by 1.12. This is existing presentation, not a directional camera-recoil mechanic or physical player displacement. Review multiple-shot and other-shake overlap and actual screen-to-world aim before declaring aim stability; no new recoil magnitude or camera offset is approved.

The actual bound Shotgun projectile range is **8 world units**, not the fallback field's 6.5. Baseline volley has six pellets, full spread 40 degrees and interval 0.85 seconds. Center weighting exponent is 1.6, angular jitter ±1.35 degrees, speed variation ±4%, range variation ±3%. Aim choke reduces spread by up to 40%, with 12-degree minimum, based on aim-point error to hostile collider geometry: full by 0.2, none by 0.95. It is aim accuracy, not a universal close-distance damage rule. Optional Overpressure applies its bonus fully through 1.25 travel distance and fades to zero by 4; ordinary shotgun effectiveness also comes from pellet coverage. Slug Coupler has a separate central range at Max3. Current equipment changes range/spread, so frozen labels would be misleading.

**Confirmed requirement:** help the player judge actual distance and spread. Read-only UI must derive from the equipped weapon/projectile, current modifiers, choke and applicable distance-sensitive effects. It must distinguish projectile reach, pellet coverage and conditional bonus range, and avoid claiming guaranteed hits or total damage. **Unapproved presentation proposal:** use a restrained cone/range preview plus distance at the aim point, with details in the existing weapon/equipment view. Alternative display placement, always-on versus contextual visibility and exact pixel treatment remain D5. No damage, spread, recoil, range or targeting retune is authorized by an information request.

### Cursor meaning and overlap

Current types are Default, Hover, Pressed, Disabled, Upgrade, Select, Launch and Crosshair. Loading selects Disabled and locks ordinary SetCursor calls; forced setters can override it. Settlement defaults to pointer; Expedition/BossBattle defaults to Crosshair. MouseCursorTarget uses Disabled for unusable Selectable, Pressed while down, then authored hover/default; exiting or disabling resets scene default. Settlement animation is allowed per preset. Modal owners independently capture/restore visibility and lock state. There is no owner stack or comprehensive overlap arbitration, so event order can matter.

**Unapproved priority proposal:** blocking load/transition → topmost modal's valid pointer target (unusable → Disabled; captured usable press → Pressed; otherwise its action/hover) → world gameplay Crosshair → scene Default. Upgrade would mean an executable upgrade only, never “researched”; Select means selectable/inspectable; Launch means an eligible deployment action. Keep selected/fitted states as existing persistent UI indicators, not cursor claims. No target means no actionable cursor. This preserves comprehension while avoiding a new cursor type or global framework. Crosshair replacement inside a modal, overlapping target exits and disable-while-pressed need explicit tests before implementing this policy.

### Melee versus ranged Charging Enemy

The common Melee Charger is a separate prefab/controller: 0.85-second telegraph, direction locked for the last 0.2 seconds, 7-unit dash over 0.36 seconds, damage 5 and 0.7-second recovery. Its obstacle probe and once-per-dash hit guard own collision; the current target is a committed charge that can miss, followed by recovery.

Ordinary charge_enemy is ranged: charge 1.5 seconds, attack interval 2.5, attack range 8, single charged projectile. Its prediction chance is now 0, and EnemyBaseAI's ordinary Charging approach uses current player position. AttackController freezes aim at the authored 0.75 charge fraction, leaving a committed final segment; Elite/other predictors remain separate. The older roster audit's 0.6 ordinary prediction figure is stale. Do not copy the shop security melee or Elite Charging behavior into the common unit.

A reported “pattern fix” therefore needs only a material clarification if it refers to an additional change: which enemy, reproducible current failure and desired result. Until supplied, preserve these identities and validate tracking-to-lock, clear telegraph, collision stop, miss/recovery and death/disable cleanup. No arbitrary new attack is a justified interpretation.

## Genuine decisions and unapproved proposals

| ID | Decision still required | Recommended proposal and rationale | Consequence if approved |
|---|---|---|---|
| D1 | Does the backlog intend permanent paid equipment levels despite the established expedition-only leveling contract? | Keep Settlement manufacture/fitting and evaluate in-run payoff first. Existing loop already provides permanent ownership plus temporary specialization. | No new save, price ladder or balance multiplier. Permanent levels would require a separate scope covering saves, offer value, deployment stats and economy. |
| D2 | What successful-trip and failure-tolerant spending pace is desired, and does cargo competition require a separate permanent ladder? | First measure competition between current cargo modules and combat manufacture. Keep prices unchanged until target progression stages, optional-return expectation and income evidence are agreed. | Lower implementation cost; no fabricated trip guarantee. A new cargo ladder would compete with Cargo Bay/Heavy/Compression and require explicit overlap and refund policy. |
| D3 | Should the Shop sell upgrades to ordinary fitted Lv1 equipment at its existing price, or intentionally restrict it to acquisition/reacquisition? | Reproduce the saved exclusion filter, then align with the documented prepared-equipment upgrade loop if that is the accepted intent. | Allowing upgrades increases Credit usefulness and bypasses some reward-choice RNG; stock scarcity and once-per-item purchase behavior must remain explicit. This audit does not flip the flag. |
| D4 | Keep one run recovery assignment, or add distinct operations, region weights/rewards and a repeat policy? | Keep current target types and reward amount first. If variety is approved, select eligible type before target and avoid immediately repeating a type when another eligible type exists; never block the sole valid candidate. | Type weights, quotas and persistence scope still require approval. A new resource quota or one reward per region changes incentives and is not a presentation fix. |
| D5 | Exact Shotgun distance/spread presentation and whether camera recoil should change | Prototype truthful contextual distance/cone information at 480×270; retain existing shake until a directional-kick target is explicitly chosen. | Improves player judgment with little combat risk; requires display sampling, pooling/cleanup and occlusion review, not weapon retuning. |
| D6 | Cursor semantics and arbitration for overlapping loading/modal/pressed/disabled/action states | Adopt the priority proposal above through current owners. | Consistent actions and fewer stale cursors; no new gameplay system, but input/modal lifecycle tests are required. |
| D7 | Any further Base/Shop geometry redesign or melee/Charging pattern target beyond established behavior | Validate current functional flows first; require a concrete navigation/readability fault or changed player decision before replacing layout/attacks. | Avoids redundant art and AI work. Unspecified redesign remains out of the implementation queue. |

No answer blocks this audit: the unapproved branches can remain explicitly pending. These decisions block implementation of the corresponding new behavior, not validation of current contracts.

Recommended order, also unapproved: first validate Shop stock, operation completion/cargo feedback and normal progression spending; next prototype the confirmed Shotgun information requirement; then review Base/Shop approach readability and cursor overlaps. Broader permanent progression, quota operations and geometry redesign wait for their decisions. Completed boss reworks, player scale, background technology and deferred audio remain outside this backlog reconciliation.

## Available QA evidence and limits

Retained XML was parsed during this audit; these are historical executions, not tests run now. [Retained QA summary][qasummary] records exact file paths, timestamps and failures.

| Evidence | Retained result | What it supports and what it does not |
|---|---|---|
| Equipment economy record | Reports 693/693 EditMode and 49-assertion transaction smoke with seven native captures | Historical manufacturing/starter/save flow. Raw equipment run output was not rerun or re-established as current; its frame simulations are superseded. |
| EnemyRoster | Focused 213/213; full 880/883 | Saved roles/base wiring and controlled 83-assertion, 20-image fixture. Three recorded save-normalization failures; not human base difficulty. |
| Region3Repeat | Focused 220/220; full 899/902 | Correct first-C versus repeat-C operation binding; 37 reported Play Mode assertions. Predates run briefing change. |
| RegionPresentation, 5 October UTC | 153/153 | Includes one-run assignment/briefing/completion, fallback, ended-run guards and saved bindings. Controlled fixtures do not prove normal mission fatigue or regional distribution. |
| RouteCoreCombat | Focused 77/77; full 963/966 | Existing deck combat/lifecycle; 161 reported assisted native assertions. Three baseline save-normalization failures. |
| HudHangar | Focused 153/154; full 993/999 | Read exact exceptions before reusing results: DarkUI idempotence, Settlement charge-gauge binding, Hangar tween/indicator plus the three save-normalization cases. Do not call this a green full suite. |
| PlayAcceptance | Focused 116/116 | Normal-input Tutorial → Settlement → A death, separate arranged encounters and assisted campaign. No full normal-values human campaign acceptance. |
| PlayerReadability, 5 October UTC | 111/111 | Recent visual source/import/binding checks and controlled native fixtures; not Shotgun distance-display or recoil-feel acceptance. |

This audit opened retained native 480×270 frames for powered-base approach, recent Shotgun presentation and Region A objective presentation. They are useful snapshots of current-style density: the base floor/power links dominate a cropped approach; the small player/projectiles and top objective share limited space. They do not establish reachability, motion readability, response timing or a new range indicator. No new screenshot was captured and no physical-input review was performed.

## Completion record

Deliverables: this current-state/decision report; full passive and Active Reinforcement catalogs; separate developer/artist handoff; source snapshot, extraction scripts and retained QA summary. All new artifacts are contained in this dated review directory. Approved design documents remain untouched.

Verification performed now: GUID/catalog membership and uniqueness, 72 passive definitions and their nonuniform maxima, 48 recipe totals, 41 active definitions, current scene/configuration flags, source/consumer paths, retained XML outcomes, three retained native images, and final source preservation comparison. No Unity tests, new simulation, normal gameplay or new native presentation acceptance is claimed. The current tree may contain unrelated historical failures and unfinished presentation work; this audit does not certify release readiness.

The source snapshot records HEAD 44b81def6a2717d1abb19bf8ea6aa224963e181e plus the dirty working tree, captured at 07:48:57 UTC. The final comparison covered 2,673 existing files and detected concurrent edits outside this audit: the DefenseOverseer partial and operation Briefing partial changed, and four DefenseOverseer QA source/meta files appeared. This audit wrote none of those files. The relevant briefing change was reread and reconciled above; unrelated boss/QA work was preserved and not used as acceptance evidence. See preservation_check.json for the exact paths and comparison time. Accordingly, the preservation result is not falsely reported as an entirely unchanged workspace.

The implementation handoff is safe to use for preserving and validating established behavior. New gameplay, price, quota, priority or presentation choices marked D1–D7 require their own approval before production changes.

<!-- evidence references -->
[activecatalog]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/Reviews/2026-10-06-backlog/ACTIVE_REINFORCEMENT_CATALOG.md:1>
[base]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/RunRuntime/FieldBaseController.cs:471>
[baseaudit]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/ENEMY_ROSTER_AND_FIELD_BASE_AUDIT.md:75>
[bossreward]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Campaign/CampaignBossRewardService.cs:34>
[briefing]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/RunRuntime/ExpeditionOperationController.Briefing.cs:22>
[cargo]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Player/PlayerCargoController.cs:28>
[catalog]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/Reviews/2026-10-06-backlog/EQUIPMENT_CATALOG.md:1>
[charging]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Config/EnemyDefinition/Charge_enemy.asset:32>
[chargingapproach]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Enemies/EnemyBaseAI.cs:1672>
[context]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Core/Flow/RunContext.cs:433>
[cursor]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Settlement/MouseCursorManager.cs:242>
[cursortarget]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Settlement/MouseCursorTarget.cs:78>
[deck]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/ROUTE_CORE_DECK_AUTHORING.md:108>
[dropper]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Enemies/RewardDropper.cs:388>
[economydoc]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/EQUIPMENT_ECONOMY.md:17>
[equipment]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Progression/PermanentProgress.Equipment.cs:136>
[feedback]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Player/PlayerVisualStateController.cs:866>
[frames]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Data/StructuralFrameProfile.cs:1>
[handoff]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/Reviews/2026-10-06-backlog/IMPLEMENTATION_HANDOFF.md:1>
[loop]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/SYSTEM_DESIGN.md:274>
[mapconfig]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Config/New Map Generation Config.asset:54>
[melee]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Enemies/EnemyMeleeChargeController2D.cs:33>
[oldguard]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Settlement/SettlementController.cs:1576>
[operations]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/RunRuntime/ExpeditionOperationController.cs:170>
[qasummary]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/Reviews/2026-10-06-backlog/retained_qa_summary.json:1>
[recent]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/DESIGN_CHANGELOG.md:10>
[reinforcement]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Player/PlayerReinforcementController.cs:1>
[return]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Core/Flow/RunManager.cs:584>
[returnflow]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/RunRuntime/BossRewardExitCoordinator.cs:189>
[rewards]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/Reviews/2026-10-06-backlog/REWARD_DEFINITION_LEDGER.md:1>
[roster]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/EQUIPMENT_FINAL_ROSTER.md:15>
[routecore]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Campaign/SettlementRouteCoreController.cs:165>
[shop]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Shop/ShopStructure.cs:389>
[shopfilter]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/ShopStockController.cs:418>
[shopprefab]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab:2453>
[shotgun]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Player/ShotgunWeapon.cs:68>
[shotgundef]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Config/Weapon_Shotgun.asset:19>
[shotgunprojectile]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Config/ProjectileDefinition/Projectile_Shotgun.asset:20>
[store]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/RunRuntime/RunRuntimeTraitStore.cs:40>
[technology]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Settlement/SectorTechnologyCatalog.cs:80>
[trait]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Data/TraitDefinition.cs:135>
[types]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Assets/02_Scripts/Core/Config/CoreTypes.cs:87>
