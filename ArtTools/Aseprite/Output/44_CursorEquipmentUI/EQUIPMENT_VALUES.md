# Current equipment values — audit, not a balance proposal

Captured from the current local saved assets. Effect rows below are serialized level increments/settings; see HANDOFF.txt for accumulation and special consumers. Manufacturing costs are Scrap Parts / Core Shards. A serialized zero recipe on legacy/reinforcement entries does not grant free manufacturing. Full raw fields, prerequisites, cooldowns and reinforcement effects are in equipment-live-inventory.json.

| ID | Catalog status | Max level | Scrap / Core | Serialized level effects |
|---|---|---:|---:|---|
| boss_sector_barrier | hidden boss | 3 | 0 / 0 | L1 SectorBarrierProtocol 1; L2 SectorBarrierProtocol 2; L3 SectorBarrierProtocol 3 |
| boss_matter_reconstructor | hidden boss | 3 | 0 / 0 | L1 CargoCapacityBonus 20; L1 MatterReconstructorProtocol 1; L2 CargoCapacityBonus 10; L2 MatterReconstructorProtocol 2; L3 CargoCapacityBonus 10; L3 MatterReconstructorProtocol 3 |
| boss_phase_afterimage | hidden boss | 3 | 0 / 0 | L1 PhaseAfterimageProtocol 1; L2 PhaseAfterimageProtocol 2; L3 PhaseAfterimageProtocol 3 |
| shared_cargo_bay | development roster | 3 | 12 / 0 | L1 CargoCapacityBonus 8; L2 CargoCapacityBonus 10; L3 CargoCapacityBonus 14 |
| shared_salvage_protocol | compatibility legacy | 3 | 20 / 0 | L1 HarvestYieldPercent 8; L2 HarvestYieldPercent 8; L3 HarvestYieldPercent 8 |
| shared_salvage_magnet | development roster | 3 | 10 / 0 | L1 PickupRangeBonus 1.2; L2 PickupRangeBonus 1.2; L3 PickupRangeBonus 1.2 |
| shared_reinforced_plating | compatibility legacy | 3 | 18 / 1 | L1 MaxHpBonus 2; L2 MaxHpBonus 2; L3 MaxHpBonus 4 |
| shared_engine_tuning | development roster | 3 | 12 / 0 | L1 MoveSpeedPercent 5; L2 MoveSpeedPercent 5; L3 MoveSpeedPercent 5 |
| shared_dash_capacitor | development roster | 3 | 30 / 0 | L1 DashCooldownReduction 0.08; L2 DashCooldownReduction 0.08; L3 DashCooldownReduction 0.08 |
| shared_vector_thruster | compatibility legacy | 3 | 0 / 0 | L1 DashDistanceBonus 0.5; L2 DashDistanceBonus 0.5; L3 DashDistanceBonus 0.5 |
| shared_repair_foam | compatibility legacy | 3 | 18 / 0 | L1 HealEfficiencyPercent 15; L2 HealEfficiencyPercent 15; L3 HealEfficiencyPercent 15 |
| shared_targeting_bus | compatibility legacy | 3 | 30 / 2 | L1 DamagePercent 5; L2 DamagePercent 6; L3 DamagePercent 8 |
| shared_accelerator_coil | compatibility legacy | 3 | 0 / 0 | L1 ProjectileSpeedPercent 8; L2 ProjectileSpeedPercent 8; L3 ProjectileSpeedPercent 8 |
| shared_range_focusing | compatibility legacy | 3 | 0 / 0 | L1 RangePercent 8; L2 RangePercent 8; L3 RangePercent 8 |
| shared_rapid_feed | compatibility legacy | 3 | 20 / 1 | L1 FireRatePercent 5; L2 FireRatePercent 6; L3 FireRatePercent 8 |
| shared_combat_gyro | compatibility legacy | 3 | 30 / 2 | L1 SpreadReductionPercent 8; L2 SpreadReductionPercent 10; L3 SpreadReductionPercent 14 |
| shared_scrap_sorter | compatibility legacy | 3 | 0 / 0 | L1 HarvestYieldPercent 5; L1 PickupRangeBonus 0.6; L2 HarvestYieldPercent 5; L2 PickupRangeBonus 0.6; L3 HarvestYieldPercent 5; L3 PickupRangeBonus 0.6 |
| shared_return_container | development roster | 3 | 44 / 0 | L1 EmergencyReturnCapacityRatioBonus 4; L2 EmergencyReturnCapacityRatioBonus 5; L3 EmergencyReturnCapacityRatioBonus 7 |
| shared_radar_amplifier | development roster | 3 | 28 / 1 | L1 RadarScanRadiusBonus 2; L2 RadarScanRadiusBonus 2; L3 RadarScanRadiusBonus 2 |
| shared_active_cooler | development roster | 3 | 46 / 1 | L1 ActiveCooldownReductionPercent 8; L2 ActiveCooldownReductionPercent 8; L3 ActiveCooldownReductionPercent 8 |
| shared_bulkhead_cargo_frame | compatibility legacy | 3 | 0 / 0 | L1 MaxHpBonus 1; L1 CargoCapacityBonus 8; L2 MaxHpBonus 1; L2 CargoCapacityBonus 8; L3 MaxHpBonus 1; L3 CargoCapacityBonus 8 |
| shared_collection_route | compatibility legacy | 3 | 0 / 0 | L1 MoveSpeedPercent 3; L1 PickupRangeBonus 0.8; L2 MoveSpeedPercent 3; L2 PickupRangeBonus 0.8; L3 MoveSpeedPercent 3; L3 PickupRangeBonus 0.8 |
| shared_cutting_ammo | development roster | 3 | 32 / 1 | L1 HarvestObjectDamagePercent 10; L1 DamagePercent 3; L2 HarvestObjectDamagePercent 10; L2 DamagePercent 3; L3 HarvestObjectDamagePercent 10; L3 DamagePercent 3 |
| shared_longshot_stabilizer | compatibility legacy | 3 | 0 / 0 | L1 RangePercent 6; L1 ProjectileSpeedPercent 6; L2 RangePercent 6; L2 ProjectileSpeedPercent 6; L3 RangePercent 6; L3 ProjectileSpeedPercent 6 |
| shared_survival_protocol | compatibility legacy | 3 | 0 / 0 | L1 MaxHpBonus 2; L1 HealEfficiencyPercent 8; L2 MaxHpBonus 2; L2 HealEfficiencyPercent 8; L3 MaxHpBonus 2; L3 HealEfficiencyPercent 8 |
| shared_lightweight_cargo | compatibility legacy | 3 | 0 / 0 | L1 CargoCapacityBonus 8; L1 MoveSpeedPercent 3; L2 CargoCapacityBonus 8; L2 MoveSpeedPercent 3; L3 CargoCapacityBonus 8; L3 MoveSpeedPercent 3 |
| shared_return_protocol | compatibility legacy | 3 | 0 / 0 | L1 EmergencyReturnCapacityRatioBonus 4; L1 DashCooldownReduction 0.04; L2 EmergencyReturnCapacityRatioBonus 4; L2 DashCooldownReduction 0.04; L3 EmergencyReturnCapacityRatioBonus 4; L3 DashCooldownReduction 0.04 |
| shared_standard_upgrade | compatibility legacy | 3 | 0 / 0 | L1 DamagePercent 4; L1 MaxHpBonus 1; L2 DamagePercent 4; L2 MaxHpBonus 1; L3 DamagePercent 4; L3 MaxHpBonus 1 |
| shared_periodic_reflector | development roster | 3 | 52 / 2 | L1 PeriodicReflectiveShield 20; L2 PeriodicReflectiveShield 17; L3 PeriodicReflectiveShield 14 |
| shared_lightweight_frame | development roster | 1 | 20 / 0 | StructuralFrameProfile deployment combination |
| shared_standard_frame | development roster | 1 | 18 / 0 | StructuralFrameProfile deployment combination |
| shared_heavy_frame | development roster | 1 | 18 / 1 | StructuralFrameProfile deployment combination |
| special_sector_stabilization | research special | 3 | 24 / 1 | L1 MaxHpBonus 1; L1 HealEfficiencyPercent 5; L1 EmergencyReturnCapacityRatioBonus 5; L2 MaxHpBonus 1; L2 HealEfficiencyPercent 5; L2 EmergencyReturnCapacityRatioBonus 5; L3 MaxHpBonus 1; L3 HealEfficiencyPercent 5; L3 EmergencyReturnCapacityRatioBonus 5 |
| special_matter_compression | research special | 3 | 32 / 2 | L1 CargoCapacityBonus 6; L1 HarvestYieldPercent 3; L1 PickupRangeBonus 0.2; L2 CargoCapacityBonus 6; L2 HarvestYieldPercent 3; L2 PickupRangeBonus 0.2; L3 CargoCapacityBonus 6; L3 HarvestYieldPercent 3; L3 PickupRangeBonus 0.2 |
| special_phase_navigation | research special | 3 | 40 / 3 | L1 RadarScanRadiusBonus 1; L1 RangePercent 5; L1 SpreadReductionPercent 3; L2 RadarScanRadiusBonus 1; L2 RangePercent 5; L2 SpreadReductionPercent 3; L3 RadarScanRadiusBonus 1; L3 RangePercent 5; L3 SpreadReductionPercent 3 |
| mg_sustained_harvest_fire | development roster | 3 | 20 / 0 | L1 FireRatePercent 8; L1 HarvestObjectDamagePercent 8; L2 FireRatePercent 8; L2 HarvestObjectDamagePercent 8; L3 FireRatePercent 8; L3 HarvestObjectDamagePercent 8 |
| mg_guidance_control | development roster | 3 | 14 / 0 | L1 HomingAngleBonus 6; L1 HomingRangeBonus 1; L2 HomingAngleBonus 8; L2 HomingRangeBonus 1.5; L3 HomingAngleBonus 10; L3 HomingRangeBonus 2 |
| mg_stable_feed | development roster | 3 | 14 / 0 | L1 SpreadReductionPercent 6; L1 FireRatePercent 4; L2 SpreadReductionPercent 8; L2 FireRatePercent 5; L3 SpreadReductionPercent 10; L3 FireRatePercent 6 |
| mg_salvage_sweep | development roster | 3 | 18 / 1 | L1 ProjectileSpeedPercent 8; L1 PickupRangeBonus 0.6; L2 ProjectileSpeedPercent 8; L2 PickupRangeBonus 0.6; L3 ProjectileSpeedPercent 8; L3 PickupRangeBonus 0.6 |
| mg_midrange_pressure | development roster | 3 | 22 / 0 | L1 RangePercent 6; L1 DamagePercent 5; L2 RangePercent 6; L2 DamagePercent 5; L3 RangePercent 6; L3 DamagePercent 5 |
| mg_terminal_guidance | development roster | 3 | 52 / 2 | L1 MachineGunTerminalGuidance 1; L2 HomingAngleBonus 6; L2 HomingRangeBonus 0.5; L3 HomingAngleBonus 10; L3 HomingRangeBonus 0.75 |
| mg_dash_missile_salvo | development roster | 3 | 50 / 2 | L1 MachineGunDashMissileSalvo 1; L2 DamagePercent 4; L3 DamagePercent 6 |
| mg_traverse_servo | development roster | 3 | 12 / 0 | L1 MoveSpeedPercent 3; L2 ProjectileSpeedPercent 8; L3 MoveSpeedPercent 4; L3 ProjectileSpeedPercent 10 |
| mg_heat_exchanger | development roster | 3 | 28 / 1 | L1 MachineGunCoolingRatePercent 20; L2 MachineGunCoolingDelayReduction 0.05; L3 MachineGunCoolingRatePercent 30; L3 MachineGunCoolingDelayReduction 0.05 |
| mg_line_penetrator | development roster | 3 | 30 / 0 | L1 PierceCountBonus 1; L2 ProjectileSpeedPercent 10; L3 ProjectileSpeedPercent 12; L3 RangePercent 5 |
| mg_target_distributor | development roster | 3 | 36 / 1 | L1 MachineGunTargetDistribution 1; L2 MachineGunTargetDistribution 1; L3 MachineGunTargetDistribution 1 |
| mg_twin_feed | development roster | 3 | 54 / 2 | L1 MachineGunTwinFeed 1; L2 MachineGunTwinFeed 1; L3 MachineGunTwinFeed 1 |
| sg_choke_barrel | development roster | 3 | 12 / 0 | L1 SpreadReductionPercent 10; L2 SpreadReductionPercent 12; L3 SpreadReductionPercent 16 |
| sg_extra_pellet | development roster | 3 | 14 / 0 | L1 ProjectileCountBonus 1; L2 SpreadReductionPercent 4; L3 SpreadReductionPercent 6 |
| sg_breaching_drive | development roster | 3 | 12 / 0 | L1 DashDistanceBonus 0.6; L1 MaxHpBonus 1; L2 DashDistanceBonus 0.6; L2 MaxHpBonus 1; L3 DashDistanceBonus 0.6; L3 MaxHpBonus 1 |
| sg_close_harvest_burst | development roster | 3 | 18 / 0 | L1 HarvestObjectDamagePercent 12; L1 DamagePercent 4; L2 HarvestObjectDamagePercent 12; L2 DamagePercent 4; L3 HarvestObjectDamagePercent 12; L3 DamagePercent 4 |
| sg_taunt_resonator | development roster | 3 | 22 / 1 | L1 RadarTauntDurationBonus 1; L1 MoveSpeedPercent 3; L2 RadarTauntDurationBonus 1; L2 MoveSpeedPercent 3; L3 RadarTauntDurationBonus 1; L3 MoveSpeedPercent 3 |
| sg_close_quarters_overpressure | development roster | 3 | 50 / 2 | L1 ShotgunCloseRangeDamagePercent 18; L2 ShotgunCloseRangeDamagePercent 18; L3 ShotgunCloseRangeDamagePercent 24 |
| sg_cycle_actuator | development roster | 3 | 18 / 0 | L1 FireRatePercent 5; L2 FireRatePercent 7; L3 FireRatePercent 10 |
| sg_pellet_penetrator | development roster | 3 | 30 / 0 | L1 PierceCountBonus 1; L2 ProjectileSpeedPercent 8; L3 ProjectileSpeedPercent 12 |
| sg_impact_ejector | development roster | 3 | 32 / 1 | L1 ShotgunImpactDisplacement 0.35; L2 ShotgunImpactDisplacement 0.2; L3 ShotgunImpactDisplacement 0.25 |
| sg_breach_compensator | development roster | 3 | 30 / 1 | L1 DashDamageReductionPercent 10; L2 DashDamageReductionPercent 5; L3 DashDamageReductionPercent 5 |
| sg_slug_coupler | development roster | 3 | 54 / 2 | L1 ShotgunSlugCoupler 1; L2 ShotgunSlugCoupler 1; L3 ShotgunSlugCoupler 1 |
| sg_breach_sequencer | development roster | 3 | 52 / 2 | L1 ShotgunBreachSequence 1; L2 ShotgunBreachSequence 1; L3 ShotgunBreachSequence 1 |
| sn_charge_accelerator | development roster | 3 | 12 / 0 | L1 ChargeTimeReductionPercent 8; L2 ChargeTimeReductionPercent 10; L3 ChargeTimeReductionPercent 14 |
| sn_piercing_amplifier | development roster | 2 | 14 / 0 | L1 PierceCountBonus 1; L2 PierceCountBonus 1; L2 RemovePierceDamageFalloff 1 |
| sn_focus_lens | development roster | 3 | 20 / 0 | L1 RadarScanRadiusBonus 2; L1 ChargeDamagePercent 8; L2 RadarScanRadiusBonus 2; L2 ChargeDamagePercent 8; L3 RadarScanRadiusBonus 2; L3 ChargeDamagePercent 8 |
| sn_high_output_core | development roster | 3 | 24 / 1 | L1 ChargeDamagePercent 12; L2 ChargeDamagePercent 15; L3 ChargeDamagePercent 18 |
| sn_stealth_scan | development roster | 3 | 28 / 0 | L1 RadarStealthDurationBonus 1; L2 RadarStealthDurationBonus 1; L3 RadarStealthDurationBonus 1 |
| sn_semi_auto_laser | development roster | 3 | 50 / 2 | L1 SniperSemiAutoMode 1; L2 FireRatePercent 6; L3 FireRatePercent 9 |
| sn_dash_echo_shot | development roster | 3 | 52 / 2 | L1 SniperDashEchoShot 1; L2 ChargeDamagePercent 5; L3 ChargeDamagePercent 8 |
| sn_ballistic_alignment | development roster | 3 | 10 / 0 | L1 ProjectileSpeedPercent 8; L2 RangePercent 8; L3 ProjectileSpeedPercent 10; L3 RangePercent 10 |
| sn_mobile_charge_coupler | development roster | 3 | 22 / 1 | L1 SniperMovingChargeBonus 10; L2 SniperMovingChargeBonus 10; L3 SniperMovingChargeBonus 20 |
| sn_charge_aperture | development roster | 3 | 30 / 1 | L1 ChargedProjectileSizePercent 15; L2 ChargedProjectileSizePercent 10; L3 ChargedProjectileSizePercent 15 |
| sn_anchor_optics | development roster | 3 | 32 / 1 | L1 ChargeSightBonusPercent 10; L2 ChargeSightBonusPercent 10; L3 ChargeSightBonusPercent 15 |
| sn_reserve_capacitor | development roster | 3 | 54 / 2 | L1 SniperReserveCapacitor 10; L2 SniperReserveCapacitor 5; L3 SniperReserveCapacitor 10 |
| pixel_curse | story Curse | 1 | not a manufacturing recipe / not a manufacturing recipe | See dedicated status consumer |
