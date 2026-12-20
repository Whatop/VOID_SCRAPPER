# Remaining UI review — refreshed after concurrent development

The local tree changed during this art pass. The initial audit found borrowed icon bindings, a top lock/frame intersection and tiny ellipsized Reward text. Another development pass has now integrated the 28 icons, revised the slot marker owner, added Reward body scrolling and fixed cursor pointer ownership. Those changes were inspected and preserved, not authored by this art task. Initial evidence remains in Evidence/initial-*.json. Do not apply the superseded recommendations over the current implementation.

## Equipment frames: historical overlap is now separated

Current TestSlotButton remains 44x44 with an 18x18 icon at top-left (13,5). Kind text is 36x9 starting at (4,24.5); amount is 40x9 at (2,33.5). Detail/current-active frames use 32px framing and 18px icons. The saved Settlement development cards retain small 10px icons and 18px inspection icons. Keep essential names and detail text beside these small silhouettes.

The refreshed prefab binds lockedMarkerImage to EquipmentLockedMarker. It reserves an 8x8 rect at (33,3) with preserveAspect; the existing 16x12 glyph renders about 8x6 at (33,4). The equipped marker is 8x6 at (33,3). BuildStatusSlotButtonUI now uses Selected or Idle borders independently of the lock; shows the separate lock when locked; shows the separate equipped marker when equipped and not locked. Selected+Locked therefore retains selection visibility. The legacy top-lock frame remains a fallback for owners without the new marker binding, not the current prefab's normal path.

The starting renderer had 1–27 frame/icon intersection pixels across the 28 prepared icons in an integer nearest-neighbor model. The refreshed separate top-right marker has zero intersections in the same model, with the icon ending at x=31 and markers starting at x=33. The initial frame was drawn before the icon, so marker readability was also at risk; intersection counts alone never establish which object covers which. The current marker is a later sibling. No additional lock asset or relocation is needed. Keep the developer's existing fix.

Equipment_UI_States_480x270.png is a compatibility fixture of the refreshed saved renderer. It shows all selected/equipped/locked bit combinations and the existing Current Active slot, not a proposal to make impossible combinations playable. Current Active is a slot role. PlayerBuildStatusPanelUI, ReinforcementSlotUI and PlayerReinforcementController own ready, duration, charge and unavailable state. Do not bake any of these into item PNGs or change completed HUD duration/recharge separation.

All 28 prepared icons are now bound to pixel-identical runtime copies. The 10px and 18px comparison sheets show audit-start borrowed art -> retained dedicated art; they do not request a second import. The purple Sniper optics/aperture and narrow penetrators still need perceptual checks at 10px. Zero exact duplicates is not proof of human distinguishability. Keep names, levels, effects and action state accessible; no item redraw was justified.

## Reward/Reinforcement: preserve new scroll presentation

The initial saved panel was 300x240 with three 250x50 cards and 30px icons; code allowed essential text to shrink to 5px and ellipsize. The concurrent RemainingUiEquipmentAuthoring update now saves a 448x248 panel, three 416x62 cards spaced 67px, 24px icons, name 9px, category/level/body/effects 8px. Each card has a 368x26 detail ScrollRect at local (42,32), a masked viewport inset 6px for the scrollbar, effects followed by full description, and scroll reset on rebinding. Current saved layout evidence is ui-live-layout.json. Do not confuse its layout-driven child sizeDelta values with final ContentSizeFitter sizes.

The art pass's earlier alternate Reward layout was superseded before delivery and retained only under Evidence/Superseded. It is not recommended for implementation. No replacement layout mockup is being offered over this newly saved developer work. The completed HUD/shop scrolling is also untouched.

Remaining validation: native text rasterization and all supported localized strings; title/level separation; category height; effects and descriptions reachable by wheel, keyboard/gamepad where supported; scroll reset on option replacement; click versus drag does not consume a reward unintentionally; selection/paused ownership; header body still uses Ellipsis so verify worst-case actual source text. Do not fix a failure by shrinking essential text. No new confirm step, cost or reward mechanic is authorized by this review. Reinforcement options use GetAvailabilityText and BuildRichEffectSummary rather than trait MaxLevel.

## Still observed: research-special manufacturing costs

ShipTraitTreePanel.RefreshManufacturingCosts still requires trait.IsDevelopmentRoster. The three research Specials have that false, but TraitDefinition.IsManufacturableBlueprint and PermanentProgress.GetManufacturingAvailability allow their researched recipes. RefreshEquipmentDetails calls this display method; BuildEquipmentRequirements supplies requirements/status, not a fallback cost. Static result: a researched, unmanufactured Special can reach Manufacture while its price rows remain hidden.

Developer follow-up: reproduce this state, then align the existing cost-row visibility with the existing manufacturable-blueprint authority. Reuse the authored Scrap/Core rows and ownership text. No new layout or art is needed. Current costs are special_sector_stabilization 24 Scrap +1 Core, special_matter_compression 32+2, special_phase_navigation 40+3. The art task did not change this code. Verify researched/unresearched, manufactured/unmanufactured, insufficient resources, unsafe state and failed save. This is an implementation finding, not a balance proposal.

## Acceptance boundary

Offline fixtures are not new Play Mode captures. No Unity tests were run by this art task, and concurrent test files are not credited as our validation. Require current Unity import/reference checks, relevant tests, actual native 480x270 full-speed checks and human readability review after cursor integration. Preserve the separate developer pass's code and saved changes. Recheck the refreshed snapshot if development continues beyond this handoff.
