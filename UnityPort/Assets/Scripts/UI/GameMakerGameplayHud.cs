using System.Linq;
using CushionChallenge.Core;
using CushionChallenge.Physics;
using CushionChallenge.Gameplay;
using CushionChallenge.Rules;
using CushionChallenge.Story;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>obj_ui Draw_64 + story_versus_draw_hud at GMS GUI coordinates.</summary>
    public class GameMakerGameplayHud : MonoBehaviour
    {
        GameRoomController _room;
        GameMakerGameplayUi _ui;
        CueAimController _cue;
        float _powerNormalized;
        static Texture2D _white;

        public static GameMakerGameplayHud Ensure(GameRoomController room)
        {
            var existing = room.GetComponent<GameMakerGameplayHud>();
            if (existing != null)
                return existing;
            return room.gameObject.AddComponent<GameMakerGameplayHud>();
        }

        void Awake()
        {
            _room = GetComponent<GameRoomController>();
            _ui = GameMakerGameplayUi.Ensure(_room);
            _cue = GetComponentInChildren<CueAimController>(true);
            _white = Texture2D.whiteTexture;
        }

        void Update()
        {
            if (_cue == null)
                _cue = GetComponentInChildren<CueAimController>(true);
            _powerNormalized = 0f;
            if (_cue != null && _cue.TryGetPowerNormalized(out var power))
                _powerNormalized = power;
        }

        void OnGUI()
        {
            if (_room == null || _ui == null)
                return;
            var scale = new Vector2(Screen.width / (float)GameConstants.TargetWidth,
                Screen.height / (float)GameConstants.TargetHeight);
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale.x, scale.y, 1f));
            var guiW = GameConstants.TargetWidth;
            var guiH = GameConstants.TargetHeight;

            DrawFxLayer(guiW, guiH);

            if (_room.Mode == GameModeKind.StoryFiftyRound)
                DrawStoryHud(guiW, guiH, _room.StorySession);
            else
                DrawEndlessHud(guiW, _room.Mode, _room.EndlessRules);

            GUI.matrix = matrix;
        }

        void DrawFxLayer(float guiW, float guiH)
        {
            var fx = _ui.Fx;
            DrawCushionFx(guiW, fx);
            DrawPayoutFx(guiW, fx);
            DrawScoreGainFx(guiW, guiH, fx);
            DrawScoreVoidFx(fx);
        }

        void DrawCushionFx(float guiW, GameplayUiFxStore fx)
        {
            for (var i = 0; i < fx.CushionFx.Count; i++)
            {
                var entry = fx.CushionFx[i];
                var progress = entry.Age / (float)entry.Life;
                var fade = 1f - progress;
                var color = entry.Count switch
                {
                    1 => new Color(78f / 255f, 225f / 255f, 240f / 255f),
                    2 => new Color(1f, 214f / 255f, 74f / 255f),
                    _ => new Color(1f, 115f / 255f, 204f / 255f)
                };
                var ring = 10f + 38f * progress;
                DrawRing(entry.X, entry.Y, ring, color, 0.65f * fade);
                DrawRing(entry.X, entry.Y, ring + 7f, color, 0.28f * fade);
                for (var ray = 0; ray < 8; ray++)
                {
                    var dir = ray * 45f + entry.Count * 17f;
                    var inner = 13f + 27f * progress;
                    var outer = inner + 8f + 5f * fade;
                    var rad = dir * Mathf.Deg2Rad;
                    var x0 = entry.X + Mathf.Cos(rad) * inner;
                    var y0 = entry.Y - Mathf.Sin(rad) * inner;
                    var x1 = entry.X + Mathf.Cos(rad) * outer;
                    var y1 = entry.Y - Mathf.Sin(rad) * outer;
                    GameMakerPixelTextGui.DrawLine(x0, y0, x1, y1, 2f, new Color(color.r, color.g, color.b, 0.8f * fade));
                }

                var textHold = 30;
                var textFade = Mathf.Max(1, entry.Life - textHold);
                var textProgress = Mathf.Clamp01((entry.Age - textHold) / (float)textFade);
                var labelLane = (i % 3) - 1;
                var labelY = Mathf.Max(108f, Mathf.Round(entry.Y - 52f - 20f * labelLane - 16f * textProgress));
                var bonus = Mathf.Pow(entry.Risk ? 10f : 2f, entry.Count);
                var label = "CUSHION " + entry.Count + "   x" + bonus;
                const float labelScale = 3f;
                var halfW = GameMakerPixelTextGui.TextWidth(label) * labelScale * 0.5f;
                var labelX = Mathf.Clamp(Mathf.Round(entry.X + ((i % 2) == 0 ? -10f : 10f)), halfW + 8f, guiW - halfW - 8f);
                var shadowA = 0.7f * (1f - textProgress);
                GameMakerPixelTextGui.DrawScaled(labelX + 3f, labelY + 3f, label, labelScale, new Color(0, 0, 0, shadowA));
                GameMakerPixelTextGui.DrawScaled(labelX, labelY, label, labelScale,
                    new Color(color.r, color.g, color.b, 1f - textProgress));
            }
        }

        void DrawPayoutFx(float guiW, GameplayUiFxStore fx)
        {
            foreach (var pay in fx.PayoutFx)
            {
                var payProgress = pay.Age / (float)pay.Life;
                var payHold = 30;
                var payFadeProgress = Mathf.Clamp01((pay.Age - payHold) / (float)Mathf.Max(1, pay.Life - payHold));
                var payFade = 1f - payFadeProgress;
                var payLabel = "+" + pay.Points;
                var paySub = "x" + pay.Multiplier + " PAYOUT";
                var payScale = 3f;
                if (GameMakerPixelTextGui.TextWidth(payLabel) * payScale > guiW - 32f) payScale = 2f;
                if (GameMakerPixelTextGui.TextWidth(payLabel) * payScale > guiW - 32f) payScale = 1f;
                var subScale = 2f;
                if (GameMakerPixelTextGui.TextWidth(paySub) * subScale > guiW - 32f) subScale = 1f;
                var half = Mathf.Max(GameMakerPixelTextGui.TextWidth(payLabel) * payScale,
                    GameMakerPixelTextGui.TextWidth(paySub) * subScale) * 0.5f;
                var payX = Mathf.Clamp(pay.X, half + 8f, guiW - half - 8f);
                var payY = Mathf.Max(150f, pay.Y - 42f - 42f * payProgress);
                GameMakerPixelTextGui.DrawScaled(payX + 4f, payY + 4f, payLabel, payScale, new Color(0, 0, 0, 0.85f * payFade));
                GameMakerPixelTextGui.DrawScaled(payX, payY, payLabel, payScale, new Color(1f, 229f / 255f, 110f / 255f, payFade));
                GameMakerPixelTextGui.DrawScaled(payX, payY + 30f * subScale, paySub, subScale, new Color(1, 1, 1, payFade),
                    anchor: TextAnchor.UpperLeft);
            }
        }

        void DrawScoreGainFx(float guiW, float guiH, GameplayUiFxStore fx)
        {
            if (!fx.ScoreGainFx.Active)
                return;
            var big = fx.ScoreGainFx;
            var bigT = Mathf.Clamp01(big.Age / 42f);
            var bigEased = 1f - Mathf.Pow(1f - bigT, 4f);
            var bigAlpha = Mathf.Min(1f, big.Age / 5f) * Mathf.Min(1f, (big.Life - big.Age) / 28f);
            var bigY = guiH * 0.48f - 18f * Mathf.Min(1f, big.Age / 24f);
            var burst = Mathf.Max(0f, 1f - big.Age / 24f);
            GameMakerPixelTextGui.DrawSolidRect(0, 0, guiW, guiH, new Color(1f, 210f / 255f, 74f / 255f, 0.18f * burst));
            GameMakerPixelTextGui.DrawRoundRect(guiW * 0.5f - 260f, bigY - 92f, guiW * 0.5f + 260f, bigY + 96f,
                new Color(9f / 255f, 23f / 255f, 27f / 255f, 0.86f * bigAlpha), false);
            GameMakerPixelTextGui.DrawRoundRect(guiW * 0.5f - 260f, bigY - 92f, guiW * 0.5f + 260f, bigY + 96f,
                new Color(1f, 207f / 255f, 78f / 255f, bigAlpha), true);
            var title = big.Life - big.Age <= 60 ? "PAYOUT!" : "BIG SCORE";
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, bigY - 62f, title, 1, new Color(1, 1, 1, bigAlpha));
            var numberScale = 2.85f + 1.05f * burst;
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, bigY - 6f,
                "+" + Mathf.RoundToInt(big.Gain * bigEased), Mathf.RoundToInt(numberScale),
                new Color(1, 1, 1, bigAlpha), true);
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, bigY + 62f,
                "TOTAL " + (big.From + Mathf.RoundToInt(big.Gain * bigEased)), 1,
                new Color(1, 1, 1, bigAlpha));
        }

        void DrawScoreVoidFx(GameplayUiFxStore fx)
        {
            if (!fx.ScoreVoidFx.Active)
                return;
            var v = fx.ScoreVoidFx;
            var t = Mathf.Clamp01(v.Age / (float)v.Life);
            var points = Mathf.RoundToInt(v.From * (1f - t) * (1f - t));
            var alpha = Mathf.Min(1f, (1f - t) * 3f);
            GameMakerPixelTextGui.DrawSolidRect(0, 0, GameConstants.TargetWidth, GameConstants.TargetHeight,
                new Color(230f / 255f, 35f / 255f, 55f / 255f, 0.12f * alpha));
            GameMakerPixelTextGui.DrawScaled(v.X + 3f, v.Y - 50f + 3f, "FOUL!", 2.1f, new Color(0, 0, 0, alpha));
            GameMakerPixelTextGui.DrawScaled(v.X + 3f, v.Y - 15f + 3f, points + " -> 0", 1.7f, new Color(0, 0, 0, alpha));
            GameMakerPixelTextGui.DrawScaled(v.X, v.Y - 50f, "FOUL!", 2.1f, new Color(1f, 78f / 255f, 88f / 255f, alpha));
            GameMakerPixelTextGui.DrawScaled(v.X, v.Y - 15f, points + " -> 0", 1.7f, new Color(1f, 78f / 255f, 88f / 255f, alpha));
        }

        static void DrawRing(float cx, float cy, float radius, Color color, float alpha)
        {
            const int segments = 24;
            var prev = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, alpha);
            for (var s = 0; s < segments; s++)
            {
                var a0 = s / (float)segments * Mathf.PI * 2f;
                var a1 = (s + 1) / (float)segments * Mathf.PI * 2f;
                GameMakerPixelTextGui.DrawLine(cx + Mathf.Cos(a0) * radius, cy - Mathf.Sin(a0) * radius,
                    cx + Mathf.Cos(a1) * radius, cy - Mathf.Sin(a1) * radius, 2f, GUI.color);
            }

            GUI.color = prev;
        }

        void DrawEndlessHud(float guiW, GameModeKind mode, EndlessRulesEngine rules)
        {
            if (rules == null)
                return;
            var displayScore = _ui.Fx.ResolveDisplayScore(rules.Score, rules.ShotPendingPoints);
            var foulCount = rules.Items.FoulCount;
            var pending = rules.Items.PendingFoulSpawns;
            var reserved = foulCount + pending;
            var foulCap = GameModeRules.FoulCap(mode);
            var itemsOn = GameModeRules.ItemsEnabled(mode);
            var nextItem = rules.Items.MilestoneIndex < 3
                ? GameItemRules.KoreanName(GameItemRules.MilestoneItem(rules.Items.MilestoneIndex))
                : "선택";
            var nextDesc = !itemsOn ? "점수만"
                : reserved >= foulCap ? "아이템만"
                : "파울 + " + nextItem;
            var bestGap = Mathf.Max(0, rules.BestScore - displayScore);

            var status = "";
            var statusColor = new Color(1f, 190f / 255f, 120f / 255f);
            if (pending > 0)
                status = "FOUL PENDING " + pending;
            else if (rules.ShotPendingPoints > 0)
            {
                status = "PENDING +" + rules.ShotPendingPoints;
                statusColor = new Color(1f, 229f / 255f, 110f / 255f);
            }
            else if (rules.ShotLossTimerFrames > 0 && !string.IsNullOrEmpty(rules.ShotLossReason))
                status = rules.ShotLossReason;
            else if (rules.NewBestTimerFrames > 0)
            {
                status = "NEW BEST";
                statusColor = new Color(1f, 235f / 255f, 120f / 255f);
            }

            var powerLeft = GameMakerUiLayout.PowerPanelLeft;
            var powerRight = GameMakerUiLayout.PowerPanelRight(guiW);
            var panelLeft = GameMakerUiLayout.MainPanelLeft(guiW);
            var panelRight = GameMakerUiLayout.MainPanelRight(guiW);
            var panelMid = GameMakerUiLayout.MainPanelMid(guiW);
            var gold = new Color(213f / 255f, 168f / 255f, 85f / 255f);
            var panel = new Color(10f / 255f, 23f / 255f, 27f / 255f);

            GameMakerPixelTextGui.DrawRoundRect(powerLeft, 8f, powerRight, 76f, panel, false);
            GameMakerPixelTextGui.DrawFit(powerLeft + 14f, 12f, "파워", powerRight - powerLeft - 28f, 2f, gold);
            GameMakerPixelTextGui.DrawRoundRect(powerLeft + 14f, 50f, powerRight - 14f, 66f, new Color(42f / 255f, 60f / 255f, 63f / 255f), false);
            var fillW = (powerRight - powerLeft - 28f) * _powerNormalized;
            GameMakerPixelTextGui.DrawRoundRect(powerLeft + 14f, 50f, powerLeft + 14f + fillW, 66f,
                new Color(237f / 255f, 187f / 255f, 76f / 255f), false);

            GameMakerPixelTextGui.DrawRoundRect(panelLeft, 8f, panelRight, 76f, panel, false);
            GameMakerPixelTextGui.DrawFit(panelLeft + 14f, 11f, "기회 " + rules.Chances + "/3", 230f, 2f, Color.white);
            GameMakerPixelTextGui.DrawFit(panelMid - 8f, 11f, "점수 " + displayScore, 260f, 2f, Color.white);
            GameMakerPixelTextGui.DrawFit(panelRight - 14f, 11f, "최고 " + rules.BestScore, 360f, 2f, Color.white);
            if (status != "")
                GameMakerPixelTextGui.DrawFit(panelLeft + 14f, 43f, status, 260f, 2f, statusColor);
            else
                GameMakerPixelTextGui.DrawFit(panelLeft + 14f, 43f,
                    rules.BestScore <= 0 ? "첫 기록" : "간격 " + bestGap, 260f, 2f, gold);
            GameMakerPixelTextGui.DrawFit(panelMid - 8f, 43f, "파울 " + foulCount + "/" + foulCap, 230f, 2f, gold);
            if (itemsOn)
                GameMakerPixelTextGui.DrawFit(panelRight - 14f, 43f,
                    "아이템 " + rules.Items.ItemMeter + "/" + rules.Items.ItemGoal + " " + nextDesc, 400f, 2f, Color.white);
            else
                GameMakerPixelTextGui.DrawFit(panelRight - 14f, 43f, GameModeRules.DisplayName(mode) + "  " + nextDesc,
                    400f, 2f, gold);

            if (rules.PlaceMode && AllBallsStopped())
                DrawPlaceModeHint(rules.PlaceFromItem);

            if (itemsOn)
            {
                DrawInventory(guiW, rules);
                if (_ui.UiMessageTimerFrames > 0)
                    GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, GameMakerUiLayout.InventoryY - 50f,
                        _ui.UiMessage, 1, Color.white);
                if (rules.RewardChoiceOpen)
                    DrawRewardChoice(guiW, rules.Inventory.Count);
                DrawItemTooltip(guiW, rules);
            }
        }

        bool AllBallsStopped() =>
            FindObjectsByType<BilliardBallMotor>(FindObjectsSortMode.None).All(b => !b.IsMoving);

        void DrawPlaceModeHint(bool fromItem)
        {
            var hint = GameMakerUiLayout.PlaceModeHintPanel;
            GameMakerPixelTextGui.DrawRoundRect(hint.x, hint.y, hint.xMax, hint.yMax,
                new Color(10f / 255f, 23f / 255f, 27f / 255f, 0.86f), false);
            var title = fromItem ? "테이블을 클릭해 공을 옮기세요" : "테이블을 클릭해 공을 놓으세요";
            GameMakerPixelTextGui.DrawMenuTextCentered(640f, 162f, title, 2, new Color(1f, 222f / 255f, 116f / 255f));
            GameMakerPixelTextGui.DrawMenuTextCentered(640f, 197f, "초록 영역의 빈 곳을 선택하세요", 2, Color.white);
        }

        void DrawInventory(float guiW, EndlessRulesEngine rules)
        {
            var startX = GameMakerUiLayout.InventoryStartX(guiW);
            var invLength = rules.Inventory.Count;
            var pages = Mathf.Max(1, Mathf.CeilToInt(invLength / (float)GameMakerUiLayout.SlotCount));
            _ui.InventoryPage = Mathf.Clamp(_ui.InventoryPage, 0, pages - 1);
            var gui = GameMakerUiLayout.GuiMouse();
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, GameMakerUiLayout.InventoryY - 34f, "인벤토리", 1, new Color(213f / 255f, 168f / 255f, 85f / 255f));

            for (var i = 0; i < GameMakerUiLayout.SlotCount; i++)
            {
                var slot = GameMakerUiLayout.InventorySlotRect(guiW, i);
                var index = _ui.InventoryPage * GameMakerUiLayout.SlotCount + i;
                var hover = GameMakerUiButton.Hit(gui.x, gui.y, slot.x, slot.y, slot.width, slot.height);
                var state = index >= invLength
                    ? GameMakerUiButtonState.Disabled
                    : GameMakerUiButton.Resolve(hover, _ui.Press.IsPressed("inv" + index));
                GameMakerUiButton.Draw("", slot.x, slot.y, slot.width, slot.height, true, state);
                if (index < invLength)
                    DrawItemIcon(slot, rules.Inventory[index]);
            }

            var prevState = _ui.InventoryPage <= 0
                ? GameMakerUiButtonState.Disabled
                : GameMakerUiButton.Resolve(
                    GameMakerUiButton.Hit(gui.x, gui.y, startX - 48f, GameMakerUiLayout.InventoryY, 40f, GameMakerUiLayout.SlotSize),
                    _ui.Press.IsPressed("pageprev"));
            GameMakerUiButton.Draw("<", startX - 48f, GameMakerUiLayout.InventoryY, 40f, GameMakerUiLayout.SlotSize, true, prevState);
            var nextRect = GameMakerUiLayout.InventoryPageNextRect(guiW);
            var nextState = _ui.InventoryPage >= pages - 1
                ? GameMakerUiButtonState.Disabled
                : GameMakerUiButton.Resolve(GameMakerUiButton.Hit(gui.x, gui.y, nextRect.x, nextRect.y, nextRect.width, nextRect.height),
                    _ui.Press.IsPressed("pagenext"));
            GameMakerUiButton.Draw(">", nextRect.x, nextRect.y, nextRect.width, nextRect.height, true, nextState);
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, GameMakerUiLayout.InventoryY + GameMakerUiLayout.SlotSize + 10f,
                (_ui.InventoryPage + 1) + " / " + pages, 1, new Color(213f / 255f, 168f / 255f, 85f / 255f));
        }

        void DrawRewardChoice(float guiW, int ownedCount)
        {
            var panel = GameMakerUiLayout.RewardChoicePanel;
            GameMakerPixelTextGui.DrawRoundRect(panel.x, panel.y, panel.xMax, panel.yMax,
                new Color(10f / 255f, 23f / 255f, 27f / 255f), false);
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, 250f, "보상을 선택하세요", 1, Color.white);
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, 268f, "소유  " + ownedCount, 1, Color.white);
            var gui = GameMakerUiLayout.GuiMouse();
            for (var choice = 1; choice <= 3; choice++)
            {
                var rect = GameMakerUiLayout.RewardChoiceButton(choice);
                var hover = GameMakerUiButton.Hit(gui.x, gui.y, rect.x, rect.y, rect.width, rect.height);
                var state = GameMakerUiButton.Resolve(hover, _ui.Press.IsPressed("reward" + choice));
                GameMakerUiButton.Draw("", rect.x, rect.y, rect.width, rect.height, true, state);
                DrawItemIcon(rect, (GameItemKind)choice, 0.5f);
                var label = choice switch
                {
                    1 => "PLACE BALL",
                    2 => "10X RISK",
                    _ => "REMOVE FOUL"
                };
                GameMakerPixelTextGui.DrawFit(rect.x + 50f, 365f, label, 92f, 1f, Color.white);
            }
        }

        void DrawItemTooltip(float guiW, EndlessRulesEngine rules)
        {
            var gui = GameMakerUiLayout.GuiMouse();
            GameItemKind? item = null;
            if (rules.RewardChoiceOpen)
            {
                for (var choice = 1; choice <= 3; choice++)
                {
                    var rect = GameMakerUiLayout.RewardChoiceButton(choice);
                    var hoverRect = new Rect(rect.x, rect.y, rect.width, 110f);
                    if (GameMakerUiLayout.HitRect(hoverRect, gui))
                    {
                        item = (GameItemKind)choice;
                        break;
                    }
                }
            }
            else
            {
                for (var slot = 0; slot < GameMakerUiLayout.SlotCount; slot++)
                {
                    var index = _ui.InventoryPage * GameMakerUiLayout.SlotCount + slot;
                    if (index >= rules.Inventory.Count)
                        break;
                    if (GameMakerUiLayout.HitRect(GameMakerUiLayout.InventorySlotRect(guiW, slot), gui))
                    {
                        item = rules.Inventory[index];
                        break;
                    }
                }
            }

            if (item == null)
                return;
            var kind = item.Value;
            const float tw = 560f;
            const float th = 148f;
            var tx = gui.x + 20f;
            var ty = gui.y + 20f;
            if (tx + tw > guiW - 8f) tx = gui.x - tw - 20f;
            if (ty + th > GameConstants.TargetHeight - 8f) ty = gui.y - th - 16f;
            tx = Mathf.Clamp(tx, 8f, guiW - tw - 8f);
            ty = Mathf.Clamp(ty, 8f, GameConstants.TargetHeight - th - 8f);
            GameMakerPixelTextGui.DrawSolidRect(tx + 4f, ty + 4f, tx + tw + 4f, ty + th + 4f, new Color(0, 0, 0, 0.88f));
            GameMakerPixelTextGui.DrawSolidRect(tx, ty, tx + tw, ty + th, new Color(10f / 255f, 23f / 255f, 27f / 255f));
            GameMakerPixelTextGui.DrawOutlineRect(tx, ty, tx + tw, ty + th, new Color(213f / 255f, 168f / 255f, 85f / 255f));
            GameMakerPixelTextGui.DrawFit(tx + 16f, ty + 16f, GameItemRules.KoreanName(kind), tw - 32f, 2f,
                new Color(1f, 222f / 255f, 116f / 255f));
            GameMakerPixelTextGui.DrawFit(tx + 16f, ty + 57f, GameItemRules.KoreanEffect(kind), tw - 32f, 2f, Color.white);
            GameMakerPixelTextGui.DrawFit(tx + 16f, ty + 100f, "사용: " + GameItemRules.KoreanHint(kind), tw - 32f, 2f,
                new Color(179f / 255f, 224f / 255f, 210f / 255f));
        }

        void DrawStoryHud(float guiW, float guiH, StoryVersusSession story)
        {
            if (story == null)
                return;
            if (!story.FiftyRoundMatch || !story.IntroMatch)
            {
                DrawStandardStoryBar(guiW, story);
                return;
            }

            var powerLeft = GameMakerUiLayout.PowerPanelLeft;
            var powerRight = GameMakerUiLayout.PowerPanelRight(guiW);
            var panelLeft = GameMakerUiLayout.MainPanelLeft(guiW);
            var panelRight = GameMakerUiLayout.MainPanelRight(guiW);
            var columnW = (panelRight - panelLeft - 28f) / 3f;
            var column1 = panelLeft + 14f;
            var column2 = column1 + columnW;
            var column3 = column2 + columnW;
            var panel = new Color(10f / 255f, 23f / 255f, 27f / 255f);
            var gold = new Color(213f / 255f, 168f / 255f, 85f / 255f);

            GameMakerPixelTextGui.DrawRoundRect(powerLeft, 8f, powerRight, 76f, panel, false);
            GameMakerPixelTextGui.DrawFit(powerLeft + 14f, 12f, "파워", powerRight - powerLeft - 28f, 2f, gold);
            GameMakerPixelTextGui.DrawRoundRect(powerLeft + 14f, 50f, powerRight - 14f, 66f, new Color(42f / 255f, 60f / 255f, 63f / 255f), false);
            GameMakerPixelTextGui.DrawRoundRect(powerLeft + 14f, 50f, powerLeft + 14f + (powerRight - powerLeft - 28f) * _powerNormalized, 66f,
                new Color(237f / 255f, 187f / 255f, 76f / 255f), false);

            GameMakerPixelTextGui.DrawRoundRect(panelLeft, 8f, panelRight, 76f, panel, false);
            var roundLabel = story.BreakPending ? "브레이크" : story.CurrentRoundNumber + "/" + StoryConstants.MaxTurns;
            var turnLabel = story.CurrentTurn == StoryTurnSide.Player ? "손님 차례" : "바텐더 차례";
            var diff = story.PlayerScore - story.AiScore;
            var diffLabel = diff == 0 ? "동점" : "차이 " + Mathf.Abs(diff) + (diff > 0 ? "↑" : "↓");
            GameMakerPixelTextGui.DrawFit(column1, 11f, "합 " + roundLabel, columnW - 12f, 2f, Color.white);
            GameMakerPixelTextGui.DrawFit(column2, 11f, "손님 " + story.PlayerScore, columnW - 12f, 2f, Color.white);
            GameMakerPixelTextGui.DrawFit(column3, 11f, "바텐더 " + story.AiScore, columnW - 12f, 2f, Color.white);
            GameMakerPixelTextGui.DrawFit(column1, 43f, diffLabel, columnW - 12f, 2f, gold);
            GameMakerPixelTextGui.DrawFit(column2, 43f, turnLabel, columnW - 12f, 2f, gold);
            GameMakerPixelTextGui.DrawFit(column3, 43f, "H 도움말", columnW - 12f, 2f, Color.white);

            DrawStoryTurnBanner(guiW, story);
            if (story.MatchOver)
                DrawStoryMatchOver(guiW, story);
            else
            {
                DrawStoryShop(guiW, story);
                if (!string.IsNullOrEmpty(story.ItemMessage))
                    GameMakerPixelTextGui.DrawScaled(24f, 244f, story.ItemMessage, 1f, new Color(1f, 222f / 255f, 116f / 255f));
                DrawStoryDialoguePanel(story);
            }
        }

        void DrawStandardStoryBar(float guiW, StoryVersusSession story)
        {
            var panel = new Color(10f / 255f, 23f / 255f, 27f / 255f);
            GameMakerPixelTextGui.DrawRoundRect(18f, 8f, guiW - 18f, 76f, panel, false);
            var turnLabel = story.CurrentTurn == StoryTurnSide.Player ? "손님 차례" : "바텐더 차례";
            GameMakerPixelTextGui.DrawFit(32f, 14f,
                "손님 " + story.PlayerScore + "   바텐더 " + story.AiScore + "   " + turnLabel, 900f, 2f, Color.white);
            DrawStoryShop(guiW, story);
        }

        void DrawStoryTurnBanner(float guiW, StoryVersusSession story)
        {
            if (story.TurnBannerSeconds <= 0f || story.MatchOver)
                return;
            var bannerY = story.Dialogue.HasVisibleDialogue ? 242f : 166f;
            var maxFrames = StoryConstants.TurnBannerSeconds * 60f;
            var remaining = story.TurnBannerSeconds * 60f;
            var alpha = Mathf.Min(1f, remaining / 6f) * Mathf.Min(1f, (maxFrames - remaining) / 6f);
            var color = story.CurrentTurn == StoryTurnSide.Player
                ? new Color(1f, 214f / 255f, 110f / 255f)
                : new Color(98f / 255f, 211f / 255f, 231f / 255f);
            var round = story.CurrentRoundNumber;
            var turnLabel = story.CurrentTurn == StoryTurnSide.Player ? "손님 차례" : "바텐더 차례";
            var breakLabel = story.BreakPending ? "브레이크" : "0합";
            var text = round <= 0
                ? breakLabel + " · " + turnLabel
                : round + "합 · " + turnLabel + (round == StoryConstants.MaxTurns ? " (마지막)" : "");
            GameMakerPixelTextGui.DrawRoundRect(guiW * 0.5f - 220f, bannerY, guiW * 0.5f + 220f, bannerY + 64f,
                new Color(10f / 255f, 23f / 255f, 27f / 255f, 0.9f * alpha), false);
            GameMakerPixelTextGui.DrawRoundRect(guiW * 0.5f - 220f, bannerY, guiW * 0.5f + 220f, bannerY + 64f,
                new Color(color.r, color.g, color.b, alpha), true);
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, bannerY + 18f, text, 2, new Color(color.r, color.g, color.b, alpha));
        }

        void DrawStoryShop(float guiW, StoryVersusSession story)
        {
            var shopActive = story.IsHumanTurn();
            var gui = GameMakerUiLayout.GuiMouse();
            var brass = new Color(205f / 255f, 165f / 255f, 80f / 255f);
            GameMakerPixelTextGui.DrawMenuTextCentered(guiW * 0.5f, GameMakerUiLayout.StoryShopY - 36f, "상점", 1, brass);
            var prices = new[] { 200, 800, 400 };
            var names = new[] { "이동", "위험", "제거" };
            for (var i = 0; i < 3; i++)
            {
                var slot = GameMakerUiLayout.StoryShopSlotRect(guiW, i);
                var canBuy = shopActive && !story.ItemUsedThisTurn && story.PlayerScore >= prices[i]
                             && (i != 2 || story.FoulBallCountOnTable > 0);
                var hover = canBuy && GameMakerUiButton.Hit(gui.x, gui.y, slot.x, slot.y, slot.width, slot.height);
                var state = !canBuy
                    ? GameMakerUiButtonState.Disabled
                    : GameMakerUiButton.Resolve(hover, _ui.Press.IsPressed("shop" + (i + 1)));
                GameMakerUiButton.Draw("", slot.x, slot.y, slot.width, slot.height, true, state);
                var iconAlpha = canBuy ? 1f : 0.45f;
                DrawItemIcon(slot, (GameItemKind)(i + 1), 0.65f, slot.y + 29f, iconAlpha);
                var labelColor = canBuy ? new Color(1f, 222f / 255f, 116f / 255f) : new Color(148f / 255f, 148f / 255f, 148f / 255f);
                GameMakerPixelTextGui.DrawMenuTextCentered(slot.x + slot.width * 0.5f, slot.y - 14f,
                    (i + 1) + " " + names[i], 1, labelColor);
                GameMakerPixelTextGui.DrawMenuTextCentered(slot.x + slot.width * 0.5f, slot.y + 52f,
                    prices[i].ToString(), 1, labelColor, true);
            }

            GameMakerPixelTextGui.DrawScaled(16f, 684f, "H: 도움말  ·  아이템은 가진 점수에서 바로 차감", 1f, brass);
        }

        void DrawStoryDialoguePanel(StoryVersusSession story)
        {
            if (!story.Dialogue.HasVisibleDialogue)
                return;
            story.Dialogue.TryGetDisplay(out var speaker, out var line);
            GameMakerPixelTextGui.DrawSolidRect(170f, 84f, 1110f, 234f, new Color(13f / 255f, 37f / 255f, 32f / 255f, 0.96f));
            GameMakerPixelTextGui.DrawOutlineRect(170f, 84f, 1110f, 234f, new Color(205f / 255f, 165f / 255f, 80f / 255f));
            GameMakerPixelTextGui.DrawSolidRect(178f, 92f, 322f, 226f, new Color(33f / 255f, 66f / 255f, 53f / 255f));
            var dialogueId = story.Dialogue.MainDialogueId;
            if (string.IsNullOrEmpty(dialogueId))
                dialogueId = story.Dialogue.ActiveReactionId;
            var portraitFrame = StoryVersusPortraitFrame.Resolve(dialogueId);
            var portrait = GameMakerGuiSprites.LoadFrame("GameArt/Opening/spr_assistant_dialogue", portraitFrame);
            if (portrait != null)
                GameMakerGuiSprites.DrawPartExt(portrait, new Rect(0f, 0f, 342f, 380f), 192f, 94f, 0.34f, 0.34f, Color.white);
            GameMakerPixelTextGui.DrawFit(346f, 99f, "바텐더", 200f, 1.6f, new Color(232f / 255f, 189f / 255f, 104f / 255f), true);
            GameMakerPixelTextGui.DrawFit(346f, 132f, line ?? "", 735f, 2f, new Color(239f / 255f, 225f / 255f, 193f / 255f));
        }

        void DrawStoryMatchOver(float guiW, StoryVersusSession story)
        {
            GameMakerPixelTextGui.DrawSolidRect(120f, 580f, 1160f, 710f, new Color(12f / 255f, 34f / 255f, 30f / 255f, 0.92f));
            var assistant = GameMakerGuiSprites.LoadFrame("GameArt/Opening/spr_assistant_dialogue", 0);
            if (assistant != null)
                GameMakerGuiSprites.DrawExt(assistant, 1063f, 704f, 0.1f, 0.1f, Color.white);
            var scoreLine = "손님 " + story.PlayerScore + "  ·  바텐더 " + story.AiScore;
            GameMakerPixelTextGui.DrawMenuTextCentered(640f, 598f, scoreLine, 1, new Color(239f / 255f, 225f / 255f, 193f / 255f));
            story.Dialogue.TryGetDisplay(out _, out var line);
            if (!string.IsNullOrEmpty(line))
                GameMakerPixelTextGui.DrawMenuTextCentered(640f, 628f, "바텐더: " + line, 1, Color.white);
            GameMakerPixelTextGui.DrawMenuTextCentered(640f, 688f, "ENTER 또는 클릭: 메뉴로", 1, Color.white);
        }

        static void DrawItemIcon(Rect slot, GameItemKind item, float scale = 0.7f, float centerY = 0f, float alpha = 1f)
        {
            var sprite = LoadItemSprite(item);
            if (sprite == null)
                return;
            var cy = centerY > 0f ? centerY : slot.y + slot.height * 0.5f;
            var cx = slot.x + slot.width * 0.5f;
            GameMakerGuiSprites.DrawExt(sprite, cx, cy, scale, scale, new Color(1f, 1f, 1f, alpha));
        }

        static Sprite LoadItemSprite(GameItemKind item)
        {
            var path = item switch
            {
                GameItemKind.Move => "GameArt/Items/spr_item_move",
                GameItemKind.RiskShot => "GameArt/Items/spr_item_risk_shot",
                GameItemKind.RemoveFoul => "GameArt/Items/spr_item_remove",
                _ => null
            };
            return path == null ? null : GameMakerGuiSprites.LoadFrame(path, 0);
        }
    }
}
