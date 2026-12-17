using System.Collections.Generic;
using System.Linq;
using CushionChallenge.Core;
using CushionChallenge.Bootstrap;
using CushionChallenge.Physics;
using CushionChallenge.Rules;
using CushionChallenge.Story;
using CushionChallenge.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CushionChallenge.Gameplay
{
    [DefaultExecutionOrder(-150)]
    public class GameRoomController : MonoBehaviour
    {
        [SerializeField] Sprite tableSprite;
        [SerializeField] Sprite playerBallSprite;
        [SerializeField] Sprite targetBallSprite;
        [SerializeField] Sprite foulBallSprite;

        public GameModeKind Mode { get; private set; } = GameModeKind.Endless;
        public StoryVersusSession StorySession => _story;
        public bool DialogueInputConsumed { get; private set; }
        public EndlessRulesEngine EndlessRules => _rules;
        EndlessRulesEngine _rules = new();
        StoryVersusSession _story = new();
        readonly List<BilliardBallView> _foulBalls = new();
        BilliardBallView _playerBall;
        BilliardBallView _aiBall;
        BilliardBallView _targetBall;
        CueAimController _cue;
        StoryDialoguePanel _dialogue;
        GameHudPanel _hud;
        StoryShopPanel _shop;
        MatchResultPanel _result;
        GameMakerGameplayUi _gameUi;
        int _cushionsThisShot;
        bool _storyMode;
        bool _shotInProgress;
        bool _endShotHandled;
        bool _aiTurnScheduled;
        float _aiTurnDelay;
        bool _resultShown;
        readonly Dictionary<int, int> _ruleContactLocks = new();
        readonly List<Sprite> _runtimeSprites = new();
        Material _gameplayMaterial;
        AudioSource _roll;

        const int RuleContactLockFrames = 30;

        public static GameRoomController Instance { get; private set; }

        BilliardBallView Striker =>
            _storyMode && _story.CurrentTurn == StoryTurnSide.Ai ? _aiBall : _playerBall;

        public static void Launch(GameModeKind mode)
        {
            SessionRequest.PendingMode = mode;
            SceneFlow.LoadGamePlay(mode);
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            PortSceneCamera.EnsureMainCamera();
            PortUiRuntime.EnsureEventSystem();
            Mode = SessionRequest.PendingMode;
            _storyMode = Mode == GameModeKind.StoryFiftyRound;
            if (!_storyMode)
            {
                _rules.Mode = Mode;
                _rules.ResetRun();
            }

            LoadSpritesFromResources();
            BuildRoom();
            if (_storyMode)
            {
                _story.IntroMatch = SessionRequest.StoryIntroMatch;
                _story.BeginFiftyRoundMatch();
                var breaker = _story.RollBreakBreaker();
                _story.AssignBreakBreaker(breaker);
                _story.PlayerScoreAtTurnStart = 0;
                ApplyStorySpawnLayout();
                if (breaker == StoryTurnSide.Ai)
                    ScheduleAiTurn();
            }
            else
            {
                ApplyEndlessSpawnLayout(new System.Random(
                    SessionRequest.EndlessSpawnSeed != 0
                        ? SessionRequest.EndlessSpawnSeed
                        : System.Environment.TickCount));
            }

            EnsureCueAndDialogue();
            if (_playerBall != null)
                _cue.Bind(_playerBall);

            GameMakerGameplayHud.Ensure(this);
            _gameUi = GameMakerGameplayUi.Ensure(this);
            _hud = GameHudPanel.Create(transform);
            _hud.gameObject.SetActive(false);
            _shop = StoryShopPanel.Create(transform);
            _shop.gameObject.SetActive(false);
            _result = MatchResultPanel.Create(transform, ReturnToMenu);
            SettingsPanel.Create(transform);
            gameObject.AddComponent<GameMakerAudioDebugPanel>();
            // Capture/tests may load GamePlay without sitting on the main menu.
            MenuPreload.EnsureComplete();
            RefreshHud();
        }

        void ReturnToMenu() => SceneFlow.LoadMainMenu();

        void LoadSpritesFromResources()
        {
            _gameplayMaterial = Resources.Load<Material>("GameArt/GameplayUnlit");
            if (tableSprite == null) tableSprite = LoadSprite("GameArt/Table/spr_table");
            if (playerBallSprite == null) playerBallSprite = LoadSprite("GameArt/Balls/spr_ball_player");
            if (targetBallSprite == null) targetBallSprite = LoadSprite("GameArt/Balls/spr_ball_target");
            if (foulBallSprite == null) foulBallSprite = LoadSprite("GameArt/Balls/spr_ball_foul");
        }

        Sprite LoadSprite(string path)
        {
            var sprites = Resources.LoadAll<Sprite>(path);
            if (sprites.Length == 0) return null;
            var source = sprites[0];
            var pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
            var sprite = Sprite.Create(source.texture, source.rect, pivot, 1f);
            _runtimeSprites.Add(sprite);
            return sprite;
        }

        void OnDestroy()
        {
            foreach (var sprite in _runtimeSprites)
                if (sprite != null) Destroy(sprite);
            if (Instance == this) Instance = null;
        }

        void BuildRoom()
        {
            var cam = Camera.main;
            if (cam != null)
                PortSceneCamera.ApplyToExisting(cam);

            var tableGo = transform.Find("Table");
            if (tableGo != null && tableGo.TryGetComponent<SpriteRenderer>(out var existingTable))
            {
                if (existingTable.sprite == null && tableSprite != null)
                    existingTable.sprite = tableSprite;
            }
            else if (tableSprite != null)
            {
                tableGo = new GameObject("Table").transform;
                tableGo.SetParent(transform, false);
                var sr = tableGo.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = tableSprite;
                tableGo.position = new Vector3(GameConstants.TableOriginX, GameConstants.TableOriginY, 0f);
            }

            if (tableGo != null && tableSprite != null)
            {
                var renderer = tableGo.GetComponent<SpriteRenderer>();
                if (renderer != null && _gameplayMaterial != null) renderer.sharedMaterial = _gameplayMaterial;
                // rm_game Table background uses a top-left origin at (160, 90).
                tableGo.position = GameMakerDisplay.ToDisplay(new Vector3(
                    GameConstants.TableOriginX + tableSprite.rect.width * 0.5f,
                    GameConstants.TableOriginY + tableSprite.rect.height * 0.5f, 0f));
            }

            TableCushionLayout.EnsureCushions(transform);
        }

        void EnsureCueAndDialogue()
        {
            var cueTransform = transform.Find("Cue");
            GameObject cueGo;
            if (cueTransform != null)
            {
                cueGo = cueTransform.gameObject;
                _cue = cueGo.GetComponent<CueAimController>() ?? cueGo.AddComponent<CueAimController>();
            }
            else
            {
                cueGo = new GameObject("Cue");
                cueGo.transform.SetParent(transform, false);
                _cue = cueGo.AddComponent<CueAimController>();
            }

            if (cueGo.GetComponent<GameMakerCueVisual>() == null)
                cueGo.AddComponent<GameMakerCueVisual>();
            if (cueGo.GetComponent<GameMakerCueAimGuide>() == null)
                cueGo.AddComponent<GameMakerCueAimGuide>();

            var dialogueTransform = transform.Find("StoryDialogue");
            if (dialogueTransform != null)
                _dialogue = dialogueTransform.GetComponent<StoryDialoguePanel>() ?? dialogueTransform.gameObject.AddComponent<StoryDialoguePanel>();
            else
            {
                var dialogueGo = new GameObject("StoryDialogue");
                dialogueGo.transform.SetParent(transform, false);
                _dialogue = dialogueGo.AddComponent<StoryDialoguePanel>();
            }
        }

        void ApplyStorySpawnLayout()
        {
            ClearRuntimeBalls();
            var layout = StoryVersusSpawnLayout.BuildLayout(_story.IntroMatch);
            var foulIndex = 0;
            foreach (var spawn in layout)
            {
                switch (spawn.Role)
                {
                    case BallRole.Player:
                        _playerBall = SpawnBall("PlayerBall", playerBallSprite, spawn.Role, spawn.Position);
                        break;
                    case BallRole.AiStriker:
                        _aiBall = SpawnBall("AiBall", playerBallSprite, spawn.Role, spawn.Position);
                        break;
                    case BallRole.Target:
                        _targetBall = SpawnBall("TargetBall", targetBallSprite, spawn.Role, spawn.Position);
                        break;
                    case BallRole.Foul:
                        _foulBalls.Add(SpawnBall(ResolveFoulBallName(foulIndex), foulBallSprite, spawn.Role, spawn.Position));
                        foulIndex++;
                        break;
                }
            }

            DeactivateUnusedSceneFoulPlaceholders();
            WireBallEvents();
            SyncStoryFoulCount();
        }

        void ApplyEndlessSpawnLayout(System.Random rng)
        {
            ClearRuntimeBalls();
            var sceneAi = transform.Find("AiBall");
            if (sceneAi != null)
                sceneAi.gameObject.SetActive(false);
            _aiBall = null;
            var layout = ApplicationBallSpawner.BuildInitialLayout(_rules.Items.FoulCount, rng);
            var foulIndex = 0;
            foreach (var spawn in layout)
            {
                switch (spawn.Role)
                {
                    case BallRole.Player:
                        _playerBall = SpawnBall("PlayerBall", playerBallSprite, spawn.Role, spawn.Position);
                        break;
                    case BallRole.Target:
                        _targetBall = SpawnBall("TargetBall", targetBallSprite, spawn.Role, spawn.Position);
                        break;
                    case BallRole.Foul:
                        _foulBalls.Add(SpawnBall(ResolveFoulBallName(foulIndex), foulBallSprite, spawn.Role, spawn.Position));
                        foulIndex++;
                        break;
                }
            }

            DeactivateUnusedSceneFoulPlaceholders();
            WireBallEvents();
        }

        static string ResolveFoulBallName(int foulIndex)
        {
            return foulIndex switch
            {
                0 => "FoulBallA",
                1 => "FoulBallB",
                _ => $"FoulBall{foulIndex}"
            };
        }

        void ClearRuntimeBalls()
        {
            foreach (var foul in _foulBalls)
            {
                if (foul == null)
                    continue;
                if (IsSceneFoulPlaceholder(foul.name))
                    foul.gameObject.SetActive(false);
                else
                    Destroy(foul.gameObject);
            }

            _foulBalls.Clear();

            for (var i = 0; i < 16; i++)
            {
                var indexed = transform.Find($"FoulBall{i}");
                if (indexed != null)
                    Destroy(indexed.gameObject);
            }

            for (var i = 0; i < 16; i++)
            {
                var spawned = transform.Find($"FoulBall_{i}");
                if (spawned != null)
                    Destroy(spawned.gameObject);
            }

            foreach (var legacyName in new[] { "FoulBallA", "FoulBallB" })
            {
                var legacy = transform.Find(legacyName);
                if (legacy != null)
                    legacy.gameObject.SetActive(false);
            }
        }

        static bool IsSceneFoulPlaceholder(string ballName) =>
            ballName == "FoulBallA" || ballName == "FoulBallB";

        void DeactivateUnusedSceneFoulPlaceholders()
        {
            foreach (var legacyName in new[] { "FoulBallA", "FoulBallB" })
            {
                var legacy = transform.Find(legacyName);
                if (legacy == null || !legacy.gameObject.activeSelf)
                    continue;
                if (_foulBalls.Any(f => f != null && f.transform == legacy))
                    continue;
                legacy.gameObject.SetActive(false);
            }
        }

        void WireBallEvents()
        {
            foreach (var view in new[] { _playerBall, _aiBall, _targetBall })
            {
                if (view == null)
                    continue;
                view.Motor.OnCushionContact += motor =>
                {
                    if (motor.gameObject != Striker.gameObject)
                        return;
                    if (_storyMode)
                    {
                        if (!_story.ShotActive || _story.ShotScored || _story.ShotPenalized)
                            return;
                    }
                    else if (!_rules.ShotActive || _rules.ShotScored || _rules.ShotPenalized)
                        return;

                    var previous = _storyMode ? _story.ShotCushionCount : _rules.ShotCushionCount;
                    _cushionsThisShot++;
                    if (_cushionsThisShot <= previous)
                        return;

                    var risk = _storyMode ? _story.RiskShotActive : _rules.RiskShotActive;
                    if (_storyMode)
                        _story.OnCushionHit(_cushionsThisShot);
                    else
                        _rules.OnCushionHit(_cushionsThisShot);

                    var accepted = (_storyMode ? _story.ShotCushionCount : _rules.ShotCushionCount) >= _cushionsThisShot;
                    var ui = _gameUi ?? GameMakerGameplayUi.Ensure(this);
                    CushionHitPresentation.TryPresent(
                        acceptedByRules: accepted,
                        cushionCount: _cushionsThisShot,
                        risk: risk,
                        roomPos: motor.transform.position,
                        fx: ui.Fx);
                };
            }

            foreach (var view in FindObjectsByType<BilliardBallView>(FindObjectsSortMode.None))
                view.Motor.OnBallContact += OnBallContact;
        }

        BilliardBallView SpawnBall(string name, Sprite sprite, BallRole role, Vector2 pos)
        {
            var existing = transform.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                go.SetActive(true);
                go.transform.position = pos;
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(transform, false);
                go.transform.position = pos;
            }

            if (!go.TryGetComponent(out SpriteRenderer sr))
                sr = go.AddComponent<SpriteRenderer>();
            sr.enabled = true;
            sr.sprite = sprite;
            sr.color = GameMakerBallDrawStyle.TintForRole(role);
            sr.sortingOrder = 1;

            if (!go.TryGetComponent(out GameMakerBallVisual ballVisual))
                ballVisual = go.AddComponent<GameMakerBallVisual>();
            ballVisual.Configure(sr);

            if (!go.TryGetComponent(out BilliardBallMotor motor))
                motor = go.AddComponent<BilliardBallMotor>();
            if (!go.TryGetComponent(out BilliardBallView view))
                view = go.AddComponent<BilliardBallView>();
            view.Role = role;
            if (!go.TryGetComponent(out Rigidbody2D rb))
                rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            return view;
        }

        void SyncStoryFoulCount()
        {
            if (!_storyMode)
                return;
            _story.FoulBallCountOnTable = _foulBalls.Count(b => b.gameObject.activeSelf);
        }

        void OnBallContact(BilliardBallMotor self, BilliardBallMotor other)
        {
            // The live solver has already exchanged the normal velocities.
            // A grazing touch has low separation speed even on a powerful shot.
            Vector2 normal = other.transform.position - self.transform.position;
            float separation = Vector2.Dot(other.Velocity - self.Velocity, normal.normalized);
            if (separation > .15f)
            {
                float impact = Mathf.Sqrt(Mathf.Clamp01(separation / 15f));
                PortAudio.PlaySfx("snd_ball_hit", .13f + .57f * impact, .93f + .13f * impact);
            }

            var selfView = self.GetComponent<BilliardBallView>();
            var otherView = other.GetComponent<BilliardBallView>();
            if (selfView == null || otherView == null)
                return;

            TryApplyBallRules(selfView, otherView);
            TryApplyBallRules(otherView, selfView);
        }

        static float SpeedSquared(BilliardBallView ball) =>
            ball != null && ball.isActiveAndEnabled && ball.Motor.IsMoving
                ? ball.Motor.Velocity.sqrMagnitude : 0f;

        void LateUpdate()
        {
            // One scene-local loop for the fastest ball keeps a busy break from
            // stacking identical waveforms. Removed foul balls are silent.
            float speed2 = Mathf.Max(SpeedSquared(_playerBall), SpeedSquared(_aiBall));
            speed2 = Mathf.Max(speed2, SpeedSquared(_targetBall));
            foreach (var ball in _foulBalls)
                speed2 = Mathf.Max(speed2, SpeedSquared(ball));
            if (speed2 == 0f || SettingsPanel.IsOpen)
            {
                if (_roll != null && _roll.isPlaying) _roll.Stop();
                return;
            }
            if (_roll == null)
            {
                _roll = gameObject.AddComponent<AudioSource>();
                _roll.playOnAwake = false;
                _roll.loop = true;
                _roll.clip = PortAudio.ResolveClip("snd_ball_roll");
            }
            float speed = Mathf.Clamp01(Mathf.Sqrt(speed2) / 18f);
            _roll.pitch = Mathf.Lerp(.62f, 1.2f, speed);
            _roll.volume = .145f * Mathf.Sqrt(speed) * PortAudio.SfxScale;
            if (!_roll.isPlaying && _roll.clip != null) _roll.Play();
        }

        void OnDisable()
        {
            if (_roll != null) _roll.Stop();
        }

        void TryApplyBallRules(BilliardBallView strikerSide, BilliardBallView otherBall)
        {
            if (Striker == null || strikerSide != Striker)
                return;
            if (!BeginRuleContact(otherBall))
                return;

            if (_storyMode)
            {
                if (!_story.ShotActive)
                    return;
                _story.OnCushionHit(_cushionsThisShot);
                if (otherBall.Role == BallRole.Target)
                {
                    var scoredBefore = _story.ShotScored;
                    var pendingBefore = _story.ShotPendingPoints;
                    var scoreBefore = _story.CurrentTurn == StoryTurnSide.Player
                        ? _story.PlayerScore : _story.AiScore;
                    _story.OnTargetHit();
                    // GMS: payout/gain FX + snd_payout only when rules newly succeed; no snd_payout under big gain FX.
                    if (_story.ShotScored && !scoredBefore && !_story.ShotPenalized
                        && _story.ShotPendingPoints > pendingBefore)
                    {
                        _gameUi?.OnStoryTargetHit(otherBall.transform.position, _story.ShotPendingPoints,
                            _story.ShotCushionCount, _story.RiskShotActive, scoreBefore);
                        if (_story.ShotPendingPoints < 1000)
                            CushionHitPresentation.PlayTargetPayoutSfx();
                    }
                }
                else if (otherBall.Role == BallRole.Foul)
                {
                    var risk = _story.RiskShotActive;
                    var pending = _story.ShotPendingPoints;
                    var score = _story.CurrentTurn == StoryTurnSide.Player
                        ? _story.PlayerScore : _story.AiScore;
                    var penalizedBefore = _story.ShotPenalized;
                    var foulPos = Striker != null ? (Vector2)Striker.transform.position
                        : (Vector2)_playerBall.transform.position;
                    _story.OnFoulHit();
                    if (_story.ShotPenalized && !penalizedBefore)
                    {
                        _gameUi?.OnEndlessFoulHit(foulPos, risk, score, pending);
                        CushionHitPresentation.PlayFoulSfx(risk);
                    }
                }
                RefreshHud();
                return;
            }

            if (!_rules.ShotActive)
                return;

            if (otherBall.Role == BallRole.Target)
            {
                var scoreBefore = _rules.Score;
                var scoredBefore = _rules.ShotScored;
                var pendingBefore = _rules.ShotPendingPoints;
                _rules.OnTargetHit(_cushionsThisShot);
                // GMS rules_on_target_hit returns false after first score — only then push payout/gain FX.
                if (_rules.ShotScored && !scoredBefore && !_rules.ShotPenalized
                    && _rules.ShotPendingPoints > pendingBefore)
                {
                    _gameUi?.OnEndlessTargetHit(otherBall.transform.position, _rules.ShotPendingPoints,
                        _rules.ShotCushionCount, _rules.RiskShotActive, scoreBefore);
                    if (_rules.ShotPendingPoints < 1000)
                        CushionHitPresentation.PlayTargetPayoutSfx();
                }
            }
            else if (otherBall.Role == BallRole.Foul)
            {
                var pending = _rules.ShotPendingPoints;
                var score = _rules.Score;
                var risk = _rules.RiskShotActive;
                var penalizedBefore = _rules.ShotPenalized;
                _rules.OnFoulHit(risk);
                if (_rules.ShotPenalized && !penalizedBefore)
                {
                    _gameUi?.OnEndlessFoulHit(_playerBall.transform.position, risk, score, pending);
                    CushionHitPresentation.PlayFoulSfx(risk);
                }
            }

            RefreshHud();
        }

        bool BeginRuleContact(BilliardBallView other)
        {
            var key = other.GetInstanceID();
            if (_ruleContactLocks.TryGetValue(key, out var frames) && frames > 0)
                return false;
            _ruleContactLocks[key] = RuleContactLockFrames;
            return true;
        }

        void TickRuleContactLocks()
        {
            if (_ruleContactLocks.Count == 0)
                return;
            var keys = new List<int>(_ruleContactLocks.Keys);
            foreach (var key in keys)
            {
                _ruleContactLocks[key]--;
                if (_ruleContactLocks[key] <= 0)
                    _ruleContactLocks.Remove(key);
            }
        }

        void Update()
        {
            if (SettingsPanel.IsOpen) return;
            if (_storyMode && _story.MatchOver && _story.IntroMatch)
            {
                if (Keyboard.current?.enterKey.wasPressedThisFrame == true
                    || Mouse.current?.leftButton.wasPressedThisFrame == true)
                    ReturnToMenu();
                return;
            }
            TickRuleContactLocks();
            if (_storyMode)
            {
                _story.Tick(Time.deltaTime);
                _story.TryShowBreakAssignDialogue();
            }
            else
                _rules.Tick(Time.deltaTime);

            UpdateDialogueDisplay();
            TrySpawnPendingFouls();
            ShowResultIfReady();
            HandleDialogueInput();
            HandleEndlessPlaceMode();
            HandleStoryPlaceMode();
            HandleEndlessItemKeys();
            if (!_storyMode && GameModeRules.ItemsEnabled(Mode))
                _rules.TryOpenRewardChoice(AllBallsStopped());

            if (_storyMode && !_story.MatchOver && _story.CurrentTurn == StoryTurnSide.Ai)
                TryScheduleAiTurn();
            else if (!_storyMode || _story.CurrentTurn == StoryTurnSide.Player)
                _cue.Bind(_playerBall);
            else
                _cue.Bind(_aiBall);

            if (_cue != null && _cue.WantsShoot && CanAcceptInput())
            {
                var strikerSide = _storyMode
                    ? (_story.CurrentTurn == StoryTurnSide.Ai ? StoryTurnSide.Ai : StoryTurnSide.Player)
                    : StoryTurnSide.Player;
                if (_storyMode)
                {
                    if (!_story.TryBeginShot(strikerSide))
                        return;
                    _gameUi?.OnEndlessShotBegin();
                    _cushionsThisShot = 0;
                    _shotInProgress = true;
                    _endShotHandled = false;
                }
                else if (_rules.TryBeginShot())
                {
                    _gameUi?.OnEndlessShotBegin();
                    _cushionsThisShot = 0;
                    _shotInProgress = true;
                    _endShotHandled = false;
                }
                else
                    return;

                if (strikerSide == StoryTurnSide.Ai)
                    return;
                _cue.ExecuteShot();
            }

            if (_aiTurnScheduled)
            {
                _aiTurnDelay -= Time.deltaTime;
                if (_aiTurnDelay <= 0f)
                {
                    _aiTurnScheduled = false;
                    ExecuteAiTurn();
                }
            }

            var moving = !AllBallsStopped();
            if (moving)
                _endShotHandled = false;
            else if (_shotInProgress && !_endShotHandled)
            {
                EndShotIfNeeded();
                _endShotHandled = true;
                _shotInProgress = false;
                RestoreStoryFouls();
                RefreshHud();
                if (_storyMode && !_story.MatchOver && _story.CurrentTurn == StoryTurnSide.Ai)
                    ScheduleAiTurn();
            }

            RefreshHud();
        }

        void UpdateDialogueDisplay()
        {
            if (_dialogue == null)
                return;
            // Both story HUD branches are now presented by the saved GameplayCanvas.
            _dialogue.Hide();
        }

        void ShowResultIfReady()
        {
            if (_resultShown)
                return;
            if (_storyMode)
            {
                // The intro has a bottom strip; VERIFY draws its winner in the HUD.
                return;
            }

            if (!_rules.ResultReady)
                return;
            // GMS obj_game Step_0: stop slot spin/payout when result overlay opens.
            UI.ScoreGainSlotAudio.StopAll();
            _result.ShowEndless(_rules);
            _resultShown = true;
        }

        void HandleDialogueInput()
        {
            DialogueInputConsumed = false;
            if (!_storyMode) return;
            var kb = Keyboard.current;
            if (_story.Dialogue.SkippableActive && (kb?.enterKey.wasPressedThisFrame == true
                || Mouse.current?.leftButton.wasPressedThisFrame == true))
            {
                DialogueInputConsumed = true;
                _story.Dialogue.Skip();
            }
        }

        void TryStoryPurchase(GameItemKind item)
        {
            if (!_story.TryPurchaseItem(item, true))
                return;
            if (_story.RequestFoulRemoval)
                HideAllFouls();
            RefreshHud();
        }

        void HideAllFouls()
        {
            foreach (var foul in _foulBalls)
            {
                if (!foul.gameObject.activeSelf)
                    continue;
                _story.NoteRemovedFoul(foul.transform.position);
                foul.gameObject.SetActive(false);
            }

            _story.RequestFoulRemoval = false;
            SyncStoryFoulCount();
        }

        void RestoreStoryFouls()
        {
            if (!_storyMode || _story.RemovedFoulPositions.Count == 0)
                return;
            foreach (var pos in _story.RemovedFoulPositions)
            {
                foreach (var foul in _foulBalls)
                {
                    if (foul.gameObject.activeSelf)
                        continue;
                    if (Vector2.Distance(foul.transform.position, pos) < 1f)
                        foul.gameObject.SetActive(true);
                }
            }

            _story.RestoreRemovedFouls();
            SyncStoryFoulCount();
        }

        public bool TryStoryShopPurchase(GameItemKind item)
        {
            if (!_storyMode || DialogueInputConsumed || !_story.IsHumanTurn())
                return false;
            if (!_story.TryPurchaseItem(item, true))
                return false;
            if (_story.RequestFoulRemoval)
                HideAllFouls();
            RefreshHud();
            return true;
        }

        public bool TryUseEndlessInventoryIndex(int index)
        {
            if (_storyMode || index < 0 || index >= _rules.Inventory.Count)
                return false;
            var item = _rules.Inventory[index];
            if (!_rules.TryUseInventoryItem(item))
                return false;
            if (item == GameItemKind.RemoveFoul)
                TryUseEndlessRemoveFoul();
            RefreshHud();
            return true;
        }

        void HandleStoryPlaceMode()
        {
            if (!_storyMode || !_story.PlaceMode || DialogueInputConsumed || _story.InputLocked())
                return;
            TryPlaceBall(_playerBall, pos =>
            {
                _playerBall.transform.position = pos;
                _playerBall.Motor.Stop();
                _story.TryFinishPlaceMode();
            });
        }

        void HandleEndlessPlaceMode()
        {
            if (_storyMode || !_rules.PlaceMode)
                return;
            TryPlaceBall(_playerBall, pos =>
            {
                _playerBall.transform.position = pos;
                _playerBall.Motor.Stop();
                _rules.TryFinishPlaceMode(pos, true);
            });
        }

        void TryPlaceBall(BilliardBallView ball, System.Action<Vector2> apply)
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return;
            var cam = Camera.main;
            if (cam == null)
                return;
            var world = cam.ScreenToWorldPoint(mouse.position.ReadValue());
            var pos = (Vector2)GameMakerDisplay.ToRoom(world);
            var views = FindObjectsByType<BilliardBallView>(FindObjectsSortMode.None);
            if (!BallPlacementUtility.IsPositionClear(pos, GameConstants.BallRadius, ball, views))
                return;
            apply(pos);
        }

        void HandleEndlessItemKeys()
        {
            if (_storyMode || _rules.GameOver || _rules.ShotActive || _rules.RewardChoiceOpen)
                return;
            var kb = Keyboard.current;
            if (kb == null)
                return;
            if (kb.digit1Key.wasPressedThisFrame && _rules.TryUseInventoryItem(GameItemKind.Move))
                RefreshHud();
            if (kb.digit2Key.wasPressedThisFrame && _rules.TryUseInventoryItem(GameItemKind.RiskShot))
                RefreshHud();
            if (kb.digit3Key.wasPressedThisFrame && TryUseEndlessRemoveFoul())
                RefreshHud();
        }

        bool TryUseEndlessRemoveFoul()
        {
            if (!_rules.TryUseInventoryItem(GameItemKind.RemoveFoul))
                return false;
            foreach (var foul in _foulBalls)
            {
                if (!foul.gameObject.activeSelf)
                    continue;
                foul.gameObject.SetActive(false);
                _rules.Items.FoulCount = Mathf.Max(0, _rules.Items.FoulCount - 1);
                return true;
            }

            return true;
        }

        void TrySpawnPendingFouls()
        {
            if (_storyMode || _rules.Items.PendingFoulSpawns <= 0 || !AllBallsStopped())
                return;
            var cap = GameModeRules.FoulCap(Mode);
            while (_rules.Items.PendingFoulSpawns > 0 && _foulBalls.Count(f => f.gameObject.activeSelf) < cap)
            {
                var pos = new Vector2(UnityEngine.Random.Range(520f, 760f), UnityEngine.Random.Range(420f, 500f));
                var foul = SpawnBall($"FoulBall_{_foulBalls.Count}", foulBallSprite, BallRole.Foul, pos);
                _foulBalls.Add(foul);
                foul.Motor.OnBallContact += OnBallContact;
                _rules.Items.PendingFoulSpawns--;
                _rules.Items.FoulCount++;
            }
        }

        void TryScheduleAiTurn()
        {
            if (_shotInProgress || !AllBallsStopped() || _aiTurnScheduled)
                return;
            ScheduleAiTurn();
        }

        void ScheduleAiTurn()
        {
            _aiTurnScheduled = true;
            _aiTurnDelay = StoryConstants.AiTurnDelaySeconds;
        }

        void ExecuteAiTurn()
        {
            if (_story.MatchOver || _story.CurrentTurn != StoryTurnSide.Ai || !AllBallsStopped())
                return;

            _cushionsThisShot = 0;
            if (!_story.TryBeginShot(StoryTurnSide.Ai))
                return;
            _shotInProgress = true;
            _endShotHandled = false;

            if (_story.BreakPending)
            {
                var targetPos = _targetBall.transform.position;
                var aiPos = _aiBall.transform.position;
                var baseDir = (Vector2)(targetPos - aiPos);
                var side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                var dir = Rotate(baseDir.normalized, side * UnityEngine.Random.Range(5f, 6f));
                var power = UnityEngine.Random.Range(26f, 30f);
                _aiBall.Motor.Shoot(dir, power);
                CushionHitPresentation.PlayShotSfx();
                return;
            }

            TryRelocateAiIfPending();
            var layout = LiveLayoutSnapshot();
            var aiPos2 = (Vector2)_aiBall.transform.position;
            var plan = StoryAiTurnPlanner.PlanAiTurn(_story, layout, aiPos2);
            if (plan.PassTurn)
            {
                _story.AbortActiveShot();
                _story.PassTurnNoShot();
                _shotInProgress = false;
                RefreshHud();
                return;
            }

            if (!plan.Shoot)
            {
                _story.AbortActiveShot();
                _story.PassTurnNoShot();
                _shotInProgress = false;
                return;
            }

            var shotDir = AngleToVector(plan.DirectionDeg);
            _aiBall.Motor.Shoot(shotDir, plan.Power);
            CushionHitPresentation.PlayShotSfx();
        }

        void TryRelocateAiIfPending()
        {
            if (!_story.ConsumePendingAiRelocate())
                return;
            var views = FindObjectsByType<BilliardBallView>(FindObjectsSortMode.None);
            for (var i = 0; i < 40; i++)
            {
                var pos = new Vector2(
                    UnityEngine.Random.Range(GameConstants.TableLeft + 32f, GameConstants.TableRight - 32f),
                    UnityEngine.Random.Range(GameConstants.TableTop + 32f, GameConstants.TableBottom - 32f));
                if (!BallPlacementUtility.IsPositionClear(pos, GameConstants.BallRadius, _aiBall, views))
                    continue;
                _aiBall.transform.position = pos;
                _aiBall.Motor.Stop();
                return;
            }
        }
        static Vector2 AngleToVector(float deg) => GameConstants.LengthDir(deg, 1f);

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            var rad = degrees * Mathf.Deg2Rad;
            var c = Mathf.Cos(rad);
            var s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        List<StoryAiSimulator.SimBall> LiveLayoutSnapshot()
        {
            var list = new List<StoryAiSimulator.SimBall>();
            foreach (var view in FindObjectsByType<BilliardBallView>(FindObjectsSortMode.None))
            {
                if (!view.gameObject.activeSelf)
                    continue;
                var pos = view.transform.position;
                list.Add(new StoryAiSimulator.SimBall
                {
                    Role = view.Role,
                    X = pos.x,
                    Y = pos.y,
                    R = GameConstants.BallRadius
                });
            }

            return list;
        }

        bool CanAcceptInput()
        {
            if (SettingsPanel.IsOpen || DialogueInputConsumed) return false;
            if (_resultShown)
                return false;
            if (_storyMode)
            {
                if (_story.PlaceMode || _story.InputLocked())
                    return false;
                return !_story.MatchOver && _story.CurrentTurn == StoryTurnSide.Player && !_aiTurnScheduled
                       && !_story.ShotActive && AllBallsStopped();
            }

            if (_rules.PlaceMode || _rules.RewardChoiceOpen || _rules.Items.PendingRewardChoice)
                return false;

            return !_rules.GameOver && !_rules.ShotActive && AllBallsStopped();
        }

        bool AllBallsStopped() =>
            FindObjectsByType<BilliardBallMotor>(FindObjectsSortMode.None).All(b => !b.IsMoving);

        void EndShotIfNeeded()
        {
            if (_storyMode)
            {
                _story.EndShot();
                if (_story.MatchOver && StoryDialogueDatabase.TryGet(_story.ResultDialogue.Id, out var resultEntry))
                    _story.Dialogue.ShowMain(_story.ResultDialogue.Id, resultEntry.speaker, resultEntry.line, 8f);
                RefreshHud();
                return;
            }

            if (_rules.ShotActive)
                _rules.EndShot();
        }

        public void RefreshGameplayHud() => RefreshHud();

        void RefreshHud()
        {
            if (_hud == null)
                return;
            if (_storyMode)
            {
                _hud.RefreshStory(_story);
            }
            else
                _hud.RefreshEndless(Mode, _rules);
        }

        void ShowStoryLine(string fallbackSpeaker, string id)
        {
            if (_dialogue == null)
                return;
            if (StoryDialogueDatabase.TryGet(id, out var entry))
            {
                if (_storyMode && id.StartsWith("RESULT"))
                    _story.Dialogue.ShowMain(id, entry.speaker, entry.line, 8f);
                else
                    _story.Dialogue.ShowMain(id, entry.speaker, entry.line, 4f);
            }
        }
    }

    public static class SessionRequest
    {
        public static GameModeKind PendingMode = GameModeKind.Endless;
        public static bool StoryIntroMatch;
        /// <summary>Fixed seed for deterministic endless layout in tests; 0 = random each run.</summary>
        public static int EndlessSpawnSeed;
    }
}
