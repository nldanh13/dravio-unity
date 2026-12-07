using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Domain;
using Dravio.Domain.Biology;
using Dravio.Domain.Battle;
using Dravio.Domain.Catalog;

namespace Dravio
{
    /// <summary>
    /// Text of the dragon passport book (Docs/DRAVIO_UI_UX_DESIGN_SPEC.md 3.4 level 2): left page = the individual,
    /// right page = genetics and two generations of lineage. Plain C#, read-only.
    /// </summary>
    public static class PassportPolicy
    {
        public sealed class Pages
        {
            public string Uid,Name,Species,Elements,CombatElements,Stamp,Profile,Genes,Lineage,RadiantSeal;
            /// <summary>Cozy extras: radiant dragon, gold star seal on the left page.</summary>
            public bool Radiant;
            public ElementType MainElement;
            /// <summary>Six stats of the level system (HP/ATK/DEF/SPD/HARVEST/BOND), right page.</summary>
            public List<(string label,string value)> Stats=new List<(string,string)>();
            /// <summary>Four skill slots, right page: a locked slot says the level that opens it.</summary>
            public List<SkillCard> Skills=new List<SkillCard>();
        }

        public sealed class SkillCard
        {
            public string Slot,Name,Detail;public bool Open,Inherited;
        }

        static readonly Dictionary<string,(string vi,string en)> SkillNames=new Dictionary<string,(string,string)>(StringComparer.Ordinal)
        {
            ["ember_spark"]=("Tia Lửa Nhỏ","Ember Spark"),["ember_breath"]=("Hơi Thở Than Hồng","Ember Breath"),
            ["flame_dance"]=("Vũ Điệu Lửa","Flame Dance"),["nest_warmth"]=("Hơi Ấm Tổ Rồng","Nest Warmth"),
            ["wing_flap"]=("Vỗ Cánh","Wing Flap"),["gentle_breeze"]=("Gió Dịu","Gentle Breeze"),
            ["petal_storm"]=("Bão Cánh Hoa","Petal Storm"),["wind_friend"]=("Bạn Của Gió","Wind Friend"),
            ["jade_wave"]=("Sóng Ngọc","Jade Wave"),["crystal_shield"]=("Khiên Pha Lê","Crystal Shield"),
            ["glow_tide"]=("Thủy Triều Phát Sáng","Glow Tide"),["abundant_spring"]=("Suối Trù Phú","Abundant Spring"),
            ["meteor_ray"]=("Tia Thiên Thạch","Meteor Ray"),["astral_vortex"]=("Xoáy Tinh Tú","Astral Vortex"),
            ["star_rain"]=("Mưa Sao","Star Rain"),["astral_blessing"]=("Phước Lành Tinh Tú","Astral Blessing"),
            ["vine_lash"]=("Roi Dây Leo","Vine Lash"),["thorn_bind"]=("Gai Trói","Thorn Bind"),
            ["verdant_bloom"]=("Nở Rộ Xanh Tươi","Verdant Bloom"),["fertile_meadow"]=("Đồng Cỏ Màu Mỡ","Fertile Meadow"),
        };

        public static string SkillName(string id,bool vi)=>id!=null && SkillNames.TryGetValue(id,out var n)?(vi?n.vi:n.en):id??"";

        public static string SlotName(DragonSkillSlot slot,bool vi)=>slot switch
        {
            DragonSkillSlot.Basic=>vi?"Cơ bản":"Basic",
            DragonSkillSlot.Elemental=>vi?"Nguyên tố":"Elemental",
            DragonSkillSlot.Signature=>vi?"Tuyệt kỹ":"Signature",
            _=>vi?"Nội tại":"Passive",
        };

        public static List<(string label,string value)> Stats(GameState s,DragonState d)
        {
            var st=DragonStatRules.Compute(s,d);
            return new List<(string,string)>
            {
                ("HP",st.MaxHp.ToString(CultureInfo.InvariantCulture)),("ATK",st.Attack.ToString(CultureInfo.InvariantCulture)),
                ("DEF",st.Defense.ToString(CultureInfo.InvariantCulture)),("SPD",st.Speed.ToString(CultureInfo.InvariantCulture)),
                ("HARVEST",st.HarvestPerCycle.ToString(CultureInfo.InvariantCulture)),("BOND",st.Bond+"/100"),
            };
        }

