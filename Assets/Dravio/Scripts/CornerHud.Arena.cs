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
        bool arenaClaimed;

        void OpenArena()
        {
            arenaStep = ArenaStep.Stages; arenaSession = null; arenaTeam.Clear();
            ShowArena();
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
                btn.onClick.AddListener(() => { arenaStageId = id; arenaStep = ArenaStep.Team; ShowArena(); });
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
            var box = Box(panel, Vector2.zero, Vector2.one, new Vector2(24, 96), new Vector2(-24, -100));
            for (int i = 0; i < list.Count && i < 12; i++)
            {
                var c = list[i]; string uid = c.Uid;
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
                Write(cell, c.Name, 17, fg, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0, .4f), new Vector2(1, 1), new Vector2(6, 0), new Vector2(-6, -6));
                Write(cell, c.Info + (c.Blocked != null ? " · " + c.Blocked : picked ? (vi ? " · đã chọn" : " · picked") : ""), 13,
                    picked ? fg : ink2, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, .45f), new Vector2(6, 6), new Vector2(-6, 0));
            }
            var back = Pill(panel, vi ? "‹ Chọn màn" : "‹ Stages", C(DravioUiTokens.BorderWoodLight), C(DravioUiTokens.SurfaceParchment), () => { arenaStep = ArenaStep.Stages; ShowArena(); });
            Pin((RectTransform)back.transform, new Vector2(0, 0), new Vector2(24, 20), new Vector2(200, Touch));
            var go = Pill(panel, vi ? "Vào trận" : "Fight", C(DravioUiTokens.ActionTealPrimary), C(DravioUiTokens.SurfaceParchment), () =>
            {
                var err = BattleRules.CheckStart(host.Session.State, arenaStageId, arenaTeam);
                if (err != null) { Hint(BattleUiPolicy.Reason(err.Code, true), BattleUiPolicy.Reason(err.Code, false)); return; }
                arenaSeed = BattleUiPolicy.Seed(host.Session.State, arenaStageId, NowMs);
                arenaSession = BattleRules.CreateSession(host.Session.State, arenaStageId, arenaTeam, arenaSeed);
                arenaClaimed = false;
                arenaStep = ArenaStep.Fight;
                ShowArena();
            });
            Pin((RectTransform)go.transform, new Vector2(1, 0), new Vector2(-24, 20), new Vector2(260, Touch));
            go.interactable = arenaTeam.Count > 0 && stage != null;
        }

        void ArenaFight(GameState s, bool vi)
        {
            var b = arenaSession;
            if (b == null) { arenaStep = ArenaStep.Stages; ShowArena(); return; }
            var panel = OpenModal("Arena fight", new Vector2(1180, 640));
            var ink = C(DravioUiTokens.TextInkPrimary); var ink2 = C(DravioUiTokens.TextInkSecondary);
            Write(panel, (vi ? "Vòng " : "Round ") + b.Round + " / " + b.MaxRounds, 22, ink, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(28, -54), new Vector2(-120, -16));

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
                    Write(cell, BattleUiPolicy.UnitLine(u, vi), 15, u.IsStanding ? ink : ink2, FontStyle.Bold, TextAnchor.MiddleLeft,
                        new Vector2(0, 0), new Vector2(1, 1), new Vector2(12, 16), new Vector2(-8, -4));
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
                for (int i = 0; i < choices.Count && i < 8; i++)
                {
                    var c = choices[i];
                    int colI = i % 4, rowI = i / 4;
                    var btn = Pill(bar, BattleUiPolicy.ChoiceLabel(b, c, vi), C(DravioUiTokens.ActionTealPrimary), C(DravioUiTokens.SurfaceParchment), () =>
                    {
                        if (arenaSession != null && arenaSession.AwaitingPlayer && arenaSession.IsLegal(c)) { arenaSession.Submit(c); ShowArena(); }
                    });
                    var rt = (RectTransform)btn.transform;
                    rt.anchorMin = new Vector2(colI / 4f, rowI == 0 ? .5f : 0f); rt.anchorMax = new Vector2((colI + 1) / 4f, rowI == 0 ? 1f : .5f);
                    rt.offsetMin = new Vector2(4, 3); rt.offsetMax = new Vector2(-4, -3);
                }
            }
            else
            {
                Write(bar, BattleUiPolicy.Result(b, vi), 22, b.Outcome == BattleOutcome.PlayerWon ? C(DravioUiTokens.StatusSuccess) : C(DravioUiTokens.ActionWarmDanger),
                    FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(.55f, 1), Vector2.zero, Vector2.zero);
                if (b.Outcome == BattleOutcome.PlayerWon && !arenaClaimed)
                {
                    var claim = Pill(bar, vi ? "Nhận thưởng" : "Claim reward", C(DravioUiTokens.ActionUnlockGold), ink, () =>
                    {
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
                var again = Pill(bar, vi ? "Chọn màn" : "Stages", C(DravioUiTokens.BorderWoodLight), C(DravioUiTokens.SurfaceParchment), () => OpenArena());
                var ra = (RectTransform)again.transform; ra.anchorMin = new Vector2(.8f, .1f); ra.anchorMax = new Vector2(1f, .9f); ra.offsetMin = ra.offsetMax = Vector2.zero;
            }
        }
    }
}
