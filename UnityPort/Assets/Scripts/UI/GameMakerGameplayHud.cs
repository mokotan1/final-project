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
        bool CueDragging => _cue != null && _cue.IsDragging;
        float _powerNormalized;
        [SerializeField] GameMakerGameplayCanvasView _view;
        GameMakerGameplayPainter _draw;
        TavernDialogueFrame _dialogueFrame;
        BartenderRig _bartender;
        BartenderRig _resultBartender;
        static readonly int[] ShopPrices = { 200, 800, 400 };
        static readonly string[] ShopNames = { "이동", "위험", "제거" };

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
            if (_view == null)
            {
                var prefab = Resources.Load<GameMakerGameplayCanvasView>("UI/GameplayCanvas");
                if (prefab == null)
                {
                    Debug.LogError("Missing editor-built Resources/UI/GameplayCanvas.prefab. Run Build Gameplay uGUI Prefab.", this);
                    enabled = false;
                    return;
                }
                _view = Instantiate(prefab, transform);
                _view.name = "GameplayCanvas";
            }
            _draw = new GameMakerGameplayPainter(_view);
            // A regenerated prefab can already contain the editor preview. Reuse it.
            _resultBartender = _view.layers[(int)GameplayCanvasLayer.MatchOver].root.GetComponentInChildren<BartenderRig>(true);
            if (_resultBartender != null) _resultBartender.gameObject.SetActive(false);
            var root = _view.layers[(int)GameplayCanvasLayer.Dialogue].root;
            _dialogueFrame = root.GetComponentInChildren<TavernDialogueFrame>(true);
            if (_dialogueFrame != null)
            {
                _bartender = _dialogueFrame.GetComponentInChildren<BartenderRig>(true);
                _dialogueFrame.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (_cue == null)
                _cue = GetComponentInChildren<CueAimController>(true);
            _powerNormalized = 0f;
            if (_cue != null && _cue.TryGetPowerNormalized(out var power))
                _powerNormalized = power;
        }

        void LateUpdate()
        {
            if (_room == null || _ui == null || _view == null) return;
            _view.BeginFrame();
            var story = _room.StorySession;
            if (_resultBartender != null && _resultBartender.gameObject.activeSelf &&
                (_room.Mode != GameModeKind.StoryFiftyRound || !story.MatchOver))
                _resultBartender.gameObject.SetActive(false);
            if (_dialogueFrame != null && _dialogueFrame.gameObject.activeSelf &&
                (_room.Mode != GameModeKind.StoryFiftyRound || !story.IntroMatch || story.MatchOver || !story.Dialogue.HasVisibleDialogue))
                _dialogueFrame.gameObject.SetActive(false);
            DrawFxLayer(GameConstants.TargetWidth, GameConstants.TargetHeight);
            if (_room.Mode == GameModeKind.StoryFiftyRound)
                DrawStoryHud(GameConstants.TargetWidth, GameConstants.TargetHeight, _room.StorySession);
            else
                DrawEndlessHud(GameConstants.TargetWidth, _room.Mode, _room.EndlessRules);
            _view.EndFrame();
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
            _draw.Layer(GameplayCanvasLayer.CushionFx);
            // Fixed prefab pools bound geometry and text even in long or instrumented shots.
            var first = Mathf.Max(0, fx.CushionFx.Count - _view.layers[(int)GameplayCanvasLayer.CushionFx].texts.Length / 2);
            for (var i = first; i < fx.CushionFx.Count; i++)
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
                    _draw.DrawLine(x0, y0, x1, y1, 2f, new Color(color.r, color.g, color.b, 0.8f * fade));
                }

                var textHold = 30;
                var textFade = Mathf.Max(1, entry.Life - textHold);
                var textProgress = Mathf.Clamp01((entry.Age - textHold) / (float)textFade);
                var labelLane = (i % 3) - 1;
                var labelY = Mathf.Max(108f, Mathf.Round(entry.Y - 52f - 20f * labelLane - 16f * textProgress));
                var bonus = Mathf.Pow(entry.Risk ? 10f : 2f, entry.Count);
                var label = "CUSHION " + entry.Count + "   x" + bonus;
                const float labelScale = 3f;
                var halfW = _draw.TextWidth(label) * labelScale * 0.5f;
                var labelX = Mathf.Clamp(Mathf.Round(entry.X + ((i % 2) == 0 ? -10f : 10f)), halfW + 8f, guiW - halfW - 8f);
                var shadowA = 0.7f * (1f - textProgress);
                _draw.DrawScaled(labelX + 3f, labelY + 3f, label, labelScale, new Color(0, 0, 0, shadowA), anchor: TextAnchor.MiddleCenter);
                _draw.DrawScaled(labelX, labelY, label, labelScale,
                    new Color(color.r, color.g, color.b, 1f - textProgress), anchor: TextAnchor.MiddleCenter);
            }
        }

        void DrawPayoutFx(float guiW, GameplayUiFxStore fx)
        {
            _draw.Layer(GameplayCanvasLayer.PayoutFx);
            var first = Mathf.Max(0, fx.PayoutFx.Count - _view.layers[(int)GameplayCanvasLayer.PayoutFx].texts.Length / 3);
            for (var i = first; i < fx.PayoutFx.Count; i++)
            {
                var pay = fx.PayoutFx[i];
                var payProgress = pay.Age / (float)pay.Life;
                var payHold = 30;
                var payFadeProgress = Mathf.Clamp01((pay.Age - payHold) / (float)Mathf.Max(1, pay.Life - payHold));
                var payFade = 1f - payFadeProgress;
                var payLabel = "+" + pay.Points;
                var paySub = "x" + pay.Multiplier + " PAYOUT";
                var payScale = 3f;
                if (_draw.TextWidth(payLabel) * payScale > guiW - 32f) payScale = 2f;
                if (_draw.TextWidth(payLabel) * payScale > guiW - 32f) payScale = 1f;
                var subScale = 2f;
                if (_draw.TextWidth(paySub) * subScale > guiW - 32f) subScale = 1f;
                var half = Mathf.Max(_draw.TextWidth(payLabel) * payScale,
                    _draw.TextWidth(paySub) * subScale) * 0.5f;
                var payX = Mathf.Clamp(pay.X, half + 8f, guiW - half - 8f);
                var payY = Mathf.Max(150f, pay.Y - 42f - 42f * payProgress);
                _draw.DrawScaled(payX + 4f, payY + 4f, payLabel, payScale, new Color(0, 0, 0, 0.85f * payFade), anchor: TextAnchor.MiddleCenter);
                _draw.DrawScaled(payX, payY, payLabel, payScale, new Color(1f, 229f / 255f, 110f / 255f, payFade), anchor: TextAnchor.MiddleCenter);
                _draw.DrawScaled(payX, payY + 30f * subScale, paySub, subScale, new Color(1, 1, 1, payFade),
                    anchor: TextAnchor.MiddleCenter);
            }
        }

        void DrawScoreGainFx(float guiW, float guiH, GameplayUiFxStore fx)
        {
            _draw.Layer(GameplayCanvasLayer.ScoreGainFx);
            if (!fx.ScoreGainFx.Active)
                return;
            var big = fx.ScoreGainFx;
            var bigT = Mathf.Clamp01(big.Age / 42f);
            var bigEased = 1f - Mathf.Pow(1f - bigT, 4f);
            var bigAlpha = Mathf.Min(1f, big.Age / 5f) * Mathf.Min(1f, (big.Life - big.Age) / 28f);
            var bigY = guiH * 0.48f - 18f * Mathf.Min(1f, big.Age / 24f);
            var burst = Mathf.Max(0f, 1f - big.Age / 24f);
            _draw.DrawSolidRect(0, 0, guiW, guiH, new Color(1f, 210f / 255f, 74f / 255f, 0.18f * burst));
            _draw.DrawRoundRect(guiW * 0.5f - 260f, bigY - 92f, guiW * 0.5f + 260f, bigY + 96f,
                new Color(9f / 255f, 23f / 255f, 27f / 255f, 0.86f * bigAlpha), false);
            _draw.DrawRoundRect(guiW * 0.5f - 260f, bigY - 92f, guiW * 0.5f + 260f, bigY + 96f,
                new Color(1f, 207f / 255f, 78f / 255f, bigAlpha), true);
            // GMS Draw_64: title + gain number keep make_color_rgb(255, 207, 78); TOTAL is white.
            var gold = new Color(255f / 255f, 207f / 255f, 78f / 255f, bigAlpha);
            var title = big.Life - big.Age <= 60 ? "PAYOUT!" : "BIG SCORE";
            _draw.DrawScaled(guiW * 0.5f, bigY - 62f, title, 1.4f, gold, anchor: TextAnchor.MiddleCenter);
            var numberScale = 2.85f + 1.05f * burst;
            _draw.DrawScaled(guiW * 0.5f, bigY - 6f,
                "+" + Mathf.RoundToInt(big.Gain * bigEased), numberScale,
                gold, true, TextAnchor.MiddleCenter);
            _draw.DrawScaled(guiW * 0.5f, bigY + 62f,
                "TOTAL " + (big.From + Mathf.RoundToInt(big.Gain * bigEased)), 1.25f,
                new Color(1, 1, 1, bigAlpha), anchor: TextAnchor.MiddleCenter);
        }

        void DrawScoreVoidFx(GameplayUiFxStore fx)
        {
            _draw.Layer(GameplayCanvasLayer.ScoreVoidFx);
            if (!fx.ScoreVoidFx.Active)
                return;
            var v = fx.ScoreVoidFx;
            var t = Mathf.Clamp01(v.Age / (float)v.Life);
            var points = Mathf.RoundToInt(v.From * (1f - t) * (1f - t));
            var alpha = Mathf.Min(1f, (1f - t) * 3f);
            _draw.DrawSolidRect(0, 0, GameConstants.TargetWidth, GameConstants.TargetHeight,
                new Color(230f / 255f, 35f / 255f, 55f / 255f, 0.12f * alpha));
            _draw.DrawScaled(v.X + 3f, v.Y - 50f + 3f, "FOUL!", 2.1f, new Color(0, 0, 0, alpha), anchor: TextAnchor.MiddleCenter);
            _draw.DrawScaled(v.X + 3f, v.Y - 15f + 3f, points + " -> 0", 1.7f, new Color(0, 0, 0, alpha), anchor: TextAnchor.MiddleCenter);
            _draw.DrawScaled(v.X, v.Y - 50f, "FOUL!", 2.1f, new Color(1f, 78f / 255f, 88f / 255f, alpha), anchor: TextAnchor.MiddleCenter);
            _draw.DrawScaled(v.X, v.Y - 15f, points + " -> 0", 1.7f, new Color(1f, 78f / 255f, 88f / 255f, alpha), anchor: TextAnchor.MiddleCenter);
        }

        void DrawRing(float cx, float cy, float radius, Color color, float alpha)
        {
            const int segments = 24;
            var ringColor = new Color(color.r, color.g, color.b, alpha);
            for (var s = 0; s < segments; s++)
            {
                var a0 = s / (float)segments * Mathf.PI * 2f;
                var a1 = (s + 1) / (float)segments * Mathf.PI * 2f;
                _draw.DrawLine(cx + Mathf.Cos(a0) * radius, cy - Mathf.Sin(a0) * radius,
                    cx + Mathf.Cos(a1) * radius, cy - Mathf.Sin(a1) * radius, 2f, ringColor);
            }

        }

        void DrawEndlessHud(float guiW, GameModeKind mode, EndlessRulesEngine rules)
        {
            _draw.Layer(GameplayCanvasLayer.EndlessHud);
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

            _draw.DrawRoundRect(powerLeft, 8f, powerRight, 76f, panel, false);
            _draw.DrawFit(powerLeft + 14f, 12f, "파워", powerRight - powerLeft - 28f, 2f, gold);
            _draw.DrawRoundRect(powerLeft + 14f, 50f, powerRight - 14f, 66f, new Color(42f / 255f, 60f / 255f, 63f / 255f), false);
            var fillW = (powerRight - powerLeft - 28f) * _powerNormalized;
            _draw.DrawRoundRect(powerLeft + 14f, 50f, powerLeft + 14f + fillW, 66f,
                new Color(237f / 255f, 187f / 255f, 76f / 255f), false);

            _draw.DrawRoundRect(panelLeft, 8f, panelRight, 76f, panel, false);
            _draw.DrawFit(panelLeft + 14f, 11f, "기회 " + rules.Chances + "/3", 230f, 2f, Color.white);
            _draw.DrawFit(panelMid - 8f, 11f, "점수 " + displayScore, 260f, 2f, Color.white, anchor: TextAnchor.UpperRight);
            _draw.DrawFit(panelRight - 14f, 11f, "최고 " + rules.BestScore, 360f, 2f, Color.white, anchor: TextAnchor.UpperRight);
            if (status != "")
                _draw.DrawFit(panelLeft + 14f, 43f, status, 260f, 2f, statusColor);
            else
                _draw.DrawFit(panelLeft + 14f, 43f,
                    rules.BestScore <= 0 ? "첫 기록" : "간격 " + bestGap, 260f, 2f, gold);
            _draw.DrawFit(panelMid - 8f, 43f, "파울 " + foulCount + "/" + foulCap, 230f, 2f, gold, anchor: TextAnchor.UpperRight);
            if (itemsOn)
                _draw.DrawFit(panelRight - 14f, 43f,
                    "아이템 " + rules.Items.ItemMeter + "/" + rules.Items.ItemGoal + " " + nextDesc, 400f, 2f, Color.white, anchor: TextAnchor.UpperRight);
            else
                _draw.DrawFit(panelRight - 14f, 43f, GameModeRules.DisplayName(mode) + "  " + nextDesc,
                    400f, 2f, gold, anchor: TextAnchor.UpperRight);

            if (rules.PlaceMode && AllBallsStopped())
                DrawPlaceModeHint(rules.PlaceFromItem);

            if (itemsOn)
            {
                DrawInventory(guiW, rules);
                _draw.Layer(GameplayCanvasLayer.Inventory);
                if (_ui.UiMessageTimerFrames > 0)
                    _draw.DrawTopCentered(guiW * 0.5f, GameMakerUiLayout.InventoryY - 50f,
                        _ui.UiMessage, 1, Color.white);
                if (rules.RewardChoiceOpen)
                    DrawRewardChoice(guiW, rules.Inventory.Count);
                if (!CueDragging) DrawItemTooltip(guiW, rules);
            }
        }

        bool AllBallsStopped() =>
            FindObjectsByType<BilliardBallMotor>(FindObjectsSortMode.None).All(b => !b.IsMoving);

        void DrawPlaceModeHint(bool fromItem)
        {
            _draw.Layer(GameplayCanvasLayer.Placement);
            var hint = GameMakerUiLayout.PlaceModeHintPanel;
            _draw.DrawRoundRect(hint.x, hint.y, hint.xMax, hint.yMax,
                new Color(10f / 255f, 23f / 255f, 27f / 255f, 0.86f), false);
            var title = fromItem ? "테이블을 클릭해 공을 옮기세요" : "테이블을 클릭해 공을 놓으세요";
            _draw.DrawTopCentered(640f, 162f, title, 2, new Color(1f, 222f / 255f, 116f / 255f), true);
            _draw.DrawTopCentered(640f, 197f, "초록 영역의 빈 곳을 선택하세요", 2, Color.white);
        }

        void DrawInventory(float guiW, EndlessRulesEngine rules)
        {
            _draw.Layer(GameplayCanvasLayer.Inventory);
            var startX = GameMakerUiLayout.InventoryStartX(guiW);
            var invLength = rules.Inventory.Count;
            var pages = Mathf.Max(1, Mathf.CeilToInt(invLength / (float)GameMakerUiLayout.SlotCount));
            _ui.InventoryPage = Mathf.Clamp(_ui.InventoryPage, 0, pages - 1);
            var gui = GameMakerUiLayout.GuiMouse();
            _draw.DrawTopCentered(guiW * 0.5f, GameMakerUiLayout.InventoryY - 34f, "인벤토리", 1, new Color(213f / 255f, 168f / 255f, 85f / 255f));

            for (var i = 0; i < GameMakerUiLayout.SlotCount; i++)
            {
                var slot = GameMakerUiLayout.InventorySlotRect(guiW, i);
                var index = _ui.InventoryPage * GameMakerUiLayout.SlotCount + i;
                var hover = !CueDragging && GameMakerUiButton.Hit(gui.x, gui.y, slot.x, slot.y, slot.width, slot.height);
                var state = index >= invLength
                    ? GameMakerUiButtonState.Disabled
                    : GameMakerUiButton.Resolve(hover, _ui.Press.IsPressed("inv" + index));
                _draw.Button("", slot, state);
                if (index < invLength)
                    DrawItemIcon(slot, rules.Inventory[index]);
            }

            var prevState = _ui.InventoryPage <= 0
                ? GameMakerUiButtonState.Disabled
                : GameMakerUiButton.Resolve(
                    GameMakerUiButton.Hit(gui.x, gui.y, startX - 48f, GameMakerUiLayout.InventoryY, 40f, GameMakerUiLayout.SlotSize),
                    _ui.Press.IsPressed("pageprev"));
            _draw.Button("<", GameMakerUiLayout.InventoryPagePrevRect(guiW), prevState);
            var nextRect = GameMakerUiLayout.InventoryPageNextRect(guiW);
            var nextState = _ui.InventoryPage >= pages - 1
                ? GameMakerUiButtonState.Disabled
                : GameMakerUiButton.Resolve(GameMakerUiButton.Hit(gui.x, gui.y, nextRect.x, nextRect.y, nextRect.width, nextRect.height),
                    _ui.Press.IsPressed("pagenext"));
            _draw.Button(">", nextRect, nextState);
            _draw.DrawTopCentered(guiW * 0.5f, GameMakerUiLayout.InventoryY + GameMakerUiLayout.SlotSize + 10f,
                (_ui.InventoryPage + 1) + " / " + pages, 1, new Color(213f / 255f, 168f / 255f, 85f / 255f));
        }

        void DrawRewardChoice(float guiW, int ownedCount)
        {
            _draw.Layer(GameplayCanvasLayer.Rewards);
            var panel = GameMakerUiLayout.RewardChoicePanel;
            _draw.DrawRoundRect(panel.x, panel.y, panel.xMax, panel.yMax,
                new Color(10f / 255f, 23f / 255f, 27f / 255f), false);
            _draw.DrawTopCentered(guiW * 0.5f, 250f, "보상을 선택하세요", 1, Color.white);
            _draw.DrawTopCentered(guiW * 0.5f, 268f, "소유  " + ownedCount, 1, Color.white);
            var gui = GameMakerUiLayout.GuiMouse();
            for (var choice = 1; choice <= 3; choice++)
            {
                var rect = GameMakerUiLayout.RewardChoiceButton(choice);
                var hover = GameMakerUiButton.Hit(gui.x, gui.y, rect.x, rect.y, rect.width, rect.height);
                var state = GameMakerUiButton.Resolve(hover, _ui.Press.IsPressed("reward" + choice));
                _draw.Button("", rect, state);
                DrawItemIcon(rect, (GameItemKind)choice, 1f, 325f);
                var label = choice switch
                {
                    1 => "PLACE BALL",
                    2 => "10X RISK",
                    _ => "REMOVE FOUL"
                };
                _draw.DrawFit(rect.x + 50f, 365f, label, 92f, 1f, Color.white, anchor: TextAnchor.UpperCenter);
            }
        }

        void DrawItemTooltip(float guiW, EndlessRulesEngine rules)
        {
            _draw.Layer(GameplayCanvasLayer.Tooltip);
            if (SettingsPanel.IsOpen) return;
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
            _draw.DrawSolidRect(tx + 4f, ty + 4f, tx + tw + 4f, ty + th + 4f, new Color(0, 0, 0, 0.88f));
            _draw.DrawSolidRect(tx, ty, tx + tw, ty + th, new Color(10f / 255f, 23f / 255f, 27f / 255f));
            _draw.DrawOutlineRect(tx, ty, tx + tw, ty + th, new Color(213f / 255f, 168f / 255f, 85f / 255f));
            _draw.DrawFit(tx + 16f, ty + 16f, GameItemRules.KoreanName(kind), tw - 32f, 2f,
                new Color(1f, 222f / 255f, 116f / 255f));
            _draw.DrawFit(tx + 16f, ty + 57f, GameItemRules.KoreanEffect(kind), tw - 32f, 2f, Color.white);
            _draw.DrawFit(tx + 16f, ty + 100f, "사용: " + GameItemRules.KoreanHint(kind), tw - 32f, 2f,
                new Color(179f / 255f, 224f / 255f, 210f / 255f));
        }

        void DrawStoryHud(float guiW, float guiH, StoryVersusSession story)
        {
            _draw.Layer(GameplayCanvasLayer.StoryHud);
            if (story == null)
                return;
            if (!story.IntroMatch)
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

            _draw.DrawRoundRect(powerLeft, 8f, powerRight, 76f, panel, false);
            _draw.DrawFit(powerLeft + 14f, 12f, "파워", powerRight - powerLeft - 28f, 2f, gold);
            _draw.DrawRoundRect(powerLeft + 14f, 50f, powerRight - 14f, 66f, new Color(42f / 255f, 60f / 255f, 63f / 255f), false);
            _draw.DrawRoundRect(powerLeft + 14f, 50f, powerLeft + 14f + (powerRight - powerLeft - 28f) * _powerNormalized, 66f,
                new Color(237f / 255f, 187f / 255f, 76f / 255f), false);

            _draw.DrawRoundRect(panelLeft, 8f, panelRight, 76f, panel, false);
            var roundLabel = story.BreakPending ? "브레이크" : story.CurrentRoundNumber + "/" + StoryConstants.MaxTurns;
            var turnLabel = story.CurrentTurn == StoryTurnSide.Player ? "손님 차례" : "바텐더 차례";
            var diff = story.PlayerScore - story.AiScore;
            var diffLabel = diff == 0 ? "동점" : "차이 " + Mathf.Abs(diff) + (diff > 0 ? "↑" : "↓");
            _draw.DrawFit(column1, 11f, "합 " + roundLabel, columnW - 12f, 2f, Color.white);
            _draw.DrawFit(column2, 11f, "손님 " + story.PlayerScore, columnW - 12f, 2f, Color.white);
            _draw.DrawFit(column3, 11f, "바텐더 " + story.AiScore, columnW - 12f, 2f, Color.white);
            _draw.DrawFit(column1, 43f, diffLabel, columnW - 12f, 2f, gold);
            _draw.DrawFit(column2, 43f, turnLabel, columnW - 12f, 2f, gold);
            _draw.DrawFit(column3, 43f, "H 도움말", columnW - 12f, 2f, Color.white);

            DrawStoryTurnBanner(guiW, story);
            if (story.MatchOver)
                DrawStoryMatchOver(guiW, story);
            else
            {
                DrawStoryShop(guiW, story);
                _draw.Layer(GameplayCanvasLayer.StoryHud);
                if (!string.IsNullOrEmpty(story.ItemMessage))
                    _draw.DrawScaled(24f, 244f, story.ItemMessage, 1f, new Color(1f, 222f / 255f, 116f / 255f));
                DrawStoryDialoguePanel(story);
                if (story.TurnSkipSeconds > 0)
                {
                    _draw.Layer(GameplayCanvasLayer.StoryHud);
                    _draw.DrawScaled(24, story.Dialogue.HasVisibleDialogue ? 314 : 144, story.TurnSkipMessage, 1, Color.white);
                }
            }
        }

        void DrawStandardStoryBar(float guiW, StoryVersusSession story)
        {
            _draw.Layer(GameplayCanvasLayer.StoryVerify);
            _draw.DrawScaled(24, 16, "STORY AI VERIFY", 1, Color.white);
            _draw.DrawScaled(24, 44, "YOU  " + story.PlayerScore + "  CH " + story.PlayerChances, 1, Color.white);
            _draw.DrawScaled(24, 72, "AI   " + story.AiScore + "  CH " + story.AiChances, 1, Color.white);
            _draw.DrawScaled(24, 100, story.CurrentTurn == StoryTurnSide.Player ? "PLAYER TURN" : "AI TURN", 1, Color.white);
            if (story.LastAiHasResult && story.LastAiPredictedCushions >= 2)
            {
                _draw.DrawScaled(24, 128, "AI PRED " + story.LastAiPredictedCushions + " / ACTUAL " + story.LastAiActualCushions, 1, Color.white);
                var result = story.LastAiFoul ? "FOUL" : story.LastAiPoints > 0 ? "+" + story.LastAiPoints : "MISS";
                _draw.DrawScaled(24, 156, "AI RESULT " + result, 1, Color.white);
            }
            if (story.TurnSkipSeconds > 0)
                _draw.DrawScaled(24, 184, story.TurnSkipMessage, 1, Color.white);
            if (story.MatchOver)
                _draw.DrawTopCentered(guiW * 0.5f, 320, story.Winner == 0 ? "YOU WIN" : story.Winner == 1 ? "AI WINS" : "DRAW", 1, Color.white);
        }

        void DrawStoryTurnBanner(float guiW, StoryVersusSession story)
        {
            _draw.Layer(GameplayCanvasLayer.TurnBanner);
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
            _draw.DrawRoundRect(guiW * 0.5f - 220f, bannerY, guiW * 0.5f + 220f, bannerY + 64f,
                new Color(10f / 255f, 23f / 255f, 27f / 255f, 0.9f * alpha), false);
            _draw.DrawRoundRect(guiW * 0.5f - 220f, bannerY, guiW * 0.5f + 220f, bannerY + 64f,
                new Color(color.r, color.g, color.b, alpha), true);
            _draw.DrawTopCentered(guiW * 0.5f, bannerY + 18f, text, 2, new Color(color.r, color.g, color.b, alpha), true);
        }

        void DrawStoryShop(float guiW, StoryVersusSession story)
        {
            _draw.Layer(GameplayCanvasLayer.Shop);
            var shopActive = story.IsHumanTurn();
            var gui = GameMakerUiLayout.GuiMouse();
            var brass = new Color(205f / 255f, 165f / 255f, 80f / 255f);
            _draw.DrawTopCentered(guiW * 0.5f, GameMakerUiLayout.StoryShopY - 36f, "상점", 1, brass);
            var prices = ShopPrices;
            var names = ShopNames;
            for (var i = 0; i < 3; i++)
            {
                var slot = GameMakerUiLayout.StoryShopSlotRect(guiW, i);
                var canBuy = shopActive && !story.ItemUsedThisTurn && story.PlayerScore >= prices[i]
                             && (i != 2 || story.FoulBallCountOnTable > 0);
                var hover = !CueDragging && canBuy && GameMakerUiButton.Hit(gui.x, gui.y, slot.x, slot.y, slot.width, slot.height);
                var state = !canBuy
                    ? GameMakerUiButtonState.Disabled
                    : GameMakerUiButton.Resolve(hover, _ui.Press.IsPressed("shop" + (i + 1)));
                _draw.Button("", slot, state);
                var iconAlpha = canBuy ? 1f : 0.45f;
                DrawItemIcon(slot, (GameItemKind)(i + 1), 0.65f, slot.y + 29f, iconAlpha);
                var labelColor = canBuy ? new Color(1f, 222f / 255f, 116f / 255f) : new Color(148f / 255f, 148f / 255f, 148f / 255f);
                _draw.DrawTopCentered(slot.x + slot.width * 0.5f, slot.y - 14f,
                    (i + 1) + " " + names[i], 1, labelColor);
                _draw.DrawMenuTextCentered(slot.x + slot.width * 0.5f, slot.y + 52f,
                    prices[i].ToString(), 1, labelColor, true);
            }

            _draw.DrawScaled(16f, 684f, "H: 도움말  ·  아이템은 가진 점수에서 바로 차감", 1f, brass);
        }

        void DrawStoryDialoguePanel(StoryVersusSession story)
        {
            _draw.Layer(GameplayCanvasLayer.Dialogue);
            if (!story.Dialogue.HasVisibleDialogue)
                return;
            story.Dialogue.TryGetDisplay(out var speaker, out var line);
            var dialogueId = story.Dialogue.MainDialogueId;
            if (string.IsNullOrEmpty(dialogueId))
                dialogueId = story.Dialogue.ActiveReactionId;
            bool guest = speaker == "플레이어" || speaker == "손님" || speaker == "Player";
            if (_dialogueFrame == null)
            {
                var layer = _view.layers[(int)GameplayCanvasLayer.Dialogue];
                var panel = GameMakerMenuUiRect.Box(layer.root.transform, "DialogueFrame", 110, 86, 1060, 142);
                panel.SetAsFirstSibling();
                _dialogueFrame = panel.gameObject.AddComponent<TavernDialogueFrame>();
                _dialogueFrame.Compact = true;
                var portrait = GameMakerMenuUiRect.Box(panel, "PortraitWindow", 10, 10, 160, 118);
                portrait.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                _bartender = BartenderRig.Create(portrait, -5, -1, 0.51f);
            }
            if (!_dialogueFrame.gameObject.activeSelf) _dialogueFrame.gameObject.SetActive(true);
            _bartender.SetLine(dialogueId, line, !guest);
            _draw.DrawFit(310, 102, guest ? "손님" : "바텐더", 200, 1.6f, new Color32(255, 207, 120, 255), true);
            if (story.Dialogue.SkippableActive)
                _draw.DrawScaled(1136, 107, "클릭  /  ENTER   다음", 1, new Color32(232, 189, 104, 255), anchor: TextAnchor.UpperRight, maxWidth: 220);
            _draw.DrawScaled(310, 142, line ?? "", 1.8f, new Color32(248, 235, 206, 255), maxWidth: 830, wrap: true, height: 76);
        }

        void DrawStoryMatchOver(float guiW, StoryVersusSession story)
        {
            _draw.Layer(GameplayCanvasLayer.MatchOver);
            _draw.DrawSolidRect(120f, 580f, 1160f, 710f, new Color(12f / 255f, 34f / 255f, 30f / 255f, 0.92f));
            var scoreLine = "손님 " + story.PlayerScore + "  ·  바텐더 " + story.AiScore + "  ·  " + story.CompletedPairs + "합";
            _draw.DrawMenuTextCentered(640f, 598f, scoreLine, 1, new Color(239f / 255f, 225f / 255f, 193f / 255f), baseFontSize: 11);
            story.Dialogue.TryGetDisplay(out _, out var line);
            var result = string.IsNullOrEmpty(story.ResultDialogue.Text)
                ? StoryVersusSession.BuildResultDialogue(story.Winner) : story.ResultDialogue;
            if (string.IsNullOrEmpty(line)) line = result.Text;
            if (_resultBartender == null)
            {
                var layer = _view.layers[(int)GameplayCanvasLayer.MatchOver];
                _resultBartender = BartenderRig.Create(layer.root.transform, 1002, 586, .32f);
            }
            if (!_resultBartender.gameObject.activeSelf) _resultBartender.gameObject.SetActive(true);
            _resultBartender.SetLine(result.Id, line, true);
            _draw.DrawMenuTextCentered(640f, 628f, "바텐더: " + line, 1, Color.white, baseFontSize: 11);
            _draw.DrawMenuTextCentered(640f, 658f, result.Discount, 1, Color.white, baseFontSize: 11);
            _draw.DrawMenuTextCentered(640f, 688f, "ENTER 또는 클릭: 메뉴로", 1, Color.white, baseFontSize: 11);
        }

        void DrawItemIcon(Rect slot, GameItemKind item, float scale = 0.7f, float centerY = 0f, float alpha = 1f)
        {
            var sprite = LoadItemSprite(item);
            if (sprite == null)
                return;
            var cy = centerY > 0f ? centerY : slot.y + slot.height * 0.5f;
            var cx = slot.x + slot.width * 0.5f;
            _draw.DrawExt(sprite, cx, cy, scale, scale, new Color(1f, 1f, 1f, alpha));
        }

        Sprite LoadItemSprite(GameItemKind item) => _view.Item(item);

