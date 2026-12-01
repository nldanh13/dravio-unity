using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dravio.Character;
using Dravio.Character.Integration;
using Dravio.EnvironmentArt;
using Dravio.Online;
using Dravio.Platform.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>Native, server-only pilot UI over the existing scenery. Never creates a local GameSession.
    /// Presentation frames are disposable; every gameplay command goes through SeoulSession.</summary>
    [DisallowMultipleComponent]
    public sealed class OnlineSanctuaryPilot : MonoBehaviour
    {
        public DragonVisualManager visuals;
        public SanctuaryLocationData locations;
        SeoulSession session;
        SanctuaryDragonSync sync;
        Canvas canvas;
        RectTransform safe,content;
        Font font;
        Text status;
        ScrollRect scroll;
        ServerWorld displayed;
        OnlinePhase lastPhase=(OnlinePhase)(-1);
        bool lastBusy,lastCanAct,paused,dirty=true;
        string confirmation;
        Rect lastSafe;
        string selected,partner,visualWarning="";
        static readonly Color Dark=new Color(.075f,.14f,.11f,.96f),Cream=new Color(.96f,.91f,.79f),Gold=new Color(.88f,.74f,.42f),Green=new Color(.29f,.43f,.22f);
        static string G(long v)=>(v/1000000m).ToString("0.######",CultureInfo.InvariantCulture)+" G";
        static string DragonName(ServerDragon d)=>d.Nickname??(d.Species=="emberling"?"Hỏa Long Nhí":d.Species=="sprout"?"Mầm Long Nhí":d.Species);
        static string Habitat(string h)=>h==null?"Kho":h=="origin_meadow"?"Đồng cỏ":h=="origin_warm_rocks"?"Đá ấm":"Bờ hồ";
        void Start()
        {
            if(FindAnyObjectByType<DravioSessionHost>(FindObjectsInactive.Include)!=null)
            {
                Debug.LogError("[Dravio Online] Refusing mixed local/online scene.");
                enabled=false;return;
            }
            if(visuals==null||visuals.catalog==null||locations==null)
            {
                Debug.LogError("[Dravio Online] Missing visual catalog or location data.");
                enabled=false;return;
            }
            sync=new SanctuaryDragonSync(visuals);
            if(Application.isMobilePlatform)
            {
                Application.targetFrameRate=30;
                Screen.autorotateToPortrait=false;Screen.autorotateToPortraitUpsideDown=false;
                Screen.autorotateToLandscapeLeft=true;Screen.autorotateToLandscapeRight=true;Screen.orientation=ScreenOrientation.AutoRotation;
            }
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(FindAnyObjectByType<EventSystem>()==null)
            {
                var e=new GameObject("Online EventSystem",typeof(EventSystem));
                e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var root=new GameObject("Dravio Online HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=800;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            safe=Node("Safe area",root.transform);
            FitSafe();
            // Right-side action panel leaves the native 3D world visible.
            var panel=Node("Online panel",safe);
            panel.anchorMin=new Vector2(.64f,0);panel.anchorMax=Vector2.one;panel.offsetMin=new Vector2(4,8);panel.offsetMax=new Vector2(-8,-8);
            panel.gameObject.AddComponent<Image>().color=Dark;
            var layout=panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding=new RectOffset(12,12,10,10);layout.spacing=5;layout.childForceExpandHeight=false;layout.childForceExpandWidth=true;
            Label(panel,"DRAVIO • ONLINE ALPHA",24,38,Gold);
            status=Label(panel,"",16,58,Cream);
            var area=Node("Actions scroll",panel);var flex=area.gameObject.AddComponent<LayoutElement>();flex.flexibleHeight=1;flex.minHeight=80;
            scroll=area.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            var viewport=Node("Viewport",area);Stretch(viewport);viewport.gameObject.AddComponent<Image>().color=new Color(1,1,1,.015f);viewport.gameObject.AddComponent<RectMask2D>();
            content=Node("Content",viewport);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=Vector2.zero;
            var group=content.gameObject.AddComponent<VerticalLayoutGroup>();group.spacing=6;group.childForceExpandHeight=false;group.childForceExpandWidth=true;
            var fitter=content.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport=viewport;scroll.content=content;
            Rebuild();
        }
        static RectTransform Node(string name,Transform parent)
        {
            var obj=new GameObject(name,typeof(RectTransform));var rt=(RectTransform)obj.transform;rt.SetParent(parent,false);return rt;
        }
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;}
        void FitSafe()
        {
            if(safe==null||Screen.width<=0||Screen.height<=0)return;
            lastSafe=Screen.safeArea;safe.anchorMin=new Vector2(lastSafe.xMin/Screen.width,lastSafe.yMin/Screen.height);
            safe.anchorMax=new Vector2(lastSafe.xMax/Screen.width,lastSafe.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;
        }
        Text Label(Transform parent,string value,int size,int height,Color color)
        {
            var t=Node("Label",parent).gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.color=color;t.text=value;t.alignment=TextAnchor.MiddleLeft;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;
            t.gameObject.AddComponent<LayoutElement>().minHeight=height;return t;
        }
        void Info(string value,int height=32)=>Label(content,value,16,height,Cream);
        Button ActionButton(string title,Action click,bool enabled=true)
        {
            var rt=Node(title,content);var img=rt.gameObject.AddComponent<Image>();img.color=Green;
            var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=img;button.interactable=enabled;
            var colors=button.colors;colors.normalColor=Color.white;colors.disabledColor=new Color(.52f,.52f,.52f,.85f);button.colors=colors;
            rt.gameObject.AddComponent<LayoutElement>().minHeight=48;
            var label=Node("Text",rt).gameObject.AddComponent<Text>();Stretch(label.rectTransform);label.font=font;label.fontSize=16;label.color=Cream;label.text=title;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
            button.onClick.AddListener(()=>click());return button;
        }
        void ConfirmButton(string title,string detail,Action click,bool enabled=true)
        {
            if(confirmation==title)
            {
                Info(detail,58);
                ActionButton("Xác nhận · "+title,()=>{confirmation=null;click();dirty=true;},enabled);
                ActionButton("Hủy",()=>{confirmation=null;dirty=true;});
            }
            else ActionButton(title,()=>{confirmation=title;dirty=true;},enabled);
        }
        InputField Field(string hint,bool secret=false,string initial="")
        {
            var go=DefaultControls.CreateInputField(new DefaultControls.Resources());
            go.name=hint;go.transform.SetParent(content,false);go.AddComponent<LayoutElement>().minHeight=48;
            var f=go.GetComponent<InputField>();f.textComponent.font=font;f.textComponent.fontSize=17;f.textComponent.color=Color.black;
            var p=f.placeholder as Text;if(p!=null){p.font=font;p.fontSize=16;p.text=hint;}
            f.contentType=secret?InputField.ContentType.Password:InputField.ContentType.Standard;f.text=initial;
            return f;
        }
        void Update()
        {
            if(canvas==null)return;
            if(Screen.safeArea!=lastSafe)FitSafe();
            if(session==null)return;
            session.SetReachable(Application.internetReachability!=NetworkReachability.NotReachable);
            session.Tick(!paused&&Application.isFocused);
            var w=session.World;
            if(w!=displayed||session.Phase!=lastPhase||session.Busy!=lastBusy||session.CanAct!=lastCanAct||dirty)
                Rebuild();
            status.text=session.Phase+" • "+session.Message+(session.Busy?"\nĐang xử lý…":"");
        }
        void OnApplicationPause(bool value){paused=value;if(!value&&session!=null)session.Refresh();}
        void OnApplicationFocus(bool value){if(value&&session!=null)session.Refresh();}
        void OnDestroy(){sync?.Clear();session?.Dispose();session=null;}
        void Rebuild()
        {
            dirty=false;
            if(content==null)return;
            foreach(Transform c in content){c.gameObject.SetActive(false);Destroy(c.gameObject);}
            if(session==null)
            {
                status.text="Kết nối dự án Seoul";
                Info("Bản Alpha Unity · chỉ dùng publishable key.",48);
                var key=Field("sb_publishable_…",true);
                ActionButton("Kết nối",()=>{
                    if(!SeoulWire.ValidKey(key.text)){status.text="Khóa không hợp lệ. Không dùng secret key.";return;}
                    session=new SeoulSession(key.text);key.text="";dirty=true;
                });
                return;
            }
            var w=session.World;var phase=session.Phase;
            if(w!=displayed){displayed=w;Render(w);confirmation=null;}
            if(lastPhase!=phase)confirmation=null;
            lastPhase=phase;lastBusy=session.Busy;lastCanAct=session.CanAct;
            status.text=phase+" • "+session.Message;
            if(phase==OnlinePhase.Login)
            {
                var email=Field("Email đã xác minh");var password=Field("Mật khẩu",true);
                ActionButton("Đăng nhập",()=>{session.SignIn(email.text,password.text);password.text="";},!session.Busy);
                ActionButton("Đổi khóa",()=>{session.Dispose();session=null;displayed=null;selected=partner=null;Render(null);Rebuild();},!session.Busy);
                return;
            }
            if(phase==OnlinePhase.Occupied||phase==OnlinePhase.SessionEnded)
            {
                Info("Tài khoản đang dùng ở phiên khác. Nhấn để chuyển quyền chơi.",64);
                ConfirmButton("Chuyển quyền chơi","Thiết bị cũ sẽ mất quyền chơi.",()=>session.Takeover(),!session.Busy);
            }
            if(w!=null)
            {
                bool act=session.CanAct;
                Info("Vàng: "+G(w.GoldMicro)+" • "+w.Occupied+"/"+w.Capacity,42);
                Info("Có thể nhận: "+G(w.AvailableMicro));ActionButton("Thu hoạch",()=>session.Collect(),act&&w.AvailableMicro>0);
                if(!act)Info("Đang khóa lệnh. Chờ kết nối và dữ liệu xác nhận.",52);
                if(!string.IsNullOrEmpty(visualWarning))Info(visualWarning,56);
                if(!string.IsNullOrEmpty(session.LastAction))Info(session.LastAction,38);
                Info("Khu Khởi Nguyên",32);
                if(!w.EmberProfile)ActionButton("Đọc hồ sơ Emberling",()=>session.Discover("origin_warm_rocks","profile"),act);
                if(!w.ThermalDiscovered)ActionButton("Khảo sát Đá ấm",()=>session.Discover("origin_warm_rocks","survey"),act&&w.EmberProfile);
                if(!w.WarmUnlocked)ActionButton("Mở Đá ấm",()=>session.Discover("origin_warm_rocks","unlock"),act&&w.ThermalDiscovered);
                if(!w.AquaticDiscovered)ActionButton("Khảo sát Bờ hồ",()=>session.Discover("origin_pondbank","survey"),act);
                if(!w.PondUnlocked)ActionButton("Mở Bờ hồ",()=>session.Discover("origin_pondbank","unlock"),act&&w.AquaticDiscovered);
                Info("Rồng của bạn",34);
                if(!w.Dragons.Any(d=>d.Id==selected))selected=w.Dragons.FirstOrDefault()?.Id;
                foreach(var d in w.Dragons)
                {
                    string id=d.Id;ActionButton((id==selected?"✓ ":"")+DragonName(d)+" · "+Habitat(d.Habitat),()=>{selected=id;dirty=true;});
                }
                var current=w.Dragons.FirstOrDefault(d=>d.Id==selected);
                if(current!=null)
                {
                    string id=current.Id;
                    Info("Gắn kết "+current.Bond+" · Tăng trưởng "+current.Xp+"/"+current.Growth,42);
                    Info("Thế hệ "+current.Lineage+" · "+string.Join(" ",current.Genes.Values),35);
                    var name=Field("Tên rồng",false,current.Nickname??"");
                    ActionButton("Đổi tên",()=>session.Rename(id,name.text),act);
                    ActionButton("Vuốt ve",()=>session.Care(id,true),act&&current.PetWait==0);
                    ActionButton("Cho ăn (luật Alpha)",()=>session.Care(id,false),act&&current.FeedWait==0);
                    ActionButton("Đưa về kho",()=>session.Place(id,null,false),act&&current.Habitat!=null);
                    if(current.Habitat!=null)ActionButton(current.Producing?"Dừng sản xuất":"Bật sản xuất",()=>session.Place(id,current.Habitat,!current.Producing),act);
                    ActionButton("Đến Đồng cỏ",()=>session.Place(id,"origin_meadow",current.Producing),act&&current.Species!="magma");
                    ActionButton("Đến Đá ấm",()=>session.Place(id,"origin_warm_rocks",current.Producing),act&&w.WarmUnlocked&&current.Species!="sprout");
                    ActionButton("Đến Bờ hồ",()=>session.Place(id,"origin_pondbank",current.Producing),act&&w.PondUnlocked&&current.Species=="sprout");
                }
                Info("Tổ ấp Starter",34);
                if(w.EggStatus=="available")ActionButton("Mua trứng Sproutling · 100 G",()=>session.BuyStarter(),act&&w.GoldMicro>=100000000);
                else if(w.EggStatus=="incubating")
                {
                    Info("Còn "+Math.Ceiling(w.EggWait/1000.0)+" giây (lần đồng bộ cuối)");
                    ActionButton("Nở vào Đồng cỏ",()=>session.HatchStarter("origin_meadow"),act&&w.EggWait==0&&w.Occupied<w.Capacity);
                    ActionButton("Nở vào kho",()=>session.HatchStarter(null),act&&w.EggWait==0);
                }
                else Info("Đã nhận Sproutling");
                Info("Lai tạo",34);
                if(w.BreedEggId!=null)
                {
                    Info("Trứng "+w.BreedSpecies+" · còn "+Math.Ceiling(w.BreedWait/1000.0)+" giây");
                    ActionButton("Nhận rồng lai vào kho",()=>session.HatchBreed(null),act&&w.BreedWait==0);
                }
                else if(current!=null)
                {
                    foreach(var d in w.Dragons.Where(d=>d.Id!=current.Id))
                    {
                        string id=d.Id;ActionButton((partner==id?"✓ ":"")+"Chọn bố/mẹ: "+DragonName(d),()=>{partner=id;dirty=true;});
                    }
                    var mate=w.Dragons.FirstOrDefault(d=>d.Id==partner&&d.Id!=current.Id);
                    if(mate!=null)
                    {
                        bool related=current.Parents.Contains(mate.Id)||current.Grandparents.Contains(mate.Id)||mate.Parents.Contains(current.Id)||mate.Grandparents.Contains(current.Id)||current.Parents.Intersect(mate.Parents).Any()||current.Grandparents.Intersect(mate.Grandparents).Any();
                        long fee=(current.Species=="amberhorn"||mate.Species=="amberhorn")?1500:current.Species=="magma"||mate.Species=="magma"?350:80;
                        Info(related?"Không thể lai do huyết thống.":"Phí lai: "+fee+" G",38);
                        ActionButton("Xác nhận lai tạo",()=>session.Breed(current.Id,mate.Id),act&&!related&&current.Xp==current.Growth&&mate.Xp==mate.Growth&&current.BreedWait==0&&mate.BreedWait==0&&w.GoldMicro>=fee*1000000);
                    }
                }
                ActionButton("Đồng bộ lại",()=>session.Refresh(),!session.Busy);
            }
            Info("Các chức năng Unity chưa có API (cửa hàng, xây dựng, thám hiểm, chiến đấu...) không xuất hiện trong Alpha này.",72);
            ActionButton("Đăng xuất",()=>session.SignOut(),!session.Busy);
            ConfirmButton("Đăng xuất mọi thiết bị","Các phiên đăng nhập khác cũng sẽ bị thu hồi.",()=>session.SignOut(true),!session.Busy);
        }
        void Render(ServerWorld w)
        {
            if(sync==null)return;
            var frames=new List<SanctuaryDragonFrame>();var used=new HashSet<string>();visualWarning="";
            if(w!=null)
            {
                foreach(var d in w.Dragons.OrderBy(d=>d.Id,StringComparer.Ordinal))
                {
                    if(d.Habitat==null)continue;
                    var sp=locations.SpawnPointsIn(d.Habitat).FirstOrDefault(p=>(string.IsNullOrEmpty(p.medium)||p.medium=="ground")&&!used.Contains(p.id)&&locations.IsWalkable(p.Position,d.Habitat));
                    if(sp==null){visualWarning="Một số rồng chưa có điểm đặt 3D phù hợp; vẫn hiển thị trong danh sách.";continue;}
                    used.Add(sp.id);
                    var stage=d.Xp>=d.Growth?DragonVisualStage.Adult:d.Xp*100>=d.Growth*35?DragonVisualStage.Juvenile:DragonVisualStage.Baby;
                    frames.Add(new SanctuaryDragonFrame{uid=d.Id,speciesId=d.Species,variantId=d.Mutation,stage=stage,
                        genotype=d.Genes.Select(g=>new GenotypeEntry(g.Key,g.Value)).ToArray(),visible=true,position=sp.Position,rotation=sp.Rotation,locomotion=DragonLocomotion.Idle});
                }
            }
            var report=sync.Sync(frames);
            if(report.failed>0)visualWarning="Thiếu model hoặc điểm đặt cho một số rồng. Dữ liệu máy chủ vẫn nguyên vẹn.";
        }
    }
}
