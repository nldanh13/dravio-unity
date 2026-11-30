using System;
using System.Globalization;
using Dravio.Domain.Core;
using Dravio.Domain.Queries;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    public sealed partial class CornerHud
    {
        void OpenBuildingHub()
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var q=BuildingProgressPolicy.Quote(s,NowMs);
            var panel=OpenModal("Building hub",new Vector2(880,500));
            InventoryTitle(panel,vi?"Xây dựng khu bảo tồn":"Sanctuary construction",vi?"Sinh cảnh, vị trí công trình và phục dựng dùng dữ liệu thật.":"Habitats, building placement and restoration use live game data.");
            InventoryButton(panel,vi?"Sinh cảnh · xây / nâng bậc":"Habitats · build / upgrade",24,-100,832,68,()=>{
                if(!hud.CanBuild){Hint("Chờ khu bảo tồn tải xong","Wait for the sanctuary to load");return;}
                CloseModal(true);if(!hud.BuildModeOn)hud.ToggleBuild();
            },true,"build");
            Write(panel,vi?"Mở sinh cảnh theo khám phá. Nâng bậc 2/3 ở cấp 5/10; miễn phí.":"Unlock through discoveries. Tier 2/3 at level 5/10; free.",16,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(30,-208),new Vector2(-30,-174));
            InventoryButton(panel,vi?"Đại điện · phục dựng "+q.ProjectsBuilt+"/"+q.ProjectsMax:"Hall · restoration "+q.ProjectsBuilt+"/"+q.ProjectsMax,24,-218,832,68,()=>OpenRestoration(false),true,"build");
            Write(panel,vi?"Dự án trang trí dùng vàng và vật liệu, không cộng buff.":"Cosmetic projects spend gold and materials; no gameplay buffs.",16,Ink2,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(30,-332),new Vector2(-30,-292));
            InventoryButton(panel,vi?"Túi vật phẩm":"Material inventory",24,-350,400,60,()=>OpenItems(0),true,"inventory");
            InventoryButton(panel,vi?"Quản lý & thám hiểm":"Manage & expeditions",440,-350,416,60,()=>Open(HudPage.Manage),true,"expedition");
            if(Hybrid25DWorld.Active)Write(panel,vi?"Trong chế độ xây, kéo công trình đã mở để đổi vị trí.":"In build mode, drag unlocked buildings to reposition them.",15,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,new Vector2(0,0),new Vector2(1,0),new Vector2(24,12),new Vector2(-24,58));
        }

        static string ProjectGold(long micro)=> (micro/1000000).ToString("N0",CultureInfo.InvariantCulture)+" G";
        static string ProjectBlock(string wire,bool vi)=>wire switch
        {
            "not-enough-gold"=>vi?"Chưa đủ vàng":"Not enough gold",
            "not-enough-materials"=>vi?"Chưa đủ vật liệu":"Not enough materials",
            "projects-maxed"=>vi?"Đã hoàn thành mọi dự án":"All projects complete",
            null=>vi?"Đủ điều kiện xây":"Ready to build",
            _=>wire
        };
        void OpenRestoration(bool confirm,SanctuaryEconomyDto accepted=null)
        {
            var s=host.Session?.State;if(s==null)return;bool vi=ui.Vietnamese;
            var q=BuildingProgressPolicy.Quote(s,NowMs);
            var panel=OpenModal("Sanctuary restoration",new Vector2(900,590));
            int appearance=BuildingProgressPolicy.HallAppearance(q.ProjectsBuilt);
            InventoryTitle(panel,vi?"Đại điện · Phục dựng":"Hall · Restoration",
                (vi?"Dự án đã hoàn thành ":"Projects completed ")+q.ProjectsBuilt+"/"+q.ProjectsMax+
                (vi?" · Diện mạo đại điện ":" · Hall appearance ")+appearance+"/3");
            if(q.NextProject==null)
                Write(panel,vi?"Đã hoàn thành tất cả dự án.":"All restoration projects complete.",24,Ink,FontStyle.Bold,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one,new Vector2(24,100),new Vector2(-24,-100));
            else
            {
                var sprite=Hybrid25DWorld.Active?Hybrid25DWorld.Current.HallArt:null;
                if(sprite!=null)
                {
                    var pic=Node("Hall art",panel);Pin(pic,new Vector2(1,1),new Vector2(-24,-100),new Vector2(205,180));
                    var img=pic.gameObject.AddComponent<Image>();img.sprite=sprite;img.preserveAspect=true;img.raycastTarget=false;
                }
                Write(panel,(vi?"Dự án kế tiếp: ":"Next project: ")+(vi?q.NextProject.NameVi:q.NextProject.Id.Replace('_',' ')),22,Ink,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-160),new Vector2(-246,-100));
                Write(panel,(vi?"Giá: ":"Price: ")+ProjectGold(q.NextProjectCostGoldMicro??0)+"\n"+(vi?"Đang có: ":"Available: ")+ProjectGold(s.Player.Gold.Micro),19,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-232),new Vector2(-246,-164));
                string needs=q.NextProjectMaterialEach==0?(vi?"Không cần vật liệu":"No materials required"):string.Join("  ·  ",System.Linq.Enumerable.Select(q.NextProjectMaterials,m=>ItemName(m.MaterialId,vi)+" "+m.Have+"/"+m.Required));
                Write(panel,needs,18,Ink,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-315),new Vector2(-24,-286));
                Write(panel,ProjectBlock(q.NextProjectBlockedBy,vi),18,Ink2,FontStyle.Bold,TextAnchor.UpperLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(24,-357),new Vector2(-24,-322));
                bool ready=q.NextProjectBlockedBy==null;
                bool unchanged=!confirm||BuildingProgressPolicy.SameProjectQuote(accepted,q);
                string label=confirm?(vi?"Xác nhận tiêu tài nguyên":"Confirm spending"):(vi?"Xây dự án tiếp theo":"Build next project");
                InventoryButton(panel,label,24,-382,852,62,()=>{
                    var latest=BuildingProgressPolicy.Quote(host.Session?.State,NowMs);
                    if(!BuildingProgressPolicy.SameProjectQuote(q,latest)||latest.NextProjectBlockedBy!=null)
                    {OpenRestoration(false);Hint("Chi phí hoặc điều kiện đã thay đổi","Cost or eligibility changed");return;}
                    if(!confirm){OpenRestoration(true,q);return;}
                    if(!BuildingProgressPolicy.SameProjectQuote(accepted,latest)){OpenRestoration(false);return;}
                    if(Send(id=>new BuildSanctuaryProjectCommand(id)))OpenRestoration(false);
                },ready&&unchanged,"build");
            }
            Write(panel,vi?"Đại điện đổi diện mạo sau 4 và 8 dự án. Không thay đổi sản xuất hay sức chứa.":"Hall appearance changes after 4 and 8 projects. No production or capacity effect.",16,Ink2,FontStyle.Normal,TextAnchor.MiddleCenter,new Vector2(0,0),new Vector2(1,0),new Vector2(24,70),new Vector2(-24,126));
            InventoryButton(panel,vi?"Quay lại xây dựng":"Back to construction",24,-526,410,44,OpenBuildingHub);
            InventoryButton(panel,vi?"Xem vật liệu":"View materials",450,-526,426,44,()=>OpenItems(0));
        }
    }
}
