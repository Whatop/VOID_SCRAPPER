# Exact asset mapping

All paths below are relative to this pack unless they begin with `Assets/`. Production means authorized artwork delivery; Unity integration and acceptance remain pending. No existing production file was replaced.

| New asset | Existing owner | Old texture | Canvas / PPU / scale |
|---|---|---|---|
| Tutorial_Craft_Normal | `Assets/01_Scenes/Tutorial.unity` | `Assets/Space Kit/Player/MuchineGun.png` | 32x32 / 32 / [0.75, 0.75, 1.0] |
| Wreck_02 | `Assets/03_Prefabs/Object/HighValueWreck 1.prefab` | `Assets/Space Kit/high_value_debris1.png` | 64x64 / 100 / [1.0, 1.0, 1.0] |
| Wreck_03 | `Assets/03_Prefabs/Object/HighValueWreck 2.prefab` | `Assets/Space Kit/high_value_debris6.png` | 64x64 / 100 / [1.0, 1.0, 1.0] |
| Wreck_04 | `Assets/03_Prefabs/Object/HighValueWreck 3.prefab` | `Assets/Space Kit/high_value_debris4.png` | 64x64 / 100 / [1.0, 1.0, 1.0] |
| Wreck_01 | `Assets/03_Prefabs/Object/HighValueWreck.prefab` | `Assets/Space Kit/high_value_debris3.png` | 64x64 / 100 / [1.0, 1.0, 1.0] |
| Hull_02 | `Assets/03_Prefabs/Object/PF_DestroyedHull 1.prefab` | `Assets/Space Kit/DestroyedHull2.png` | 128x128 / 100 / [2.0, 2.0, 1.0] |
| Hull_03 | `Assets/03_Prefabs/Object/PF_DestroyedHull 2.prefab` | `Assets/Space Kit/DestroyedHull3.png` | 128x128 / 100 / [2.0, 2.0, 1.0] |
| Hull_04 | `Assets/03_Prefabs/Object/PF_DestroyedHull 3.prefab` | `Assets/Space Kit/DestroyedHull4.png` | 128x128 / 100 / [2.0, 2.0, 1.0] |
| Hull_01 | `Assets/03_Prefabs/Object/PF_DestroyedHull.prefab` | `Assets/Space Kit/DestroyedHull1.png` | 128x128 / 100 / [2.0, 2.0, 1.0] |
| Supply_02 | `Assets/03_Prefabs/Object/PF_SupplyContainer 1.prefab` | `Assets/Space Kit/container7.png` | 64x32 / 32 / [0.5, 0.5, 1.0] |
| Supply_03 | `Assets/03_Prefabs/Object/PF_SupplyContainer 2.prefab` | `Assets/Space Kit/container4.png` | 64x32 / 32 / [0.5, 0.5, 1.0] |
| Supply_01 | `Assets/03_Prefabs/Object/PF_SupplyContainer.prefab` | `Assets/Space Kit/container1.png` | 64x32 / 32 / [0.5, 0.5, 1.0] |
| NPC_Technician | `Assets/03_Prefabs/NPC/FieldNPC_Base.prefab` | `Assets/Space Kit/Npc/NPC_0.png` | 64x64 / 32 / [0.7, 0.7, 1.0] |
| NPC_Converter | `Assets/03_Prefabs/NPC/NPC_Converter.prefab` | `Assets/Space Kit/Npc/NPC_Converter.png` | 64x64 / 32 / [0.7, 0.7, 1.0] |
| NPC_BlackMarket | `Assets/03_Prefabs/NPC/NPC_BlackMarket.prefab` | `Assets/Space Kit/Npc/NPC_BlackMarket.png` | 64x64 / 32 / [0.7, 0.7, 1.0] |
| NPC_RescueContact | `Assets/03_Prefabs/NPC/NPC_RescueContact.prefab` | `Assets/Space Kit/Npc/NPC_RescueContact.png` | 64x64 / 32 / [0.7, 0.7, 1.0] |
| Player_Square_Conservative | `Concept only` | `Assets/Art/ApprovedIntegration/Player/CurseBase.png` | 16x16 / 32 / see concept note |
| Player_Square_Alternative | `Concept only` | `Assets/Art/ApprovedIntegration/Player/CurseBase.png` | 16x16 / 32 / see concept note |
| Curse_Fragment_Mask | `Concept only` | `Procedural particles; no current sprite replacement` | 3x3 / 32 / see concept note |

