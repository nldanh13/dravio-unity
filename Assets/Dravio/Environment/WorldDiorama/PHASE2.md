# Diorama materials

**Dravio > Open 3D World** applies the materials when preparing the preview. For a material-only pass, open the reframed preview in Edit Mode and use **Dravio > Công cụ > Worlds > Apply Phase 2 Materials to Diorama Preview**.

- The surface shader uses slope and material settings for moss. Shared toon lighting controls the shadow tint.
- Water samples scene depth for shore foam. Waterfalls and the sky wind ribbon use scrolling UVs.
- Cloud banks use depth fade and a world-space cutout for the aquatic terraces. The dual sky limits the star field to the upper-right of the overview.
- Crystal, portal and window glow use HDR emission and the global Bloom volume.

Generated material variants live in the preview’s `Phase2Atmosphere` folder. Review color, depth intersections and bloom in Game View after changing the materials.
