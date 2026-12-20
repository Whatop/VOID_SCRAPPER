# Phase 1 expedition recovery mission

Implementation date: 2026-10-17. Production activation remains disabled.

## Approved behavior and ownership

Only `M_REC_SCRAP_40` / `C_SCRAP_01` is implemented. It requires 40 `CurrencyType.ScrapParts` actually committed to settlement, consumes no target resource, and spans the entire expedition. The new mission is independent of `operation.recovery.field`; its existing briefing, completion latch, local objectives and field rewards are unchanged.

Departure creates a GUID in `RunContext.BeginRecoveryMission`. `ExpeditionMapGenerator.AnyMapGenerated` reaches `RunManager.HandleRecoveryMapGenerated`, which asks the current context to evaluate assignment once. Repeated callbacks and later regions cannot retry an Unassigned decision. `PrepareNextRegion` retains the identity and mission; `Begin` resets them. Unassigned has a reason and no runtime mission instance.

The enabled definition must validate, verified accessible deterministic first-map supply must reach 40, and `RunContext.GetCargoWeight(ScrapParts) * 40` must fit its current maximum cargo. No resource generation, pickup bundle, weight, capacity, loss or return eligibility rule is changed.

`RunWallet.Changed` reaches the existing RunManager subscription. The context reads present ownership after acquisitions, spending or discarding. State reverses between InProgress and TargetSecured, while the display clamps at 40 and actual quantities remain intact. Assigned condition/reward values are copied, so later asset changes cannot replace the configuration during a region transition.

`CompleteRun` creates its ordinary resource result with the existing loss/protection calculation, evaluates the recovery condition from committed Scrap, then calls `PermanentProgress.ApplyRunResult`. For an assigned mission the settlement owner updates ordinary currency, any completed-mission bonus, statistics and the ExpeditionID:MissionID receipt before publishing changes. The existing SaveManager atomic save writes all of these together. A repeated receipt skips both base income and the bonus. This adds an optional receipt list to the existing v8 save; it does not save or resume an expedition. Failed and NotAchieved missions retain ordinary settlement income. The existing abandon-without-rewards path still grants no income and marks the detached run's mission Failed.

`TryPreviewEmergencyReturn` calls the same side-effect-free `CreateRunResult` calculation, without ending the run, awarding, saving or consuming anything. Actual settlement recalculates. Emergency preparation cancellation never touches mission state.

## Saved bindings and presentation

- Boot RunManager references `Assets/02_Scripts/Config/RecoveryMission_Phase1.asset`; it is disabled and has no reward rows.
- Boot RunResultPanelUI owns an authored recovery-result label, separate from base recovery, loss and permanent totals.
- ExpeditionHUD owns an authored recovery summary with current progress, actual-import objective and configured bonus. Only this label moves below a visible transient field briefing; an inactive panel's retained alpha does not count as visible.
- The existing navigation communication UI provides one deferred Operator/start notice after story, pause and field-briefing ownership release. It does not create a dialogue or pause manager.
- EmergencyReturnGaugeUI owns the authored estimate; GaugeBarUI has an explicit reference to its original preparation message so its automatic TMP lookup cannot overwrite the estimate with a percentage.
- Korean and English mission text is in the existing localization CSV and generated catalog. Existing fallback conventions apply to other languages.

`RecoveryMissionAuthoring.Run` guards unsaved scenes/prefabs and is repeatable without resetting existing mission data. It does not activate the feature or choose a production reward.

## Release gates and production supply

Reward currency and positive amount(s) still require explicit approval. Valid real permanent currency IDs are ScrapParts, CoreShards and StabilizedAlloy. Each row needs a unique RewardEntryID and the M_REC_SCRAP_40 reference. Alloy x1 exists only in the disposable test definition (`TEST_ONLY_ALLOY_1`), not the production asset.

The existing generator provides local clearance/reservations and actual harvest placement lists, but no proof of a player-accessible route to the harvest object and its scattered pickups. `RecoverySupplyEvidence.Inspect` therefore deliberately returns unavailable rather than inventing a guarantee. Production assignment cannot currently qualify, even if someone only enables the definition. Activation also requires an evidence-backed supply/access implementation and real-map validation. No general pathfinder, expected-value estimate, future-region supply or extra drops were added.

Observed Region A generated examples contained 3 HighValueWreck, 16 Container and 8 DestroyedHull harvest objects. Their fixed Scrap rows sum to 14 before runtime multipliers/access checks; their random Scrap rows allow zero. This observation is not a verified total accessible-map supply figure. Conditional enemy/event sources have not been promoted into a guarantee.

## Validation and limits

See `Logs/RecoveryMissionPhase1QA/REPORT.txt`, test XML, preservation audit and `REVIEW.html` for the final executed results and native evidence. Controlled supply and end-state fixtures do not establish naturally assigned campaign completion. The disposable profile seeds access/history; production ship/loadout and assistance are logged per attempt. No boss gameplay QA is included.

A pre-existing limitation was reproduced separately: the saved Expedition PlayerInteractor mask (4352) excludes the production RewardPickup's layer 0, so F did not select a nearby pickup with auto-pickup disabled. This pass leaves that shared pickup/input binding unchanged. Auto collection, inventory discard and emergency preparation are validated separately.

Human ON/OFF comparison remains future work after release gates. Match build, recorded map seed, loadout and settlement progression; counterbalance ON/OFF order; separate first-time learning from repeat familiarity. Record assignment failures, actual discard quantities, exploration/return decisions, mission result and the player's stated reasons. Completion rates, duration targets, enjoyment and balance approval have not been inferred from automation. Investigation, Core, Black Box, elite kills, OR conditions, new rewards or other future mission types remain unapproved.