Every asset uses center pivot (0.5,0.5), Single Sprite, no trimming, no animation. Sources and PNGs have matching stems.

## Tutorial_Craft_Normal

- Editable: [Tutorial_Craft_Normal.aseprite](Production/Sources/Tutorial_Craft_Normal.aseprite)
- Export: [Tutorial_Craft_Normal.png](Production/Exports/Tutorial_Craft_Normal.png)
- Status: authorized production replacement.
- Renderer: `World/Player/AimVisualRoot/VisualRoot/Body_StaticSprite` / fileID `1059251391`.
- Old reference: GUID `2da69cc1c7dfd1642ae26cc7f68a2c85`, sprite fileID `-1300307241`, rect `{'x': 0.0, 'y': 0.0, 'width': 32.0, 'height': 32.0}`.
- Native canvas: `[24.0, 24.0]`; solid bounds size: `[22.5, 19.5]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Tutorial_Craft_Normal.png`.
- Tutorial-only normalMachineGunSprite plus initial body sprite. Do not replace the shared ShipDefinition or cursedBaseSprite. Runtime tint, recoil and break-up remain owned by existing components.

## Wreck_02

- Editable: [Wreck_02.aseprite](Production/Sources/Wreck_02.aseprite)
- Export: [Wreck_02.png](Production/Exports/Wreck_02.png)
- Status: authorized production replacement.
- Renderer: `HighValueWreck 1` / fileID `8775469340773344928`.
- Old reference: GUID `69ee6f6c53b3f064d9a86b0fe8f6ecb7`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 64}`.
- Native canvas: `[20.48, 20.48]`; solid bounds size: `[17.6, 17.28]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Wreck_02.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Wreck_03

- Editable: [Wreck_03.aseprite](Production/Sources/Wreck_03.aseprite)
- Export: [Wreck_03.png](Production/Exports/Wreck_03.png)
- Status: authorized production replacement.
- Renderer: `HighValueWreck 2` / fileID `8775469340773344928`.
- Old reference: GUID `a95f124eceb3fde4eb66050854a6355a`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 64}`.
- Native canvas: `[20.48, 20.48]`; solid bounds size: `[17.28, 16.64]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Wreck_03.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Wreck_04

- Editable: [Wreck_04.aseprite](Production/Sources/Wreck_04.aseprite)
- Export: [Wreck_04.png](Production/Exports/Wreck_04.png)
- Status: authorized production replacement.
- Renderer: `HighValueWreck 3` / fileID `8775469340773344928`.
- Old reference: GUID `59aaa6411096a524d8a4aac87ac0e2c2`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 64}`.
- Native canvas: `[20.48, 20.48]`; solid bounds size: `[16.96, 16.96]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Wreck_04.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Wreck_01

- Editable: [Wreck_01.aseprite](Production/Sources/Wreck_01.aseprite)
- Export: [Wreck_01.png](Production/Exports/Wreck_01.png)
- Status: authorized production replacement.
- Renderer: `HighValueWreck` / fileID `8775469340773344928`.
- Old reference: GUID `687aa196c28c63e4d856e4092678eb9e`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 64}`.
- Native canvas: `[20.48, 20.48]`; solid bounds size: `[17.28, 16.96]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Wreck_01.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Hull_02

- Editable: [Hull_02.aseprite](Production/Sources/Hull_02.aseprite)
- Export: [Hull_02.png](Production/Exports/Hull_02.png)
- Status: authorized production replacement.
- Renderer: `PF_DestroyedHull 1/VisualRoot` / fileID `5766433100214747940`.
- Old reference: GUID `8ed3317d2b455ca4db6d79c839c90e5a`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 128, 'height': 128}`.
- Native canvas: `[81.92, 81.92]`; solid bounds size: `[65.28, 37.76]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Hull_02.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Hull_03

