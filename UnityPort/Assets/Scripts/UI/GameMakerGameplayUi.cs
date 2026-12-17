using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Rules;
using CushionChallenge.Story;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CushionChallenge.UI
{
    /// <summary>obj_ui Step_0 input (inventory, shop buttons, FX tick).</summary>
    public class GameMakerGameplayUi : MonoBehaviour
    {
        public readonly GameplayUiFxStore Fx = new();
        public readonly GameMakerUiPressTracker Press = new();

        public int InventoryPage { get; set; }
        public string UiMessage { get; set; } = "";
        public int UiMessageTimerFrames { get; set; }

        GameRoomController _room;

        public static GameMakerGameplayUi Ensure(GameRoomController room)
        {
            var existing = room.GetComponent<GameMakerGameplayUi>();
            if (existing != null)
                return existing;
            return room.gameObject.AddComponent<GameMakerGameplayUi>();
        }

        void Awake() => _room = GetComponent<GameRoomController>();

        void Update()
        {
            if (SettingsPanel.IsOpen) return;
            if (_room == null)
                return;
            // GMS obj_ui ages FX once per Step at option_game_speed 60 — not once per render frame.
            Fx.Tick(Time.deltaTime);
            if (UiMessageTimerFrames > 0)
            {
                UiMessageTimerFrames--;
                if (UiMessageTimerFrames <= 0)
                    UiMessage = "";
            }

            if (_room.Mode == GameModeKind.StoryFiftyRound
                && (_room.DialogueInputConsumed || _room.StorySession.InputLocked()))
            {
                Press.Cancel();
                return;
            }

            var ready = Press.PressTick();
            if (!string.IsNullOrEmpty(ready))
            {
                if (HandleReadyAction(ready))
                    return;
            }

            if (Press.PressFrames > 0)
                return;

            if (_room.Mode == GameModeKind.StoryFiftyRound)
                HandleStoryShopInput();
            else if (GameModeRules.ItemsEnabled(_room.Mode))
            {
                HandleEndlessInventoryInput();
                HandleEndlessRewardKeys();
            }
        }

        void HandleEndlessRewardKeys()
        {
            if (!_room.EndlessRules.RewardChoiceOpen)
                return;
            var kb = Keyboard.current;
            if (kb == null)
                return;
            if (kb.digit1Key.wasPressedThisFrame)
                Press.PressStart("reward1");
            if (kb.digit2Key.wasPressedThisFrame)
                Press.PressStart("reward2");
            if (kb.digit3Key.wasPressedThisFrame)
                Press.PressStart("reward3");
        }

        bool HandleReadyAction(string action)
        {
            if (_room.Mode == GameModeKind.StoryFiftyRound)
            {
                if (action == "shop1") return _room.TryStoryShopPurchase(GameItemKind.Move);
                if (action == "shop2") return _room.TryStoryShopPurchase(GameItemKind.RiskShot);
                if (action == "shop3") return _room.TryStoryShopPurchase(GameItemKind.RemoveFoul);
                return false;
            }

            if (action == "pageprev")
            {
                InventoryPage = Mathf.Max(0, InventoryPage - 1);
                return true;
            }

            if (action == "pagenext")
            {
                var count = _room.EndlessRules.Inventory.Count;
                var pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)GameMakerUiLayout.SlotCount));
                InventoryPage = Mathf.Min(pages - 1, InventoryPage + 1);
                return true;
            }

            if (action.StartsWith("reward") && action.Length == 7
                && int.TryParse(action.Substring(6, 1), out var choice))
            {
                if (_room.EndlessRules.RewardChoiceOpen
                    && _room.EndlessRules.TryChooseReward((GameItemKind)choice))
                {
                    UiMessage = "선택됨  " + GameItemRules.KoreanName((GameItemKind)choice);
                    UiMessageTimerFrames = 120;
                    _room.RefreshGameplayHud();
                }

                return true;
            }

            if (action.StartsWith("inv") && int.TryParse(action.Substring(3), out var index))
            {
                if (index >= 0 && index < _room.EndlessRules.Inventory.Count
                    && _room.TryUseEndlessInventoryIndex(index))
                {
                    UiMessage = "아이템 사용";
                    UiMessageTimerFrames = 120;
                }
                else
                {
                    UiMessage = "공이 멈출 때까지 기다리세요";
                    UiMessageTimerFrames = 120;
                }

                return true;
            }

            return false;
        }

        void HandleStoryShopInput()
        {
            var story = _room.StorySession;
            if (story == null || !story.IntroMatch || story.MatchOver || !story.IsHumanTurn() || story.InputLocked())
                return;

            var kb = Keyboard.current;
            var item = 0;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) item = 1;
                else if (kb.digit2Key.wasPressedThisFrame) item = 2;
                else if (kb.digit3Key.wasPressedThisFrame) item = 3;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                var gui = GameMakerUiLayout.GuiMouse();
                var guiW = GameConstants.TargetWidth;
                if (GameMakerUiLayout.HitRect(GameMakerUiLayout.StoryShopStripRect(guiW), gui))
                {
                    for (var slot = 0; slot < 3; slot++)
                    {
                        if (GameMakerUiLayout.HitRect(GameMakerUiLayout.StoryShopSlotRect(guiW, slot), gui))
                        {
                            item = slot + 1;
                            break;
                        }
                    }
                }
            }

            if (item <= 0)
                return;
            var kind = (GameItemKind)item;
            var price = GameItemRules.StoryPrice(kind, true);
            if (story.PlayerScore < price)
                return;
            Press.PressStart("shop" + item);
        }

        void HandleEndlessInventoryInput()
        {
            var rules = _room.EndlessRules;
            if (rules.GameOver)
                return;

            var guiW = GameConstants.TargetWidth;
            var gui = GameMakerUiLayout.GuiMouse();
            var mouse = Mouse.current;
            if (mouse == null)
                return;

            var invLength = rules.Inventory.Count;
            var pages = Mathf.Max(1, Mathf.CeilToInt(invLength / (float)GameMakerUiLayout.SlotCount));
            InventoryPage = Mathf.Clamp(InventoryPage, 0, pages - 1);

            if (GameMakerUiLayout.HitRect(new Rect(0, GameMakerUiLayout.InventoryY, guiW, GameMakerUiLayout.SlotSize), gui))
            {
                if (mouse.scroll.ReadValue().y > 0.01f)
                    InventoryPage = Mathf.Max(0, InventoryPage - 1);
                if (mouse.scroll.ReadValue().y < -0.01f)
                    InventoryPage = Mathf.Min(pages - 1, InventoryPage + 1);
            }

            if (rules.RewardChoiceOpen)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    for (var choice = 1; choice <= 3; choice++)
                    {
                        if (GameMakerUiLayout.HitRect(GameMakerUiLayout.RewardChoiceButton(choice), gui))
                            Press.PressStart("reward" + choice);
                    }
                }

                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame)
                return;

            if (InventoryPage > 0 && GameMakerUiLayout.HitRect(GameMakerUiLayout.InventoryPagePrevRect(guiW), gui))
            {
                Press.PressStart("pageprev");
                return;
            }

            if (InventoryPage < pages - 1 && GameMakerUiLayout.HitRect(GameMakerUiLayout.InventoryPageNextRect(guiW), gui))
            {
                Press.PressStart("pagenext");
                return;
            }

            for (var i = 0; i < GameMakerUiLayout.SlotCount; i++)
            {
                var index = InventoryPage * GameMakerUiLayout.SlotCount + i;
                if (index >= invLength)
                    break;
                if (GameMakerUiLayout.HitRect(GameMakerUiLayout.InventorySlotRect(guiW, i), gui))
                    Press.PressStart("inv" + index);
            }
        }

        // Item strips own presses that start on them. Crossing one while pulling
        // the cue must preserve the charge, including on the release frame.
        public bool BlocksCueDrag(bool dragging = false)
        {
            if (SettingsPanel.IsOpen) return true;
            if (_room != null && (_room.DialogueInputConsumed
                || _room.Mode == GameModeKind.StoryFiftyRound && _room.StorySession.InputLocked())) return true;
            if (_room == null)
                return false;
            if (_room.Mode == GameModeKind.StoryFiftyRound)
            {
                var story = _room.StorySession;
                return !dragging && story != null && story.IsHumanTurn()
                       && GameMakerUiLayout.HitRect(
                           GameMakerUiLayout.StoryShopStripRect(GameConstants.TargetWidth),
                           GameMakerUiLayout.GuiMouse());
            }

            if (!GameModeRules.ItemsEnabled(_room.Mode))
                return false;
            var rules = _room.EndlessRules;
            if (rules.RewardChoiceOpen || rules.Items.PendingRewardChoice)
                return true;
            if (dragging) return false;
            var gui = GameMakerUiLayout.GuiMouse();
            var guiW = GameConstants.TargetWidth;
            if (GameMakerUiLayout.HitRect(new Rect(GameMakerUiLayout.InventoryPagePrevRect(guiW).x,
                    GameMakerUiLayout.InventoryY, GameMakerUiLayout.InventoryTotalWidth() + 96f,
                    GameMakerUiLayout.SlotSize), gui))
                return true;
            return false;
        }

        public void OnEndlessShotBegin() => Fx.ClearShotFx();

        public void OnEndlessCushionHit(Vector2 roomPos, int count, bool risk)
        {
            var gui = roomPos;
            Fx.AddCushionHit(gui.x, gui.y, count, risk);
        }

        public void OnEndlessTargetHit(Vector2 roomPos, int creditedGain, int cushionCount, bool riskActive, int scoreBefore)
        {
            var gui = roomPos;
            var mult = riskActive ? Mathf.Pow(10f, cushionCount) : Mathf.Pow(2f, cushionCount);
            Fx.AddPayout(gui.x, gui.y, creditedGain, mult);
            if (creditedGain >= 1000)
                Fx.StartScoreGain(scoreBefore, creditedGain);
        }

        /// <summary>GMS story_versus_on_target_hit payout_fx + optional score_gain_fx (fifty-round mult).</summary>
        public void OnStoryTargetHit(Vector2 roomPos, int creditedGain, int cushionCount, bool riskActive, int scoreBefore)
        {
            var gui = roomPos;
            float mult;
            if (riskActive)
                mult = cushionCount <= 0 ? 1f : Mathf.Pow(10f, Mathf.Min(6, cushionCount));
            else
                mult = creditedGain / 100f;
            Fx.AddPayout(gui.x, gui.y, creditedGain, mult);
            if (creditedGain >= 1000)
                Fx.StartScoreGain(scoreBefore, creditedGain);
        }

        public void OnEndlessFoulHit(Vector2 roomPos, bool riskActive, int score, int pending)
        {
            var gui = roomPos;
            var from = riskActive ? score + pending : pending;
            Fx.StartScoreVoid(from, gui.x, gui.y);
        }
    }
}
