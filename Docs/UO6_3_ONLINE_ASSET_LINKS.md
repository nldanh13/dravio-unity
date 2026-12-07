# UO6.3 — Reload Online assets after switching scenes

Windows Unity 6000.6.10f1 now reports "Working scene opened" and then "linked=True, catalog=False, locations=False, pilotActive=True, managerActive=True" before the first save. This proves controller creation and component linking worked, but both asset fields were null. The earlier preflight had succeeded. The likely cause is stale Unity object handles retained across preview generation, asset import and scene switching.

The builder now preflights asset existence without retaining object handles. After the working scene is open and preview cleanup/component creation is finished, it loads both canonical assets fresh, validates persistence, and assigns their serialized references with SerializedObject. It checks both exact asset paths before and after saving/reopening the generated scene. No fake placeholder assets, no bypass of validation, no changes to source world or server.

Verification in Unity: Open Online Alpha; expect "Working scene opened", "Reloaded asset links: catalog=True, locations=True" and "Created and validated Assets/Dravio/Scenes/OriginOnlineAlpha.unity". Then Play. If an earlier generated scene is invalid use Rebuild Online Alpha (keep backup). Real Unity test remains required. No account changes.
