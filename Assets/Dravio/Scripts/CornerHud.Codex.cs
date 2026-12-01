using Dravio.Character;
using Dravio.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// "Đồ giám rồng" modal (<see cref="DragonCodexPolicy"/>): element tabs, then one wide card per species with its
    /// element colour, rarity stars, the three growth stages (portrait when seen, silhouette otherwise) and the real
    /// chance per egg pack. Opened from the "Bách khoa" building and the dragon inventory. Read-only.
    /// </summary>
    public sealed partial class CornerHud
    {
        const int CodexPerPage=3;

        void OpenCodex(ElementType? tab,int page)
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var cards=DragonCodexPolicy.Cards(s,tab,vi);
            int pages=Mathf.Max(1,(cards.Count+CodexPerPage-1)/CodexPerPage);page=Mathf.Clamp(page,0,pages-1);
            var panel=OpenModal("Dragon codex",new Vector2(1100,680));
            InventoryTitle(panel,vi?"Đồ giám rồng":"Dragon codex",DragonCodexPolicy.Progress(s,vi));
            var tabs=DragonCodexPolicy.Tabs();
            for(int i=0;i<tabs.Count;i++)
            {
                var t=tabs[i];
                InventoryButton(panel,DragonCodexPolicy.TabName(t,vi)+(t==tab?" ✓":""),24+i*172,-96,162,44,()=>OpenCodex(t,0));
            }
            for(int i=0;i<CodexPerPage && page*CodexPerPage+i<cards.Count;i++)
                CodexCard(panel,s,cards[page*CodexPerPage+i],-152-i*160,vi);
            InventoryButton(panel,vi?"Hồ sơ nghiên cứu":"Research profiles",24,-632,260,44,()=>Open(HudPage.Biology));
            InventoryButton(panel,vi?"Kho rồng":"Dragons",296,-632,180,44,()=>OpenInventory(0,0));
            if(pages>1)
            {
                InventoryButton(panel,"‹",780,-632,90,44,()=>OpenCodex(tab,page-1),page>0);
                InventoryButton(panel,"›",986,-632,90,44,()=>OpenCodex(tab,page+1),page+1<pages);
                Write(panel,(page+1)+"/"+pages,16,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(1,0),new Vector2(1,0),new Vector2(-226,4),new Vector2(-118,48));
            }
        }

        void CodexCard(RectTransform panel,GameState s,DragonCodexPolicy.Card c,float y,bool vi)
        {
            var tint=ElementTint(c.MainElement);
            var card=Panel("Codex "+c.SpeciesId,panel,Color.Lerp(C(DravioUiTokens.SurfaceParchmentAlt),tint,.18f));
            Pin(card,new Vector2(0,1),new Vector2(24,y),new Vector2(1052,150));
            // Left: name plate in the element colour, element and rarity stars.
            var plate=Node("Plate",card);Pin(plate,new Vector2(0,1),new Vector2(0,0),new Vector2(250,150));
            var pi=plate.gameObject.AddComponent<Image>();pi.sprite=rounded;pi.type=Image.Type.Sliced;pi.color=new Color(tint.r,tint.g,tint.b,.85f);pi.raycastTarget=false;
            Write(plate,c.Name,19,C(DravioUiTokens.SurfaceParchment),FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(12,-44),new Vector2(-8,-10));
            Write(plate,c.Elements,14,C(DravioUiTokens.SurfaceParchment),FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(12,-70),new Vector2(-8,-46));
            Write(plate,new string('★',c.Stars)+new string('☆',4-c.Stars)+" · "+SanctuaryCollection.RarityName(c.Rarity,vi),15,C(DravioUiTokens.AccentAntiqueGold),FontStyle.Bold,
                TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(12,-96),new Vector2(-8,-72));
            Write(plate,c.Owned>0?(vi?"Đang nuôi: ":"Owned: ")+c.Owned:(c.Discovered?(vi?"Chưa nuôi":"None owned"):""),13,C(DravioUiTokens.SurfaceParchment),FontStyle.Italic,
                TextAnchor.LowerLeft,new Vector2(0,0),new Vector2(1,0),new Vector2(12,8),new Vector2(-8,30));
            // Middle: three growth stages, small to large.
            for(int i=0;i<DragonCodexPolicy.Stages.Length;i++)
            {
                float size=78+i*14;
                var slot=Node("Stage "+i,card);Pin(slot,new Vector2(0,1),new Vector2(266+i*132,-(130-size)/2f-4),new Vector2(size,size)); // centred in the 130 above the stage label
                var bg=slot.gameObject.AddComponent<Image>();bg.sprite=circle;bg.raycastTarget=false;
                bg.color=c.Seen[i]?C(DravioUiTokens.SurfaceParchment):new Color(.18f,.16f,.14f,.55f);
                var art=Node("Art",slot);Stretch(art);art.offsetMin=new Vector2(4,4);art.offsetMax=new Vector2(-4,-4);
                Texture shot=c.Seen[i]?DragonPortraitStudio.Portrait(c.SpeciesId,(DragonVisualStage)(i+1)):null;
                if(shot!=null){var raw=art.gameObject.AddComponent<RawImage>();raw.texture=shot;raw.raycastTarget=false;}
                else
                {
                    var q=Label(art,c.Seen[i]?14:26,c.Seen[i]?Ink:C(DravioUiTokens.SurfaceParchment,.8f),TextAnchor.MiddleCenter,FontStyle.Bold);
                    q.text=c.Seen[i]?DragonCodexPolicy.StageName(DragonCodexPolicy.Stages[i],vi):"?";
                }
                Write(card,DragonCodexPolicy.StageName(DragonCodexPolicy.Stages[i],vi),12,Ink2,FontStyle.Normal,TextAnchor.UpperCenter,
                    new Vector2(0,0),new Vector2(0,0),new Vector2(258+i*132,2),new Vector2(258+i*132+size+16,20));
            }
            // Right: chance per egg pack, then the other ways to get it.
            var odds=Node("Odds",card);Pin(odds,new Vector2(0,1),new Vector2(676,-8),new Vector2(368,134));
            string lines=c.Packs.Count==0?(vi?"Không có trong gói trứng":"Not in egg packs")
                :(vi?"Tỉ lệ từ gói trứng:\n":"Egg pack chance:\n")+string.Join("   ",System.Linq.Enumerable.Select(c.Packs,p=>p.Name+" "+p.Text));
            Write(odds,lines,14,Ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-60),Vector2.zero);
            Write(odds,c.How,12,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,0),new Vector2(1,1),new Vector2(0,0),new Vector2(0,-62));
        }

        Color ElementTint(ElementType e)=>e switch
        {
            ElementType.Fire=>C(DravioUiTokens.ActionWarmDanger),
            ElementType.Water=>C(DravioUiTokens.ActionTealPrimary),
            ElementType.Sky=>C(DravioUiTokens.ActionUnlockGold),
            ElementType.Astral=>C(DravioUiTokens.StatusAstral),
            _=>C(DravioUiTokens.StatusSuccess),
        };
    }
}
