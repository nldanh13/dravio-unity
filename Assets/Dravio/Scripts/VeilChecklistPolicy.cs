using System.Collections.Generic;
using Dravio.Domain;

namespace Dravio
{
    /// <summary>Where a checklist row's "go to" arrow leads (spec 3.5).</summary>
    public enum ChecklistGoTo { None, Guide, Eggs, Build, Care, Research }

    /// <summary>
    /// The locked-veil card of Docs/DRAVIO_UI_UX_DESIGN_SPEC.md 3.5: the next stage, its conditions as [✓]/[ ] rows with
    /// numbers, a go-to for each missing one, and the footer state. Plain C#; reads <see cref="SanctuaryStageEvaluator"/>.
    /// </summary>
    public static class VeilChecklistPolicy
    {
        public readonly struct Row
        {
            public readonly string Label;public readonly int Current,Required;public readonly bool Met;public readonly ChecklistGoTo GoTo;
            public Row(string label,int current,int required,bool met,ChecklistGoTo go){Label=label;Current=current;Required=required;Met=met;GoTo=go;}
            public string Text=>(Met?"[✓] ":"[ ] ")+Label+(Required>1||Current>1?": "+System.Math.Min(Current,Required)+" / "+Required:"");
        }

        public enum Footer { Locked, Ready, OpensByItself, AllOpen }

        public sealed class Card
        {
            public SanctuaryStage Stage;public string Title,Lore,Note;public List<Row> Rows=new List<Row>();public Footer Footer;
            public string FooterText;
        }

        public static ChecklistGoTo GoToOf(string requirementId)
        {
            if(requirementId==null)return ChecklistGoTo.None;
            if(requirementId=="level")return ChecklistGoTo.Guide;
            if(requirementId.StartsWith("built:") || requirementId.EndsWith("_plots"))return ChecklistGoTo.Build;
            if(requirementId.StartsWith("research:"))return ChecklistGoTo.Research;
            if(requirementId=="feed" || requirementId=="health")return ChecklistGoTo.Care;
            return ChecklistGoTo.Eggs; // dragons, species, elements, adults, rarity
        }

        public static string NameEn(SanctuaryStage s)=>s switch
        {
            SanctuaryStage.Act0_FirstEgg=>"The first egg",SanctuaryStage.Act0B_FirstHome=>"The first home",
            SanctuaryStage.Act1A_MeadowCompanion=>"Meadow companion",SanctuaryStage.Act1B_Greenhouse=>"The greenhouse",
            SanctuaryStage.Act2A_CoastalMangrove=>"Sand shore & mangroves",SanctuaryStage.Act2B_CoralReef=>"Coral lagoon",
            SanctuaryStage.Act3_AbyssCrystal=>"Crystal abyss",SanctuaryStage.Act4A_SunGateWindmill=>"Sun gate & windmill isle",
            SanctuaryStage.Act4B_TwinSkyIslands=>"Twin sky isles",SanctuaryStage.Act5_AstralPortal=>"Astral portal",
            _=>"Ruined plateau & full view",
        };

        /// <summary>One line of the Lost Migration story for the realm behind each veil.</summary>
        public static string Lore(string veilId,bool vi)=>veilId switch
        {
            "Veil_Zone2_Upper"=>vi?"Dưới lớp mây phía Tây, dòng nước cổ bị tắc. Đàn rồng nước từng về đây mỗi mùa.":"West, under the clouds, an ancient stream lies blocked. Water dragons once returned here every season.",
            "Veil_Zone2_Abyss"=>vi?"Ánh pha lê le lói dưới vực sâu. Chỉ một hệ sinh thái nước vững mạnh mới chạm tới được.":"Crystal light glimmers in the abyss. Only a strong water ecosystem can reach it.",
            "Veil_Zone3_Sky"=>vi?"Cổng Mặt Trời còn ngủ. Khi nó thức dậy, gió trời sẽ thổi tan mây trên các đảo bay.":"The Sun Gate sleeps. When it wakes, the sky wind will clear the floating isles.",
            "Veil_Zone4_Ruins"=>vi?"Sương dày phủ cao nguyên đổ nát, nơi cuộc di cư năm xưa dừng lại.":"Thick mist hides the ruined plateau, where the old migration stopped.",
            _=>vi?"Mây còn che vùng này.":"Clouds still cover this realm.",
        };

        /// <summary>
        /// Card for a tapped veil (or a locked realm). It always shows the next stage: conditions are met one stage at a
        /// time; when the tapped veil belongs to a later stage, <see cref="Card.Note"/> says so.
        /// </summary>
        public static Card For(SanctuaryProgressSnapshot snapshot,SanctuaryStage shown,string veilId,bool vi)
        {
            var card=new Card();
            if(shown>=SanctuaryStageEvaluator.Last)
            {
                card.Stage=shown;card.Title=vi?"Toàn bộ thế giới đã mở":"The whole world is open";card.Lore="";card.Footer=Footer.AllOpen;
                card.FooterText=vi?"Mọi vùng đã được khai mở":"Every realm is open";
                return card;
            }
            var next=(SanctuaryStage)((int)shown+1);
            card.Stage=next;
            card.Title=vi?SanctuaryStageEvaluator.NameVi(next):NameEn(next);
            card.Lore=Lore(veilId,vi);
            foreach(var r in SanctuaryStageEvaluator.Requirements(next,snapshot))
                card.Rows.Add(new Row(r.Label(vi),r.Current,r.Required,r.Met,r.Met?ChecklistGoTo.None:GoToOf(r.Id)));
            SanctuaryStage? target=null;
            if(veilId!=null)
                foreach(var st in SanctuaryStageEvaluator.All)
                    if(st>shown && SanctuaryStageEvaluator.VeilOfGate(st)==veilId){target=st;break;}
            if(target.HasValue && target.Value>next)
                card.Note=vi?"Mây này tan ở chặng \""+SanctuaryStageEvaluator.NameVi(target.Value)+"\". Trước hết cần mở chặng dưới đây."
                            :"This cloud clears at \""+NameEn(target.Value)+"\". Open the stage below first.";
            bool met=SanctuaryStageEvaluator.PrerequisitesMet(next,snapshot);
            bool gated=SanctuaryStageEvaluator.RequiresGate(next);
            card.Footer=!met?Footer.Locked:gated?Footer.Ready:Footer.OpensByItself;
            card.FooterText=card.Footer switch
            {
                Footer.Locked=>vi?"Hoàn thành các điều kiện trên để khai mở":"Complete the conditions above to open",
                Footer.Ready=>vi?"Vén mây & Khai mở vùng":"Clear the clouds & open the realm",
                _=>vi?"Đã đủ điều kiện: chặng này tự mở":"All met: this stage opens by itself",
            };
            return card;
        }

        /// <summary>Domain world that opens with a gated stage ("ocean" at Act2A, "sky" at Act4A), or null.</summary>
        public static string ZoneOf(SanctuaryStage stage)=>stage switch
        {
            SanctuaryStage.Act2A_CoastalMangrove=>"ocean",
            SanctuaryStage.Act4A_SunGateWindmill=>"sky",
            _=>null,
        };
    }
}
