# VOID SCRAPPER design handoff and acceptance

Read with [Backlog reconciliation][report] and the [current equipment catalog][catalog]. This handoff records approved baseline contracts and the user's confirmed Shotgun information direction. It authorizes no production edits by itself. Requirements under a pending decision remain gated by D1–D7 in the reconciliation. Runtime owners, serialized references, save compatibility and unrelated local changes must be preserved.

## Developer handoff for established behavior

### Equipment progression and transactions

**Condition:** safe Settlement state, known blueprint, completed analysis and branch/ship access, valid recipe, sufficient permanent Scrap/Core, item not manufactured. Loading, active run, equipment transaction, blocking dialogue and pause retain their existing gates.

**Order and owner:** PermanentProgress validates → prepares deducted SaveData snapshot → SaveManager persists → PermanentProgress commits wallet/manufacture state → Changed refreshes existing UI. Manufacture does not fit. Fit/unfit uses the existing saved preferences and is free. New-run creation snapshots usable IDs; RunStarted clears runtime state before RunRuntimeTraitStore initializes Lv1 once. PlayerRuntimeStatApplier and RunTraitEffectApplier rebuild actual effects without reseeding on a portal.

**Exceptions:** Terminal Guidance waits for runtime Guidance Lv3; structural modules remain Max1 even if their runtime level is removed; legacy ownership stays usable but not newly purchasable; hidden boss and persistent Curse definitions do not enter the ordinary blueprint pool. Nonrefundable deployment provenance follows dropped/recollected equipment. Preserve zero-cost ship gates and migration receipts. Do not interpret legacy APIs or serialized fallback costs as a request to restore permanent trait levels.

**UI:** research requirements before unlock; authoritative one-time cost and available funds before manufacture; explicit manufacture result; owned Fit/Unfit action and separate fitted indicator afterward. Show actual maximum and level increments, staged-mode text and one fused structural profile. Shared plus currently selected ship is the visible branch scope. Yellow inspection/selection and blue hover/focus remain. The Hangar preview shows fresh deployment, while Inventory shows attained runtime levels; neither is the other owner's data source.

**Known validation issue:** production shop excludeAlreadyOwnedRunTraits=1 can suppress ordinary upgrades after Lv1 deployment. Reproduce with the saved prefab and a legitimate researched/manufactured/fitted loadout. Compare the intended shop role with D3 before changing that field. Do not reopen master catalog offers when no candidate survives. Keep 45-Credit transaction, per-shop purchase receipt and failed-acquisition refund under ShopStockController unless a new rule is approved.

### Cargo reward and return

**Condition:** active run, positive reward amount and eligible reward path. Canonical cargo currencies are ScrapParts/CoreShards/StabilizedAlloy; weights 2/12/2. World Alloy is Normal-depth-only. Current map route and actual RewardDropper/definition bindings determine source availability.

**Order and owner:** production reward rolls/rounding → world pickup availability → current cargo acceptance → pending RunWallet → result calculation under RunManager → PermanentProgress commit → SaveManager. Render accepted amount and remaining world amount accurately. A protected first-B Core grant uses its separate existing reward service and bypasses ordinary capacity; never route all Core through that exception.

**Exceptions:** ordinary partial pickup, auto-pickup disabled, jettison and owned recollection retain existing handling; full cargo cannot create an invisible deferred claim. Operation completion consumes its latch even if Alloy acceptance is zero. Emergency applies floor(capacity × ratio), proportional floors, then Core/Alloy/Scrap remainder. Protected Core floor follows; Death keeps half Scrap/Alloy and no ordinary Core. Credits/chips are not permanent resources. DebugAbort is not a player outcome for pacing estimates.

**UI:** preserve Cargo Show All default and deterministic selection; Owned Only empty state is distinct from three zero rows. Show quantity, unit weight, used/capacity and auto-pickup state. Return preview/result must use actual outcome arithmetic and explain protected versus ordinary resources without inventing insurance. Do not label capacity stages with prices that have not been approved.

**Economy data boundary:** manufacturing recipes stay on TraitDefinition; ship base capacity on ShipDefinition; structural fusion on StructuralFrameProfile; runtime levels and stat consumers supply extra capacity; Alloy technology prices stay in SectorTechnologyCatalog. Facilities are story/restoration gates, not a hidden Scrap sink. Source simulations must account for current CoinBox MidBossReward and the shop's additive reward paths, not duplicate a mythical base midboss payout.

### Raider Base

