# UO6.2 — Edit Mode scene opening
Real Windows Editor report (Unity 6000.6.10f1): "[Dravio Online] Could not activate working scene." This occurred after the preview was built, before Online controller creation. The previous generation code treated a false return from SceneManager.SetActiveScene as fatal even after EditorSceneManager.OpenScene(Single).

Use Unity's editor SaveScene(saveAsCopy:true), synchronous ImportAsset and OpenScene(Single). Verify actual active scene's path, validity and loaded state rather than forcing activation a second time. The controller must be created in the verified working scene; if Unity redirects creation into another stage, abort rather than move or edit objects there. Print returned scene state, path lookup and editor setup if scene opening fails. Save and reload validation still applies. Cleanup must never delete a loaded scene or the original preview.

Reference: https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/scenemanagement/editorscenemanager/openscene and https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/scenemanagement/scenemanager/setactivescene.

Verification: update the Unity project, clear Console, choose Dravio > Online > Open Online Alpha. Look for Working scene opened and Created and validated OriginOnlineAlpha. Then Play. If a failure remains, report the first new error and complete diagnostic. This is a targeted Editor-side correction, not a confirmed real Unity test. No database/account changes.
