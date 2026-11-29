using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio
{
    /// <summary>
    /// Hides leftovers of retired world-build steps in scenes already built on the player's machine, so they do not have to
    /// rebuild the diorama. Today: the emissive sun emblem of the section 11 patch, which read as a floating white block
    /// above the Sun Gate model (SM_ENV_Gate_Ancient carries its own carved gold sun).
    /// </summary>
    public static class SanctuarySceneCleanup
    {
        public const string RetiredSunEmblem="SunArch_SunEmblem";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            Clean(SceneManager.GetActiveScene(),LoadSceneMode.Single);
            SceneManager.sceneLoaded-=Clean;
            SceneManager.sceneLoaded+=Clean;
        }

        static void Clean(Scene scene,LoadSceneMode mode)
        {
            if(!scene.IsValid() || !scene.isLoaded)return;
            foreach(var root in scene.GetRootGameObjects())
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                    if(t.name==RetiredSunEmblem && t.gameObject.activeSelf)t.gameObject.SetActive(false);
        }
    }
}
