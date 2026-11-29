using UnityEditor;
using UnityEngine;

namespace Dravio.EditorTools
{
    /// <summary>Turns the four-corner HUD (spec 3.1) on or off; off restores the previous drawer + dock HUD in the 3D game.</summary>
    internal static class CornerHudMenu
    {
        const string Path="Dravio/Công cụ/UI/Corner HUD (spec) on-off";

        [MenuItem(Path)]
        static void Toggle()
        {
            bool on=!CornerHud.Enabled;
            PlayerPrefs.SetInt(CornerHud.PrefKey,on?1:0);PlayerPrefs.Save();
            Debug.Log("Dravio: corner HUD "+(on?"ON":"OFF")+" (takes effect on the next Play).");
        }

        [MenuItem(Path,true)]
        static bool Check(){Menu.SetChecked(Path,CornerHud.Enabled);return true;}
    }
}
