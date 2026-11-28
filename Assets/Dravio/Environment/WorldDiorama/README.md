# World Diorama — Phase 1 visual review freeze

One supported preview: **Dravio > Worlds > Create Diorama Phase 1c Silhouette Preview**.
This is a visual greybox, not the game. The three JSON input files are required
for the single builder; the two generator scripts reproduce terrain and landmark
proxy data. The older builders and Phase 1d experiments have been removed from
the PR tip (still available in Git history). No new Phase 1 subdivisions.
No coordinate edits in this consolidation. Preserve 13 anchors and 12 plots.

## Visual review (blocking)

Open Unity 6000.6.10f1 using this branch, wait for asset import and confirm
Console has no compile errors. Run the menu. In the generated isolated scene
the active camera is Overview_DIAGNOSTIC_147m, FOV34, pitch35.5/yaw-38.
Open Game View at 1920x1080 (16:9), Play or use the Game View preview, capture
the actual image and Console status, attach both to PR #124. Do not use the
reference concept, a schematic or the CPU projection as a screenshot.
If a previously generated Phase1c scene is stale, preserve it externally or
rename its preview folder manually before rerunning; builder never overwrites.
Review visual silhouette, depth separation, composition and clarity of the
three regions. Original 64m/FOV30 camera is an inactive comparison; 147m is
a diagnostic choice, not an approved gameplay zoom. Prior 1d audit
(fda1814) found support/occlusion issues; 1c's bridge and waterfalls are
unverified block proxies. These are known limitations for the review, not
permission to add more procedural phases. No Unity image or compile obtained
in this environment. **Do not merge or start Phase 2 before owner visual approval.**

## Presentation integration contract (proposed)

3D is the target world presentation. On main 6832583, RealmVista creates
a camera-facing RealmHorizons backdrop and world landmark sprites through
SanctuaryIllustration.Place. IslandHud unconditionally adds RealmVista.
SanctuaryIllustration.Track sets forceRenderingOff on original dragon renderers
for normal phenotypes; rare variants retain 3D. Merely replacing the camera
would not disable existing sprites or restore hidden renderers.

Keep current orthographic gameplay and 2D presentation unchanged until migration.
For approved 3D mode, use a single mutually exclusive presentation choice:
no RealmVista horizon/landmark sprites in 3D mode, release illustration proxies
and restore original renderer state (without overriding other visibility
policies); retain HUD, selection anchors, saves, genetics, navigation and
rare phenotype behavior. Keep RealmHorizons and StorybookActors as legacy 2D
or codex/loading/UI art, not an overlapping world layer. Audit all callers
of Place/Track before integrating. ConnectedWorldController and IslandCamera
currently require orthographic; Perspective migration needs explicit runtime
owner coordination and end-to-end tests, not a camera toggle in this PR.
No runtime change in Phase 1.

## After owner approves the screenshot

Proceed directly to Phase 2: shared DravioToonLighting.hlsl and URP Stylized
Surface, Foliage and Water, aligned to approved Hex palette, softened
lighting/normal transitions and mobile budget. Check shader import,
actual Game View and device performance before promoting materials.
No shaders added in this PR.

## CI scope

Existing Alpha QA tools and Domain & persistence tests workflow path filters
include the environment Editor/data paths so PR changes can trigger them.
They run Python QA and .NET/TypeScript tests; neither is a real Unity Editor
compile. Draft remains until owner visual review; no automatic merge.
