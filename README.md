# Dravio — Unity Edition

Cozy Ancient Fantasy dragon sanctuary simulation. Unity 6000.6.10f1, Universal Render Pipeline. Unity is the sole game client. The historical TypeScript repository is retained only for backend contract and migration reference, not for gameplay or deployment: https://github.com/nldanh13/dravio.

## Quick start (current game)

1. Open the project in Unity 6000.6.10f1 and wait until the Console has no red errors.
2. **Dravio > Open Game**. The first time, it builds `Assets/Dravio/Scenes/OriginDioramaGameplay.unity`: the playable game (session, save, HUD, dragons, food, eggs) inside the 3D diorama world. After that it just opens the scene. Press Play.
3. **Dravio > Open 3D World** opens the diorama alone, as a scenery preview with no gameplay.
4. The old 2D game remains available at **Dravio > Công cụ > Legacy Previews > Open 2D Game (old)**. **Dravio > Công cụ > Advanced > Rebuild 3D Game Scene** rebuilds the 3D game and keeps the previous file as a backup.

In the 3D game, realm buttons (map, Management page) move the camera; clouds cover realms that are still locked.
5. **Player builds:** **Dravio > Công cụ > Release > Build 3D Game (Android APK / Windows)** builds the 3D game scene if this machine has not yet, rebuilds the audio bank and packages the 3D game as scene 0 (batch mode: `-executeMethod Dravio.EditorTools.DravioReleaseBuilder.BuildFromCommandLine -dravioTarget Android -dravioOut Builds/Dravio.apk`). Open Game also puts the 3D game first in the build list. The old 2D alpha APK menu is labelled "(2D cũ)".

## World art and development

- [World preview and authoring menus](Assets/Dravio/Environment/WorldDiorama/README.md)
- [Visual and world specification](Docs/DRAVIO_VISUAL_AND_WORLD_SPEC.md)
- [Player journey](Docs/U6.1_PLAYER_JOURNEY.md)
- [Character asset pipeline](Assets/Dravio/Character/README.md)
- [Game rules](Assets/Dravio/Domain/README.md) and [save system](Assets/Dravio/Persistence/README.md)

Commit Unity assets with their .meta files, Packages and ProjectSettings. Keep Library, Temp, Logs, UserSettings, local builds and secrets out of Git. Only include third-party assets with redistribution rights.

[Historical U0–U4 setup and migration notes](https://github.com/nldanh13/dravio-unity/blob/c66d27f5e9609dd1da9bdca1201fbdcb708139ee/README.md#run-the-u0-prototype)

## Online integration (UO1)
See [Unity Online — Seoul](Docs/UO1_UNITY_ONLINE.md). The separate Unity Editor connection probe does not replace or mutate the existing 3D game/local saves. No web client required.

[Native Unity Online Alpha scene and development builds](Docs/UO2_UO5_ONLINE_PILOT.md) — use Dravio > Online > Open Online Alpha; no web client.

## UO6 — Online entry flow
Use **Dravio > Online > Cấu hình kết nối (một lần)** on the build machine, then **Open Online Alpha**. Players see splash, connection check, login, S01 selection, play-session authorization, loading, then the 3D world. No API-key field in the game. See [UO6](Docs/UO6_NATIVE_ENTRY.md).

## UO7A — One authored world
**Dravio > Open Game** now opens the native Online game derived from the current Open Game 3D scene. Local development remains under Legacy Previews; see [UO7A](Docs/UO7A_UNIFIED_OPEN_GAME.md) for scope and remaining server parity.