**Condition:** live generated A/B base with its existing security, storage, prison, captive, cargo-route and portal bindings. Use the saved variant structure; do not replace it with another enemy-base framework.

**Order and owner:** discover/approach → disable node by authored hold/damage → FieldBaseController's one-time security resolution → configured gate opening/turret power-off/storage and prison vulnerability → optional CoinBox harvest and prison destruction → existing NPC rescue/move/portal creation → optional local travel. Security completion may leave guards alive. CoinBox reward comes from its destruction, not automatic completion; nested hulls use their own reward paths. Rival/Scavenger deposit can increase stored reward through existing growth logic.

**Exceptions:** cancel node hold on release or damage; no second ObjectiveCompleted from duplicate node events; disabled/destroyed targets unsubscribe; missing portal destination shows denial without moving the player; local portal never banks cargo. Hostile destination shop is not guaranteed to trade. Storage already full or destroyed rejects further deposit via its current owner.

**UI:** retain distinct security-online/offline, protected/vulnerable prison/storage, rescue and portal-ready cues. Use “disable defense network” for the operation, not “kill all enemies.” Existing interaction and radar reveal gates remain. Layout changes wait for D7 and a verified navigation problem.

### Shop Station

**Condition:** reachable collider within the saved PlayerInteractor 1.5 overlap radius; ShopStructure.CanTrade true; current stock/repair/maintenance eligibility. Radius measures interaction overlap, not body-center distance.

**Order and owner:** discover/approach → existing interaction prompt → ShopTradeUI acquires its current modal/input ownership → choose repair, eligible stock or maintenance → transaction validates and spends → owner updates state/UI → close restores prior input/pause/cursor state. Central body, shield, neutral zone and defense groups remain separate owners; layout must not conflate damage and interaction colliders.

**Exceptions:** Warning remains tradable while not globally hostile; repeated shield hits restart warning recovery; shield break ends forgiveness and sets global run hostility; power-node disable or accumulated turret damage can also trigger it. Moving beyond detection only yields HostileIdle. Death closes trade and resolves both bound RewardDropper and GiveDeathRewards once. A hit that exhausts shield does not carry excess into body. Maintain storage charges and run reset; do not create banked equipment storage.

**UI:** show neutral versus warning versus hostile availability and meaningful denial. Repair cost/amount is 25 Credits/up to 8 HP. Reinforcement price uses actual definition, rarity and depth; passive trait offer availability needs D3 validation. A shop redesign must not imply a new currency exchange, sale-back, insurance or independent module purchase.

### Operations and Operator briefing

**Condition:** normal active Expedition run; saved enableRunBriefing true. Generator's first-C predicate overrides ordinary target selection. On ordinary maps, use eligible live undiscovered wreck/event/base targets at minimum distance 24, then 20, then 0 if needed. Each eligible instance is equally likely under the current algorithm.

**Order and owner:** generated map → clear old local bindings → bind/select current target → establish run assignment once → wait for loading/dialogue/pause gates → start existing two-line Operator conversation → mark briefed only on successful start. Use the same Pixel Crushers entry point and localization owner; dialogue never awards resources or changes campaign state.

Target event → guard active/not-completing run and unresolved local state → consume run completion latch → attempt existing A-only Alloy 1 cargo award once → unsubscribe and update existing HUD → existing run settlement decides permanent retained reward. The target's own loot remains independent. First-C encounter-start completes investigation without new Alloy. Missing/failed/cancelled local target enables only the next real Core Signal completion as fallback, not a polling or elapsed-time completion.

**Exceptions:** an ended or completing run cannot award. Failed event is local Failed, invalid target Cancelled. Region change retains run assignment/briefing/completion while rebuilding the local objective. Reloading a new run is not restoring a persistent operation ledger. Full cargo finishes the operation with warning and no owed reward. Selection repetition is currently allowed. A missing first-C encounter is a fault; it must not silently select a random base and conceal broken generation.

**UI:** use current title/state/direction/approximate search region and identified target details, plus run recovery status. Preserve Core Signal's separate 2/3/4 thresholds and boss/dialogue suppression. Explain completed-with-no-cargo separately from incomplete. Normalize local labels through existing localization if work is authorized; do not add another mission manager or HUD root. Validate run-complete plus later-region local-target messaging before adding content.

At the final local read, the Briefing partial also suppresses the run recovery label through Region B's existing ActiveDefenseEncounter lifetime. Include entry/release and language-change refresh in validation of that current version. This concurrent edit is outside the design audit's authored files.

