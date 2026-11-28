# Diorama VFX (7 standalone prefabs)

Each prefab holds one `DioramaVfxEmitter` (Assets/Dravio/Scripts) with a `presetId`.
On Awake it builds its own ParticleSystem, a 64x64 procedural sprite and a URP
`Particles/Unlit` material (fallback `Sprites/Default`). No texture, material or
mesh assets, so any prefab can be dropped into the diorama on its own.
Presets live in `DioramaVfxPresets.cs`. The whole set is capped at 640 particles
(all seven together use 454).

| Prefab | Effect | Suggested landmark | Anchor |
|---|---|---|---|
| VFX_WaterfallFoam | Waterfall foam spray | LM_CoralSanctuary (waterfall foot) | AquaticAbyss |
| VFX_CherryPetals | Falling cherry petals | LM_CherryBlossom, +8 m | Meadow |
| VFX_CrystalAbyssDust | Glowing crystal-abyss motes (additive) | LM_CrystalShrine | AquaticAbyss |
| VFX_AstralStarSwirl | Orbiting star swirl (additive) | LM_AstralPortal, +5.5 m | SkyAstral |
| VFX_LotusPondRipples | Flat expanding ripples | LM_LotusPond water surface | Meadow |
| VFX_GoldenButterflies | 6 golden butterflies flying a figure 8 | LM_SunArchway | Meadow |
| VFX_SkyWindRibbons | Soft sky wind streaks | LM_TwinSkyIslands | SkyAstral |

`scale` on the component scales shape, size and speed together.
The particle system is built at runtime, so it shows in Play mode, not in prefab
edit mode. Not verified in the Unity Editor yet (no Editor in the build sandbox):
please check the look in Play mode and that the URP particle shader is included in
the build (Graphics settings > Always Included, or reference it from a material).
