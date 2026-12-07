using System;
using System.Collections.Generic;

namespace Dravio
{
    /// <summary>
    /// Layout of the "trang trí quảng trường" pass (owner reference image, 2026-12): a wooden fence around each habitat
    /// plot with an opening on the side that faces the plaza, flower beds at the corners and along the closed sides,
    /// a lantern on each side of every opening, a ring of lanterns and flowers around the plaza centre.
    /// Pure and seeded (tested outside Unity); the Editor menu turns placements into objects.
    /// </summary>
    public static class PlazaDecorPolicy
    {
        public enum Kind { Fence, Flower, Lantern }

        public struct Plot{public string Id;public float X,Z,Size,YawDeg;}

        public struct Placement
        {
            public Kind Kind;public float X,Z,YawDeg,Length;public int Variant;public string Near;
        }

        public const float FenceOffset=.35f,GapWidth=1.8f,FlowerOffset=1.0f,LanternOffset=.5f;
        public const float PlazaLanternRadius=5.5f,PlazaFlowerRadius=4.2f;
        public const int PlazaLanterns=8,PlazaFlowers=12;

        /// <summary>Corners of a plot square (yaw about +y, Unity convention), counter-clockwise from above, offset outward.</summary>
        public static (float x,float z)[] Corners(Plot p,float outward)
        {
            float h=p.Size*.5f+outward;
            double a=p.YawDeg*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
            var local=new[]{(-h,-h),(h,-h),(h,h),(-h,h)};
            var r=new (float,float)[4];
            for(int i=0;i<4;i++){var (lx,lz)=local[i];r[i]=((float)(p.X+lx*c+lz*s),(float)(p.Z-lx*s+lz*c));}
            return r;
        }

        /// <summary>Index of the edge (corner i → i+1) whose outward normal points most toward the plaza centre.</summary>
        public static int EntranceEdge(Plot p,float cx,float cz)
        {
            var k=Corners(p,0f);int best=0;double bestDot=double.MinValue;
            double tx=cx-p.X,tz=cz-p.Z,tl=Math.Sqrt(tx*tx+tz*tz);if(tl<1e-6)return 0;tx/=tl;tz/=tl;
            for(int i=0;i<4;i++)
            {
                var (ax,az)=k[i];var (bx,bz)=k[(i+1)%4];
                double mx=(ax+bx)*.5-p.X,mz=(az+bz)*.5-p.Z,ml=Math.Sqrt(mx*mx+mz*mz);
                double d=(mx*tx+mz*tz)/ml;
                if(d>bestDot){bestDot=d;best=i;}
            }
            return best;
        }

        public static List<Placement> Layout(IReadOnlyList<Plot> plots,float cx,float cz,float fenceLength,int seed)
        {
            var list=new List<Placement>();
            if(plots==null || !(fenceLength>0f))return list;
            var rng=new Random(seed);
            foreach(var p in plots)
            {
                int door=EntranceEdge(p,cx,cz);
                var k=Corners(p,FenceOffset);
                for(int e=0;e<4;e++)
                {
                    var (ax,az)=k[e];var (bx,bz)=k[(e+1)%4];
                    float len=(float)Math.Sqrt((bx-ax)*(bx-ax)+(bz-az)*(bz-az));
                    float yaw=(float)(Math.Atan2(bx-ax,bz-az)*180/Math.PI);
                    int n=Math.Max(1,(int)Math.Round(len/fenceLength));
                    float seg=len/n;
                    for(int i=0;i<n;i++)
                    {
                        float t=(i+.5f)/n,x=ax+(bx-ax)*t,z=az+(bz-az)*t;
                        // Opening in the middle of the side that faces the plaza.
                        if(e==door && Math.Abs(t-.5f)*len<GapWidth*.5f)continue;
                        list.Add(new Placement{Kind=Kind.Fence,X=x,Z=z,YawDeg=yaw,Length=seg,Near=p.Id});
                    }
                    if(e==door)
                    {
                        // Lanterns on both sides of the opening, just outside the fence.
                        float ux=(bx-ax)/len,uz=(bz-az)/len,nx=uz,nz=-ux;
                        float mx=(ax+bx)*.5f,mz=(az+bz)*.5f;
                        foreach(float side in new[]{-1f,1f})
                            list.Add(new Placement{Kind=Kind.Lantern,X=mx+ux*side*(GapWidth*.5f+.25f)+nx*LanternOffset,Z=mz+uz*side*(GapWidth*.5f+.25f)+nz*LanternOffset,YawDeg=yaw,Near=p.Id});
                    }
                    else
                    {
                        // Two flower beds along each closed side, outside the fence.
                        float ux=(bx-ax)/len,uz=(bz-az)/len,nx=uz,nz=-ux;
                        foreach(float t in new[]{.3f,.7f})
                            list.Add(Flower(ax+(bx-ax)*t+nx*FlowerOffset,az+(bz-az)*t+nz*FlowerOffset,rng,p.Id));
                    }
                }
                // Flower beds on the outer corners.
                foreach(var (x,z) in Corners(p,FenceOffset+FlowerOffset*.7f))list.Add(Flower(x,z,rng,p.Id));
            }
            // Plaza ring: lanterns and flowers, leaving the ways to each plot opening free.
            var doors=new List<double>();
            foreach(var p in plots){double a=Math.Atan2(p.X-cx,p.Z-cz);doors.Add(a);}
            bool Free(double a){foreach(var d in doors){double diff=Math.Abs(Math.IEEERemainder(a-d,Math.PI*2));if(diff<.32)return false;}return true;}
            for(int i=0;i<PlazaLanterns;i++)
            {
                double a=(i+.5)*Math.PI*2/PlazaLanterns;if(!Free(a))continue;
                list.Add(new Placement{Kind=Kind.Lantern,X=cx+(float)Math.Sin(a)*PlazaLanternRadius,Z=cz+(float)Math.Cos(a)*PlazaLanternRadius,YawDeg=(float)(a*180/Math.PI),Near="plaza"});
            }
            for(int i=0;i<PlazaFlowers;i++)
            {
                double a=i*Math.PI*2/PlazaFlowers;if(!Free(a))continue;
                list.Add(Flower(cx+(float)Math.Sin(a)*PlazaFlowerRadius,cz+(float)Math.Cos(a)*PlazaFlowerRadius,rng,"plaza"));
            }
            // Nothing (but its own fence) inside any plot.
            list.RemoveAll(pl=>pl.Kind!=Kind.Fence && InsideAny(plots,pl.X,pl.Z));
            return list;
        }

        static Placement Flower(float x,float z,Random rng,string near)=>
            new Placement{Kind=Kind.Flower,X=x,Z=z,YawDeg=(float)(rng.NextDouble()*360),Variant=rng.Next(3),Near=near};

        public static bool Inside(Plot p,float x,float z,float margin=0f)
        {
            double a=-p.YawDeg*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
            double dx=x-p.X,dz=z-p.Z,lx=dx*c+dz*s,lz=-dx*s+dz*c;
            double h=p.Size*.5+margin;
            return Math.Abs(lx)<h && Math.Abs(lz)<h;
        }

        static bool InsideAny(IReadOnlyList<Plot> plots,float x,float z){foreach(var p in plots)if(Inside(p,x,z,.05f))return true;return false;}
    }
}
