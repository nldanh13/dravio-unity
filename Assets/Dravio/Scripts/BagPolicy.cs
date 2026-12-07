using System;
using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Catalog;
using Dravio.Domain.Progression;
using Dravio.Domain.Queries;

namespace Dravio
{
    /// <summary>
    /// "Túi" modal: what the save holds, by tab, as a grid of cells with a count in the corner.
    /// Read-only (nothing is used or sold from here). Materials follow the canonical catalog order, including the ones still at 0.
    /// </summary>
    public static class BagPolicy
    {
        public enum Tab { Materials, Supplies, Eggs, Decorations }
        public static readonly Tab[] Tabs={Tab.Materials,Tab.Supplies,Tab.Eggs,Tab.Decorations};

        public sealed class Cell
        {
            public string Id,Name,Count,Note,Icon;
            /// <summary>Icon is an item sprite (true) or a UI glyph (false), as <c>GameplayAssetArt</c> expects.</summary>
            public bool ItemIcon;
            public bool Empty;
            /// <summary>Slot art rarity (common/rare/epic/legendary); eggs show their species rarity once it is known.</summary>
            public string Slot="common";
        }

        public static string TabName(Tab t,bool vi)=>t switch
        {
            Tab.Materials=>vi?"Vật liệu":"Materials",
            Tab.Supplies=>vi?"Thức ăn & vàng":"Food & gold",
            Tab.Eggs=>vi?"Trứng":"Eggs",
            _=>vi?"Trang trí":"Decor",
        };

        public static List<Cell> Cells(GameState s,Tab tab,long nowMs,bool vi)
        {
            var list=new List<Cell>();
            if(s==null)return list;
            switch(tab)
            {
                case Tab.Materials:
                    var seen=new HashSet<string>(StringComparer.Ordinal);
                    foreach(var m in Ecosystem.Materials(s))
                    {
                        seen.Add(m.MaterialId);
                        list.Add(new Cell{Id=m.MaterialId,Name=ItemName(m.MaterialId,vi),Count=CornerHudPolicy.Compact(m.Quantity),
                            Note=m.Active?null:(vi?"Chưa có nguồn":"No source yet"),Icon=m.MaterialId,ItemIcon=true,Empty=m.Quantity<=0});
                    }
                    // Other items the save holds (not in the material catalog) still show, after the catalog ones.
                    var extra=new List<string>();
                    if(s.Player.Inventory!=null)foreach(var kv in s.Player.Inventory)if(kv.Value>0 && !seen.Contains(kv.Key))extra.Add(kv.Key);
                    extra.Sort(StringComparer.Ordinal);
                    foreach(var id in extra)
                        list.Add(new Cell{Id=id,Name=ItemName(id,vi),Count=CornerHudPolicy.Compact(s.Player.Inventory[id]),Icon=id,ItemIcon=true});
                    break;
                case Tab.Supplies:
                    long food=FoodRules.FoodOf(s);
                    list.Add(new Cell{Id="food",Name=vi?"Thức ăn":"Food",Count=CornerHudPolicy.Food(s),Icon="fruit",ItemIcon=true,Empty=food<=0,
                        Note=vi?"Mua thêm ở Cửa hàng":"Buy more at the Market"});
                    list.Add(new Cell{Id="gold",Name=vi?"Vàng":"Gold",Count=CornerHudPolicy.Gold(s),Icon="gold",ItemIcon=true,Empty=s.Player.Gold.Micro<=0,
                        Note=vi?"Rồng trong habitat sinh vàng":"Dragons in habitats earn gold"});
                    break;
                case Tab.Eggs:
                    foreach(var e in NestPolicy.Eggs(s,nowMs,vi))
                        list.Add(new Cell{Id=e.Id,Name=e.Title,Count="1",Note=e.Status,Icon="egg",ItemIcon=true,Slot=EggSlot(s,e.SpeciesId)});
                    if(s.RewardQueue!=null)
                        foreach(var q in s.RewardQueue)
                            list.Add(new Cell{Id=q.RewardId,Name=NestPolicy.EggTitle(s,q.SpeciesId,vi),Count="1",Icon="egg",ItemIcon=true,Slot=EggSlot(s,q.SpeciesId),
                                Note=vi?"Trứng thưởng đang chờ":"Reward egg waiting"});
                    break;
                default:
                    var owned=new SortedDictionary<string,int>(StringComparer.Ordinal);
                    foreach(var z in s.Zones)
                        if(z?.DecorationIds!=null)foreach(var id in z.DecorationIds)owned[id]=owned.TryGetValue(id,out int n)?n+1:1;
                    foreach(var kv in owned)
                    {
                        string name=DecorationCatalog.TryGet(kv.Key,out var def)?def.NameVi:kv.Key;
                        list.Add(new Cell{Id=kv.Key,Name=name,Count=kv.Value.ToString(),Icon="build",Note=vi?"Đồ trang trí habitat":"Habitat decoration"});
                    }
                    var placed=new SortedDictionary<string,int>(StringComparer.Ordinal);
                    var props=s.PlayerProgress?.IslandProps;
                    if(props!=null)foreach(var p in props)placed[p.PropId]=placed.TryGetValue(p.PropId,out int n)?n+1:1;
                    foreach(var kv in placed)
                    {
                        string name=IslandPropCatalog.TryGet(kv.Key,out var def)?(vi?def.NameVi:def.NameEn):kv.Key;
                        list.Add(new Cell{Id="prop:"+kv.Key,Name=name,Count=kv.Value.ToString(),Icon="build",Note=vi?"Đã đặt trên đảo":"Placed on the island"});
                    }
                    break;
            }
            return list;
        }