- Editable: [Hull_03.aseprite](Production/Sources/Hull_03.aseprite)
- Export: [Hull_03.png](Production/Exports/Hull_03.png)
- Status: authorized production replacement.
- Renderer: `PF_DestroyedHull 2/VisualRoot` / fileID `5766433100214747940`.
- Old reference: GUID `5b61a3885d7aad6469b1bb426e8efcf9`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 128, 'height': 128}`.
- Native canvas: `[81.92, 81.92]`; solid bounds size: `[69.76, 35.2]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Hull_03.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Hull_04

- Editable: [Hull_04.aseprite](Production/Sources/Hull_04.aseprite)
- Export: [Hull_04.png](Production/Exports/Hull_04.png)
- Status: authorized production replacement.
- Renderer: `PF_DestroyedHull 3/VisualRoot` / fileID `5766433100214747940`.
- Old reference: GUID `766dd8fe62e310443ac32cdcc9bdad60`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 128, 'height': 128}`.
- Native canvas: `[81.92, 81.92]`; solid bounds size: `[62.08, 40.96]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Hull_04.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Hull_01

- Editable: [Hull_01.aseprite](Production/Sources/Hull_01.aseprite)
- Export: [Hull_01.png](Production/Exports/Hull_01.png)
- Status: authorized production replacement.
- Renderer: `PF_DestroyedHull/VisualRoot` / fileID `5766433100214747940`.
- Old reference: GUID `a52c785be7ef860429861f4924ec13d9`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 128, 'height': 128}`.
- Native canvas: `[81.92, 81.92]`; solid bounds size: `[71.04, 33.92]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Hull_01.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Supply_02

- Editable: [Supply_02.aseprite](Production/Sources/Supply_02.aseprite)
- Export: [Supply_02.png](Production/Exports/Supply_02.png)
- Status: authorized production replacement.
- Renderer: `PF_SupplyContainer 1/VisualRoot` / fileID `7660012157684558576`.
- Old reference: GUID `b3447e04b5c5a3c47a075e6bc3f9fc74`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 32}`.
- Native canvas: `[32.0, 16.0]`; solid bounds size: `[22.0, 14.5]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Supply_02.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Supply_03

- Editable: [Supply_03.aseprite](Production/Sources/Supply_03.aseprite)
- Export: [Supply_03.png](Production/Exports/Supply_03.png)
- Status: authorized production replacement.
- Renderer: `PF_SupplyContainer 2/VisualRoot` / fileID `7660012157684558576`.
- Old reference: GUID `da55df08aae78ae44b5862569ec01f82`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 32}`.
- Native canvas: `[32.0, 16.0]`; solid bounds size: `[21.0, 13.0]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Supply_03.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## Supply_01

- Editable: [Supply_01.aseprite](Production/Sources/Supply_01.aseprite)
- Export: [Supply_01.png](Production/Exports/Supply_01.png)
- Status: authorized production replacement.
- Renderer: `PF_SupplyContainer/VisualRoot` / fileID `7660012157684558576`.
- Old reference: GUID `1990fc04cb42b94459f4e79d33922f67`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 32}`.
- Native canvas: `[32.0, 16.0]`; solid bounds size: `[21.0, 13.0]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/Supply_01.png`.
- Single intact-in-game harvestable pose. Existing hit, death, reward, collider and pooling behavior unchanged; no new damaged state. Original occupancy mask retained exactly.

## NPC_Technician

- Editable: [NPC_Technician.aseprite](Production/Sources/NPC_Technician.aseprite)
- Export: [NPC_Technician.png](Production/Exports/NPC_Technician.png)
- Status: authorized production replacement.
- Renderer: `FieldNPC_Base/ShipRotationRoot/VisualRoot/NPCSprite` / fileID `8700074888315482203`.
- Old reference: GUID `6e48d0067065c354b933ad0eeb77efe2`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 64}`.
- Native canvas: `[44.8, 44.8]`; solid bounds size: `[42.0, 42.699999999999996]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/NPC_Technician.png`.
- One persistent body for WaitingForRescue, RescueCombat, Available, Exhausted and RewardPending. PromptAnchor, InteractionEffect, PLAT, thrusters and rescue/portal visuals remain separate. No baked availability markers.

## NPC_Converter

