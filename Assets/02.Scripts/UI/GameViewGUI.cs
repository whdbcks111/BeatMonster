using System;
using System.Collections.Generic;
using _02.Scripts.Settings;
using System.Threading;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class GameViewGUI : MonoBehaviour
    {
        private UIDocument _uiDocument;
        private VisualElement _root;

        [NonSerialized] private VisualElement _bossHpBar, _bossHpTrail, _pauseWindow,
            _checkpointOutline, _clearWindow, _starContainer;

        [NonSerialized] private Label _judgementLabel, _levelNameLabel, _bossNameLabel,
            _pauseWindowCurTimeLabel,
            _checkpointLabel, _prepareCountdownLabel,
            _clearWindowAccuracyLabel, _clearWindowPlayTimeLabel, _checkpointUseCountLabel;

        private Button _playBtn, _goToTitleBtn, _levelEditorBtn, _clearWindowRestartBtn, _clearWindowContinueBtn;

        [Header("SFX")] 
        [SerializeField] private AudioClip buttonSoundClip;
        [SerializeField] private float buttonSoundVolume = 1f;
        [SerializeField] private AudioClip starGettingSound;
        [SerializeField] private float starGettingSoundVolume = 1f;
        [SerializeField] private AudioClip perfectClearSound;
        [SerializeField] private float perfectClearSoundVolume = 1f;
        
        [Header("GUI")]
        [SerializeField] private LoadingScreenGUI loadingScreenGUI;
        
        [Header("Star Sprites")]
        [SerializeField] private Sprite starEmptySprite, starFullSprite, starFullPerfectSprite;
        
        // Coin3의 주음(약 997Hz)을 클리어 화음에 맞춰 솔에서 도, 미, 솔, 높은 도 순으로 올린다.
        private static readonly float[] StarPitches = { .393f, .525f, .661f, .786f, 1.05f };
        private readonly List<Image> _starImages = new();
        private CancellationTokenSource _starAnimationCts;
        
        private LevelManager _manager;
        private UiFeedback _ui;
        private Label _help, _combo;
        private VisualElement _tutorialKeys;
        private Texture2D _tutorialIcons;
        private readonly List<TutorialMark> _marks = new();
        private int _markCount;
        private TutorialStep _lesson;
        private bool _stopped;
        private VisualElement _hearts;
        private float _heartsRight;
        private Label _reviveMessage;
        private int _shownHearts = -1;
        private Button _pause;
        private MenuControls _controls;
        private Button _restart, _stageMenu;
        private int _previousHp = -1, _lastCombo;
        private float _hideJudgement;
        private int _countdown = -1;

        private void OnEnable()
        {
            _uiDocument = GetComponent<UIDocument>();
            _root = _uiDocument.rootVisualElement;
            _ui = new UiFeedback(_root, buttonSoundClip, buttonSoundVolume);
            _ui.FitScreen();
            if (loadingScreenGUI) loadingScreenGUI.Revealing += RevealHeader;

            BindElements();
            ConfigureOptions();
            RegisterEvents();
            _manager = LevelManager.instance;
            if (_manager)
            {
                _manager.onAddJudgement += OnAddJudgement;
                _manager.onLoaded += RefreshHeader;
                _manager.onMessage += ShowError;
                if (_manager.isLoaded) RefreshHeader();
            }
        }

        private void OnDisable()
        {
            if (loadingScreenGUI) loadingScreenGUI.Revealing -= RevealHeader;
            _controls?.Dispose();
            _ui?.Dispose();
            _pause.clicked -= TogglePauseWindow;
            _restart.clicked -= RestartFromPause;
            _stageMenu.clicked -= GoToStageSelectScene;
            _playBtn.clicked -= OnClickPlayButton;
            _goToTitleBtn.clicked -= OnClickGoToTitleButton;
            _levelEditorBtn.clicked -= OnClickLevelEditorButton;
            _clearWindowRestartBtn.clicked -= RestartGame;
            _clearWindowContinueBtn.clicked -= GoToStageSelectScene;
            if (_manager)
            {
                _manager.onAddJudgement -= OnAddJudgement;
                _manager.onLoaded -= RefreshHeader;
                _manager.onMessage -= ShowError;
            }
            _starImages.Clear();
            CloseClearWindow();
        }

        private void BindElements()
        {
            _pauseWindow = _root.Q<VisualElement>("PauseWindow");
            _bossHpBar = _root.Q<VisualElement>("BossBarHP");
            _bossHpTrail = _root.Q<VisualElement>("BossBarCombo");

            _bossNameLabel = _root.Q<Label>("BossNameLabel");
            _levelNameLabel = _root.Q<Label>("LevelNameLabel");

            _pauseWindowCurTimeLabel = _root.Q<Label>("PauseWindowCurTimeLabel");
            _prepareCountdownLabel = _root.Q<Label>("PrepareCountdownLabel");
            
            _clearWindow = _root.Q<VisualElement>("ClearWindow");
            _clearWindowAccuracyLabel = _root.Q<Label>("ClearWindowAccuracyLabel");
            _clearWindowPlayTimeLabel = _root.Q<Label>("ClearWindowPlayTimeLabel");
            _checkpointUseCountLabel = _root.Q<Label>("CheckpointUseCountLabel");
            _clearWindowRestartBtn = _root.Q<Button>("ClearWindowRestartBtn");
            _clearWindowContinueBtn = _root.Q<Button>("ClearWindowContinueBtn");
            
            _starContainer = _root.Q<VisualElement>("StarContainer");
            _starContainer.Query<Image>().ToList().ForEach(image => _starImages.Add(image));

            _playBtn = _root.Q<Button>("PlayBtn");
            _goToTitleBtn = _root.Q<Button>("GoToTitleBtn");
            _levelEditorBtn = _root.Q<Button>("LevelEditorBtn");
            
            _checkpointOutline = _root.Q<VisualElement>("CheckpointOutline");
            _checkpointLabel = _root.Q<Label>("CheckpointLabel");

            _judgementLabel = _root.Q<Label>("JudgementLabel");
        }

        private void ConfigureOptions()
        {
            _help = _root.Q<Label>("CombatHelp");
            _tutorialKeys = _root.Q("TutorialKeys");
            _tutorialIcons = Resources.Load<Texture2D>("BeatArt/UI/Markers");
            _marks.Clear();
            _markCount = 0;
            _lesson = null;
            _combo = _root.Q<Label>("Combo");
            _hearts = _root.Q("PlayerHearts");
            _reviveMessage = _root.Q<Label>("ReviveMessage");
            _controls = new MenuControls(_pauseWindow);
            _pause = _root.Q<Button>("Pause");
            _restart = _pauseWindow.Q<Button>("Restart");
            _stageMenu = _pauseWindow.Q<Button>("StageMenu");
            _pause.clicked += TogglePauseWindow;
            _restart.clicked += RestartFromPause;
            _stageMenu.clicked += GoToStageSelectScene;
            _pauseWindow.SetEnabled(false);
        }

        // 같은 프레임에 그린 캐릭터의 뷰포트 좌표를 패널 좌표로 옮긴다.
        internal void TrackHearts(Vector2 anchor)
        {
            if (!_manager) return;
            RefreshHearts();
            _heartsRight = 0;
            if (_shownHearts < 0) return;
            var panel = _root.contentRect;
            var row = _hearts.layout;
            if (!(row.width > 0 && row.height > 0 && panel.width > 0 && panel.height > 0)) return;
            var x = Mathf.Clamp(anchor.x * panel.width - row.width * .5f, 8, panel.width - row.width - 8);
            var y = Mathf.Clamp((1 - anchor.y) * panel.height - row.height * .5f, 8, panel.height - row.height - 8);
            _heartsRight = x + row.width;
            _hearts.style.translate = new Translate(Mathf.Round(x), Mathf.Round(y));
        }

        private void RefreshHearts(bool reset = false)
        {
            var enabled = _manager.UsesHearts;
            var count = !enabled ? -1 : _manager.Reviving ? 0 : _manager.Hearts;
            if (!reset && count == _shownHearts) return;
            if (reset || count < 0 || _shownHearts < 0)
            {
                _hearts.style.display = enabled ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (count == 0)
            {
                // 깃발과 같은 박의 탄이 마지막 실수라면 아직 사라지지 않은 저장 안내를 가린다.
                _checkpointLabel.style.visibility = Visibility.Hidden;
                _reviveMessage.text = _manager.CheckpointBeat > 0 ? "체크포인트에서 다시 시작" : "처음부터 다시 시작";
                _ui.Pulse(_reviveMessage, .09f);
            }
            _reviveMessage.EnableInClassList("appear", count == 0);
            for (var i = 0; enabled && i < LevelManager.MaxHearts; i++)
            {
                var heart = _hearts[i];
                heart.EnableInClassList("empty", i >= count);
                if (reset || _shownHearts < 0) continue;
                if (i >= count && i < _shownHearts) _ui.Pulse(heart, -.34f);
                if (i < count && i >= _shownHearts) _ui.Pulse(heart, .23f, i * .065f);
            }
            _shownHearts = count;
        }

        private void RevealHeader()
        {
            _ui.Reveal(_root.Q("BossBarContainer"), y: -12, delay: .08f);
            if (_manager.UsesHearts)
                for (var i = 0; i < _hearts.childCount; i++)
                    _ui.Reveal(_hearts[i], y: -6, delay: .10f + i * .035f);
        }

        private void RefreshHeader()
        {
            var level = _manager.currentLevel;
            _bossNameLabel.text = _manager.BossName;
            if (!loadingScreenGUI || !loadingScreenGUI.IsVisible) RevealHeader();
            _levelNameLabel.text = $"{level.levelName}     ♪ {level.musicName}";
            RefreshHearts(true);
            _previousHp = _lastCombo = -999;
            if (_manager.IsTesting)
            {
                _levelEditorBtn.text = _clearWindowContinueBtn.text = "에디터로 돌아가기";
                _root.Q("ExitRoutes").style.display = DisplayStyle.None;
            }
        }

        private void ShowError(string message)
        {
            _help.text = message;
            _help.style.display = DisplayStyle.Flex;
            _ui.Pulse(_help, .08f);
        }

        private sealed class TutorialMark : VisualElement
        {
            internal readonly Label Key = new();
            internal readonly Label Hold = new("꾹 누르세요!");
            private readonly Image _action = new();
            internal Target Input { get; private set; }
            internal Rect Area;

            internal TutorialMark(Texture2D icons, bool first)
            {
                usageHints = UsageHints.DynamicTransform;
                pickingMode = Key.pickingMode = Hold.pickingMode = _action.pickingMode = PickingMode.Ignore;
                AddToClassList("lesson-mark");
                EnableInClassList("following", !first);
                Key.AddToClassList("lesson-key");
                Hold.AddToClassList("lesson-hold");
                _action.AddToClassList("lesson-action");
                _action.image = icons;
                if (first)
                {
                    Key.name = "TutorialKey";
                    _action.name = "TutorialAction";
                }
                Add(Key);
                Add(Hold);
                // 방패 뒤에서 양옆으로 뻗는 두 줄은 색을 구분하기 어려울 때도 버티기를 알린다.
                var bands = new VisualElement { pickingMode = PickingMode.Ignore };
                bands.AddToClassList("lesson-bands");
                for (var i = 0; i < 2; i++)
                {
                    var band = new VisualElement { pickingMode = PickingMode.Ignore };
                    band.AddToClassList("lesson-band");
                    band.EnableInClassList("short", i == 1);
                    bands.Add(band);
                }
                Add(bands);
                Add(_action);
            }

            internal void Bind(Target input)
            {
                Input = input;
                visible = false;
                Area = default;
                if (input == null) return;
                var guard = input.Note.IsGuard;
                Key.text = Application.isMobilePlatform ? (guard ? "왼쪽" : "오른쪽") : (guard ? "F" : "J");
                EnableInClassList("sustain", input.Note.IsHold);
                var icon = guard ? 30 : 29;
                _action.uv = new Rect(icon % 8 / 8f, 1 - (icon / 8 + 1f) / 6, 1 / 8f, 1 / 6f);
                Color tint = input.Note.IsHold ? new Color32(199, 167, 255, 255) :
                    guard ? new Color32(161, 228, 255, 255) : new Color32(255, 219, 131, 255);
                Key.style.backgroundColor = tint;
                _action.tintColor = tint;
            }
        }

        internal void HideTutorial()
        {
            for (var i = 0; i < _markCount; ++i) _marks[i].Bind(null);
            _markCount = 0;
            _lesson = null;
            _stopped = false;
            _help.style.display = DisplayStyle.None;
            _tutorialKeys.style.display = DisplayStyle.None;
        }

        private void ShowKeys(TutorialStep lesson)
        {
            HideTutorial();
            _lesson = lesson;
            foreach (var input in lesson.MarkedInputs())
            {
                if (_markCount == _marks.Count)
                {
                    var mark = new TutorialMark(_tutorialIcons, _markCount == 0);
                    _marks.Add(mark);
                    _tutorialKeys.Add(mark);
                }
                _marks[_markCount++].Bind(input);
            }
            _help.text = lesson.Cue.text;
            _ui.Reveal(_help, y: 6);
        }

        internal void TrackTutorial(TutorialStep lesson, BattleStage stage)
        {
            if (lesson != null && lesson != _lesson && lesson.Visible(_manager.currentPlayTime)) ShowKeys(lesson);
            if (_lesson == null) return;
            if (_manager.player.autoPlay || _manager.IsOver || !float.IsPositiveInfinity(_manager.TimeToRetry))
            {
                HideTutorial();
                return;
            }
            // 첫 키로 재생을 재개한 뒤에는 남은 조각과 매듭에만 키를 남긴다.
            _tutorialKeys.style.display = DisplayStyle.Flex;
            _help.style.display = lesson == _lesson && !string.IsNullOrWhiteSpace(_help.text)
                ? DisplayStyle.Flex : DisplayStyle.None;
            var panel = _root.contentRect;
            var pending = false;
            for (var i = 0; i < _markCount; i++)
            {
                var mark = _marks[i];
                pending |= mark.Input.State == HitState.Waiting;
                mark.Area = default;
                var row = mark.layout;
                if (!(row.width > 0 && row.height > 0 && panel.width > 0 && panel.height > 0) ||
                    !stage.TryTutorialAnchor(mark.Input, out var anchor))
                {
                    mark.visible = false;
                    continue;
                }
                var width = row.width + (mark.Input.Note.IsHold ? mark.Hold.layout.width + 6 : 0);
                var right = panel.width - width - 8;
                var x = Mathf.Clamp(anchor.x * panel.width - row.width * .5f, Mathf.Min(right, _heartsRight + 10), right);
                var y = Mathf.Clamp((1 - anchor.y) * panel.height - row.height, 8, panel.height - row.height - 8);
                var area = new Rect(x, y, width, row.height);
                // 갈라지는 순간 한 점에서 출발한 키는 서로 떨어졌을 때부터 보여 준다.
                var clear = true;
                for (var j = 0; j < i; j++)
                    if (_marks[j].Area.width > 0 && _marks[j].Area.Overlaps(area)) clear = false;
                mark.visible = clear;
                if (!clear) continue;
                mark.Area = area;
                mark.style.translate = new Translate(Mathf.Round(x), Mathf.Round(y));
            }
            if (!pending) { HideTutorial(); return; }
            if (lesson == null || !lesson.Frozen || _stopped) return;
            _stopped = true;
            _ui.Pulse(_marks[0].Key, .13f);
        }

        private void RegisterEvents()
        {
            _playBtn.clicked += OnClickPlayButton;
            _goToTitleBtn.clicked += OnClickGoToTitleButton;
            _levelEditorBtn.clicked += OnClickLevelEditorButton;
            
            _clearWindowRestartBtn.clicked += RestartGame;
            _clearWindowContinueBtn.clicked += GoToStageSelectScene;
            
        }

        private void GoToStageSelectScene()
        {
            if (_manager.IsTesting)
            {
                OnClickLevelEditorButton();
                return;
            }
            loadingScreenGUI.ShowLoadingPanel(() =>
            {
                SceneManager.LoadSceneAsync("StageSelectScene");
            });
        }

        private void RestartGame()
        {
            LevelManager.instance.LoadLevel(LevelManager.instance.currentLevel).Forget();
        }

        public void SetPrepareCountdown(int countdown)
        {
            if (countdown == _countdown) return;
            _countdown = countdown;
            _prepareCountdownLabel.text = countdown > 0 ? countdown.ToString() : "";
            if (countdown > 0) _ui.Pulse(_prepareCountdownLabel, .17f);
        }

        private void OnClickLevelEditorButton()
        {
            loadingScreenGUI.ShowLoadingPanel(() =>
            {
                SceneTransitionData.levelData = (_manager.IsTesting ? SceneTransitionData.editorReturnLevel :
                    _manager.currentLevel)?.Copy();
                SceneManager.LoadSceneAsync("LevelEditor");
            });
        }

        private void OnClickGoToTitleButton()
        {
            loadingScreenGUI.ShowLoadingPanel(() =>
            {
                SceneManager.LoadSceneAsync("TitleScene");
            });
        }

        private void RestartFromPause()
        {
            _manager.Stop();
            RefreshHeader();
            ClosePauseWindow();
        }

        private void OnClickPlayButton()
        {
            ClosePauseWindow();
        }

        public bool OverMenu(Vector2 position)
        {
            if (!_manager || _manager.BlockGameInput || _manager.IsOver || _pause?.panel == null) return true;
            position.y = Screen.height - position.y;
            return _pause.worldBound.Contains(RuntimePanelUtils.ScreenToPanel(_pause.panel, position));
        }

        public void OpenPauseWindow()
        {
            if (!_manager || !_manager.isLoaded || _manager.IsOver || _pauseWindow.ClassListContains("appear")) return;
            _manager.BlockGameInput = true;
            if (_lesson != null)
            {
                _help.style.display = DisplayStyle.None;
                _tutorialKeys.style.display = DisplayStyle.None;
            }
            _manager.Pause();
            _controls.Open();
            _pauseWindowCurTimeLabel.text = $"{ClockText(_manager.currentPlayTime)} / {ClockText(_manager.maxPlayTime)}";
            _pauseWindow.SetEnabled(true);
            _pauseWindow.AddToClassList("appear");
            _root.AddToClassList("paused");
            _ui.Reveal(_root.Q("Backdrop"), y: 0);
            _ui.Reveal(_root.Q("PauseTitle"), y: -10, delay: .09f);
            _ui.Reveal(_levelNameLabel, y: 6, delay: .105f);
        }

        public void ClosePauseWindow()
        {
            _controls.Save();
            _root.focusController?.focusedElement?.Blur();
            _pauseWindow.SetEnabled(false);
            _manager.BlockGameInput = false;
            if (!_manager.WaitingForTutorial) _manager.Play();
            _pauseWindow.RemoveFromClassList("appear");
            _root.RemoveFromClassList("paused");
        }

        public void TogglePauseWindow()
        {
            if (!_manager || !_manager.isLoaded || _manager.IsOver) return;
            _ui.Sound(_pauseWindow.ClassListContains("appear") ? UiSound.Play : UiSound.Pause);
            if (_pauseWindow.ClassListContains("appear"))
            {
                ClosePauseWindow();
            }
            else
            {
                OpenPauseWindow();
            }
        }
        
        public void OpenClearWindow()
        {
            if(_clearWindow.ClassListContains("appear")) return;
            
            _clearWindow.AddToClassList("appear");
            _root.AddToClassList("result");
            var score = _manager.currentLevelPlayerData;
            _clearWindowAccuracyLabel.text = $"{score.GetAccuracy():0.00}%";
            _clearWindowPlayTimeLabel.text = ClockText(_manager.maxPlayTime);
            _checkpointUseCountLabel.text = $"{score.respawnCount}번";
            foreach (var starImage in _starImages)
            {
                starImage.image = starEmptySprite.texture;
                starImage.RemoveFromClassList("stamp");
            }

            var success = _manager.IsCleared;
            var count = _manager.Session.HitCount;
            var title = _clearWindow.Q<Label>("ResultTitle");
            _ui.Reveal(_root.Q("Backdrop"), y: 0);
            _ui.Pulse(title, .22f, .18f);
            _ui.Reveal(_clearWindow.Q("ResultHits"), y: 11, delay: .14f);
            _ui.Reveal(_clearWindowAccuracyLabel, y: 9, delay: .18f);
            _ui.Reveal(_clearWindowPlayTimeLabel, y: 7, delay: .21f);
            _ui.Reveal(_starContainer, y: 8, delay: .185f);
            if (!success) _ui.Sound(UiSound.Warn);
            title.text = success ? "CLEAR" : "RETRY";
            title.EnableInClassList("retry", !success);
            _clearWindow.Q<Label>("ResultHits").text = $"{count}타 성공   {score.missCount}타 놓침";
            if (success) StarAnimationTask().Forget();
        }

        private async UniTask StarAnimationTask()
        {
            _starAnimationCts = new CancellationTokenSource();
            try
            {
                for (var i = 0; i < LevelManager.instance.currentLevelPlayerData.GetStarCount(); i++)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(0.3f), cancellationToken: _starAnimationCts.Token);
                    var star = _starImages[i];
                    star.image = starFullSprite.texture;
                    if (!GameSettings.settings.reduceMotion)
                    {
                        star.AddToClassList("stamp");
                        star.schedule.Execute(() => star.RemoveFromClassList("stamp")).StartingIn(53);
                    }
                    if (SoundManager.instance)
                        SoundManager.instance.PlaySfx(starGettingSound, .16f * starGettingSoundVolume, StarPitches[i]);
                }

                if (LevelManager.instance.currentLevelPlayerData.IsPerfectClear())
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: _starAnimationCts.Token);
                    
                    foreach (var starImage in _starImages)
                    {
                        starImage.image = starFullPerfectSprite.texture;
                    }
                    if (SoundManager.instance)
                        SoundManager.instance.PlaySfx(perfectClearSound, Mathf.Clamp01(perfectClearSoundVolume));
                }
            }
            catch (OperationCanceledException)
            {
            }
        }
        
        public void CloseClearWindow()
        {
            _starAnimationCts?.Cancel();
            _starAnimationCts?.Dispose();
            _starAnimationCts = null;
            
            if(!_clearWindow.ClassListContains("appear")) return;
            _clearWindow.RemoveFromClassList("appear");
            _root.RemoveFromClassList("result");
        }

        private void OnAddJudgement(JudgementType type)
        {
            if (type == JudgementType.Miss) RefreshHearts();
            _judgementLabel.text = type.ToString().ToUpperInvariant();
            _judgementLabel.style.color = type == JudgementType.Miss
                ? new Color(1, .48f, .48f) : Color.white;
            _judgementLabel.AddToClassList("appear");
            _ui.Pulse(_judgementLabel, type == JudgementType.Miss ? -.12f : .115f);
            _hideJudgement = Time.unscaledTime + .12f;
        }

        public async UniTask TriggerCheckpointVFX()
        {
            if (!GameSettings.settings.hideFlashes) _checkpointOutline.AddToClassList("appear");
            _checkpointLabel.style.visibility = Visibility.Visible;
            _checkpointLabel.AddToClassList("appear");
            _ui.Pulse(_checkpointLabel, .12f);
            await UniTask.WaitForSeconds(.1f, cancellationToken: destroyCancellationToken);
            _checkpointOutline.RemoveFromClassList("appear");
            _checkpointLabel.RemoveFromClassList("appear");
        }

        private static string ClockText(float seconds)
        {
            var s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60:00}:{s % 60:00}";
        }

        private void Update()
        {
            if (!_manager || !_manager.isLoaded) return;
            if (_hideJudgement > 0 && Time.unscaledTime > _hideJudgement)
            {
                _judgementLabel.RemoveFromClassList("appear");
                _hideJudgement = 0;
            }
            var boss = _manager.currentBoss;
            if ((int)boss.hp != _previousHp)
            {
                if (_previousHp >= 0 && (int)boss.hp < _previousHp) _ui.Pulse(_bossNameLabel, .035f);
                _previousHp = (int)boss.hp;
                _bossHpBar.style.right = Length.Percent(100f - boss.hp / boss.maxHp * 100f);
                _bossHpTrail.style.right = _bossHpBar.style.right;
            }
            var chain = _manager.Session.Combo;
            if (_lastCombo != chain)
            {
                _lastCombo = chain;
                _combo.text = chain > 1 ? $"{chain}   COMBO" : "";
                if (chain > 1) _ui.Pulse(_combo, chain % 10 == 0 ? .18f : .065f);
            }
            if (_pauseWindow.ClassListContains("appear")) _controls.RefreshScreen();
        }
    }
}
