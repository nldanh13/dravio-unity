using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    // Hooks for the four-corner HUD (CornerHud, spec 3.1). In corner mode the old bottom dock, the build button and the
    // map button are hidden: CornerHud draws Build in the bottom-right cluster and the realm pills in the bottom-left.
    public sealed partial class IslandHud
    {
        /// <summary>Set by <see cref="CornerHud"/> while it owns the corners (3D diorama game only).</summary>
        public bool CornerMode{get;set;}
        public bool InDioramaMode=>InDiorama();
        public bool CanBuild=>scenery!=null && scenery.Ready;
        public IslandCamera Camera3D=>islandCamera;
        public Font HudFont=>font;
        public Sprite RoundedSprite=>rounded;
        public Sprite CircleSprite=>circle;

        /// <summary>Corner HUD: lets a building plate open a modal instead of a drawer page (true = handled).</summary>
        public System.Func<HudPage,bool> PageOverride;

        public void ToggleBuild(){if(BuildModeOn)ExitBuildMode();else if(CanBuild)EnterBuildMode();}

        /// <summary>Called at the end of Update: hide what the corner HUD replaces.</summary>
        void ApplyCornerMode()
        {
            if(!CornerMode)return;
            if(dock!=null && dock.gameObject.activeSelf)dock.gameObject.SetActive(false);
            if(buildButton!=null && buildButton.activeSelf)buildButton.SetActive(false);
            if(buildBar!=null && buildBar.gameObject.activeSelf)buildBar.gameObject.SetActive(false); // the corner HUD's build tray replaces it
            var map=atlasLauncher!=null?atlasLauncher.transform.parent:null;
            if(map!=null && map.gameObject.activeSelf)map.gameObject.SetActive(false);
        }
    }
}
