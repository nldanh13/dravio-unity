# Dravio — notes for AI assistants

Cozy dragon-sanctuary sim. Unity 6000.6.10f1, URP, uGUI. The owner writes in Vietnamese; answer in Vietnamese.
This file is a map so you do not have to explore. **Read only what the task needs.**

## Save tokens
- Searches (`rg`, Grep, Glob) skip art, Unity YAML, golden vectors and build output via `.ignore`. Use `rg --no-ignore` only when you really need them.
- Never open these with Read (blocked in `.claude/settings.json`): `ArtSource/`, `ArtStaging/`, `*.fbx`, `*.glb`, `*.blend`, `*.wav`, `*.unity` (0.5–1.4 MB each), `**/Golden/**` (single JSON lines up to 1.1 MB).
- Scene contents: list the roots with a script instead of reading the file:
  `python3 -c "import re;s=open('Assets/Dravio/Scenes/X.unity').read();print(re.findall(r'm_Name: (.*)',s)[:80])"`
- `README.md` is ~40 KB of milestone history: read only its **Quick start** section. Feature specs live in `Docs/` (one file per milestone); open just the one you need.
- Do not read `*.meta` except to copy the format. A new `.cs` under `Assets/` needs a `.meta` with a fresh GUID:
  `printf 'fileFormatVersion: 2\nguid: %s\n' $(python3 -c "import uuid;print(uuid.uuid4().hex)") > File.cs.meta`

## Code map (`Assets/Dravio/`)
| Folder | What | Notes |
|---|---|---|
| `Domain/` | Pure C# rules: commands, events, economy (`MicroGold`), biology, breeding, battle, progression | **No `UnityEngine`.** Deterministic RNG. `Core/CommandDispatcher.cs` is the entry point |
| `Persistence/` | Save JSON, schema v10, migrations, atomic file store | Optional blocks (`battle`, `dragonSkills`, `playerProgress`) do not bump the schema |
| `Platform/` | `GameSession` (command bus, autosave), `Unity/DravioSessionHost` | |
| `Scripts/` | Presentation MonoBehaviours + pure `*Policy.cs` helpers | One assembly: **check that a member name is not already defined** before adding it (partial classes) |
| `Editor/`, `Environment/Editor/` | Menus that build scenes and art | |
| `Tests/` | .NET test projects (`*~` folders are ignored by Unity) | |

Key runtime pieces: `IslandHud` (bubbles, chips, build mode), `CornerHud` (+`.Modals`) the 4-corner HUD of `Docs/DRAVIO_UI_UX_DESIGN_SPEC.md`,
`LivingSanctuaryPresentation` (dragons, feeding; 100 KB, open only the part you need), `IslandCamera` (2D ortho / 3D diorama anchors),
`SanctuaryStageEvaluator` + `SanctuaryStageDirector` (Act0–Act6 cloud veils), `FantasyPreviewUI` (drawer pages = `HudPage`),
`CozyModeKit` (photo C / zen Z / decorations / radiant visuals, `Docs/DRAVIO_COZY_EXTRAS_SPEC.md`),
`Scripts/Themes/` theme packs (art/light/UI/music as one asset, `Docs/DRAVIO_THEME_PACK_GUIDE.md`).

Editor menus: **Dravio > Open Game** (game inside the 3D diorama, builds `Scenes/OriginDioramaGameplay.unity` once),
**Dravio > Open 3D World** (scenery only), everything else under **Dravio > Công cụ**.

## Tests (run what CI runs; .NET 8, `apt-get install -y dotnet-sdk-8.0` if missing)
```
dotnet test "Assets/Dravio/Tests/Domain/DotNet~/Dravio.Domain.Tests.csproj"
dotnet test "Assets/Dravio/Tests/Persistence/DotNet~/Dravio.Persistence.Tests.csproj"
dotnet test "Assets/Dravio/Tests/Integration~/Dravio.LivingIntegration.Tests.csproj"
dotnet test "Assets/Dravio/Character/Tests/DotNet~/Dravio.Character.Tests.csproj"
dotnet build "Assets/Dravio/Character/Tests/DotNet~/TypeCheck/Dravio.Character.TypeCheck.csproj"
dotnet build "Assets/Dravio/Tests/Integration~/LivingWorldTypeCheck/Dravio.LivingWorld.TypeCheck.csproj"
python3 -m unittest discover -s scripts/qa -p 'test_*.py' && python3 scripts/qa/check_script_meta.py
```
- Pure `Scripts/*Policy.cs` files are compiled into the Integration test project by explicit `<Compile Include>` lines: add new ones there.
- MonoBehaviour/UI code cannot be compiled outside Unity: re-read it carefully and say it was not run in Unity.

## Rules that bite
- Golden parity with the TypeScript engine (`nldanh13/dravio@b33ec7a`): do not change TS-canonical rules silently. Game-only rule changes go behind state in `playerProgress` (see `BondRuleSet`).
- Presentation never mutates GameState directly: send commands through `GameSession.Send`.
