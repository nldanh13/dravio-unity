using System;
using System.IO;
using Dravio.Online;
using UnityEditor;
using UnityEngine;

namespace Dravio.EditorTools
{
    public sealed class OnlineClientSetup : EditorWindow
    {
        // Public project identity only. Git-ignored local build input; packaged in every Online player.
        public const string PathName="Assets/Dravio/Resources/DravioOnlineConfig.txt";
        string key="";
        string feedback="";
        [MenuItem("Dravio/Online/Cấu hình kết nối (một lần)")]
        public static void Open()=>GetWindow<OnlineClientSetup>("Dravio Online Setup");
        public static bool Configured()
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(PathName);
            return asset!=null&&SeoulWire.ValidKey(asset.text.Trim());
        }
        void OnDisable(){key="";}
        void OnGUI()
        {
            EditorGUILayout.LabelField("S01 — Khởi Nguyên · Asia Seoul",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Chỉ dùng publishable key của dự án Seoul. Khóa này được đóng gói trong client, không phải mật khẩu. Không nhập service_role hoặc secret key. Người chơi sẽ không phải nhập khóa API.",MessageType.Info);
            EditorGUILayout.LabelField(Configured()?"Đã cấu hình máy build":"Chưa cấu hình máy build");
            key=EditorGUILayout.PasswordField("Publishable key",key);
            using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode||!SeoulWire.ValidKey(key.Trim())))
            {
                if(GUILayout.Button("Lưu cấu hình client"))
                {
                    try
                    {
                        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathName));
                        File.WriteAllText(PathName,key.Trim(),new System.Text.UTF8Encoding(false));
                        AssetDatabase.ImportAsset(PathName,ImportAssetOptions.ForceSynchronousImport);
                        feedback=Configured()?"Đã lưu cấu hình.":"Không import được cấu hình.";
                    }
                    catch{feedback="Không ghi được cấu hình client.";}
                    finally{key="";}
                }
            }
            if(!string.IsNullOrEmpty(feedback))EditorGUILayout.HelpBox(feedback,MessageType.None);
            if(GUILayout.Button("Mở trang API Keys"))Application.OpenURL("https://supabase.com/dashboard/project/ecyszmbcymvuftfdwiyk/settings/api-keys");
        }
    }
}