**Pending content:** resource acquisition is not a fourth ready operation. Before implementation, approve resource ID, target count, what acquisition means, eligibility stage, discard/recollect handling, failure/return/transition policy and payout ownership. Reward values, regional type weights and anti-repeat persistence are all explicitly TBD. D4's type-first anti-repeat recommendation is not a current rule.

### Route Core

Preserve Recovery Processor assembly and the existing world-core activation/defense bridge. Existing state roots show Missing/Ready/Assembled/Activated; readiness must direct the player to the actual assembly authority. Preserve the triangle layout and 32-pixels-per-unit deck framing. Return hides while defense owns navigation. Component defeat requires explicit reactivation/fusion; Purple scan/exposure remains the last stage. Failure/disable/success cleanup releases only the encounter's camera, input, HUD and projectile ownership. Natural acceptance can report confusion or timing, but this backlog does not authorize a new layout, stage, reward or boss rework.

### Shotgun information and presentation

The approved direction is truthful distance/spread information. The exact display design remains D5. For any approved prototype, derive a read-only display snapshot from current equipped WeaponDefinition/ProjectileDefinition and actual modifier/choke/slug consumers. Include actual projectile reach, full spread, aim distance and the distinction between ordinary pellet coverage and optional Overpressure's 1.25-to-4-unit bonus interval. Current base projectile range is 8, not the fallback 6.5. The outer expected envelope includes ±1.35-degree jitter and ±3% range variation; an uncertainty envelope is not a hit guarantee. Slug Max3 reach can differ from outer pellets.

Presentation must update when equipment level/fitting snapshot, weapon, charge-mode equivalent, aim error or target geometry changes, using existing update/event ownership as appropriate. No persistent save field, weapon mutation or new targeting owner is required. Menus/loading/boss cinematics must hide or suspend gameplay hints using their existing scopes. Missing target still permits geometric aim-distance information; it must not invent target HP, predicted hit count or guaranteed damage.

Retain existing visual recoil and camera shake while their feel is validated. A stronger/directional kick, aim compensation, visibility toggle or exact cone/distance layout needs D5 approval. Do not treat a screenshot as proof of motion comfort or mouse-world aim stability.

### Cursor and normal enemies

Keep all current enum values and presets. D6 gates the proposed loading/modal/pressed/disabled/action priority; implement through current cursor/modal owners only after agreement. The design must state which owner wins and restore the previous valid state after modal/target disable, not blindly assume scene default is always correct. Persistent selected/fitted state belongs to UI styling, not cursor art.

For enemy validation, distinguish common MeleeCharger, ordinary ranged Charging, EliteCharging and shop security melee. Preserve current-position ordinary Charging approach and prediction 0. Verify early aim tracking followed by committed final charge segment, then discharge. Preserve common melee's 0.85 telegraph, 0.2 final lock, 7-unit dash/0.36 duration and 0.7 recovery, including obstacle stop and one hit per dash. An additional pattern change requires D7's precise target; no new behavior is specified by the phrase “pattern fix.”

## Artist handoff for approved scope

Functional review precedes art. Do not generate replacement Base, Shop or Route Core packages merely because those topics are in the backlog. Existing approved source images, sprite references, source-to-import mappings and semantic colors remain authoritative. Preserve source masters; prepare new versions only after an approved visual scope. No boss redesign, player rescale, background technology or deferred audio is included.

| Area | Approved information and reuse requirements | Art work still gated |
|---|---|---|
| Equipment | Preserve item identity, exact rarity/maximum, generic fallback where assigned, selected/fitted/locked distinctions, and existing branch accents. Research Special and hidden boss protocol identities must not be conflated. | Dedicated icons for remaining placeholder/new-roster items require a verified current missing-icon list and separate art scope; do not assume historical TODOs are still unfilled. |
| Raider Base | Visually distinguish power node, linked turrets, protected/vulnerable CoinBox, prison, rescued NPC and ready portal. Preserve actual collider/route anchors and existing A/B roles. | New footprint, kill arena, extra rewards, new machines or guard silhouettes are not approved. Proposed clearer power routing and entry/exit emphasis await D7 scope. |
| Shop | Keep body/trade, shield/warning, neutral area, power groups, turret links and arrival point distinguishable. Exterior access must remain visible at native scale. | New service modules, independent module prices, revised shield states or interaction distance await functional approval. |
| Route Core | Existing Orange/Blue/Green station identity, Purple core, socket/assembly/activation states, reactivation and four-second Purple exposure cues. Keep danger and interactables visible against authored deck art. | No room or stage redesign; any polish must follow a specific acceptance finding. |
| Shotgun | Range, spread, aim distance and conditional close-range effect must be visually distinct and derived from real runtime values. Keep player, pellets and hostile warnings visible. | Cone shape, persistent visibility, text placement, cursor integration and animation timing await D5. Art must not imply a guaranteed hit or longer gameplay reach. |
| Cursor | Existing eight types; matching hotspots and consistent pointer target. Disabled cannot look like a valid action. UI focus/selection remains separate. | New action semantics, animation and overlap-priority presentation await D6. |
| Operations | Search, identified, completed, failed and fallback use existing HUD/map/radar surfaces. An accepted bonus and a rejected-full-cargo result must not look identical. | New mission symbols, resource-quota cards, reward badges or enlarged HUD await D4 and current layout review. |

