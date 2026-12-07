# Matte Hand-Painted Pass v12

Goal: remove the "glossy plastic" feel from every model and the scenery of `OriginDioramaGameplay`
(matte, hand-painted, Ghibli-like). Water, greenhouse glass and crystal keep their look.

## What changed
| Area | Change |
|---|---|
| Materials (`Environment/Editor/MattePaintedPassV12.cs`) | Runs in `ApplyScenicV9` (every **Dravio > Open Game**) and from **Dravio > Công cụ > Art > Apply Matte Hand-Painted Pass (v12)**. URP Lit family: `_Smoothness 0`, `_Metallic 0`, `_SPECULARHIGHLIGHTS_OFF`, `_ENVIRONMENTREFLECTIONS_OFF`, metallic/gloss maps dropped. Dravio stylized shaders: `_SpecStrength 0`, `_SoftSheen 0`, `_RimStrength ≤ 0.04`, `_ShadowTint (0.72,0.70,0.90)`. Read-only imported materials (cherry GLB = glTFast PBR with a metal/rough texture, FBX sub-assets) get an editable matte copy in `Assets/Dravio/Art/MattePainted/` and are re-bound in the scene. Names containing water / glass / crystal / caustic / waterfall are skipped. |
| `DravioToonLighting.hlsl` | Shade floor `DRAVIO_MIN_AMBIENT 0.52`, shadow tint pulled 45% toward warm violet `(0.80,0.76,0.96)`, `DravioCozyLightAO` reads URP SSAO, `DravioPaintGrain` = 6.5% tri-planar world-space value noise (2 brush scales, fades with distance). |
| Stylized Surface / Foliage / Character shaders | Grain on albedo, SSAO keyword, rim tinted by albedo (no white edge). Character: grain in object space (metres) so it does not slide on moving dragons; soft highlight default 0. |
| `PC_Renderer` SSAO | Intensity 0.45, Radius 0.75, Direct Lighting Strength 0.25, source **Depth** (the custom shaders have no DepthNormals pass). Mobile renderer unchanged (no SSAO). |
| `DravioScenicVolume_v9` | Post Exposure -0.05, Saturation 4, Highlights (1.03,1.01,0.96), Shadows (0.95,0.96,1.03); contrast/bloom unchanged. The pass re-applies it. |
| `DravioStylizedWater.shader` | Alpha 0.55 at the shore → 0.92 in the deep part (`smoothstep(0,1.6 m)` of scene depth). |
| Lotus pond | All sphere-primitive rim stones (`Rim_*`, `PondPebble_*`) deleted, replaced by `SM_Foliage_EdgeClump` on the bank (marker `MattePainted_v12/LotusEdge`). |

## Before / after (approximation)
`scripts/qa/matte_v12/render_matte_compare.py` (numpy rasterizer, **not Unity captures**):
cherry from the real GLB, simplified pond.

![cherry](Images/MattePaintedV12/cherry_before_after.png)
![pond](Images/MattePaintedV12/lotus_pond_before_after.png)

## Check in Unity
Open Game, then look at the Console: `[Dravio v12] Cherry canopy: … all matte` and
`Lotus pond: removed N sphere rim stones, placed M SM_Foliage_EdgeClump`. Not compiled or run in Unity yet.
