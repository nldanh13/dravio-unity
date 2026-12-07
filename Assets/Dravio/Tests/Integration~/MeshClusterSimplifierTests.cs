using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.EditorTools;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class MeshClusterSimplifierTests
    {
        /// <summary>A flat n×n grid of quads (2 triangles each) on [0,1]².</summary>
        static (float[] pos,int[] tri) Grid(int n)
        {
            var p=new List<float>();var t=new List<int>();
            for(int z=0;z<=n;z++)for(int x=0;x<=n;x++){p.Add(x/(float)n);p.Add(0);p.Add(z/(float)n);}
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                int a=z*(n+1)+x,b=a+1,c=a+n+1,d=c+1;
                t.AddRange(new[]{a,c,b,b,c,d});
            }
            return (p.ToArray(),t.ToArray());
        }

        [Test]
        public void Tiny_cells_keep_the_mesh_and_big_cells_reduce_it()
        {
            var (p,t)=Grid(20);
            var same=MeshClusterSimplifier.Cluster(p,t,1e-4f);
            Assert.That(same.Triangles.Length,Is.EqualTo(t.Length));
            Assert.That(same.Kept.Length,Is.EqualTo(p.Length/3));
            var small=MeshClusterSimplifier.Cluster(p,t,.2f);
            Assert.That(small.Triangles.Length/3,Is.LessThan(t.Length/3/4));
            Assert.That(small.Triangles.All(i=>i>=0 && i<small.Kept.Length),Is.True,"indices point at kept vertices");
            for(int i=0;i<small.Triangles.Length;i+=3)
                Assert.That(small.Triangles[i]!=small.Triangles[i+1] && small.Triangles[i+1]!=small.Triangles[i+2] && small.Triangles[i]!=small.Triangles[i+2],Is.True,"no degenerate triangles");
        }

        [Test]
        public void Target_share_lands_at_or_below_the_target()
        {
            var (p,t)=Grid(60);
            int original=t.Length/3;
            var r=MeshClusterSimplifier.ToShare(p,t,.25f);
            int count=r.Triangles.Length/3;
            Assert.That(count,Is.LessThanOrEqualTo(original/4));
            Assert.That(count,Is.GreaterThan(original/12),"not collapsed to nothing");
            Assert.That(r.Remap.Count(i=>i>=0),Is.EqualTo(r.Kept.Length));
        }

        [Test]
        public void Bad_input_is_refused()
        {
            Assert.Throws<ArgumentException>(()=>MeshClusterSimplifier.Cluster(new float[]{0,0},new int[0],1f));
            Assert.Throws<ArgumentException>(()=>MeshClusterSimplifier.Cluster(new float[]{0,0,0},new int[0],0f));
        }
    }
}