For any subsequently approved art handoff, deliver editable sources plus export/import manifest, native scale reference, pivot/hotspot and slice/frame map, state names and intended owner. Check 480×270 before enlarging previews. Reuse project Point filtering, established pixels-per-unit and transparency conventions where applicable; do not alter physics to fit an illustration. English and Korean text must use existing fonts/localization and fit the reserved HUD space.

## Acceptance criteria

No check below is claimed as executed in this audit. Use existing test/probe infrastructure with disposable saves. Scene/prefab authoring must first confirm the relevant Unity assets have no unsaved conflicting changes. A future validation run must report exact test results, baseline failures, save isolation, assistance and capture method. Do not equate static compilation, authored bindings, EditMode, controlled Play Mode and human acceptance.

| Area | Relevant Unity checks | Normal gameplay acceptance | Native 480×270 presentation |
|---|---|---|---|
| Catalog and deployment | SettlementAdditionalTraitsUIAuthoringTests and its Catalog/FinalRoster/Economy/StructuralFrames/ResearchSpecial partials; EquipmentWeaponRuntimeTests. Assert current totals/IDs, maxima, recipes, completed-analysis gates, duplicate/save-failure transaction, migration, no permanent ordinary Upgrade action, once-only Lv1 seed, Terminal Guidance, portal carryover and no empty-pool fallback. | Fresh save: natural introduction grants allowance once; buy and fit, change ship, deploy, upgrade, return and redeploy. Compatible Lv1 returns; manufacture/fitting persist. Test one legitimate legacy save separately. | Cost/current-funds/action state readable; accurate Max1/Max2/Max3; fitting distinct from inspection; projection matches fresh run rather than attained level. |
| Cargo and return | Relevant equipment economy, RunContext/RunManager and cargo tests; extend only for confirmed gaps. Check 0, partial, full, thresholds, every resource, exact rounding, protected Core, no duplicate result, drop/recollect provenance. Use production result code in simulations. | Short/no-boss and boss-return/continued exploration routes with actual failed runs. Record accepted versus left loot; try auto-pickup off, jettison, Heavy/Lightweight/fusion and changing cargo upgrades. | All resource zero rows versus Owned Only empty state; capacity/penalty thresholds and accepted/lost/protected amounts visible without clipping. |
| Shop | Saved-prefab stock test with prepared Lv1 and upgradable/maxed/conditional traits; duplicate purchase, acquisition-failure refund, exact Reinforcement price, full-HP repair denial, maintenance charge preservation. Shield, warning timeout, turret/node sabotage, global hostility and run reset cases. | Approach from each reachable side and after base portal. Trade, repair, swap active equipment, stop shooting during warning, deliberately break shield, retreat/reapproach and visit another shop. Verify D3 behavior before counting upgrade purchases. | Prompt reachable from visible exterior; neutral/warning/hostile state obvious; shield versus body and turret links legible; no input/ESC/cursor leak after close. |
| Base | EnemyRosterFieldBaseTests and existing generation probes; power-node hold/release/damage cancellation, once-only completion, surviving guards, protection gates, chest growth, deposit reservation and portal destination. | Discover both variants; optionally retreat; shut down with surviving guards; harvest with limited cargo; rescue; use portal. Include natural Rival/Scavenger competition, not solely forced storage. | Node and dependency links distinguishable; shutdown does not falsely imply guards vanished; storage/prison/portal cues visible while moving and taking fire. |
| Operations | ExpeditionOperationRouteTests and RegionPresentationTests. Existing cases cover new-run latches, duplicate completion, region retention, ended/completing run, first-C exception and fallback. Add full-cargo loss, later-region local messaging, no candidate and language coverage where missing. | At least one natural wreck, base and event assignment; event failure and invalid target fallback; transition before/after completion; death/return before completion; first/repeat C. Log candidate counts rather than claiming distribution from a few seeds. | Operator briefing does not overlap other dialogue; local objective and run status remain understandable; Core Signal stays distinct; completed/no-award warning is readable; no boss HUD competition or TMP overflow. |
| Route Core | RouteCoreDeckAuthoringTests, RouteCoreCombatTests and existing lifecycle probes; state roots, assembly authority, explicit fusion, Purple scan-only exposure, failure/disable cleanup, exactly-once completion and final launch eligibility. | Natural three-weapon defense with actual input and no invulnerability; understand where to restore, activate and retry. Confirm clean deck and facility return. | Test deck objectives, vitals, return button, station triangle and hidden/exposed Purple without hiding player/projectiles. Do not reopen completed boss patterns. |
| Shotgun information | Existing weapon/feedback tests plus focused display tests only after D5: bind actual range8; match modifiers/choke extremes/jitter envelope and Slug reach; Overpressure only when equipped; no change to damage or spawning; hint cleanup on weapon swap/menu/death. | Player correctly distinguishes “in projectile range” from “likely to land many pellets” and conditional bonus range. Compare aimed/misaligned shots at near/mid/end distances. Review recoil with physical input and normal fire cadence. | Native moving capture, not only enlarged stills: show target, aim distance, cone edges, projectile reach and hostile warnings with no false precise hit prediction. Check wide/tight spread and multiple pellets/slug. |
| Cursor | Focused lifecycle cases after D6: loading plus hover, disabled while pressed, overlapping targets, modal open/close, target disable/scene change and restore. Preserve enum IDs and presets. | Mouse and keyboard/controller navigation agree on executable actions; a cursor cannot promise a locked purchase or launch. | Correct hotspot and state at native scale; no stale crosshair over a modal; state remains recognizable without color alone. |
| Melee/Charging | EnemyRosterFieldBaseTests and applicable feedback/charging tests; ordinary prediction0, aim lock, obstacle stop, one-hit-per-dash, miss recovery and interruption cleanup. Preserve Elite/shop differences. | Dodge after committed direction, observe recovery and test approach around actual debris. Record the specific fault before any further pattern change. | Telegraph versus committed path distinguishable at 480×270 under normal projectile density; no post-lock tracking hidden by a visual. |

