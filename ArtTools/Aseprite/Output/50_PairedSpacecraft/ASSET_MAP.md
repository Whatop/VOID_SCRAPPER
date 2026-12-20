# Exact asset and identity mapping

All paths in the following tables are package-relative except existing production references. Additive imports only; no production binding was changed.

## Body pairs

| Pair ID | Existing production sprite | Smooth source / export | Pixel source / export |
|---|---|---|---|
| `craft.MachineGun` | `Assets/Space Kit/Player/MuchineGun.png` GUID `2da69cc1c7dfd1642ae26cc7f68a2c85`, fileID `-1300307241`, rect `[0, 0, 32, 32]` | [Sources/MachineGun_Smooth.aseprite](Sources/MachineGun_Smooth.aseprite) / [Exports/MachineGun_Smooth.png](Exports/MachineGun_Smooth.png) | [Sources/MachineGun_Pixel.aseprite](Sources/MachineGun_Pixel.aseprite) / [Exports/MachineGun_Pixel.png](Exports/MachineGun_Pixel.png) |
| `craft.Shotgun` | `Assets/Space Kit/Player/Shotgun.png` GUID `d6e89a8e98ada984186b925f7de7f222`, fileID `559467322`, rect `[0, 0, 32, 32]` | [Sources/Shotgun_Smooth.aseprite](Sources/Shotgun_Smooth.aseprite) / [Exports/Shotgun_Smooth.png](Exports/Shotgun_Smooth.png) | [Sources/Shotgun_Pixel.aseprite](Sources/Shotgun_Pixel.aseprite) / [Exports/Shotgun_Pixel.png](Exports/Shotgun_Pixel.png) |
| `craft.Sniper` | `Assets/Space Kit/Player/Sniper.png` GUID `0a01a15354de8284084df96f5005102f`, fileID `1093536261`, rect `[0, 0, 32, 32]` | [Sources/Sniper_Smooth.aseprite](Sources/Sniper_Smooth.aseprite) / [Exports/Sniper_Smooth.png](Exports/Sniper_Smooth.png) | [Sources/Sniper_Pixel.aseprite](Sources/Sniper_Pixel.aseprite) / [Exports/Sniper_Pixel.png](Exports/Sniper_Pixel.png) |
| `craft.EnemyBasic` | `Assets/Art/ApprovedIntegration/World/Enemy_Basic.png` GUID `b547449570c4fc047b26e72fbe0a305a`, fileID `21300000`, rect `[0, 0, 64, 64]` | [Sources/EnemyBasic_Smooth.aseprite](Sources/EnemyBasic_Smooth.aseprite) / [Exports/EnemyBasic_Smooth.png](Exports/EnemyBasic_Smooth.png) | [Sources/EnemyBasic_Pixel.aseprite](Sources/EnemyBasic_Pixel.aseprite) / [Exports/EnemyBasic_Pixel.png](Exports/EnemyBasic_Pixel.png) |

## Existing identity fallbacks to preserve

Rows are saved ship IDs; columns are current weapon selections. These are verified current fallback results, not newly proposed weapon or ship rules. The explicit normal MG override takes precedence.

| Saved ship ID | MachineGun | Shotgun | Sniper |
|---|---|---|---|
| `muchingun_ship` | `craft.MachineGun` | `craft.MachineGun` | `craft.MachineGun` |
| `shotgun_ship` | `craft.MachineGun` | `craft.Shotgun` | `craft.Shotgun` |
| `sniper_ship` | `craft.MachineGun` | `craft.Sniper` | `craft.Sniper` |

`basic_enemy` definition maps to `craft.EnemyBasic`. Two Tutorial references share Enemy_Basic prefab GUID `a69d9f77d4313b244b3a17fd1c67de4c`; body SpriteRenderer fileID `743191785346090253`. The new body sources replace presentation only. Preserve original GUIDs as identity references and import the new exports additively.

## Four-slot death fragments

Each source retains the full untrimmed body canvas with one quarter painted. Keep the exact custom pivots and PPU below. Do not use Center pivot or the body PPU for these fragments.