        public static List<SkillCard> Skills(GameState s,DragonState d,bool vi)
        {
            var list=new List<SkillCard>();
            var loadout=DragonSkillProgress.LoadoutOf(s,d);
            for(int i=0;i<4;i++)
            {
                var slot=(DragonSkillSlot)i;
                var c=new SkillCard{Slot=SlotName(slot,vi)};
                if(loadout[i] is DragonSkillInstance k)
                {
                    c.Open=true;c.Inherited=k.IsInherited;c.Name=SkillName(k.SkillId,vi);
                    c.Detail=Element(k.Definition.Element,vi)+" · "+(vi?"Bậc ":"Rank ")+k.Rank+(k.IsInherited?(vi?" · thừa kế":" · inherited"):"");
                }
                else
                {
                    c.Name=vi?"Chưa mở":"Locked";
                    c.Detail=(vi?"Mở ở Lv ":"Opens at Lv ")+DragonSkillCatalog.UnlockLevel(slot);
                }
                list.Add(c);
            }
            return list;
        }

        /// <summary>Dragons the book can page through: everyone not released, in save order.</summary>
        public static List<string> Browsable(GameState s)
        {
            var list=new List<string>();
            if(s==null)return list;
            foreach(var d in s.Dragons)if(d.Location.Kind!=LocationKind.Released)list.Add(d.Uid);
            return list;
        }

        public static string Step(List<string> uids,string current,int delta)
        {
            if(uids==null || uids.Count==0)return null;
            int i=uids.IndexOf(current);
            if(i<0)return uids[0];
            return uids[((i+delta)%uids.Count+uids.Count)%uids.Count];
        }

        static string Cap(string id)=>string.IsNullOrEmpty(id)?"?":char.ToUpperInvariant(id[0])+id.Substring(1);
        public static string NameOf(DragonState d)=>d==null?"?":string.IsNullOrEmpty(d.Nickname)?Cap(d.SpeciesId):d.Nickname;

        public static string Element(ElementType e,bool vi)=>e switch
        {
            ElementType.Fire=>vi?"Lửa":"Fire",ElementType.Water=>vi?"Nước":"Water",ElementType.Nature=>vi?"Thiên nhiên":"Nature",
            ElementType.Sky=>vi?"Trời":"Sky",_=>vi?"Tinh Tú":"Astral",
        };

        public static string ElementList(IReadOnlyList<ElementType> elements,bool vi)
        {
            var names=new List<string>();foreach(var e in elements)names.Add(Element(e,vi));return string.Join(" / ",names);
        }

        public static string Zone(string id,bool vi)=>id switch
        {
            "origin"=>vi?"Đồng Cỏ Khởi Nguyên":"Origin Meadow",
            "ocean"=>vi?"Thủy Vực":"Ocean Realm",
            "sky"=>vi?"Thiên Giới":"Sky Isles",
            _=>vi?"Vùng chưa rõ":"Unknown realm",
        };

        public static string StampOf(DragonState d,bool vi)=>d.Location.Kind switch
        {
            LocationKind.Zone=>Zone(d.Location.ZoneId,vi),
            LocationKind.Storage=>vi?"Kho an toàn":"Safe storage",
            LocationKind.Shelter=>vi?"Nơi trú ẩn":"Shelter",
            LocationKind.Care=>vi?"Trạm chăm sóc":"Care station",
            _=>vi?"Đã trả tự do":"Released",
        };

        static string PersonalityName(Personality p,bool vi)=>p switch
        {
            Domain.Personality.Playful=>vi?"Tinh nghịch":"Playful",Domain.Personality.Calm=>vi?"Điềm tĩnh":"Calm",
            Domain.Personality.Curious=>vi?"Tò mò":"Curious",_=>vi?"Nhút nhát":"Shy",
        };

        static string MutationName(MutationType m,bool vi)=>m switch
        {
            MutationType.Crystal=>vi?"Pha lê":"Crystal",MutationType.Golden=>vi?"Hoàng kim":"Golden",
            MutationType.Prismatic=>vi?"Lăng kính":"Prismatic",_=>vi?"Thường":"Normal",
        };

        static string OriginName(DragonOrigin o,bool vi)=>o switch
        {
            DragonOrigin.Breed=>vi?"Lai tạo":"Bred",DragonOrigin.Rescue=>vi?"Giải cứu":"Rescued",
            DragonOrigin.Gift=>vi?"Quà tặng":"Gift",_=>vi?"Gói trứng":"Egg pack",
        };

        static string Locus(string id,bool vi)=>id switch
        {
            "pigment"=>vi?"Sắc tố":"Pigment",
            "pattern"=>vi?"Hoa văn":"Pattern",
            "eye"=>vi?"Màu mắt":"Eye",
            _=>id,
        };

