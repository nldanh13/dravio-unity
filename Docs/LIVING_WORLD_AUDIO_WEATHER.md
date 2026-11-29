# Living World: adaptive audio, light weather, dragon life cues

Implements the "Dravio Audio And Living World Spec" in the presentation layer only. `Assets/Dravio/Domain` is unchanged; the layer reads Domain state and events and only ever sends the existing `PetCommand`.

## What runs

| Spec | Code | Notes |
| --- | --- | --- |
| §1.1 Mixer, 5 buses, ducking -3 dB / 1.5 s | `Scripts/Audio/DravioAudioBuses.cs`, `DravioAudioMixerBridge.cs`, Editor `Dravio > Audio > Create DravioMasterMixer` | Volumes saved per bus in PlayerPrefs (`dravio.audio.<Bus>`). Works without the mixer asset (software gain). Limiter on Master must be added by hand (Unity has no API for mixer effects). |
| §1.2 Adaptive music, 4 stems, 84 BPM, 1.8 s crossfade, 4–6 s breaths | `AdaptiveMusicMix.cs`, `AdaptiveSanctuaryMusic.cs` | Stems start together with `PlayScheduled` and never restart. Volumes follow `IslandCamera.TryLookTarget` (diorama look-at). Zone edges are 8 m soft ramps around the spec thresholds. The breath sits on bar 8 of each loop. |
| §2.1 Five 3D ambiences | `SanctuarySpatialAmbience.cs`, `DioramaAudioListener.cs` | Blend 0.85, logarithmic, 6–32 m, on `LM_LotusPond`, `LM_CoralSanctuary`, `LM_CrystalShrine`, `LM_WindmillOutpost`, `LM_CherryBlossom`. The camera is 36–64 m away, so the listener is moved to the look-at point (the camera's own listener is disabled while it runs). |
| §2.2 24 SFX, 3–4 variants, pitch 0.94–1.06, 0.08 s cooldown | `SanctuarySfxCatalog.cs`, `SanctuaryAudio.cs`, `SanctuaryAudioBank.cs` | Domain events play pet / eat / level / hatch / build / upgrade / veil / quest sounds. UI-owned sounds (plot tap, harvest, skills, buttons, page flip, locked tap) are called with `SanctuaryAudio.Fire("SFX_...")`; wiring them into each UI screen is a follow-up. |
| §3 Weather (55/20/15/10 %, 12–15 s blends, always bright) | `Scripts/LivingWorld/SanctuaryWeatherPolicy.cs`, `SanctuaryWeatherController.cs` | Sun tint and intensity, `EnvironmentWind.strength`, petal / ripple / butterfly emission, a placeholder sunshower particle system, fog tint for mist, rain and breeze beds. Lighting option Fixed Day / Soft Dusk (`dravio.lighting.mode`). Debug: Shift+W cycles, Shift+M forces CloudMist. |
| §3 CloudMist care | `MistCarePrompts` | An open Domain hazard always shows mist. Dragons with an open Domain health case get "Cần chăm sóc" (tap focuses the dragon for the existing care flow). Otherwise 1–2 dragons get "Cần sưởi ấm"; tapping sends `PetCommand` (Bond by Domain rules). Mist clears to SunnyMeadow when all prompts are done. |
| §4 Seven dragon states | `DragonLifeStates.cs`, `DragonLifeCues.cs` | Movement stays with the Domain behaviour engine. Cues added: head look at camera under 34 m, naps near the nest / cherry tree (the existing cosmetic doze, now woken by a touch), Zzz / hearts / notes / level-up labels, greet pairs under 3.5 m with `SFX_Dragon_Greet`, species prop sounds. |
| §5 Import settings, 16 voices | `Editor/LivingWorldAudioBuilder.cs`, `ProjectSettings/AudioManager.asset` | Music/Ambience/Weather: Streaming + Vorbis 70 %. SFX: Decompress On Load + ADPCM. Real voices 32 → 16. |

Everything is added at runtime by `LivingWorldBootstrap` to any scene that has a `DravioSessionHost`, so no scene file changed. Turn it off with PlayerPref `dravio.livingworld.off = 1`.

## Set up in Unity (once)

1. Let Unity import `Assets/Dravio/Audio/LivingWorld` (it applies the import rules).
2. **Dravio > Audio > Create DravioMasterMixer**. If it logs an error (Unity internals changed), follow the manual steps in the message.
3. Add a Limiter-style effect with a -1 dB ceiling on Master by hand.
4. **Dravio > Audio > Build Living World Audio Bank** (creates `Resources/Dravio/SanctuaryAudioBank.asset`; logs anything missing).
5. Play the diorama scene and run the acceptance checks below. Commit the mixer, bank and generated `.meta` files.

## Audio sources (music still needs a composer)

The three quest-claim variations and the player level-up cue use a mono edit of MatthewWong’s [Ding recording](https://freesound.org/people/MatthewWong/sounds/361564/), with separate pitch, timing and release envelopes. [Upstream credit and CC0 license declaration](https://github.com/godotengine/godot-demo-projects/blob/281a99f02178db944bcddef39aa694e3bfbe354a/audio/audio_effects/README.md#sound-effects).

All 51 other SFX, the 5 ambience loops and the 2 weather beds are now edits of recorded CC0 sounds from OpenGameArt (every pack below was checked to carry only the CC0 1.0 license). Each file was converted to mono 22.05 kHz 16-bit, trimmed to its onset, kept under 2 s (SFX) with a short fade, matched to the RMS level of the procedural clip it replaces (so the mix balance stays) and limited to −1 dBFS. Ambience and weather are 16 s loops with a 1 s equal-power crossfade from tail to head (seamless). Credit is not required by CC0; it is kept here as a courtesy.

| Clip | Source file (pitch shift) | Author · pack |
|---|---|---|
| `AMB_AquaticCascades` | `loop_water_01.ogg` | rubberduck · [40-cc0-water-splash-slime-sfx](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) |
| `AMB_CherryLeaves` | `park_ambience_birds.wav` | Thimras · [park-ambiences](https://opengameart.org/content/park-ambiences) |
| `AMB_CrystalHum` | `ambient_01.ogg` (−5 st) + `item_gem_01..04.ogg` (−5…−9 st) with soft echoes | rubberduck · [30-cc0-sfx-loops](https://opengameart.org/content/30-cc0-sfx-loops), [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `AMB_LotusWaterfall` | `park_ambience_river.wav` | Thimras · [park-ambiences](https://opengameart.org/content/park-ambiences) |
| `AMB_Weather_PetalBreeze` | `park_ambience_wind.wav` | Thimras · [park-ambiences](https://opengameart.org/content/park-ambiences) |
| `AMB_Weather_Sunshower` | `amb_rain_loop_1.wav` | Kresiek The Furry · [amb-rain-loop-1](https://opengameart.org/content/amb-rain-loop-1) |
| `AMB_WindmillCreak` | `park_ambience_wind.wav` + `creak1/2/3.ogg` (−5 st) every 3–4 s | Thimras · [park-ambiences](https://opengameart.org/content/park-ambiences), Kenney · [50-rpg-sound-effects](https://opengameart.org/content/50-rpg-sound-effects) |
| `SFX_Dragon_Eat_A` | `eat_01.ogg` | rubberduck · [80-cc0-creature-sfx](https://opengameart.org/content/80-cc0-creature-sfx) |
| `SFX_Dragon_Eat_B` | `eat_02.ogg` | rubberduck · [80-cc0-creature-sfx](https://opengameart.org/content/80-cc0-creature-sfx) |
| `SFX_Dragon_Eat_C` | `eat_03.ogg` | rubberduck · [80-cc0-creature-sfx](https://opengameart.org/content/80-cc0-creature-sfx) |
| `SFX_Dragon_Eat_D` | `eat_04.ogg` | rubberduck · [80-cc0-creature-sfx](https://opengameart.org/content/80-cc0-creature-sfx) |
| `SFX_Dragon_EmberPuff_A` | `spell_fire_01.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Dragon_EmberPuff_B` | `spell_fire_02.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Dragon_EmberPuff_C` | `spell_fire_03.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Dragon_Greet_A` | `cute_01.ogg` | rubberduck · [80-cc0-creature-sfx](https://opengameart.org/content/80-cc0-creature-sfx) |
| `SFX_Dragon_Greet_B` | `cute_02.ogg` | rubberduck · [80-cc0-creature-sfx](https://opengameart.org/content/80-cc0-creature-sfx) |
| `SFX_Dragon_Greet_C` | `cute_03.ogg` | rubberduck · [80-cc0-creature-sfx](https://opengameart.org/content/80-cc0-creature-sfx) |
| `SFX_Dragon_LevelUp` | `Rise03.aif` | wobbleboxx · [level-up-power-up-coin-get-13-sounds](https://opengameart.org/content/level-up-power-up-coin-get-13-sounds) |
| `SFX_Dragon_PetPurr_A` | `cat_purractive_loop.wav` (-3 st) | Kerzoven · [cat-purr-meow](https://opengameart.org/content/cat-purr-meow) |
| `SFX_Dragon_PetPurr_B` | `cat_purractive_loop.wav` (-3 st) | Kerzoven · [cat-purr-meow](https://opengameart.org/content/cat-purr-meow) |
| `SFX_Dragon_PetPurr_C` | `cat_mewpurr.wav` (-3 st) | Kerzoven · [cat-purr-meow](https://opengameart.org/content/cat-purr-meow) |
| `SFX_Dragon_PetPurr_D` | `cat_mewpurr2.wav` (-3 st) | Kerzoven · [cat-purr-meow](https://opengameart.org/content/cat-purr-meow) |
| `SFX_Dragon_Splash_A` | `splash_01.ogg` | rubberduck · [40-cc0-water-splash-slime-sfx](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) |
| `SFX_Dragon_Splash_B` | `splash_02.ogg` | rubberduck · [40-cc0-water-splash-slime-sfx](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) |
| `SFX_Dragon_Splash_C` | `splash_03.ogg` | rubberduck · [40-cc0-water-splash-slime-sfx](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) |
| `SFX_Egg_Hatch` | `wood_cracking_01/02/03.ogg` (+4 st) + `cute_04.ogg` (+2 st), layered | rubberduck · [100-cc0-metal-and-wood-sfx](https://opengameart.org/content/100-cc0-metal-and-wood-sfx), [80-cc0-creature-sfx](https://opengameart.org/content/80-cc0-creature-sfx) |
| `SFX_Egg_Wiggle_A` | `item_wood_01.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Egg_Wiggle_B` | `item_wood_02.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Egg_Wiggle_C` | `item_wood_03.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Habitat_Build` | `wood_hammer_01.ogg` | rubberduck · [100-cc0-metal-and-wood-sfx](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) |
| `SFX_Habitat_Upgrade` | `confirmation_002.ogg` | Kenney · [interface-sounds](https://opengameart.org/content/interface-sounds) |
| `SFX_Harvest_Pop_A` | `pop1.wav` | EZduzziteh · [pop-sounds-0](https://opengameart.org/content/pop-sounds-0) |
| `SFX_Harvest_Pop_B` | `pop2.wav` | EZduzziteh · [pop-sounds-0](https://opengameart.org/content/pop-sounds-0) |
| `SFX_Harvest_Pop_C` | `pop3.wav` | EZduzziteh · [pop-sounds-0](https://opengameart.org/content/pop-sounds-0) |
| `SFX_Harvest_Pop_D` | `pop4.wav` | EZduzziteh · [pop-sounds-0](https://opengameart.org/content/pop-sounds-0) |
| `SFX_Plot_Select_A` | `select_001.ogg` | Kenney · [interface-sounds](https://opengameart.org/content/interface-sounds) |
| `SFX_Plot_Select_B` | `select_002.ogg` | Kenney · [interface-sounds](https://opengameart.org/content/interface-sounds) |
| `SFX_Plot_Select_C` | `select_003.ogg` | Kenney · [interface-sounds](https://opengameart.org/content/interface-sounds) |
| `SFX_Skill_Astral` | `Cure5.wav` | Someoneman · [cure-magic](https://opengameart.org/content/cure-magic) |
| `SFX_Skill_Basic_A` | `sfx100v2_air_02.ogg` | rubberduck · [100-cc0-sfx-2](https://opengameart.org/content/100-cc0-sfx-2) |
| `SFX_Skill_Basic_B` | `sfx100v2_air_03.ogg` | rubberduck · [100-cc0-sfx-2](https://opengameart.org/content/100-cc0-sfx-2) |
| `SFX_Skill_Basic_C` | `spell_01.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Skill_Basic_D` | `spell_02.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Skill_Heal` | `Cure1.wav` | Someoneman · [cure-magic](https://opengameart.org/content/cure-magic) |
| `SFX_Skill_Shield` | `item_gem_02.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_SunGate_Awaken` | `gong_01.ogg` | rubberduck · [100-cc0-sfx](https://opengameart.org/content/100-cc0-sfx) |
| `SFX_UI_LockedTap_A` | `lock_01.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_UI_LockedTap_B` | `lock_02.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_UI_LockedTap_C` | `lock_03.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_UI_ModalOpen` | `bookOpen.ogg` | Kenney · [50-rpg-sound-effects](https://opengameart.org/content/50-rpg-sound-effects) |
| `SFX_UI_PageFlip_A` | `bookFlip1.ogg` | Kenney · [50-rpg-sound-effects](https://opengameart.org/content/50-rpg-sound-effects) |
| `SFX_UI_PageFlip_B` | `bookFlip2.ogg` | Kenney · [50-rpg-sound-effects](https://opengameart.org/content/50-rpg-sound-effects) |
| `SFX_UI_PageFlip_C` | `bookFlip3.ogg` | Kenney · [50-rpg-sound-effects](https://opengameart.org/content/50-rpg-sound-effects) |
| `SFX_UI_WoodClick_A` | `wooden_01.ogg` | rubberduck · [100-cc0-sfx](https://opengameart.org/content/100-cc0-sfx) |
| `SFX_UI_WoodClick_B` | `wooden_02.ogg` | rubberduck · [100-cc0-sfx](https://opengameart.org/content/100-cc0-sfx) |
| `SFX_UI_WoodClick_C` | `wooden_03.ogg` | rubberduck · [100-cc0-sfx](https://opengameart.org/content/100-cc0-sfx) |
| `SFX_UI_WoodClick_D` | `wood_01.ogg` | rubberduck · [80-cc0-rpg-sfx](https://opengameart.org/content/80-cc0-rpg-sfx) |
| `SFX_Veil_Dissolve` | `sfx100v2_air_01.ogg` | rubberduck · [100-cc0-sfx-2](https://opengameart.org/content/100-cc0-sfx-2) |

**One-track music:** drop a single track (ideally 1:45–2:15, ending in a gentle fade; see `Docs/DRAVIO_AI_AUDIO_PROMPTS.md` 1A) at `Music/Music_Main.wav` and rebuild the bank; `AdaptiveSanctuaryMusic` then plays only that track at a steady level (2 s fade-in, no zone crossfade), rests 3 s after each play-through and starts again, and ignores the stems. Without it, the 4 stems below are used. Only the 4 music stems are still procedural and listed in `PLACEHOLDERS.txt` (they need a composer, see below). Regenerating into this directory preserves existing WAVs removed from the list.

- **Composer**: 4 stems, 84 BPM, 8 bars (or a multiple), G major / E minor pentatonic, same length, sample-accurate loop, rest on bar 8. Meadow (ocarina, acoustic guitar, harp), Aquatic (crystal bells, marimba, underwater pad), Sky (celesta, harp, small wind chimes), Ruined (warm cello, ancient wind, calm not scary). Mastered so the full mix sits near -14 LUFS with -1 dBTP peaks.
- **Sound designer**: the 24 SFX in the spec table (3–4 variants for the spammable ones, under 2 s each), 5 ambience loops and 2 weather beds (sunshower on tiles, breeze through leaves).
- Replace files under the same names, delete their lines from `PLACEHOLDERS.txt`, run step 4 again.

## Not done here, on purpose

These need a Domain change (rules, saves, golden parity) and belong in a Domain thread:

- PetalBreeze -10 % expedition time and CozySunshower +10 % HARVEST. The controller only reports them (`ProposedExpeditionTimeMultiplier`, `ProposedHarvestMultiplier`).
- `ResolvedHealthEvents` for the Act 3 unlock. The Domain has no such counter; mist care is counted for the session only (`SanctuaryWeatherController.ResolvedMistCare`).
- "+5 Bond" per pet. Since U8.2 the Domain gives +5 per pet and +3 per meal (daily cap 30); the layer keeps Domain rules.
- "Act 2B" gating for CloudMist. The Domain has no acts; the proxy is "two or more zones unlocked".

Needs art or animation that does not exist yet: rainbow over the waterfall, blue mist sheet at the island edge, golden level-up pillar and spin, food fruit arc into the mouth, butterfly chase path. The cues show text labels until VFX land.

## Acceptance (spec §5)

1. Pan main island → crystal abyss → star island: covered by `LivingWorldAudioTests.PanAcrossIslandNeverSnaps`; listen in Unity.
2. Five quick harvests or feeds vary: `RapidTapsVaryAndRespectCooldown`; listen in Unity.
3. 60 s idle shows two lively behaviours: `DragonLifeCues.LivelyStatesLastMinute` (turn on `showDebugLabel`).
4. Debug CloudMist: Shift+M, care icons appear, tap, sky returns to sun: `DebugMistShowsCareThenReturnsToSun`.
5. Only presentation code changed; all dotnet suites pass. Unity compile and play-mode checks still need a local run.
