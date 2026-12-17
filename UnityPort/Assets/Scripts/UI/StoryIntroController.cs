using System.Collections.Generic;
using CushionChallenge.Bootstrap;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Story;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CushionChallenge.UI
{
    public class StoryIntroController : MonoBehaviour
    {
        enum Phase { Offering, Order, Serving, Talk, Experience, Lesson, Opening, Starting }
        static readonly Key[] NumberKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
        readonly Queue<StoryDialogueEntry> _lines = new();
        StoryIntroView _view;
        SettingsPanel _settings;
        DrinkPreparationGraphic _preparation;
        const float OrderFade = .43f;
        float _reveal;
        Phase _phase;
        int _focus, _drink;
        Vector2 _pointer;
        float _time, _inputLock;
        bool _placed;

        public string CurrentId { get; private set; }
        public bool InLesson => _phase == Phase.Lesson;
        public int ChoiceCount => _phase == Phase.Order ? 5 : _phase == Phase.Experience ? 2 : 0;
        int FirstRow => _phase == Phase.Experience ? 5 : 0;

        void Start()
        {
            PortSceneCamera.EnsureMainCamera();
            PortUiRuntime.EnsureEventSystem();
            _view = StoryIntroUiBuilder.Build(transform, out _, out _);
            _settings = SettingsPanel.ForIntro(transform, _view.Lesson);
            _view.Answers[0].text = Entry("YES").line;
            _view.Answers[1].text = Entry("NO").line;
            _view.ShowDialogue(false);
            _view.Focus(0, 5, 0);
            _view.Offer(0);
        }

        static StoryDialogueEntry Entry(string key)
        {
            if (StoryDialogueDatabase.TryGet("OPN-" + key, out var entry)) return entry;
            throw new System.InvalidOperationException("Missing opening dialogue OPN-" + key);
        }

        void Enqueue(string trigger)
        {
            foreach (var row in StoryDialogueDatabase.Entries)
                if (row.trigger == trigger)
                    _lines.Enqueue(row);
        }

        void Update()
        {
            if (_settings.BlocksIntro) return;
            if (_phase == Phase.Offering)
            {
                HandMenu(Time.deltaTime);
                return;
            }
            if (_phase == Phase.Lesson)
            {
                var state = _view.Lesson.Tick(_view.Fade, Time.deltaTime);
                if (state == StoryLesson.State.Unavailable) UseDialogueFallback();
                else if (state == StoryLesson.State.Complete || Keyboard.current?.spaceKey.wasPressedThisFrame == true)
                    SkipLesson();
                return;
            }
            if (_phase == Phase.Serving)
            {
                Serve(Time.deltaTime);
                return;
            }
            if (_phase == Phase.Opening)
            {
                var color = _view.Prompt.color;
                color.a = .76f + .24f * Mathf.Sin(Time.unscaledTime * 4);
                _view.Prompt.color = color;
            }
            _inputLock -= Time.deltaTime;
            if (_inputLock > 0 || _phase == Phase.Starting) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool confirm = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
            if (ChoiceCount == 0)
            {
                if (click || confirm) Advance();
                return;
            }
            if (mouse != null && (click || _pointer != mouse.position.ReadValue()))
            {
                _pointer = mouse.position.ReadValue();
                var canvas = _view.GetComponent<Canvas>();
                var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                for (int i = 0; i < ChoiceCount; i++)
                {
                    var row = _view.Rows[FirstRow + i];
                    if (!RectTransformUtility.RectangleContainsScreenPoint(row, _pointer, cam)) continue;
                    Focus(i);
                    if (click) { Choose(i); return; }
                    break;
                }
            }
            if (kb == null) return;
            for (int i = 0; i < ChoiceCount; i++)
                if (kb[NumberKeys[i]].wasPressedThisFrame) { Choose(i); return; }
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                Focus((_focus + ChoiceCount - 1) % ChoiceCount);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                Focus((_focus + 1) % ChoiceCount);
            if (confirm) Choose(_focus);
        }

        void HandMenu(float delta)
        {
            const float duration = 1.6f;
            float previous = _time;
            _time += Mathf.Min(delta, .1f);
            if (previous < .32f && _time >= .32f) PortAudio.PlaySfx("snd_menu_slide", .45f);
            _view.Offer(Mathf.Clamp01(_time / duration));
            if (_time < duration) return;
            _time = 0;
            _view.ShowDialogue(true);
            Show(Entry("01"));
        }

        void Focus(int index)
        {
            _focus = index;
            _view.Focus(FirstRow, ChoiceCount, index);
        }

        public void Choose(int index)
        {
            if (SettingsPanel.IsOpen || index < 0 || index >= ChoiceCount) return;
            Focus(index);
            PortAudio.PlaySfx("snd_ui_click", .5f);
            if (_phase == Phase.Order)
            {
                _drink = index;
                _phase = Phase.Serving;
                _view.Actor.Listen();
                _view.Drink.texture = _view.Icons[index].texture;
                _view.Fade.transform.SetAsLastSibling();
                _preparation = DrinkPreparationGraphic.Create(_view.Fade.transform, StoryIntroView.Drinks[index].Art);
                _reveal = OrderFade + (_preparation != null ? _preparation.Duration : .43f);
                return;
            }
            Enqueue(index == 0 ? "experienced" : "beginner");
            Enqueue("lesson_intro");
            Show(_lines.Dequeue());
        }

        void Serve(float delta)
        {
            const float duration = 1.8f;
            float reach = _reveal + .5f;
            _time += Mathf.Min(delta, .1f);
            float black = Mathf.SmoothStep(0, 1, _time / OrderFade)
                          - Mathf.SmoothStep(0, 1, (_time - _reveal) / (reach - _reveal));
            _view.Fade.color = new Color(0, 0, 0, black);
            if (_time < OrderFade) return;
            if (!_view.Coaster.enabled)
            {
                _view.ShowDialogue(false);
                _view.Menu.gameObject.SetActive(false);
                _view.Coaster.enabled = true;
                _view.Drink.enabled = true;
                PlaceDrink(0);
            }
            if (_time < _reveal)
            {
                if (_preparation != null) _preparation.PlayAt(_time - OrderFade);
                return;
            }
            if (_preparation != null)
            {
                _preparation.gameObject.SetActive(false);
                Destroy(_preparation.gameObject);
                _preparation = null;
            }
            if (_time < reach) return;
            float t = Mathf.Clamp01((_time - reach) / duration);
            PlaceDrink(t);
            if (!_placed && t >= .65f)
            {
                _placed = true;
                PortAudio.PlaySfx("snd_bar_clink", .57f);
            }
            if (t < 1) return;
            _view.ShowDialogue(true);
            Enqueue("small_talk");
            Show(Entry(StoryIntroView.Drinks[_drink].Art.ToUpperInvariant()));
        }

        void PlaceDrink(float t)
        {
            Vector2 foot = _view.Actor.Serve(t, _drink);
            _view.Drink.rectTransform.anchoredPosition = new Vector2(foot.x - 64, 89 * 1.6f - foot.y);
        }

        public void Advance()
        {
            if (SettingsPanel.IsOpen) return;
            if (_phase == Phase.Opening)
            {
                _phase = Phase.Starting;
                PortSaveStore.StoryIntroSeen = true;
                SessionRequest.StoryIntroMatch = true;
                SceneFlow.LoadGamePlay(GameModeKind.StoryFiftyRound);
                return;
            }
            if (_phase != Phase.Talk) return;
            PortAudio.PlaySfx("snd_ui_click", .5f);
            if (_lines.Count != 0) Show(_lines.Dequeue());
            else if (CurrentId == "OPN-SHOW")
            {
                _phase = Phase.Lesson;
                _view.Lesson.Prepare();
            }
            else OpenMatchPrompt();
        }

        public void SkipLesson()
        {
            if (SettingsPanel.IsOpen || _phase != Phase.Lesson) return;
            _view.Lesson.Close();
            OpenMatchPrompt();
        }

        void UseDialogueFallback()
        {
            _view.Lesson.Close();
            _view.Fade.color = Color.clear;
            Enqueue("house_rules");
            Show(_lines.Dequeue());
        }

        void OpenMatchPrompt()
        {
            var acceptance = Entry("06");
            CurrentId = acceptance.id;
            _view.Acceptance.text = acceptance.line;
            _phase = Phase.Opening;
            _view.Room.SetActive(false);
            _view.Opening.SetActive(true);
            _inputLock = .3f;
        }

        void Show(StoryDialogueEntry line)
        {
            CurrentId = line.id;
            _phase = line.id switch
            {
                "OPN-01" => Phase.Order,
                "OPN-ASK" => Phase.Experience,
                _ => Phase.Talk
            };
            _view.Speaker.text = line.speaker;
            // Let each sentence land on its own line when two phrases need wrapping.
            var split = line.line.LastIndexOf(". ", System.StringComparison.Ordinal);
            if (split < 0) split = line.line.IndexOf("? ", System.StringComparison.Ordinal);
            _view.Body.text = line.line.Length > 25 && split > 7 && line.line.Length - split < 30
                ? line.line.Remove(split + 1, 1).Insert(split + 1, "\n")
                : line.line;
            _view.Hint.text = ChoiceCount > 0 ? "클릭  /  숫자 키  /  방향키 + ENTER" : "클릭  /  ENTER  /  SPACE";
            _view.Action.text = _phase == Phase.Order ? "주문하기" : _phase == Phase.Experience ? "대답하기" : "다음  >";
            _pointer = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            Focus(0);
            if (line.id == "OPN-SHOW") _view.Action.text = "시범 보기  >";
            if (line.speaker != "바텐더") _view.Actor.Listen();
            else if (line.id == "OPN-TAP") _view.Actor.TapChest(line.line);
            else _view.Actor.Speak(line.line, line.id == "OPN-AIM", line.id == "OPN-ASK");
            if (CurrentId == "OPN-TAP") _inputLock = 1.4f;
        }
    }
}