        public static Pages For(GameState s,DragonState d,bool vi)
        {
            if(s==null || d==null)return null;
            var sp=SpeciesCatalog.TryGet(d.SpeciesId,out var found)?found:null;
            var p=new Pages{Uid=d.Uid,Name=NameOf(d),Species=Cap(d.SpeciesId)+(sp!=null?" · "+RarityName(sp.Rarity,vi):"")};
            var elements=new List<string>();
            if(sp!=null)foreach(var e in sp.Elements)elements.Add(Element(e,vi));
            p.Elements=string.Join(" / ",elements);
            p.CombatElements=sp==null?"":ElementList(BattleElements.Affinities(s,d),vi);
            p.MainElement=sp!=null && sp.Elements.Count>0?sp.Elements[0]:ElementType.Nature;
            p.Stamp=StampOf(d,vi);
            p.Radiant=Dravio.Domain.Progression.RadiantRules.IsRadiant(s,d.Uid);
            if(p.Radiant)p.RadiantSeal=vi?"★ Rồng Ánh Sắc · HARVEST +10%":"★ Radiant dragon · HARVEST +10%";
            int lv=DragonLevels.LevelOf(s,d.Uid);
            string hatched=DateTimeOffset.FromUnixTimeMilliseconds(d.HatchedAtMs).UtcDateTime.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture);
            p.Profile=string.Join("\n",new[]
            {
                (vi?"Cấp ":"Level ")+lv+" · "+CornerHudPolicy.GrowthLabel(s,d,vi),
                (vi?"Hệ gốc: ":"Native: ")+p.Elements,
                (vi?"Hệ chiến đấu: ":"Combat affinity: ")+p.CombatElements,
                (vi?"Tính cách: ":"Personality: ")+PersonalityName(d.Personality,vi),
                (vi?"Đột biến: ":"Mutation: ")+MutationName(d.Mutation,vi),
                (vi?"Gắn bó: ":"Bond: ")+d.Bond+"/100",
                (vi?"Ngày nở: ":"Hatched: ")+hatched,
                (vi?"Nguồn gốc: ":"Origin: ")+OriginName(d.Origin,vi)+" · "+(vi?"Thế hệ ":"Generation ")+d.Generation,
            });
            var genes=new List<string>();
            if(d.Genotype!=null)foreach(var kv in d.Genotype)genes.Add(Locus(kv.Key,vi)+": "+kv.Value.First+kv.Value.Second);
            p.Genes=genes.Count>0?string.Join("\n",genes):(vi?"Chưa có dữ liệu gen":"No gene data");
            p.Lineage=Lineage(s,d,vi);
            p.Stats=Stats(s,d);
            p.Skills=Skills(s,d,vi);
            return p;
        }

        static string RarityName(Rarity r,bool vi)=>r switch
        {
            Domain.Rarity.Common=>vi?"Thường":"Common",Domain.Rarity.Rare=>vi?"Hiếm":"Rare",
            Domain.Rarity.Epic=>vi?"Sử thi":"Epic",_=>vi?"Huyền thoại":"Legendary",
        };

        /// <summary>Two generations: parents and their parents. Parents that left the save keep their id only.</summary>
        public static string Lineage(GameState s,DragonState d,bool vi)
        {
            if(d.ParentIds==null || d.ParentIds.Length==0)
                return vi?"Cha mẹ: không rõ (rồng khởi đầu hoặc từ gói trứng)":"Parents: unknown (starter or egg pack)";
            var lines=new List<string>();
            string[] role=vi?new[]{"Cha/Mẹ A","Cha/Mẹ B"}:new[]{"Parent A","Parent B"};
            for(int i=0;i<d.ParentIds.Length && i<2;i++)
            {
                var parent=s.FindDragon(d.ParentIds[i]);
                lines.Add(role[i]+": "+(parent!=null?NameOf(parent)+" ("+Cap(parent.SpeciesId)+")":(vi?"đã rời khu bảo tồn":"no longer here")));
                if(parent?.ParentIds!=null && parent.ParentIds.Length>0)
                {
                    var names=new List<string>();
                    foreach(var g in parent.ParentIds){var gp=s.FindDragon(g);names.Add(gp!=null?NameOf(gp):"?");}
                    lines.Add("   └ "+(vi?"Ông bà: ":"Grandparents: ")+string.Join(", ",names));
                }
            }
            return string.Join("\n",lines);
        }
    }
}
