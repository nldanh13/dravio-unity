# Dravio — Unity Edition

Cozy Ancient Fantasy dragon sanctuary simulation. Unity 6000.6.10f1, Universal Render Pipeline. The original TypeScript project remains the migration reference: https://github.com/nldanh13/dravio.

## Quick start (current game)

1. Open the project in Unity 6000.6.10f1 and wait until the Console has no red errors.
2. **Dravio > Open Game**. The first time, it builds `Assets/Dravio/Scenes/OriginDioramaGameplay.unity`: the playable game (session, save, HUD, dragons, food, eggs) inside the 3D diorama world. After that it just opens the scene. Press Play.
3. **Dravio > Open 3D World** opens the diorama alone, as a scenery preview with no gameplay.
4. The old 2D game remains available at **Dravio > Công cụ > Legacy Previews > Open 2D Game (old)**. **Dravio > Công cụ > Advanced > Rebuild 3D Game Scene** rebuilds the 3D game and keeps the previous file as a backup.

In the 3D game, realm buttons (map, Management page) move the camera; clouds cover realms that are still locked. The Android APK menu still packages the 2D scene.

## World art and development

- [World preview and authoring menus](Assets/Dravio/Environment/WorldDiorama/README.md)
- [Visual and world specification](Docs/DRAVIO_VISUAL_AND_WORLD_SPEC.md)
- [Player journey](Docs/U6.1_PLAYER_JOURNEY.md)
- [Character asset pipeline](Assets/Dravio/Character/README.md)
- [Game rules](Assets/Dravio/Domain/README.md) and [save system](Assets/Dravio/Persistence/README.md)

Commit Unity assets with their .meta files, Packages and ProjectSettings. Keep Library, Temp, Logs, UserSettings, local builds and secrets out of Git. Only include third-party assets with redistribution rights.

[Historical U0–U4 setup and migration notes](https://github.com/nldanh13/dravio-unity/blob/c66d27f5e9609dd1da9bdca1201fbdcb708139ee/README.md#run-the-u0-prototype)
