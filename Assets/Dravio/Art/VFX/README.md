# Diorama VFX (7 standalone prefabs)

Each prefab holds one `DioramaVfxEmitter` (Assets/Dravio/Scripts) with a `presetId`.
On Awake it builds its own ParticleSystem, a 64x64 procedural sprite and a URP
`Particles/Unlit` material (fallback `Sprites/Default`). No texture, material or
mesh assets, so any prefab can be dropped into the diorama on its own.
Names and values follow DRAVIO_VISUAL_AND_WORLD_SPEC.md section 8.1 (Docs/). Presets live in
`DioramaVfxPresets.cs`. The whole set is capped at 640 particles (all seven together use 322).
Old preset ids from the first set (`crystal_dust`, `astral_swirl`, `lotus_ripples`,
`golden_butterflies`) still resolve, and the renamed prefabs keep their GUIDs.

| Prefab | Effect | Placed at | Anchor |
|---|---|---|---|
| VFX_WaterfallFoam | Soft #F2FDFF foam, 1.2 s, 18/s | LM_CoralSanctuary (waterfall foot) | AquaticAbyss |
| VFX_CherryPetals | #FFE6F2 petals in a 5 m radius, gravity 0.08, noise 0.6 | LM_CherryBlossom, +8 m | Meadow |
| VFX_AbyssSpores | Cyan #22F2FF / violet #9E7BFF motes, 4–6 s, 0.08–0.18 m | LM_CrystalShrine | AquaticAbyss |
| VFX_SkyWindRibbons | Streaks along the spline Sun Archway → Windmill → Twin Sky Islands → Astral Portal | world space (any position) | SkyAstral |
| VFX_AstralStarVortex | Violet-blue mist plus swirling stars | LM_AstralPortal, 3.5 m below | SkyAstral |
| VFX_PondRipples | Very thin white rings | LM_LotusPond water surface | Meadow |
| VFX_GoldenButterfly | 2 glowing #FFF08A butterflies (HDR 2.0) on a figure 8 | in front of SK_Dragon_AzureBaby (or the DRG_droplet hatchling) | Meadow |

`scale` on the component scales shape, size and speed together.
The particle system is built at runtime, so it shows in Play mode, not in prefab
edit mode. Not verified in the Unity Editor yet (no Editor in the build sandbox):
please check the look in Play mode and that the URP particle shader is included in
the build (Graphics settings > Always Included, or reference it from a material).
