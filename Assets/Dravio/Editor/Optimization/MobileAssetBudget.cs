using System;
using System.Collections.Generic;

namespace Dravio.EditorTools
{
    // Proposed per-asset targets, not measured device limits. Unknown objects need manual classification.
    public static class MobileAssetBudget
    {
        public enum Kind { Unknown, Grass, Flower, SmallRock, Fence, Lantern, Tree, Cherry, Building, DragonSmall, DragonAdult }
        public static Kind Guess(string name)
        {
            var n=(name??"").ToLowerInvariant();
            bool Has(params string[] words){foreach(var word in words)if(n.Contains(word))return true;return false;}
            if(Has("drg_","dragon","emberling","sproutling","droplet"))
                return Has("adult")?Kind.DragonAdult:Has("baby","juvenile")?Kind.DragonSmall:Kind.Unknown;
            if(Has("cherry","sakura"))return Kind.Cherry;
            if(Has("fence"))return Kind.Fence;
            if(Has("lantern"))return Kind.Lantern;
            if(Has("grass","tuft"))return Kind.Grass;
            if(Has("flower","blossom"))return Kind.Flower;
            if(Has("pebble","smallrock","small_rock"))return Kind.SmallRock;
            if(Has("tree","pine"))return Kind.Tree;
            if(Has("building","cottage","greenhouse","windmill","tower"))return Kind.Building;
            return Kind.Unknown;
        }
        public static int Limit(Kind kind,int level)
        {
            if(level<0||level>2)throw new ArgumentOutOfRangeException(nameof(level));
            var limits=kind switch
            {
                Kind.Grass=>new[]{60,20,0},
                Kind.Flower=>new[]{200,80,20},
                Kind.SmallRock=>new[]{200,80,20},
                Kind.Fence=>new[]{300,120,40},
                Kind.Lantern=>new[]{400,160,60},
                Kind.Tree=>new[]{1200,480,120},
                Kind.Cherry=>new[]{3000,1200,300},
                Kind.Building=>new[]{4000,1600,400},
                Kind.DragonSmall=>new[]{5000,2000,600},
                Kind.DragonAdult=>new[]{8000,3200,800},
                _=>new[]{-1,-1,-1}
            };
            return limits[level];
        }
        public static bool Over(Kind kind,int level,long triangles)
        {
            int limit=Limit(kind,level);
            return limit>=0 && triangles>limit;
        }
        public static bool NeedsLod(long triangles,int levels)=>triangles>=400 && levels<2;
        public static bool GoodReduction(long original,long reduced)=>original>0&&reduced>0&&reduced<=original*.8;
        // A material/renderer shared by multiple levels is counted once within each level, not removed from LOD0.
        public static long SumUnique<T>(IEnumerable<T> items,Func<T,long> triangles)
        {
            var seen=new HashSet<T>();long sum=0;
            foreach(var item in items)if(seen.Add(item))sum+=triangles(item);
            return sum;
        }
    }
}
