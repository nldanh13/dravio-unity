using System.Collections.Generic;
using UnityEngine;

namespace Dravio
{
    /// <summary>Hand-painted UI portraits (Resources/Portraits) preferred over off-screen model renders.</summary>
    internal static class AuthoredDragonPortraits
    {
        const string Folder="Portraits/";
        static readonly Dictionary<string,Texture> cache=new Dictionary<string,Texture>();
        public static Texture ForSpecies(string speciesId)
        {
            string asset=speciesId switch
            {
                "emberling"=>"UI_Portrait_Emberling_Red",
                // The AzureBaby painting is used for droplet.
                "droplet"=>"UI_Portrait_Dragon_AzureBaby",
                _=>null
            };
            if(asset==null)return null;
            if(cache.TryGetValue(asset,out var found) && found!=null)return found;
            var texture=Resources.Load<Texture2D>(Folder+asset);
            if(texture==null)
            {
                var sprite=Resources.Load<Sprite>(Folder+asset);
                if(sprite!=null)texture=sprite.texture;
            }
            if(texture!=null)cache[asset]=texture;
            return texture;
        }
    }
}
