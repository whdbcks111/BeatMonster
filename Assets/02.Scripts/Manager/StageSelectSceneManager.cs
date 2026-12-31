using System;
using _02.Scripts.Level;
using _02.Scripts.ScriptableObjects;
using _02.Scripts.Settings;
using _02.Scripts.UI;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace _02.Scripts.Manager
{
    public class StageSelectSceneManager : MonoBehaviour
    {
        [Tooltip("비워 두면 에디터와 같은 Resources/StageCatalog를 읽습니다. 별도 씬만 직접 지정하세요.")]
        public WorldData[] worlds;
        public LoadingScreenGUI loadingScreenGUI;

        [SerializeField] private Transform playerDummyTransform;
        [SerializeField] private SpriteRenderer sky;
        [SerializeField] private SpriteRenderer ground;
        private Camera _camera;
        private BattleCanvas _canvas;
        private BattleLandscape _landscape;
        private float _aspect;
        [SerializeField] private StageSelectGUI stageSelectGUIPrefab;
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private UIDocument stageSelectSceneUIDoc;
        
        [NonSerialized] public int currentWorldIndex = 0;
        [NonSerialized] public int currentStageIndex = 0;
        
        [Header("SFX")] 
        [SerializeField] private AudioClip buttonSoundClip;
        [SerializeField] private float buttonSoundVolume = 1f;

        private float _lerpStageIndex = 0f;
        private Vector3 _playerHome;

        private double _musicStartDspTime = -1;
        private int _musicRequest;
        private bool _addressable, _leaving;
        private Label _worldName;
        private Label _summary, _best, _story, _music;
        private VisualElement _tabs, _steps;
        private string _playingMusic;
        private float _previewVolume;
        private int _lastWorld = -1, _lastStage = -1;
        
        private StageSelectGUI _opponent;
        private UiFeedback _ui;
        private VisualElement _previous, _next, _exit;
        
        private void Start()
        {
            _playerHome = playerDummyTransform.position;
            _previewVolume = bgmSource.volume;
            _camera = Camera.main;
            if (_camera && sky && ground)
            {
                _canvas = new BattleCanvas(_camera, transform, -190, 18);
                _landscape = new BattleLandscape(_canvas, null);
            }
            if (SceneTransitionData.currentWorldIndex >= 0)
            {
                currentWorldIndex = Mathf.Clamp(SceneTransitionData.currentWorldIndex, 0, worlds.Length - 1);
            }

            if (SceneTransitionData.currentStageIndex >= 0)
            {
                currentStageIndex = Mathf.Clamp(SceneTransitionData.currentStageIndex, 0, worlds[currentWorldIndex].stages.Length - 1);
            }
            
            _lerpStageIndex = currentStageIndex;
            _opponent = Instantiate(stageSelectGUIPrefab, transform);
            _opponent.stageSelectSceneManager = this;
            _opponent.isSelected = true;

            loadingScreenGUI.HideLoadingPanel(() =>
            {
                var root = stageSelectSceneUIDoc.rootVisualElement;
                _ui.Reveal(root.Q("StageHeader"), y: -17);
                _ui.Reveal(root.Q("StageFooter"), y: 14, delay: .045f);
                PlayStageBGM().Forget();
            });
        }

        private void OnEnable()
        {
            if (worlds == null || worlds.Length == 0) worlds = StageCatalog.Read();
            var root = stageSelectSceneUIDoc.rootVisualElement;
            _ui = new UiFeedback(root, buttonSoundClip, buttonSoundVolume);
            _ui.FitScreen();
            _previous = root.Q("PrevStageBtn");
            _next = root.Q("NextStageBtn");
            _worldName = root.Q<Label>("WorldNameLabel");
            _summary = root.Q<Label>("TrackSummary");
            _best = root.Q<Label>("StageBest");
            _music = root.Q<Label>("MusicNameLabel");
            _story = root.Q<Label>("StageStory");
            _tabs = root.Q("WorldTabs");
            _steps = root.Q("StageSteps");
            _tabs.Clear();
            for (var i = 0; i < worlds.Length; i++)
            {
                var index = i;
                var name = worlds[i].DisplayName;
                _tabs.Add(new Button(() => Choose(index, 0)) { text = $"{i + 1}    {name}", focusable = false });
            }
            _exit = root.Q("GoToTitleBtn");
            _previous.RegisterCallback<ClickEvent>(Previous);
            _next.RegisterCallback<ClickEvent>(Next);
            _exit.RegisterCallback<ClickEvent>(Exit);
            _lastWorld = -1;
        }

        private void Previous(ClickEvent e) => GoToPrevStage();
        private void Next(ClickEvent e) => GoToNextStage();
        private void Exit(ClickEvent e) => GoToTitleScene();

        private void OnDisable()
        {
            _previous?.UnregisterCallback<ClickEvent>(Previous);
            _next?.UnregisterCallback<ClickEvent>(Next);
            _exit?.UnregisterCallback<ClickEvent>(Exit);
            _ui?.Dispose();
        }

        private void Choose(int world, int stage)
        {
            if (_leaving || world < 0 || world >= worlds.Length) return;
            currentWorldIndex = world;
            currentStageIndex = stage;
            _ui.Sound(UiSound.Step);
            PlayStageBGM().Forget();
        }

        private void UpdateDetails(Level level)
        {
            var chart = new BeatChart(level);
            var pickup = MidiGuide.PickupBeats(level.musicPath);
            var duration = Mathf.RoundToInt(chart.Clock.SecondsAt(chart.ResultBeat) - chart.Clock.SecondsAt(-pickup));
            _worldName.text = $"{currentWorldIndex + 1}-{currentStageIndex + 1}   {level.levelName}";
            _music.text = $"{level.musicName}\n{level.authorName}";
            _story.text = level.story ?? "";
            _story.style.display = string.IsNullOrEmpty(level.story) ? DisplayStyle.None : DisplayStyle.Flex;
            _summary.text = $"{level.defaultBpm:0.##} BPM      {duration / 60}:{duration % 60:00}";
            var record = LevelPlayerData.Best(level.RecordId);
            _best.text = record == null ? "" : $"최고 기록    {record.GetAccuracy():0.00}%";
            if (_lastWorld != currentWorldIndex)
            {
                _lerpStageIndex = currentStageIndex;
                for (var i = 0; i < _tabs.childCount; i++)
                    _tabs[i].EnableInClassList("active", i == currentWorldIndex);
                _steps.Clear();
                for (var i = 0; i < worlds[currentWorldIndex].stages.Length; i++)
                {
                    var index = i;
                    _steps.Add(new Button(() => Choose(currentWorldIndex, index))
                    {
                        text = (i + 1).ToString("00"), focusable = false
                    });
                }
            }
            for (var i = 0; i < _steps.childCount; i++)
                _steps[i].EnableInClassList("active", i == currentStageIndex);
            if (_lastWorld >= 0)
            {
                var dx = (_lastWorld == currentWorldIndex ? currentStageIndex - _lastStage :
                    currentWorldIndex - _lastWorld) < 0 ? -20f : 20f;
                _ui.Reveal(_worldName, dx, 0);
                _ui.Reveal(_summary, dx * .65f, 0, .03f);
                _ui.Reveal(_story, dx * .4f, 0, .06f);
                _ui.Reveal(_best, y: 6, delay: .055f);
                _ui.Reveal(_music, y: 5, delay: .065f);
                _ui.Pulse(_steps[currentStageIndex], .12f);
            }
            _lastWorld = currentWorldIndex;
            _lastStage = currentStageIndex;
        }

        private void Update()
        {
            currentWorldIndex = Mathf.Clamp(currentWorldIndex, 0, worlds.Length - 1);
            currentStageIndex = Mathf.Clamp(currentStageIndex, 0, worlds[currentWorldIndex].stages.Length - 1);
            
            var world = worlds[currentWorldIndex];
            var stage = world.stages[currentStageIndex];
            var changed = _lastWorld != currentWorldIndex || _lastStage != currentStageIndex;
            if (changed) UpdateDetails(stage.levelData);
            if (_landscape != null && (changed || !Mathf.Approximately(_aspect, _camera.aspect)))
            {
                _aspect = _camera.aspect;
                var level = stage.levelData;
                sky.enabled = ground.enabled = level.landmark == Landmark.Classic;
                var feet = _camera.WorldToViewportPoint(_playerHome).y;
                _landscape.Preview(level, sky.sprite, ground.sprite, 1 - feet - .018f);
            }
            var keyboard = Keyboard.current;
            if (keyboard != null)
                for (var i = 0; i < Mathf.Min(worlds.Length, 9); i++)
                    if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                    {
                        Choose(i, 0);
                        return;
                    }
            // Alt+Enter로 창 모드를 바꿀 때 선택한 곡이 시작되지 않게 한다.
            if (keyboard != null && !keyboard.altKey.isPressed &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                 keyboard.spaceKey.wasPressedThisFrame)) EnterStage();

            // 선택한 상대와 주인공만 같은 자리에 세운다. 옆 장의 이름이 화살표에 가리지 않는다.
            _lerpStageIndex = GameSettings.settings.reduceMotion ? currentStageIndex :
                Mathf.Lerp(_lerpStageIndex, currentStageIndex, 1 - Mathf.Exp(-15 * Time.deltaTime));
            var slide = Mathf.Clamp(currentStageIndex - _lerpStageIndex, -1, 1) * 3;
            var halfWidth = _camera.orthographicSize * _camera.aspect;
            var figure = Mathf.Min(1, halfWidth / 10.8f);
            playerDummyTransform.position = new Vector2(Mathf.Max(-7.9f, -.58f * halfWidth), _playerHome.y);
            _opponent.currentStageData = stage;
            // 보스만 이동시켜 연속으로 곡을 바꿔도 전투 시작 버튼은 제자리에 둔다.
            _opponent.transform.position = new Vector2(Mathf.Min(5.1f, .39f * halfWidth), _playerHome.y);
            _opponent.transform.localScale = new Vector3(figure, figure, 1);

            var m = 0f;
            if (_musicStartDspTime >= 0 && !GameSettings.settings.reduceMotion)
            {
                var curMusicTime = AudioSettings.dspTime - _musicStartDspTime - GameSettings.settings.OutputDelay;
                var bpm = stage.levelData?.defaultBpm ?? 120f;
                var curBeat = (float)curMusicTime * bpm / 60f;
                m = ExtraMath.BeatPulse(curBeat);
            }
            var pulse = new Vector3(1 - .022f * m, 1 + .06f * m, 1);
            playerDummyTransform.localScale = new Vector3(figure * pulse.x, figure * pulse.y, 1);
            _opponent.PlaceBoss(slide, pulse);
        }

        public void GoToNextStage() => ChangeStage(1);
        public void GoToPrevStage() => ChangeStage(-1);

        private void ChangeStage(int delta)
        {
            if (_leaving) return;
            _ui.Press(delta > 0 ? _next : _previous, UiSound.Step);
            currentStageIndex += delta;
            if (currentStageIndex >= worlds[currentWorldIndex].stages.Length)
            {
                currentWorldIndex = (currentWorldIndex + 1) % worlds.Length;
                currentStageIndex = 0;
            }
            else if (currentStageIndex < 0)
            {
                currentWorldIndex = (currentWorldIndex + worlds.Length - 1) % worlds.Length;
                currentStageIndex = worlds[currentWorldIndex].stages.Length - 1;
            }
            PlayStageBGM().Forget();
        }

        public void EnterStage()
        {
            if (_leaving || loadingScreenGUI.IsVisible) return;
            _ui.Sound(UiSound.Confirm);
            _leaving = true;
            SceneTransitionData.levelData = worlds[currentWorldIndex].stages[currentStageIndex].levelData.Copy();
            SceneTransitionData.currentWorldIndex = currentWorldIndex;
            SceneTransitionData.currentStageIndex = currentStageIndex;
            loadingScreenGUI.ShowLoadingPanel(() => SceneManager.LoadSceneAsync("GameScene"));
        }

        public void GoToTitleScene()
        {
            if (_leaving || loadingScreenGUI.IsVisible) return;
            _ui.Sound(UiSound.Back);
            _leaving = true;
            loadingScreenGUI.ShowLoadingPanel(() => SceneManager.LoadSceneAsync("TitleScene"));
        }

        private async UniTask PlayStageBGM()
        {
            var request = ++_musicRequest;
            var level = worlds[currentWorldIndex].stages[currentStageIndex].levelData;
            var path = LevelFiles.AudioPath(level);
            var internalMusic = path.StartsWith("$");
            try
            {
                if (_playingMusic != path || !bgmSource.clip)
                {
                    var clip = await LevelFiles.LoadAudio(level);
                    if (!this || request != _musicRequest)
                    {
                        LevelFiles.Release(clip, internalMusic);
                        return;
                    }
                    var old = bgmSource.clip;
                    bgmSource.Stop();
                    bgmSource.clip = clip;
                    bgmSource.volume = Mathf.Clamp01(_previewVolume * LevelFiles.TrackGain(path));
                    if (_playingMusic != null) LevelFiles.Release(old, _addressable);
                    _playingMusic = path;
                    _addressable = internalMusic;
                }
                if (!bgmSource.clip) return;
                var pickup = MidiGuide.PickupBeats(level.musicPath) * 60 / level.defaultBpm;
                bgmSource.time = Mathf.Clamp(level.startOffset - pickup, 0, bgmSource.clip.length - .1f);
                bgmSource.Play();
                _musicStartDspTime = AudioSettings.dspTime + pickup;
            }
            catch (Exception ex)
            {
                if (this && request == _musicRequest) Debug.LogWarning("미리듣기 실패   " + ex.Message);
            }
        }

        private void OnDestroy()
        {
            _canvas?.Dispose();
            _musicRequest++;
            if (bgmSource && _playingMusic != null)
            {
                bgmSource.Stop();
                LevelFiles.Release(bgmSource.clip, _addressable);
            }
        }
    }
}
