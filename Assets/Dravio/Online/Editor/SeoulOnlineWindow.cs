using System.Globalization;
using Dravio.Online;
using UnityEditor;
using UnityEngine;

namespace Dravio.EditorTools
{
    public sealed class SeoulOnlineWindow : EditorWindow
    {
        string key="",email="",password="";
        SeoulSession session;
        Vector2 scroll;
        [MenuItem("Dravio/Online/Kiểm tra kết nối Seoul")]
        public static void Open()=>GetWindow<SeoulOnlineWindow>("Dravio Online");
        void OnEnable()=>EditorApplication.update+=Pump;
        void OnDisable(){EditorApplication.update-=Pump;session?.Dispose();session=null;key=email=password="";}
        void Pump(){if(session!=null){session.SetReachable(Application.internetReachability!=NetworkReachability.NotReachable);session.Tick(focusedWindow==this);Repaint();}}
        static string Gold(long n)=>(n/1000000m).ToString("0.######",CultureInfo.InvariantCulture)+" G";
        void OnGUI()
        {
            EditorGUILayout.LabelField("Dravio — Unity Online UO1",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Kiểm tra kết nối Seoul trực tiếp trong Unity. Chỉ đọc dữ liệu game từ máy chủ; không dùng hoặc sửa save cục bộ, scene và HUD hiện có. Dùng tài khoản Alpha đã xác minh.",MessageType.Info);
            if(EditorApplication.isPlayingOrWillChangePlaymode){EditorGUILayout.HelpBox("Dừng Play Mode để kiểm tra riêng phiên Online.",MessageType.Warning);return;}
            if(session==null)
            {
                key=EditorGUILayout.PasswordField("Publishable key",key);
                if(!SeoulWire.ValidKey(key))EditorGUILayout.LabelField("Dùng khóa sb_publishable_ của Dravio Seoul.");
                using(new EditorGUI.DisabledScope(!SeoulWire.ValidKey(key)))
                    if(GUILayout.Button("Khởi tạo kết nối")){session=new SeoulSession(key);key="";session.Probe();}
                return;
            }
            EditorGUILayout.LabelField("Trạng thái",session.Phase.ToString());
            EditorGUILayout.LabelField(session.Message,EditorStyles.wordWrappedLabel);
            using(new EditorGUI.DisabledScope(session.Busy))
            {
                if(session.Phase==OnlinePhase.Preflight&&GUILayout.Button("Kiểm tra kết nối"))session.Probe();
                if(session.Phase==OnlinePhase.ServerSelect&&GUILayout.Button("Vào S01 — Khởi Nguyên"))session.EnterServer(OnlineEntryPolicy.ServerId);
                if(session.Phase==OnlinePhase.Login)
                {
                    email=EditorGUILayout.TextField("Email",email);
                    password=EditorGUILayout.PasswordField("Mật khẩu",password);
                    if(GUILayout.Button("Đăng nhập")){session.SignIn(email,password);password="";}
                }
                if(session.Phase==OnlinePhase.Occupied||session.Phase==OnlinePhase.SessionEnded)
                    if(session.CanTakeover&&GUILayout.Button("Chơi trên thiết bị này")&&EditorUtility.DisplayDialog("Chuyển quyền chơi","Phiên chơi cũ sẽ mất quyền. Tiếp tục?","Chuyển","Hủy"))session.Takeover();
                if(session.Phase==OnlinePhase.Ready||session.Phase==OnlinePhase.Reconnecting)
                    if(GUILayout.Button("Đọc lại từ máy chủ"))session.Refresh();
                if(session.Phase!=OnlinePhase.Login&&GUILayout.Button("Đăng xuất thiết bị này"))session.SignOut();
                if(session.Phase==OnlinePhase.Login&&GUILayout.Button("Đổi khóa kết nối")){session.Dispose();session=null;password="";return;}
            }
            if(session.Busy)EditorGUILayout.LabelField("Đang xử lý...");
            var w=session.World;
            if(w==null)return;
            if(session.Phase!=OnlinePhase.Ready)EditorGUILayout.HelpBox("Dữ liệu xác nhận gần nhất, không phải trạng thái hiện thời.",MessageType.Warning);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Vàng đã lưu",Gold(w.GoldMicro));
            EditorGUILayout.LabelField("Vàng có thể nhận",Gold(w.AvailableMicro));
            EditorGUILayout.LabelField("Sức chứa",w.Occupied+"/"+w.Capacity);
            EditorGUILayout.LabelField("Đá ấm",w.WarmUnlocked?"Đã mở":"Chưa mở");
            EditorGUILayout.LabelField("Bờ hồ",w.PondUnlocked?"Đã mở":"Chưa mở");
            EditorGUILayout.LabelField("Trứng",w.EggStatus);
            foreach(var d in w.Dragons)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(d.Nickname??d.Species,EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Sinh cảnh",d.Habitat??"Kho");
                EditorGUILayout.LabelField("Tăng trưởng",d.Xp+"/"+d.Growth);
                EditorGUILayout.LabelField("Gắn kết",d.Bond.ToString());
                EditorGUILayout.LabelField("Sản xuất",d.Producing?"Có":"Không");
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
