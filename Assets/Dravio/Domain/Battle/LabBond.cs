using System;
using System.Collections.Generic;

namespace Dravio.Domain.Battle
{
    public enum LabBondKind { Guard, Relay, Confluence }
    public sealed class LabBondLink
    {
        public LabBondLink(int first,int second,LabBondKind kind,LabSurface surface=LabSurface.Clear)
        {
            if(first<0||second>2||first>=second||!Enum.IsDefined(typeof(LabBondKind),kind))throw new ArgumentException("bond pair");
            if(kind==LabBondKind.Confluence&&surface!=LabSurface.Steam&&surface!=LabSurface.Growth&&surface!=LabSurface.Ice&&surface!=LabSurface.Ash)throw new ArgumentException("bond surface");
            First=first;Second=second;Kind=kind;Surface=kind==LabBondKind.Confluence?surface:LabSurface.Clear;
        }
        public int First{get;} public int Second{get;} public LabBondKind Kind{get;} public LabSurface Surface{get;}
        public int Mask=>LabBondRules.PairMask(First,Second);
        public bool Includes(int id)=>First==id||Second==id;
        public int Other(int id)=>id==First?Second:id==Second?First:-1;
    }

    public static class LabBondRules
    {
        public const int CareThreshold=40;
        public static int PairMask(int a,int b)
        {
            if(a>b){int temp=a;a=b;b=temp;}
            if(a==0&&b==1)return 1;
            if(a==0&&b==2)return 2;
            if(a==1&&b==2)return 4;
            return 0;
        }
        // Existing Bond measures caretaker trust, not pair friendship. Cohabitation plus trust
        // is an alternate readiness path; the actual pair-specific practice mark is separate.
        public static bool Ready(DragonState a,DragonState b,bool practiced)
        {
            if(a==null||b==null||string.IsNullOrEmpty(a.Uid)||string.IsNullOrEmpty(b.Uid)||a.Uid==b.Uid||
                a.Location==null||b.Location==null||a.Location.Kind==LocationKind.Released||b.Location.Kind==LocationKind.Released)return false;
            return practiced||(a.Bond>=CareThreshold&&b.Bond>=CareThreshold&&a.Location.Kind==LocationKind.Zone&&b.Location.Kind==LocationKind.Zone&&
                a.Location.ZoneId==b.Location.ZoneId&&a.Location.HabitatId==b.Location.HabitatId&&!string.IsNullOrEmpty(a.Location.HabitatId));
        }
        public static LabBondLink Describe(int first,int second,Personality a,Personality b,IReadOnlyList<ElementType> ea,IReadOnlyList<ElementType> eb)
        {
            // Matching temperaments favor protection. Different temperaments can create a
            // lasting terrain reaction if their actual unlocked affinities permit it.
            if(a==b)return new LabBondLink(first,second,LabBondKind.Guard);
            if(ea!=null&&eb!=null)
                foreach(var x in ea)foreach(var y in eb)
                {
                    var surface=TacticalLab.React(TacticalLab.ElementSurface(x),y);
                    if(surface==LabSurface.Steam||surface==LabSurface.Growth||surface==LabSurface.Ice||surface==LabSurface.Ash)
                        return new LabBondLink(first,second,LabBondKind.Confluence,surface);
                }
            return new LabBondLink(first,second,LabBondKind.Relay);
        }
    }
}