### Economy measurement protocol

Use a current source manifest and save/loadout snapshot. Separate initial A, first B, repeat B, sparse first C and repeat C; do not merge first-clear protected rewards into renewable income. Capture available sources, completion/outcome branches and modifiers before computing a supply budget. Simulations must use production roll, pickup rounding, cargo acceptance and result arithmetic; optional visit rates, successful-event assumptions, triage policy and failure probabilities must be declared or left unknown.

Normal gameplay records should contain starting bank/loadout/frame, loot actually acquired and rejected, resource spending, return choice and ending bank. Record real duration only when measured, with pauses/capture time identified. Do not infer human completion rates from an invulnerable probe, seed selection or fixed input driver. Until D2 defines an acceptable target and representative evidence exists, the result is a pacing finding, not a price-change instruction.

### Existing failures and completion gate

Retained full suites include three save-normalization failures in AnalyzedOldSavesDeriveUnlocksWithoutGrantReceiptOrCurrencyMutation(3/5/7). HudHangar also records DarkUI idempotence, Settlement charge-gauge binding and Hangar indicator/tween failures. Inspect the current baseline before a future change; these historical failures are not proven current and must not be silently attributed to new work or erased by this design pass. [Exact retained outcomes][qasummary]

An item is accepted only when its approved contract matches data and production bindings, relevant Unity checks pass or separately reproduce an unrelated baseline failure, normal-play requirements are exercised, and native presentation is reviewed. A proposal with an unresolved D-number remains a proposal even if a prototype looks good.

<!-- evidence references -->
[catalog]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/Reviews/2026-10-06-backlog/EQUIPMENT_CATALOG.md:1>
[qasummary]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/Reviews/2026-10-06-backlog/retained_qa_summary.json:1>
[report]: <C:/Users/pc/Desktop/빠른 8주 개발/VOID_SCRAPPER/Docs/Design/Reviews/2026-10-06-backlog/BACKLOG_RECONCILIATION.md:1>