- Editable: [NPC_Converter.aseprite](Production/Sources/NPC_Converter.aseprite)
- Export: [NPC_Converter.png](Production/Exports/NPC_Converter.png)
- Status: authorized production replacement.
- Renderer: `NPC_Converter/VisualRoot/NPCSprite` / fileID `5712349137771634810`.
- Old reference: GUID `3ab79bbbd2da53a44a8c3d21de0cd02b`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 64}`.
- Native canvas: `[44.8, 44.8]`; solid bounds size: `[43.4, 36.4]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/NPC_Converter.png`.
- One persistent body for WaitingForRescue, RescueCombat, Available, Exhausted and RewardPending. PromptAnchor, InteractionEffect, PLAT, thrusters and rescue/portal visuals remain separate. No baked availability markers.

## NPC_BlackMarket

- Editable: [NPC_BlackMarket.aseprite](Production/Sources/NPC_BlackMarket.aseprite)
- Export: [NPC_BlackMarket.png](Production/Exports/NPC_BlackMarket.png)
- Status: authorized production replacement.
- Renderer: `NPC_BlackMarket/VisualRoot/NPCSprite` / fileID `8748073421724885479`.
- Old reference: GUID `f3cc6b6c39a9b644e955910f047f0115`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 64}`.
- Native canvas: `[44.8, 44.8]`; solid bounds size: `[32.199999999999996, 42.0]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/NPC_BlackMarket.png`.
- One persistent body for WaitingForRescue, RescueCombat, Available, Exhausted and RewardPending. PromptAnchor, InteractionEffect, PLAT, thrusters and rescue/portal visuals remain separate. No baked availability markers.

## NPC_RescueContact

- Editable: [NPC_RescueContact.aseprite](Production/Sources/NPC_RescueContact.aseprite)
- Export: [NPC_RescueContact.png](Production/Exports/NPC_RescueContact.png)
- Status: authorized production replacement.
- Renderer: `NPC_RescueContact/VisualRoot/NPCSprite` / fileID `5696127480302722188`.
- Old reference: GUID `87837b05f68a22e48b2149fcf3b3f953`, sprite fileID `21300000`, rect `{'x': 0, 'y': 0, 'width': 64, 'height': 64}`.
- Native canvas: `[44.8, 44.8]`; solid bounds size: `[25.9, 42.0]` pixels.
- Proposed later import destination: `Assets/Art/ApprovedIntegration/PlayerWorldArt/NPC_RescueContact.png`.
- One persistent body for WaitingForRescue, RescueCombat, Available, Exhausted and RewardPending. PromptAnchor, InteractionEffect, PLAT, thrusters and rescue/portal visuals remain separate. No baked availability markers.

## Player_Square_Conservative

- Editable: [Player_Square_Conservative.aseprite](Concepts/Sources/Player_Square_Conservative.aseprite)
- Export: [Player_Square_Conservative.png](Concepts/Exports/Player_Square_Conservative.png)
- Status: unapproved comparison concept.
- Unapproved comparison only; unchanged full square alpha mask. Compare at 7.2px Expedition and 12px Tutorial, not at 16px assumed native size. Weapon tint and effects remain runtime owned.

## Player_Square_Alternative

- Editable: [Player_Square_Alternative.aseprite](Concepts/Sources/Player_Square_Alternative.aseprite)
- Export: [Player_Square_Alternative.png](Concepts/Exports/Player_Square_Alternative.png)
- Status: unapproved comparison concept.
- Unapproved comparison only; unchanged full square alpha mask. Compare at 7.2px Expedition and 12px Tutorial, not at 16px assumed native size. Weapon tint and effects remain runtime owned.

## Curse_Fragment_Mask

- Editable: [Curse_Fragment_Mask.aseprite](Concepts/Sources/Curse_Fragment_Mask.aseprite)
- Export: [Curse_Fragment_Mask.png](Concepts/Exports/Curse_Fragment_Mask.png)
- Status: unapproved comparison concept.
- Unapproved static mask for existing five procedural particles. White mask avoids double-purple tint. 1px and 2px footprints remain square; notch appears only at 3px. Material/texture sampling decision required. No animation tags or new timing.