| Pair / style | Editable source | Transparent export | PPU | Unity pivot | Existing Tutorial SpriteRenderer |
|---|---|---|---:|---|---|
| `death.MachineGun.UpperLeft` / Smooth | [Sources/MachineGun_Smooth_Death_UpperLeft.aseprite](Sources/MachineGun_Smooth_Death_UpperLeft.aseprite) | [Exports/MachineGun_Smooth_Death_UpperLeft.png](Exports/MachineGun_Smooth_Death_UpperLeft.png) | 409.6 | [0.3, 0.7] | `1345951879` |
| `death.MachineGun.UpperRight` / Smooth | [Sources/MachineGun_Smooth_Death_UpperRight.aseprite](Sources/MachineGun_Smooth_Death_UpperRight.aseprite) | [Exports/MachineGun_Smooth_Death_UpperRight.png](Exports/MachineGun_Smooth_Death_UpperRight.png) | 409.6 | [0.7, 0.7] | `53565300` |
| `death.MachineGun.LowerLeft` / Smooth | [Sources/MachineGun_Smooth_Death_LowerLeft.aseprite](Sources/MachineGun_Smooth_Death_LowerLeft.aseprite) | [Exports/MachineGun_Smooth_Death_LowerLeft.png](Exports/MachineGun_Smooth_Death_LowerLeft.png) | 409.6 | [0.3, 0.3] | `905215247` |
| `death.MachineGun.LowerRight` / Smooth | [Sources/MachineGun_Smooth_Death_LowerRight.aseprite](Sources/MachineGun_Smooth_Death_LowerRight.aseprite) | [Exports/MachineGun_Smooth_Death_LowerRight.png](Exports/MachineGun_Smooth_Death_LowerRight.png) | 409.6 | [0.7, 0.3] | `1277484240` |
| `death.MachineGun.UpperLeft` / Pixel | [Sources/MachineGun_Pixel_Death_UpperLeft.aseprite](Sources/MachineGun_Pixel_Death_UpperLeft.aseprite) | [Exports/MachineGun_Pixel_Death_UpperLeft.png](Exports/MachineGun_Pixel_Death_UpperLeft.png) | 25.6 | [0.3, 0.7] | `1345951879` |
| `death.MachineGun.UpperRight` / Pixel | [Sources/MachineGun_Pixel_Death_UpperRight.aseprite](Sources/MachineGun_Pixel_Death_UpperRight.aseprite) | [Exports/MachineGun_Pixel_Death_UpperRight.png](Exports/MachineGun_Pixel_Death_UpperRight.png) | 25.6 | [0.7, 0.7] | `53565300` |
| `death.MachineGun.LowerLeft` / Pixel | [Sources/MachineGun_Pixel_Death_LowerLeft.aseprite](Sources/MachineGun_Pixel_Death_LowerLeft.aseprite) | [Exports/MachineGun_Pixel_Death_LowerLeft.png](Exports/MachineGun_Pixel_Death_LowerLeft.png) | 25.6 | [0.3, 0.3] | `905215247` |
| `death.MachineGun.LowerRight` / Pixel | [Sources/MachineGun_Pixel_Death_LowerRight.aseprite](Sources/MachineGun_Pixel_Death_LowerRight.aseprite) | [Exports/MachineGun_Pixel_Death_LowerRight.png](Exports/MachineGun_Pixel_Death_LowerRight.png) | 25.6 | [0.7, 0.3] | `1277484240` |
| `death.Shotgun.UpperLeft` / Smooth | [Sources/Shotgun_Smooth_Death_UpperLeft.aseprite](Sources/Shotgun_Smooth_Death_UpperLeft.aseprite) | [Exports/Shotgun_Smooth_Death_UpperLeft.png](Exports/Shotgun_Smooth_Death_UpperLeft.png) | 409.6 | [0.3, 0.7] | `1345951879` |
| `death.Shotgun.UpperRight` / Smooth | [Sources/Shotgun_Smooth_Death_UpperRight.aseprite](Sources/Shotgun_Smooth_Death_UpperRight.aseprite) | [Exports/Shotgun_Smooth_Death_UpperRight.png](Exports/Shotgun_Smooth_Death_UpperRight.png) | 409.6 | [0.7, 0.7] | `53565300` |
| `death.Shotgun.LowerLeft` / Smooth | [Sources/Shotgun_Smooth_Death_LowerLeft.aseprite](Sources/Shotgun_Smooth_Death_LowerLeft.aseprite) | [Exports/Shotgun_Smooth_Death_LowerLeft.png](Exports/Shotgun_Smooth_Death_LowerLeft.png) | 409.6 | [0.3, 0.3] | `905215247` |
| `death.Shotgun.LowerRight` / Smooth | [Sources/Shotgun_Smooth_Death_LowerRight.aseprite](Sources/Shotgun_Smooth_Death_LowerRight.aseprite) | [Exports/Shotgun_Smooth_Death_LowerRight.png](Exports/Shotgun_Smooth_Death_LowerRight.png) | 409.6 | [0.7, 0.3] | `1277484240` |
| `death.Shotgun.UpperLeft` / Pixel | [Sources/Shotgun_Pixel_Death_UpperLeft.aseprite](Sources/Shotgun_Pixel_Death_UpperLeft.aseprite) | [Exports/Shotgun_Pixel_Death_UpperLeft.png](Exports/Shotgun_Pixel_Death_UpperLeft.png) | 25.6 | [0.3, 0.7] | `1345951879` |
| `death.Shotgun.UpperRight` / Pixel | [Sources/Shotgun_Pixel_Death_UpperRight.aseprite](Sources/Shotgun_Pixel_Death_UpperRight.aseprite) | [Exports/Shotgun_Pixel_Death_UpperRight.png](Exports/Shotgun_Pixel_Death_UpperRight.png) | 25.6 | [0.7, 0.7] | `53565300` |
| `death.Shotgun.LowerLeft` / Pixel | [Sources/Shotgun_Pixel_Death_LowerLeft.aseprite](Sources/Shotgun_Pixel_Death_LowerLeft.aseprite) | [Exports/Shotgun_Pixel_Death_LowerLeft.png](Exports/Shotgun_Pixel_Death_LowerLeft.png) | 25.6 | [0.3, 0.3] | `905215247` |
| `death.Shotgun.LowerRight` / Pixel | [Sources/Shotgun_Pixel_Death_LowerRight.aseprite](Sources/Shotgun_Pixel_Death_LowerRight.aseprite) | [Exports/Shotgun_Pixel_Death_LowerRight.png](Exports/Shotgun_Pixel_Death_LowerRight.png) | 25.6 | [0.7, 0.3] | `1277484240` |
| `death.Sniper.UpperLeft` / Smooth | [Sources/Sniper_Smooth_Death_UpperLeft.aseprite](Sources/Sniper_Smooth_Death_UpperLeft.aseprite) | [Exports/Sniper_Smooth_Death_UpperLeft.png](Exports/Sniper_Smooth_Death_UpperLeft.png) | 409.6 | [0.3, 0.7] | `1345951879` |
| `death.Sniper.UpperRight` / Smooth | [Sources/Sniper_Smooth_Death_UpperRight.aseprite](Sources/Sniper_Smooth_Death_UpperRight.aseprite) | [Exports/Sniper_Smooth_Death_UpperRight.png](Exports/Sniper_Smooth_Death_UpperRight.png) | 409.6 | [0.7, 0.7] | `53565300` |
| `death.Sniper.LowerLeft` / Smooth | [Sources/Sniper_Smooth_Death_LowerLeft.aseprite](Sources/Sniper_Smooth_Death_LowerLeft.aseprite) | [Exports/Sniper_Smooth_Death_LowerLeft.png](Exports/Sniper_Smooth_Death_LowerLeft.png) | 409.6 | [0.3, 0.3] | `905215247` |
| `death.Sniper.LowerRight` / Smooth | [Sources/Sniper_Smooth_Death_LowerRight.aseprite](Sources/Sniper_Smooth_Death_LowerRight.aseprite) | [Exports/Sniper_Smooth_Death_LowerRight.png](Exports/Sniper_Smooth_Death_LowerRight.png) | 409.6 | [0.7, 0.3] | `1277484240` |
| `death.Sniper.UpperLeft` / Pixel | [Sources/Sniper_Pixel_Death_UpperLeft.aseprite](Sources/Sniper_Pixel_Death_UpperLeft.aseprite) | [Exports/Sniper_Pixel_Death_UpperLeft.png](Exports/Sniper_Pixel_Death_UpperLeft.png) | 25.6 | [0.3, 0.7] | `1345951879` |
| `death.Sniper.UpperRight` / Pixel | [Sources/Sniper_Pixel_Death_UpperRight.aseprite](Sources/Sniper_Pixel_Death_UpperRight.aseprite) | [Exports/Sniper_Pixel_Death_UpperRight.png](Exports/Sniper_Pixel_Death_UpperRight.png) | 25.6 | [0.7, 0.7] | `53565300` |
| `death.Sniper.LowerLeft` / Pixel | [Sources/Sniper_Pixel_Death_LowerLeft.aseprite](Sources/Sniper_Pixel_Death_LowerLeft.aseprite) | [Exports/Sniper_Pixel_Death_LowerLeft.png](Exports/Sniper_Pixel_Death_LowerLeft.png) | 25.6 | [0.3, 0.3] | `905215247` |
| `death.Sniper.LowerRight` / Pixel | [Sources/Sniper_Pixel_Death_LowerRight.aseprite](Sources/Sniper_Pixel_Death_LowerRight.aseprite) | [Exports/Sniper_Pixel_Death_LowerRight.png](Exports/Sniper_Pixel_Death_LowerRight.png) | 25.6 | [0.7, 0.3] | `1277484240` |

Old four-part source: `Assets/Art/ApprovedIntegration/Player/DeathFragments.png`, GUID `46dd9763acd779d43aa5d44bcfd28b1c`. Old fileIDs in UL/UR/LL/LR order: `-2121484141`, `1283368532`, `1121910924`, `1410795175`. Preserve that asset. New mapping depends on resolved ship identity and actual presentation state; never globally assign one ship fragment set.

## Remaining square migration references

Preserve files but replace their role in the focused future integration: `Assets/Art/ApprovedIntegration/Player/CurseBase.png` GUID `d93ae4718d718314e8e3542d556782db`, fileID `21300000`; Tutorial `PlayerVisualStateController` fileID `354113159`, body `1059251391`; shared runtime methods described in README. Settlement, Expedition and the development blockout also serialize the square field. Keep production scene ownership and all unrelated state behavior intact.

The JSON manifest is the detailed authority for dimensions, normalized alpha bounds, PPU/filter, original crop, identity, scene scale and per-fragment placement. `anchor-collider-map.json` supplies the actual saved geometry for independent verification.
