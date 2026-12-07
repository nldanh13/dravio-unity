using System;
using System.Collections.Generic;

namespace Dravio.EditorTools
{
    /// <summary>
    /// Vertex-clustering mesh simplifier for distant LODs (pure C#, no UnityEngine, tested outside Unity).
    /// Vertices are snapped to a grid; every cell keeps its first vertex (so UVs/normals of a real vertex survive),
    /// triangles that collapse are dropped and duplicates removed. The cell size is searched so the result lands
    /// near a target triangle count. Good for foliage and props seen from afar; not for close-up hero meshes.
    /// </summary>
    public static class MeshClusterSimplifier
    {
        public sealed class Result
        {
            /// <summary>Old vertex index → kept vertex index in the new mesh (−1 when unused).</summary>
            public int[] Remap;
            /// <summary>Indices into the new vertex list (see <see cref="Kept"/>).</summary>
            public int[] Triangles;
            /// <summary>Old indices of the vertices the new mesh keeps, in new order.</summary>
            public int[] Kept;
            public float CellSize;
        }

        /// <summary>One pass at a fixed cell size. <paramref name="positions"/> is x,y,z per vertex.</summary>
        public static Result Cluster(float[] positions,int[] triangles,float cell)
        {
            if(positions==null || triangles==null || positions.Length%3!=0 || triangles.Length%3!=0)throw new ArgumentException("bad mesh arrays");
            if(!(cell>0f))throw new ArgumentException("cell must be > 0");
            int n=positions.Length/3;
            var cellOf=new Dictionary<(long,long,long),int>();
            var rep=new int[n];
            for(int v=0;v<n;v++)
            {
                var key=((long)Math.Floor(positions[v*3]/cell),(long)Math.Floor(positions[v*3+1]/cell),(long)Math.Floor(positions[v*3+2]/cell));
                if(!cellOf.TryGetValue(key,out int first)){first=v;cellOf[key]=v;}
                rep[v]=first;
            }
            var remap=new int[n];for(int i=0;i<n;i++)remap[i]=-1;
            var kept=new List<int>();
            var tris=new List<int>(triangles.Length/2);
            var seen=new HashSet<(int,int,int)>();
            for(int t=0;t<triangles.Length;t+=3)
            {
                int a=rep[triangles[t]],b=rep[triangles[t+1]],c=rep[triangles[t+2]];
                if(a==b || b==c || a==c)continue;
                // Same triangle in any rotation (winding kept) counts once.
                var key=Canonical(a,b,c);
                if(!seen.Add(key))continue;
                foreach(int v in new[]{a,b,c})if(remap[v]<0){remap[v]=kept.Count;kept.Add(v);}
                tris.Add(remap[a]);tris.Add(remap[b]);tris.Add(remap[c]);
            }
            return new Result{Remap=remap,Triangles=tris.ToArray(),Kept=kept.ToArray(),CellSize=cell};
        }

        static (int,int,int) Canonical(int a,int b,int c)
        {
            if(a<=b && a<=c)return (a,b,c);
            if(b<=a && b<=c)return (b,c,a);
            return (c,a,b);
        }

        /// <summary>
        /// Searches the cell size (bisection on a log scale) for about <paramref name="targetShare"/> of the original
        /// triangles (0..1). Returns the closest pass that is not above the target, or the coarsest tried.
        /// </summary>
        public static Result ToShare(float[] positions,int[] triangles,float targetShare,int iterations=18)
        {
            int original=triangles.Length/3;
            int target=Math.Max(1,(int)(original*Math.Max(.01f,Math.Min(1f,targetShare))));
            float minX=float.MaxValue,minY=float.MaxValue,minZ=float.MaxValue,maxX=float.MinValue,maxY=float.MinValue,maxZ=float.MinValue;
            for(int i=0;i<positions.Length;i+=3)
            {
                minX=Math.Min(minX,positions[i]);maxX=Math.Max(maxX,positions[i]);
                minY=Math.Min(minY,positions[i+1]);maxY=Math.Max(maxY,positions[i+1]);
                minZ=Math.Min(minZ,positions[i+2]);maxZ=Math.Max(maxZ,positions[i+2]);
            }
            float extent=Math.Max(1e-4f,Math.Max(maxX-minX,Math.Max(maxY-minY,maxZ-minZ)));
            double lo=Math.Log(extent/2000f),hi=Math.Log(extent/4f);
            Result best=null;
            for(int i=0;i<iterations;i++)
            {
                double mid=(lo+hi)*.5;
                var r=Cluster(positions,triangles,(float)Math.Exp(mid));
                int count=r.Triangles.Length/3;
                if(count>target)lo=mid;
                else{hi=mid;if(best==null || count>best.Triangles.Length/3)best=r;}
            }
            return best??Cluster(positions,triangles,(float)Math.Exp(hi));
        }
    }
}
