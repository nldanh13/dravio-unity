using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// Running-tasks list under the top-left sanctuary badge (<see cref="ActiveTaskPolicy"/>): expedition, nest egg and
    /// active care cases, one row each with a countdown and thin progress bar. A header chip folds the list.
    /// Tapping a row frames the dragon when it is on the island and opens the modal that owns the action
    /// (Manage for expeditions, Nest for eggs, Care for cases); nothing is claimed from here.
    /// </summary>
    public sealed partial class CornerHud
    {
        const float TaskWidth=300f,TaskHeader=34f,TaskRow=50f;
        RectTransform taskPanel;
        Text taskHeaderText,taskFoldText;
        readonly List<(GameObject go,Image bg,Text title,Text status,Image fill)> taskRows=new List<(GameObject,Image,Text,Text,Image)>();
        readonly List<ActiveTaskPolicy.Row> taskData=new List<ActiveTaskPolicy.Row>();
        bool tasksFolded;
        float nextTaskRefresh;

        void BuildActiveTasks()
        {
            taskPanel=Node("Active tasks",root);
            Pin(taskPanel,new Vector2(0,1),new Vector2(Margin,-Margin-76-8),new Vector2(TaskWidth,TaskHeader));

            var header=Panel("Header",taskPanel,Parchment);
            Pin(header,new Vector2(0,1),Vector2.zero,new Vector2(TaskWidth,TaskHeader));
            header.gameObject.AddComponent<Button>().onClick.AddListener(()=>{tasksFolded=!tasksFolded;nextTaskRefresh=0;});
            header.gameObject.AddComponent<Dravio.UI.DravioPressFeedback>();
            taskHeaderText=Label(header,14,Ink,TextAnchor.MiddleLeft,FontStyle.Bold);
            taskHeaderText.rectTransform.offsetMin=new Vector2(12,2);taskHeaderText.rectTransform.offsetMax=new Vector2(-70,-2);
            taskFoldText=Label(header,12,Ink2,TextAnchor.MiddleRight,FontStyle.Normal);
            taskFoldText.rectTransform.offsetMax=new Vector2(-10,-2);

            for(int i=0;i<ActiveTaskPolicy.MaxRows;i++)
            {
                int index=i;
                var row=Panel("Task "+i,taskPanel,Parchment);
                Pin(row,new Vector2(0,1),new Vector2(0,-TaskHeader-6-i*(TaskRow+4)),new Vector2(TaskWidth,TaskRow));
                var bg=row.GetComponent<Image>();
                row.gameObject.AddComponent<Button>().onClick.AddListener(()=>OpenTask(index));
                row.gameObject.AddComponent<Dravio.UI.DravioPressFeedback>();

                var title=Label(row,14,Ink,TextAnchor.UpperLeft,FontStyle.Bold);
                var tr=title.rectTransform;tr.offsetMin=new Vector2(12,TaskRow/2-6);tr.offsetMax=new Vector2(-10,-5);
                var status=Label(row,13,Ink2,TextAnchor.LowerLeft,FontStyle.Normal);
                var sr=status.rectTransform;sr.offsetMin=new Vector2(12,12);sr.offsetMax=new Vector2(-10,-TaskRow/2+6);

                var track=Node("Bar",row);
                track.anchorMin=new Vector2(0,0);track.anchorMax=new Vector2(1,0);track.pivot=new Vector2(.5f,0);
                track.offsetMin=new Vector2(12,6);track.offsetMax=new Vector2(-12,12);
                var tb=track.gameObject.AddComponent<Image>();tb.sprite=rounded;tb.type=Image.Type.Sliced;tb.color=C(DravioUiTokens.SurfaceLocked);
                tb.raycastTarget=false;
                var fillNode=Node("Fill",track);Stretch(fillNode);
                var fill=fillNode.gameObject.AddComponent<Image>();fill.sprite=rounded;fill.type=Image.Type.Sliced;fill.raycastTarget=false;

                row.gameObject.SetActive(false);
                taskRows.Add((row.gameObject,bg,title,status,fill));
            }
            taskPanel.gameObject.SetActive(false);
        }

        void RefreshActiveTasks()
        {
            if(taskPanel==null)return;
            var s=host.Session?.State;
            bool modal=!ui.Collapsed || ModalOpen;
            if(s==null || modal || hud.BuildModeOn || cozy.Busy){taskPanel.gameObject.SetActive(false);return;}
            // Countdowns show whole seconds: four refreshes a second is plenty.
            if(Time.unscaledTime<nextTaskRefresh && taskPanel.gameObject.activeSelf)return;
            nextTaskRefresh=Time.unscaledTime+.25f;

            bool vi=ui.Vietnamese;
            taskData.Clear();
            taskData.AddRange(ActiveTaskPolicy.Rows(s,NowMs,vi));
            taskPanel.gameObject.SetActive(taskData.Count>0);
            if(taskData.Count==0)return;

            taskHeaderText.text=ActiveTaskPolicy.Header(taskData,vi);
            taskFoldText.text=tasksFolded?(vi?"Mở":"Show"):(vi?"Thu gọn":"Hide");
            // Rows stop above whatever sits below the list on this canvas (care bar, dock on narrow screens; 540 high on phones).
            int fit=Mathf.Max(1,Mathf.FloorToInt((root.rect.height-(Margin+76+8)-TaskHeader-6-TaskFloor()-8)/(TaskRow+4)));
            int visible=tasksFolded?0:Mathf.Min(taskData.Count,fit);
            // The panel rect covers the visible rows so island labels reserved against it keep off them too.
            taskPanel.sizeDelta=new Vector2(TaskWidth,TaskHeader+(visible>0?6+visible*(TaskRow+4)-4:0));
            for(int i=0;i<taskRows.Count;i++)
            {
                var r=taskRows[i];
                bool shown=i<visible;
                r.go.SetActive(shown);
                if(!shown)continue;
                var d=taskData[i];
                r.title.text=d.Title;
                r.status.text=d.Status;
                r.status.color=d.Ready?Ink:Ink2;
                r.bg.color=d.Ready?C(DravioUiTokens.ActionUnlockGold,.96f):Parchment;
                r.fill.color=d.Ready?C(DravioUiTokens.StatusSuccess):C(DravioUiTokens.ActionTealPrimary);
                ((RectTransform)r.fill.transform).anchorMax=new Vector2(Mathf.Clamp01(d.Progress),1);
            }
        }

        /// <summary>Height from the bottom taken by the care bar / dock when they overlap the list's columns.</summary>
        float TaskFloor()
        {
            float floor=0f;
            var c=new Vector3[4];
            foreach(var panel in new[]{careBar,actions})
            {
                if(panel==null || !panel.gameObject.activeInHierarchy)continue;
                panel.GetWorldCorners(c);
                Vector2 min=root.InverseTransformPoint(c[0]),max=root.InverseTransformPoint(c[2]);
                // root is stretched with a centred pivot: convert to "from the left / from the bottom".
                float left=min.x-root.rect.xMin,top=max.y-root.rect.yMin;
                if(left<Margin+TaskWidth+8f)floor=Mathf.Max(floor,top);
            }
            return floor;
        }

        void OpenTask(int index)
        {
            if(index<0 || index>=taskData.Count)return;
            var t=taskData[index];
            var s=host.Session?.State;
            var d=t.FocusUid!=null&&s!=null?s.FindDragon(t.FocusUid):null;
            // Frame only dragons standing in a zone: an expedition traveller is away from the island.
            if(d!=null && d.Location.Kind==Dravio.Domain.LocationKind.Zone && living!=null)living.FocusDragon(t.FocusUid);
            switch(t.Kind)
            {
                case ActiveTaskPolicy.Kind.Expedition:OpenExpedition();break;
                case ActiveTaskPolicy.Kind.Egg:OpenNest(0);break;
                case ActiveTaskPolicy.Kind.Care:Open(HudPage.Care);break;
            }
        }
    }
}