#if UNITY_EDITOR
        /// <summary>Editor authoring preview uses the same layout path as the player, so saved children expose GMS positions.</summary>
        public void BuildEditorPreview(GameMakerGameplayCanvasView view, GameMakerGameplayUi ui)
        {
            _view = view;
            _ui = ui;
            _draw = new GameMakerGameplayPainter(view);
            var rules = new EndlessRulesEngine();
            rules.ResetRun(0);
            for (var i = 0; i < 6; i++) rules.Items.Inventory.Add((GameItemKind)(i % 3 + 1));
            ui.UiMessage = "아이템을 선택하세요";
            ui.UiMessageTimerFrames = 60;
            view.BeginFrame();
            DrawEndlessHud(1280, GameModeKind.Endless, rules);
            DrawRewardChoice(1280, 6);
            var story = new StoryVersusSession();
            story.BeginFiftyRoundMatch();
            story.Dialogue.ShowMain("BREAK-ASSIGN", "바텐더", "첫 공은 제가 칠게요. 잘 보세요.", 10);
            DrawStoryHud(1280, 720, story);
            story.Dialogue.Skip();
            DrawStoryMatchOver(1280, story);
            DrawStandardStoryBar(1280, story);
            _draw.Layer(GameplayCanvasLayer.TurnBanner);
            _draw.DrawRoundRect(420, 242, 860, 306, new Color(10f / 255f, 23f / 255f, 27f / 255f, 0.9f), false);
            _draw.DrawOutlineRect(420, 242, 860, 306, new Color(1, 214f / 255f, 110f / 255f));
            _draw.DrawTopCentered(640, 260, "브레이크 · 손님 차례", 2, Color.white);
            _draw.Layer(GameplayCanvasLayer.Tooltip);
            _draw.DrawSolidRect(350, 420, 910, 568, new Color(10f / 255f, 23f / 255f, 27f / 255f));
            _draw.DrawOutlineRect(350, 420, 910, 568, new Color(213f / 255f, 168f / 255f, 85f / 255f));
            _draw.DrawFit(366, 436, GameItemRules.KoreanName(GameItemKind.Move), 528, 2, Color.yellow);
            _draw.DrawFit(366, 477, GameItemRules.KoreanEffect(GameItemKind.Move), 528, 2, Color.white);
            _draw.DrawFit(366, 520, "사용: " + GameItemRules.KoreanHint(GameItemKind.Move), 528, 2, Color.white);
            view.EndFrame();
            foreach (var layer in view.layers)
                layer.root.SetActive(layer == view.layers[(int)GameplayCanvasLayer.StoryHud]
                    || layer == view.layers[(int)GameplayCanvasLayer.Shop]
                    || layer == view.layers[(int)GameplayCanvasLayer.Dialogue]);
        }
#endif
    }
}
