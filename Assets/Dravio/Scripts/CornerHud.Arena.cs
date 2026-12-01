using System.Collections.Generic;
using Dravio.Domain;
using Dravio.Domain.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio
{
    /// <summary>
    /// PvE arena modal (Docs/U7.1_TURN_BASED_BATTLE.md), three steps in the shared modal frame: pick a stage (15 stages,
    /// 3 chapters, stars and locks), pick 1–3 dragons (a blocked dragon says why), then play the fight turn by turn with
    /// the legal skill buttons. A win is claimed with <see cref="ClaimBattleCommand"/>; the Domain replays the fight before
    /// paying. Texts and rules: <see cref="BattleUiPolicy"/>.
    /// </summary>
    public sealed partial class CornerHud
    {
        enum ArenaStep { Stages, Team, Fight }
        ArenaStep arenaStep;
        string arenaStageId;
        readonly List<string> arenaTeam = new List<string>();
        BattleSession arenaSession;
        uint arenaSeed;
        bool arenaClaimed,arenaAuto,arenaFast,arenaTactical,arenaMultiElement;
        int arenaTeamPage,arenaChoicePage;
        float arenaNextAuto;
        string arenaSaveId;
        RectTransform arenaFightPanel;

        void OpenArena()
        {
            var s=host.Session?.State;if(s==null)return;
            if(arenaSession!=null&&!arenaClaimed&&BattleUiPolicy.SameBattleSave(s,arenaSaveId)&&
                (!arenaSession.IsOver||arenaSession.Outcome==BattleOutcome.PlayerWon))
            {arenaStep=ArenaStep.Fight;arenaAuto=false;ShowArena();return;}
            ResetArena();ShowArena();
        }

        void ResetArena()
        {
            arenaStep=ArenaStep.Stages;arenaSession=null;arenaTeam.Clear();arenaAuto=false;arenaFast=false;
            arenaTeamPage=arenaChoicePage=0;arenaTactical=false;arenaMultiElement=false;arenaSaveId=null;arenaFightPanel=null;
        }

        void TickArena()
        {
            if(arenaSession==null)return;
            if(!BattleUiPolicy.SameBattleSave(host.Session?.State,arenaSaveId)){ResetArena();return;}
            if(modal==null||arenaFightPanel==null||modal.panel!=arenaFightPanel||DravioTitleScreen.Open)
            {arenaAuto=false;return;}
            if(!arenaAuto||arenaSession.IsOver||Time.unscaledTime<arenaNextAuto)return;
            arenaNextAuto=Time.unscaledTime+(arenaFast ? .30f : .60f);
            if(BattleUiPolicy.AutoStep(arenaSession,arenaSeed)){arenaChoicePage=0;ShowArena();}
            else arenaAuto=false;
        }

        void ShowArena()
        {
            var s = host.Session?.State;
            if (s == null) return;
            bool vi = ui.Vietnamese;
            switch (arenaStep)
            {
                case ArenaStep.Stages: ArenaStages(s, vi); break;
                case ArenaStep.Team: ArenaTeam(s, vi); break;
                default: ArenaFight(s, vi); break;
            }
        }

        void ArenaStages(GameState s, bool vi)
        {
            var panel = OpenModal("Arena", new Vector2(1120, 600));
            var ink = C(DravioUiTokens.TextInkPrimary); var ink2 = C(DravioUiTokens.TextInkSecondary);
            Write(panel, vi ? "Đấu trường · chọn màn" : "Arena · pick a stage", 26, ink, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -60), new Vector2(-120, -18));
            InventoryButton(panel,arenaTactical?(vi?"Chiến thuật: Bật":"Tactical: On"):(vi?"Chiến thuật: Tắt":"Tactical: Off"),440,-16,255,44,()=>{arenaTactical=!arenaTactical;ShowArena();});
            InventoryButton(panel,arenaMultiElement?(vi?"Đa hệ: Bật":"Multi: On"):(vi?"Đa hệ: Tắt":"Multi: Off"),710,-16,275,44,()=>{arenaMultiElement=!arenaMultiElement;ShowArena();});
            var cards = BattleUiPolicy.Stages(s, NowMs, vi);
            var grid = Box(panel, Vector2.zero, Vector2.one, new Vector2(24, 24), new Vector2(-24, -76));
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i]; string id = c.Def.Id;
                int col = i % 5, row = i / 5;
                var cell = Box(grid, new Vector2(col / 5f, 1 - (row + 1) / 3f), new Vector2((col + 1) / 5f, 1 - row / 3f), new Vector2(6, 6), new Vector2(-6, -6));
                var bg = cell.gameObject.AddComponent<Image>(); bg.sprite = rounded; bg.type = Image.Type.Sliced;
                bg.color = c.Unlocked ? C(DravioUiTokens.SurfaceParchmentAlt) : C(DravioUiTokens.SurfaceLocked);
                var btn = cell.gameObject.AddComponent<Button>(); btn.targetGraphic = bg; btn.interactable = c.Unlocked;
                btn.onClick.AddListener(() => { arenaStageId = id; arenaTeamPage=0;arenaStep = ArenaStep.Team; ShowArena(); });
                Write(cell, c.Title, 17, ink, FontStyle.Bold, TextAnchor.UpperCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, -30), new Vector2(-6, -6));
                Write(cell, c.Unlocked ? BattleUiPolicy.StarText(c.Stars) : (vi ? "Khóa" : "Locked"), 20,
                    c.Stars > 0 ? C(DravioUiTokens.AccentAntiqueGold) : ink2, FontStyle.Bold, TextAnchor.MiddleCenter,
                    new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(6, -4), new Vector2(-6, 22));
                Write(cell, c.Opponents + "\n" + c.Reward, 12, ink2, FontStyle.Normal, TextAnchor.LowerCenter,
                    new Vector2(0, 0), new Vector2(1, .5f), new Vector2(6, 6), new Vector2(-6, -8));
            }
        }

        void ArenaTeam(GameState s, bool vi)
        {
            var panel = OpenModal("Arena team", new Vector2(980, 600));
            var ink = C(DravioUiTokens.TextInkPrimary); var ink2 = C(DravioUiTokens.TextInkSecondary);
            BattleCampaign.TryGet(arenaStageId, out var stage);
            var card = BattleUiPolicy.Stages(s, NowMs, vi).Find(x => x.Def.Id == arenaStageId);
            Write(panel, (card != null ? card.Title : arenaStageId) + (vi ? " · chọn tối đa 3 rồng" : " · pick up to 3 dragons"), 24, ink, FontStyle.Bold,
                TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -58), new Vector2(-120, -18));
            if (card != null)
                Write(panel, (vi ? "Đối thủ: " : "Opponents: ") + card.Opponents + " · " + card.Reward, 15, ink2, FontStyle.Normal, TextAnchor.UpperLeft,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -88), new Vector2(-28, -60));
            var list = BattleUiPolicy.Candidates(s, vi);
            arenaTeam.RemoveAll(u => !list.Exists(c => c.Uid == u && c.CanFight));
            const int perPage=12;
            int pages=BattleUiPolicy.PageCount(list.Count,perPage);arenaTeamPage=Mathf.Clamp(arenaTeamPage,0,pages-1);
            var box = Box(panel, Vector2.zero, Vector2.one, new Vector2(24, 108), new Vector2(-24, -132));
            Write(panel,(vi?"Đã chọn ":"Selected ")+arenaTeam.Count+"/3 · "+(arenaTactical?(vi?"Ô 1 hàng trước · ":"Slot 1 front · "):"")+(vi?"Trang ":"Page ")+(arenaTeamPage+1)+"/"+pages,
                16,ink2,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(0,1),new Vector2(1,1),new Vector2(28,-124),new Vector2(-24,-94));
            for (int i = 0; i < perPage && arenaTeamPage*perPage+i<list.Count; i++)
            {
                var c = list[arenaTeamPage*perPage+i]; string uid = c.Uid;
                int col = i % 4, row = i / 4;
                var cell = Box(box, new Vector2(col / 4f, 1 - (row + 1) / 3f), new Vector2((col + 1) / 4f, 1 - row / 3f), new Vector2(6, 6), new Vector2(-6, -6));
                bool picked = arenaTeam.Contains(uid);
                var bg = cell.gameObject.AddComponent<Image>(); bg.sprite = rounded; bg.type = Image.Type.Sliced;
                bg.color = !c.CanFight ? C(DravioUiTokens.SurfaceLocked) : picked ? C(DravioUiTokens.ActionTealPrimary) : C(DravioUiTokens.SurfaceParchmentAlt);
                var btn = cell.gameObject.AddComponent<Button>(); btn.targetGraphic = bg; btn.interactable = c.CanFight;
                btn.onClick.AddListener(() =>
                {
                    if (arenaTeam.Contains(uid)) arenaTeam.Remove(uid);
                    else if (arenaTeam.Count < BattleSession.MaxTeamSize) arenaTeam.Add(uid);
                    ShowArena();
                });
                var fg = picked ? C(DravioUiTokens.SurfaceParchment) : ink;
                var dragon=s.FindDragon(uid);
                if(dragon!=null)
                {
                    var portrait=Node("Team portrait",cell);Pin(portrait,new Vector2(0,.5f),new Vector2(5,0),new Vector2(54,54));DrawDragonArt(portrait,s,dragon);
                }
                int slot=arenaTeam.IndexOf(uid);
                Write(cell, (slot>=0?BattleUiPolicy.SlotLabel(slot,arenaTactical,vi)+" · ":"")+c.Name, 16, fg, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0, .4f), new Vector2(1, 1), new Vector2(60, 0), new Vector2(-6, -6));
                Write(cell, c.Info + (c.Blocked != null ? " · " + c.Blocked : picked ? (vi ? " · đã chọn" : " · picked") : ""), 13,
                    picked ? fg : ink2, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, .45f), new Vector2(60, 6), new Vector2(-6, 0));
            }
            var prevPage=Pill(panel,"‹",C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>{arenaTeamPage--;ShowArena();});
            Pin((RectTransform)prevPage.transform,new Vector2(.5f,0),new Vector2(-76,20),new Vector2(64,Touch));prevPage.interactable=arenaTeamPage>0;
            var nextPage=Pill(panel,"›",C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>{arenaTeamPage++;ShowArena();});
            Pin((RectTransform)nextPage.transform,new Vector2(.5f,0),new Vector2(0,20),new Vector2(64,Touch));nextPage.interactable=arenaTeamPage+1<pages;
            var back = Pill(panel, vi ? "‹ Chọn màn" : "‹ Stages", C(DravioUiTokens.BorderWoodLight), C(DravioUiTokens.SurfaceParchment), () => { arenaStep = ArenaStep.Stages; ShowArena(); });
            Pin((RectTransform)back.transform, new Vector2(0, 0), new Vector2(24, 20), new Vector2(200, Touch));
            var go = Pill(panel, vi ? "Vào trận" : "Fight", C(DravioUiTokens.ActionTealPrimary), C(DravioUiTokens.SurfaceParchment), () =>
            {
                var err = BattleRules.CheckStart(host.Session.State, arenaStageId, arenaTeam);
                if (err != null) { Hint(BattleUiPolicy.Reason(err.Code, true), BattleUiPolicy.Reason(err.Code, false)); return; }
                arenaSeed = BattleUiPolicy.Seed(host.Session.State, arenaStageId, NowMs);
                arenaSession = BattleRules.CreateSession(host.Session.State, arenaStageId, arenaTeam, arenaSeed,arenaTactical,arenaMultiElement);
                arenaClaimed = false;arenaSaveId=host.Session.State.SaveId;arenaAuto=false;arenaChoicePage=0;
                arenaStep = ArenaStep.Fight;
                ShowArena();
            });
            Pin((RectTransform)go.transform, new Vector2(1, 0), new Vector2(-24, 20), new Vector2(260, Touch));
            go.interactable = stage != null && BattleRules.CheckStart(s,arenaStageId,arenaTeam)==null;
        }

        void OpenArenaAbandon()
        {
            bool vi=ui.Vietnamese;
            var p=OpenModal("Confirm abandon",new Vector2(680,300));
            InventoryTitle(p,vi?"Rời trận?":"Leave battle?",vi?"Tiến trình trận chưa nhận thưởng sẽ mất. Không mất rồng hay vật phẩm.":"Unclaimed battle progress will be lost. No dragons or items are lost.");
            InventoryButton(p,vi?"Tiếp tục trận":"Resume battle",24,-174,300,64,ShowArena);
            InventoryButton(p,vi?"Rời trận":"Leave battle",344,-174,312,64,()=>{ResetArena();ShowArena();});
        }

        void ArenaFight(GameState s, bool vi)
        {
            var b = arenaSession;
            if (b == null) { arenaStep = ArenaStep.Stages; ShowArena(); return; }
            if(!BattleUiPolicy.SameBattleSave(s,arenaSaveId)){ResetArena();ShowArena();return;}
            bool refreshing=modal!=null && modal.panel==arenaFightPanel;
            var panel = OpenModal("Arena fight", new Vector2(1180, 700));arenaFightPanel=panel;
            // Keep modal open animation from restarting on every action/auto turn.
            if(refreshing){modal.startedAt=Time.unscaledTime-OpenSeconds;Animate(modal);}
            if(b.IsOver)arenaAuto=false;
            var ink = C(DravioUiTokens.TextInkPrimary); var ink2 = C(DravioUiTokens.TextInkSecondary);
            Write(panel, (vi ? "Vòng " : "Round ") + b.Round + " / " + b.MaxRounds, 22, ink, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -54), new Vector2(-460, -16));
            if(!b.IsOver)
            {
                InventoryButton(panel,arenaAuto?(vi?"Dừng Auto":"Pause auto"):"Auto",650,-12,150,42,()=>{arenaAuto=!arenaAuto;arenaNextAuto=Time.unscaledTime+.15f;ShowArena();});
                InventoryButton(panel,arenaFast?"2x":"1x",810,-12,88,42,()=>{arenaFast=!arenaFast;ShowArena();});
                InventoryButton(panel,vi?"Thoát trận":"Abandon",910,-12,148,42,()=>{arenaAuto=false;OpenArenaAbandon();});
            }

            // Teams: player left, enemy right; the dragon whose turn it is is highlighted.
            for (int side = 0; side < 2; side++)
            {
                var team = side == 0 ? b.PlayerTeam : b.EnemyTeam;
                var col = Box(panel, new Vector2(side * .5f, .45f), new Vector2(side * .5f + .5f, 1), new Vector2(24, 0), new Vector2(-24, -64));
                Write(col, side == 0 ? (vi ? "Đội của bạn" : "Your team") : (vi ? "Đối thủ" : "Opponents"), 16, ink2, FontStyle.Bold, TextAnchor.UpperLeft,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -24), new Vector2(0, 0));
                for (int i = 0; i < team.Count; i++)
                {
                    var u = team[i];
                    var cell = Box(col, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -30 - (i + 1) * 62), new Vector2(0, -30 - i * 62 - 6));
                    var bg = cell.gameObject.AddComponent<Image>(); bg.sprite = rounded; bg.type = Image.Type.Sliced;
                    bool active = b.Active == u;
                    bg.color = !u.IsStanding ? C(DravioUiTokens.SurfaceLocked) : active ? Color.Lerp(C(DravioUiTokens.SurfaceParchment), Color.white, .45f) : C(DravioUiTokens.SurfaceParchmentAlt);
                    if (active) { var o = cell.gameObject.AddComponent<Outline>(); o.effectColor = C(DravioUiTokens.AccentAntiqueGold); o.effectDistance = new Vector2(3, -3); }
                    var hp = Node("HP", cell); hp.anchorMin = new Vector2(0, 0); hp.anchorMax = new Vector2(u.MaxStamina > 0 ? (float)u.Stamina / u.MaxStamina : 0f, 0);
                    hp.offsetMin = new Vector2(8, 6); hp.offsetMax = new Vector2(-8, 14);
                    hp.gameObject.AddComponent<Image>().color = side == 0 ? C(DravioUiTokens.StatusSuccess) : C(DravioUiTokens.ActionWarmDanger);
                    var pic=Node("Combat portrait",cell);Pin(pic,new Vector2(0,.5f),new Vector2(5,0),new Vector2(48,48));
                    var tex=DragonPortraitStudio.Portrait(u.Spec.SpeciesId,DragonPortraitStudio.StageOf(Dravio.Domain.Biology.DragonLevels.StageOf(u.Spec.Level)));
                    if(tex!=null){var image=pic.gameObject.AddComponent<RawImage>();image.texture=tex;image.raycastTarget=false;}
                    else{var image=pic.gameObject.AddComponent<Image>();if(SanctuaryIllustration.Art(u.Spec.SpeciesId) is Sprite art){image.sprite=art;image.preserveAspect=true;image.raycastTarget=false;}else GameplayAssetArt.SetIcon(image,"dragons");}
                    Write(cell, BattleUiPolicy.UnitLine(u, vi,b.MultiElement), 15, u.IsStanding ? ink : ink2, FontStyle.Bold, TextAnchor.MiddleLeft,
                        new Vector2(0, 0), new Vector2(1, 1), new Vector2(62, 16), new Vector2(-8, -4));
                }
            }

            // Log: the last lines.
            var log = new List<string>();
            for (int i = System.Math.Max(0, b.Log.Count - 5); i < b.Log.Count; i++) log.Add(BattleUiPolicy.LogLine(b, b.Log[i], vi));
            Write(panel, string.Join("\n", log), 14, ink2, FontStyle.Normal, TextAnchor.UpperLeft,
                new Vector2(0, .2f), new Vector2(1, .45f), new Vector2(28, 0), new Vector2(-28, -6));

            var bar = Box(panel, new Vector2(0, 0), new Vector2(1, .2f), new Vector2(24, 16), new Vector2(-24, -4));
            if (!b.IsOver && b.AwaitingPlayer)
            {
                var choices = b.LegalChoices();
                int shownTurn=b.PlayerChoices.Count;
                const int perPage=6;
                int pages=BattleUiPolicy.PageCount(choices.Count,perPage);arenaChoicePage=Mathf.Clamp(arenaChoicePage,0,pages-1);
                for (int i = 0; i < perPage && arenaChoicePage*perPage+i<choices.Count; i++)
                {
                    var c = choices[arenaChoicePage*perPage+i];
                    int colI = i % 3, rowI = i / 3;
                    var btn = Pill(bar, BattleUiPolicy.ChoiceLabel(b, c, vi), C(DravioUiTokens.ActionTealPrimary), C(DravioUiTokens.SurfaceParchment), () =>
                    {
                        if (ReferenceEquals(arenaSession,b) && BattleUiPolicy.SameBattleSave(host.Session?.State,arenaSaveId) && !arenaAuto && arenaSession.PlayerChoices.Count==shownTurn && arenaSession.AwaitingPlayer && arenaSession.IsLegal(c)) { arenaSession.Submit(c);arenaChoicePage=0; ShowArena(); }
                    });
                    var rt = (RectTransform)btn.transform;
                    rt.anchorMin = new Vector2(colI * .27f, rowI == 0 ? .5f : 0f); rt.anchorMax = new Vector2((colI + 1) * .27f, rowI == 0 ? 1f : .5f);btn.interactable=!arenaAuto;
                    rt.offsetMin = new Vector2(4, 3); rt.offsetMax = new Vector2(-4, -3);
                }
                var prev=Pill(bar,"‹ "+(arenaChoicePage+1)+"/"+pages,C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>{arenaChoicePage--;ShowArena();});
                var pr=(RectTransform)prev.transform;pr.anchorMin=new Vector2(.82f,.5f);pr.anchorMax=Vector2.one;pr.offsetMin=new Vector2(4,3);pr.offsetMax=new Vector2(-4,-3);prev.interactable=!arenaAuto&&arenaChoicePage>0;
                var next=Pill(bar,(arenaChoicePage+1)+"/"+pages+" ›",C(DravioUiTokens.BorderWoodLight),C(DravioUiTokens.SurfaceParchment),()=>{arenaChoicePage++;ShowArena();});
                var nr=(RectTransform)next.transform;nr.anchorMin=new Vector2(.82f,0);nr.anchorMax=new Vector2(1,.5f);nr.offsetMin=new Vector2(4,3);nr.offsetMax=new Vector2(-4,-3);next.interactable=!arenaAuto&&arenaChoicePage+1<pages;
            }
            else
            {
                string summary=BattleUiPolicy.Result(b,vi);
                if(b.Outcome==BattleOutcome.PlayerWon)
                {
                    if(arenaClaimed)summary+="\n"+(vi?"Đã nhận thưởng":"Reward claimed");
                    else if(BattleCampaign.TryGet(arenaStageId,out var def))
                    {
                        var reward=BattleRules.PreviewReward(s,def,NowMs);
                        summary+="\n"+(vi?"Dự kiến: ":"Expected: ")+reward.GoldG+" G"+(reward.ReplayCapped?(vi?" · hết lượt vàng":" · gold limit reached"):"");
                    }
                }
                Write(bar, summary, 22, b.Outcome == BattleOutcome.PlayerWon ? C(DravioUiTokens.StatusSuccess) : C(DravioUiTokens.ActionWarmDanger),
                    FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(.55f, 1), Vector2.zero, Vector2.zero);
                if (b.Outcome == BattleOutcome.PlayerWon && !arenaClaimed)
                {
                    var claim = Pill(bar, vi ? "Nhận thưởng" : "Claim reward", C(DravioUiTokens.ActionUnlockGold), ink, () =>
                    {
                        if(arenaClaimed||!ReferenceEquals(arenaSession,b)||!BattleUiPolicy.SameBattleSave(host.Session?.State,arenaSaveId))return;
                        string stageId = arenaStageId; var team = new List<string>(arenaTeam); uint seed = arenaSeed; var session = arenaSession;
                        if (Send(id => BattleUiPolicy.Claim(id, stageId, team, seed, session)))
                        {
                            arenaClaimed = true;
                            Hint("Đã nhận thưởng trận đấu!", "Battle reward claimed!");
                            ShowArena();
                        }
                    });
                    var rt = (RectTransform)claim.transform; rt.anchorMin = new Vector2(.56f, .1f); rt.anchorMax = new Vector2(.78f, .9f); rt.offsetMin = rt.offsetMax = Vector2.zero;
                }
                var again = Pill(bar, vi ? "Chọn màn" : "Stages", C(DravioUiTokens.BorderWoodLight), C(DravioUiTokens.SurfaceParchment), () => {if(b.Outcome==BattleOutcome.PlayerWon&&!arenaClaimed)OpenArenaAbandon();else{ResetArena();ShowArena();}});
                var ra = (RectTransform)again.transform; ra.anchorMin = new Vector2(.8f, .1f); ra.anchorMax = new Vector2(1f, .9f); ra.offsetMin = ra.offsetMax = Vector2.zero;
            }
        }
    }
}