        /// <summary>A mystery egg keeps the plain slot: its rarity is only shown once the species was hatched.</summary>
        static string EggSlot(GameState s,string speciesId)
        {
            bool known=false;foreach(var c in s.Codex)if(c.SpeciesId==speciesId && c.TotalHatched>0)known=true;
            if(!known || !SpeciesCatalog.TryGet(speciesId,out var sp))return "common";
            return sp.Rarity.ToString().ToLowerInvariant();
        }

        public static string ItemName(string id,bool vi)=>!vi?id:id switch
        {
            "wood"=>"Gỗ","seed"=>"Hạt giống","stone"=>"Đá","crystal"=>"Pha lê","coral"=>"San hô","stardust"=>"Bụi sao",
            "fruit"=>"Trái cây","leaf"=>"Lá","aquatic"=>"Thủy thảo","aether"=>"Tinh khí","blueprint"=>"Bản thiết kế",_=>id
        };

        public static string EmptyText(Tab t,bool vi)=>t switch
        {
            Tab.Eggs=>vi?"Chưa có trứng nào. Mua gói ở Tổ trứng hoặc lai tạo ở Nhà kính.":"No eggs yet. Buy a pack in the Nest or breed in the greenhouse.",
            Tab.Decorations=>vi?"Chưa có đồ trang trí. Mở Khác → Trang trí để đặt đồ lên đảo.":"No decorations yet. Open More → Decorate to place some.",
            _=>vi?"Túi trống.":"Nothing here yet.",
        };
    }

    /// <summary>Quantity picker (− / + / max) for orders the Domain accepts in bulk, e.g. <see cref="Domain.Core.BuyFoodCommand"/>.</summary>
    public static class QuantityPolicy
    {
        public static int Clamp(int value,int max)=>Math.Max(1,Math.Min(Math.Max(1,max),value));

        /// <summary>Most food packs the gold pays for, capped by the per-order limit; at least 1 so the picker always shows a number.</summary>
        public static int MaxFoodPacks(GameState s)
        {
            if(s==null)return 1;
            long whole=s.Player.Gold.Micro/1_000_000;
            long packs=whole/Math.Max(1,FoodRules.PackPriceG);
            return (int)Math.Max(1,Math.Min(FoodRules.MaxPacksPerOrder,packs));
        }

        public static string FoodOrder(int packs,bool vi)=>
            (vi?"Mua ":"Buy ")+FoodRules.PackFood*packs+(vi?" thức ăn · ":" food · ")+FoodRules.PackPriceG*packs+" G";
    }
}
