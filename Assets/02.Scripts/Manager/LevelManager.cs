using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Level;
using _02.Scripts.ScriptableObjects;
using _02.Scripts.Settings;
using _02.Scripts.UI;
using _02.Scripts.Utils;
using _09.ScriptableObjects;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace _02.Scripts.Manager
{
    [DefaultExecutionOrder(-150)]
    [RequireComponent(typeof(AudioSource))]
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager instance { get; private set; }

        [Header("전투")]
        public Player player;
        public bool isLevelEditor;
        public bool playAtLoaded;
        public LevelEditorBindings editorBindings;
        public JudgementTimeSettings judgementTimeSettings;
        [SerializeField] private Material checkpointMat;

        [Header("전투 화면 영역")]
        public Vector2 playingViewportStart = Vector2.zero;
        public Vector2 playingViewportEnd = Vector2.one;
        [SerializeField] private SpriteRenderer groundObject;
        [SerializeField] private SpriteRenderer backgroundObject;

        [Header("화면과 준비음")]
        [SerializeField] private LoadingScreenGUI loadingScreenGUI;
        [SerializeField] private GameViewGUI gameViewGUI;
        [SerializeField] private AudioClip prepareSound;
        [SerializeField] private float prepareSoundVolume = .5f;

        [NonSerialized] public Level currentLevel;
        [NonSerialized] public Boss currentBoss;
        public string BossName => currentLevel?.customBoss?.name ?? (currentBoss ? currentBoss.bossName : "");
        [NonSerialized] public LevelPlayerData currentLevelPlayerData = new();
        [NonSerialized] public Action onLoaded;
        [NonSerialized] public Action<JudgementType> onAddJudgement;
        [NonSerialized] public Action<string> onMessage;

        public bool isLoaded { get; private set; }
        public bool isPlaying { get; private set; }
        public bool IsTesting { get; private set; }
        public bool IsOver { get; private set; }
        public bool IsCleared => IsOver && Session.CanFinishBoss;
        public float PlaybackRate { get; private set; } = 1f;
        public float MusicVolume { get; set; } = .82f;
        public float GuideVolume { get; set; }
        public float HitVolume { get; set; } = .72f;
        public float ClickBpm { get; set; }
        public float ClickOrigin { get; set; }
        public bool GridClick { get; set; }
        public bool Loop { get; set; }
        public float LoopStart { get; set; }
        public float LoopEnd { get; set; }
        public double dspTime => _dsp;
        public float AudioOffsetSeconds => GameSettings.settings.OutputDelay;
        public bool WaitingForOutput => isPlaying && AudioOffsetSeconds > 0 && _dsp < _startDsp;
        public float offset => AudioOffsetSeconds;
        private double ClockTime(double song) => _tutorial?.ClockTime(song) ?? song;
        private double PlaybackClock => ClockTime(_storedSeconds) + Math.Max(0, _dsp - _startDsp) * PlaybackRate;
        private double MusicClock => ClockTime(_storedSeconds) + Math.Max(0, _dsp - _startDsp + AudioOffsetSeconds) * PlaybackRate;
        public float currentPlayTime => (float)(!isPlaying ? _storedSeconds :
            _tutorial == null ? PlaybackClock : _tutorial.SongTime(PlaybackClock));
        public float currentBeat => Chart?.Clock.BeatAt(currentPlayTime) ?? 0;
        public float maxPlayTime => Chart == null ? 0 : BeatToPlayTime(Chart.ResultBeat);
        public AudioClip MusicClip => _audio ? _audio.clip : null;
        public BeatChart Chart { get; private set; }
        public BattleSession Session { get; private set; }
        public PracticeLog Practice { get; set; }
        public readonly PreviewMix Mix = new();
        public readonly List<Boss> Bosses = new();
        public readonly List<GroundData> Grounds = new();
        public readonly List<BackgroundData> Backgrounds = new();
        public const int MaxHearts = 3;
        public int Hearts { get; private set; } = MaxHearts;
        public bool UsesHearts => !isLevelEditor && currentLevel?.retryOnMiss == true;
        public float CheckpointBeat { get; private set; }
        internal const float ReturnSeconds = .64f;
        private const float KnockbackSeconds = .24f;
        private float _retryAt;
        internal float TimeToRetry => _retryPending ? _retryAt - currentPlayTime : float.PositiveInfinity;
        internal float LandingAge => currentPlayTime - _reviveUntil;
        public bool Reviving => LandingAge < 0;
        internal float FlagAge => currentPlayTime - _checkpointAt;
        public bool WaitingForTutorial => _tutorial?.Frozen == true;
        public bool PreviewFailure { get; set; }
        public bool BlockEditorInput { get; set; }
        public bool BlockGameInput { get; set; }
        public Sprite Background => backgroundObject.sprite;
        public Sprite Ground => groundObject.sprite;

        private double _storedSeconds, _startDsp, _dsp, _lastAudioTime;
        private double _bufferSeconds, _stalledSeconds, _clockReadAt;
        private double _wallReadAt;
        private double _previousWall;
        private float _previousSeconds;
        private bool _firstClockFrame, _refreshOutput;
        private float _prepareUntil;
        private float _reviveUntil = float.NegativeInfinity;
        private int _nextCount;
        private float _clickAfter;
        private int _nextCue, _nextGuide, _nextSoundCue;
        private bool _finisherScheduled;
        private readonly List<(Target target, int pulse)> _sustains = new();
        private AudioClip _guideTick;
        private int _loadSerial;
        private bool _isAddressable, _retryPending, _assisted, _sampledPreview;
        private string _audioKey;
        private float _trackGain = 1;
        private float PlaybackVolume => Mathf.Clamp01(MusicVolume * _trackGain);
        private AudioSource _audio;
        private LevelPlayerData _checkpointScore;
        private int _checkpointHits;
        private float? _pendingCheckpoint;
        private float _checkpointAt = float.NegativeInfinity;
        private TutorialStep _tutorial;
        private readonly List<LevelEvent> _waitingSounds = new();
        private BattleStage _stage;
        internal Camera BattleCamera { get; private set; }
        internal ScreenLook ScreenEffects => _stage?.Look ?? ScreenLook.Neutral;
        internal Material CheckpointMaterial => Mix.ReduceMotion || Mix.HideFlashes ||
            Mix.BypassFilters || !Mix.Enabled(CueTrack.Effects) ? null : checkpointMat;
        internal Vector2 CheckpointOrigin => _stage.HeroCenter;
        internal StageArtwork Artwork => _stage.Images;
        internal StageLayers LayerView => _stage.Layers;
        // 편집기와 그림 작업실이 현재 채보에서 실제로 그릴 원화와 시트 한 칸을 읽는다.
        public Texture2D TimelineImage(Note note, out Rect uv) => _stage.TimelineImage(note, out uv);
        private BattleAudio _foley;
        private readonly Dictionary<string, AudioClip> _stageSounds = new();
        private bool _resumeEditorOnFocus;
        private readonly List<float> _counterHitBeats = new();
        private readonly List<AsyncOperationHandle> _handles = new();
        private readonly HashSet<string> _tutorialSeen = new();
        private LevelEditorBindings _runtimeBindings;

        private void Awake()
        {
            instance = this;
            GameSettings.Initialize();
            if (isLevelEditor && editorBindings)
            {
                // 플레이 모드에서 편집 중인 채보로 프로젝트의 바인딩 에셋을 바꾸지 않는다.
                _runtimeBindings = Instantiate(editorBindings);
                editorBindings = _runtimeBindings;
            }
            _audio = GetComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.loop = false;
            ResetDspOrigin();
            ReadOutputBuffer();
            BattleCamera = Camera.main;
            _stage = new BattleStage(this, BattleCamera);
            _foley = new BattleAudio(this);
            _guideTick = Resources.Load<AudioClip>("BeatFoley/Measure");
            Mix.ReduceMotion = GameSettings.settings.reduceMotion;
            Mix.HideFlashes = GameSettings.settings.hideFlashes;
            groundObject.enabled = backgroundObject.enabled = false;
        }

        private async UniTask<IList<T>> Catalog<T>(string label)
        {
            var handle = Addressables.LoadAssetsAsync<T>(label, null);
            _handles.Add(handle);
            return await handle;
        }

        private void Start() => InitializeAsync().Forget();

        private async UniTask InitializeAsync()
        {
            try
            {
                var entry = SceneTransitionData.levelData;
                SceneTransitionData.levelData = null;
                IsTesting = !isLevelEditor && SceneTransitionData.testingLevel;
                if (IsTesting) Practice = SceneTransitionData.editorDocument?.Practice;
                SceneTransitionData.testingLevel = false;
                var prefabs = await Catalog<GameObject>("boss");
                if (!this) return;
                foreach (var prefab in prefabs)
                {
                    var boss = prefab.GetComponent<Boss>();
                    if (!boss) continue;
                    boss.InitNoteMap();
                    Bosses.Add(boss);
                }
                Grounds.AddRange(await Catalog<GroundData>("ground"));
                if (!this) return;
                Backgrounds.AddRange(await Catalog<BackgroundData>("background"));
                if (!this) return;
                if (entry == null && !isLevelEditor) entry = StageCatalog.Read()[0].stages[0].ReadLevel();
                await LoadLevel(entry?.Copy() ?? Level.Empty());
                if (!this) return;
                if (isLevelEditor && SceneTransitionData.editorReturnLevel != null)
                {
                    SeekBeat(SceneTransitionData.editorReturnBeat);
                    SceneTransitionData.editorReturnLevel = null;
                }
                else if (IsTesting && SceneTransitionData.previewStartBeat > 0)
                {
                    var start = SceneTransitionData.previewStartBeat;
                    Seek(BeatToPlayTime(start), Chart.Clock.Duration(start - 4, start));
                    SetCheckpoint(start);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                onMessage?.Invoke(ex.Message);
            }
            finally
            {
                if (this && loadingScreenGUI) loadingScreenGUI.HideLoadingPanel();
            }
        }

        private void OnDestroy()
        {
            _loadSerial++;
            _stage?.Dispose();
            if (_audio) LevelFiles.Release(_audio.clip, _isAddressable);
            foreach (var handle in _handles) if (handle.IsValid()) Addressables.Release(handle);
            if (_runtimeBindings) Destroy(_runtimeBindings);
            if (instance == this) instance = null;
        }

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += OutputChanged;
        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= OutputChanged;

        private void OutputChanged(bool deviceChanged) => _refreshOutput = true;

        private void ReadOutputBuffer()
        {
            AudioSettings.GetDSPBufferSize(out var buffer, out _);
            _bufferSeconds = Math.Max(.004, (double)buffer / Math.Max(1, AudioSettings.outputSampleRate));
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!isLoaded || Application.isBatchMode) return;
            if (!focused && isPlaying)
            {
                if (isLevelEditor)
                {
                    _resumeEditorOnFocus = true;
                    Pause();
                }
                else if (gameViewGUI) gameViewGUI.OpenPauseWindow();
            }
            if (focused && _resumeEditorOnFocus)
            {
                _resumeEditorOnFocus = false;
                if (isLevelEditor && !BlockEditorInput) Play();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) OnApplicationFocus(false);
        }

        private void Update()
        {
            var time = AudioSettings.dspTime;
            var now = Time.unscaledTimeAsDouble;
            var wall = Time.realtimeSinceStartupAsDouble;
            _previousWall = _wallReadAt;
            _previousSeconds = currentPlayTime;
            var elapsed = BeatClock.FrameSeconds(now - _clockReadAt, wall - _wallReadAt);
            _clockReadAt = now;
            if (elapsed > 0)
            {
                // 녹화에서는 오디오 렌더러가 처리 시간과 무관하게 지정한 프레임 길이만큼 진행한다.
                if (Time.captureDeltaTime > 0) elapsed = Time.captureDeltaTime;
                // 로드가 길어진 프레임 중간에 재생하면 프레임 시작부터 로드가 끝날 때까지의 시간은 제외한다.
                else if (_firstClockFrame)
                    elapsed = Math.Min(elapsed, Math.Max(0, wall - _wallReadAt));
                _firstClockFrame = false;
            }
            _wallReadAt = wall;
            var changed = time != _lastAudioTime;
            if (_refreshOutput || (changed && (time < _lastAudioTime || _stalledSeconds > .35)))
            {
                // 장치가 바뀌어도 DSP 값이 줄지 않을 수 있다. 판정과 보스 연출을 되감지 않고 소리 예약만 복구한다.
                _refreshOutput = false;
                ReadOutputBuffer();
                _storedSeconds = currentPlayTime;
                _startDsp = _dsp = time;
                changed = true;
                if (isLoaded && isPlaying)
                {
                    _foley.Stop();
                    if (SoundManager.instance) SoundManager.instance.StopAllSfx();
                    ResetAudioCursors(currentPlayTime);
                    StartAudio();
                }
            }
            else
            {
                _dsp = (!changed && _stalledSeconds + elapsed > .10) || time == 0 ? _dsp + elapsed :
                    BeatClock.InterpolateDspTime(_dsp, time, elapsed, _bufferSeconds);
            }
            _stalledSeconds = changed ? 0 : _stalledSeconds + elapsed;
            _lastAudioTime = time;
            if (isLoaded && WaitingForTutorial && player.autoPlay && !BlockGameInput)
            {
                EndTutorial();
                Play();
            }
            if (!isLoaded || !isPlaying) return;
            if (isLevelEditor && Loop && LoopEnd > LoopStart && currentBeat >= LoopEnd) SeekBeat(LoopStart);
            if (_retryPending) return;
            UpdatePrepare();
            if (!WaitingForOutput) DispatchCues();
            if (_tutorial != null) UpdateTutorial();
            if (isPlaying) ScheduleGuides();
        }

        private void LateUpdate()
        {
            if (!isLoaded || !currentBoss) return;
            if (_buttons.Count > 0) ReadButtons(_wallReadAt);
            if (isPlaying && !WaitingForOutput && !_retryPending)
            {
                // 판정 경계에서 들어온 키가 다른 키를 기다리다 시간 초과가 되지 않게 한다.
                var judgedUntil = _buttons.Count == 0 ? currentPlayTime : Mathf.Min(currentPlayTime, _buttons[0].seconds);
                Session.Tick(judgedUntil, player.autoPlay, TakesDamage ? Hearts : int.MaxValue, isLevelEditor && PreviewFailure);
            }
            if (_tutorial != null && (_tutorial.Target.State != HitState.Waiting || _retryPending))
                EndTutorial();
            if (isPlaying && _waitingSounds.Count > 0) PlayReadySounds();
            // 마지막 피격을 먼저 보여 준다. 일시정지 중에는 음악과 같은 위치에서 기다린다.
            if (isPlaying && TimeToRetry <= 0) GotoCheckpoint();
            if (player.autoPlay) _assisted = true;
            var beat = currentBeat;
            // 앞 탄을 늦게 치고 다음 탄을 미리 누르면 입력 순서와 반격 도착 순서가 다를 수 있다.
            for (var i = _counterHitBeats.Count - 1; i >= 0; i--)
            {
                if (beat < _counterHitBeats[i]) continue;
                _counterHitBeats.RemoveAt(i);
                currentBoss.ApplyCounterHit();
            }
            if (!_retryPending && !isLevelEditor && beat >= Chart.FinisherHitBeat && Session.CanFinishBoss) currentBoss.hp = 0;
            _stage.Draw(beat);
            if (gameViewGUI && !isLevelEditor)
            {
                gameViewGUI.TrackHearts(_stage.HeartAnchor);
                if (!BlockGameInput) gameViewGUI.TrackTutorial(_tutorial, _stage);
            }
            if (!_stage.Sampling) _foley.Update(beat);
            if (!isPlaying || _retryPending) return;
            var resultBeat = Chart.ResultBeat;
            var fade = currentLevel.fadeBeats;
            var fadeGain = isLevelEditor || fade <= 0 ? 1 : Mathf.Clamp01((resultBeat - beat) / fade);
            _audio.volume = PlaybackVolume * fadeGain * (_tutorial?.Gain(MusicClock) ?? 1);
            if (isLevelEditor)
            {
                if (!Loop && MusicClip && currentPlayTime + currentLevel.startOffset > MusicClip.length &&
                    beat > resultBeat) Pause();
                return;
            }
            if (!IsOver && beat >= resultBeat && Session.Finished)
            {
                IsOver = true;
                Pause();
                if (IsCleared && !IsTesting && !_assisted) currentLevelPlayerData.SaveData(currentLevel.RecordId);
                if (IsCleared && SoundManager.instance && Chart.Hits.Length > 0)
                    SoundManager.instance.PlaySfx(_foley.Effect("Clear"), .5f * HitVolume);
                if (gameViewGUI) gameViewGUI.OpenClearWindow();
            }
        }

        public float BeatToPlayTime(float beat) => Chart?.Clock.SecondsAt(beat) ?? 0;
        public float PlayTimeToBeat(float seconds) => Chart?.Clock.BeatAt(seconds) ?? 0;
        public void SeekBeat(float beat) => Seek(BeatToPlayTime(beat));
        public void StepFrame(int direction)
        {
            if (!isLevelEditor || !isLoaded) return;
            Pause();
            Seek(currentPlayTime + Math.Sign(direction) / 60d);
        }
        public UniTask SaveLevel(string path) => LevelFiles.Save(currentLevel, path);
        public static UniTask<AudioClip> GetAudioClipFromLevel(Level level) => LevelFiles.LoadAudio(level);
        public async UniTask LoadLevel(string path) => await LoadLevel(await LevelFiles.Read(path));

        public async UniTask LoadLevel(Level level)
        {
            var chart = BuildChart(level);
            var bossPrefab = Bosses.Find(b => b.bossId == level.bossId);
            if (!bossPrefab) throw new InvalidOperationException("보스를 찾을 수 없습니다. " + level.bossId);
            foreach (var n in level.pattern)
                if (!bossPrefab.noteMap.ContainsKey(n.noteType))
                    throw new InvalidOperationException("보스가 지원하지 않는 탄입니다. " + n.noteType);
            var serial = ++_loadSerial;
            try
            {
                _stage.Images.Prepare(level.layers);
                Pause();
                if (!await LoadClip(level, serial)) return;
            }
            catch
            {
                // 새 묶음의 그림이나 음악이 손상돼도 현재 문서의 그림만 그대로 남긴다.
                if (this && serial == _loadSerial)
                {
                    if (currentLevel != null) _stage.Images.Prepare(currentLevel.layers);
                    else _stage.Images.Prepare(new List<StageLayer>());
                    _stage.Images.Trim();
                }
                throw;
            }
            if (!this || serial != _loadSerial) return;
            isLoaded = false;
            currentLevel = level;
            if (isLevelEditor && editorBindings) editorBindings.level = level;
            SetBoss(bossPrefab);
            RefreshScenery();
            Chart = chart;
            isLoaded = true;
            ResetSession();
            onLoaded?.Invoke();
            if (playAtLoaded) Play();
        }

        private BeatChart BuildChart(Level level)
        {
            var prefab = Bosses.Find(b => b.bossId == level.bossId);
            var distance = prefab ? 28f * 16f / 9f - 1 + prefab.shootPoint.localPosition.x - player.hitPoint.localPosition.x : 41;
            return new BeatChart(level, distance);
        }

        private async UniTask<bool> LoadClip(Level level, int serial)
        {
            var key = LevelFiles.AudioPath(level);
            if (_audioKey == key && (MusicClip || string.IsNullOrEmpty(key))) return true;
            var clip = await LevelFiles.LoadAudio(level);
            var internalClip = key.StartsWith("$");
            if (!this || serial != _loadSerial)
            {
                LevelFiles.Release(clip, internalClip);
                return false;
            }
            var old = MusicClip;
            _audio.Stop();
            _audio.clip = clip;
            LevelFiles.Release(old, _isAddressable);
            _isAddressable = internalClip;
            _audioKey = key;
            _trackGain = LevelFiles.TrackGain(key);
            return true;
        }

        public async UniTask LoadMusic(string path)
        {
            Pause();
            var copy = currentLevel.Copy();
            copy.musicPath = path;
            if (!await LoadClip(copy, ++_loadSerial)) return;
            currentLevel.musicPath = path;
            SeekBeat(0);
        }

        // 이력에 든 레벨은 음악을 성공적으로 연 뒤 편집기가 선택한다. 과거 문서의 경로를 변경하지 않는다.
        public async UniTask<bool> PreparePreviewMusic(Level next)
        {
            if (!isLevelEditor || !isLoaded) return false;
            next.CheckData();
            ValidateBoss(next);
            Pause();
            return await LoadClip(next, ++_loadSerial);
        }

        private Boss ValidateBoss(Level level)
        {
            var prefab = Bosses.Find(b => b.bossId == level.bossId);
            if (!prefab || level.pattern.Any(n => !prefab.noteMap.ContainsKey(n.noteType)))
                throw new InvalidOperationException("이 보스가 지원하지 않는 입력입니다.");
            return prefab;
        }

        private void SetBoss(Boss prefab)
        {
            if (currentBoss && currentBoss.bossId == prefab.bossId) return;
            if (currentBoss) Destroy(currentBoss.gameObject);
            currentBoss = Instantiate(prefab, transform);
            foreach (var renderer in currentBoss.GetComponentsInChildren<SpriteRenderer>()) renderer.enabled = false;
        }

        public void ChangeBoss(Boss boss)
        {
            if (!boss || !isLoaded) return;
            currentLevel.bossId = boss.bossId;
            SetBoss(boss);
            foreach (var n in currentLevel.pattern)
                if (!boss.noteMap.ContainsKey(n.noteType)) n.noteType = boss.noteMap.First().Key;
            RebuildChart();
        }

        public void RefreshScenery()
        {
            foreach (var data in Grounds)
                if (data.groundId == currentLevel.groundId) groundObject.sprite = data.sprite;
            foreach (var data in Backgrounds)
                if (data.backgroundId == currentLevel.backgroundId) backgroundObject.sprite = data.sprite;
        }

        internal BeatChart BeginSample(Level level)
        {
            if (!isLevelEditor || !isLoaded || level.bossId != currentLevel.bossId)
                throw new InvalidOperationException("맵을 열고 공격을 선택하세요.");
            level.CheckData();
            var chart = BuildChart(level);
            Pause();
            try
            {
                _stage.SetSample(new BattleSession(chart, judgementTimeSettings, Session.Timing));
                return chart;
            }
            catch
            {
                _stage.SetSample(null);
                throw;
            }
        }

        internal void SampleAt(float beat) => _stage.SampleAt(beat);
        internal void EndSample() => _stage?.SetSample(null);

        public void Preview(Level level, float beat)
        {
            if (!isLevelEditor || !isLoaded) return;
            EndSample();
            var prefab = ValidateBoss(level);
            var chart = BuildChart(level);
            Pause();
            currentLevel = level;
            if (editorBindings) editorBindings.level = level;
            SetBoss(prefab);
            Chart = chart;
            RefreshScenery();
            currentLevelPlayerData = new LevelPlayerData();
            AssignSession();
            currentBoss.ResetHealth(Mathf.Max(1, chart.Hits.Length));
            SeekBeat(beat);
        }

        public void RebuildChart()
        {
            if (!isLoaded) return;
            var beat = currentBeat;
            Chart = BuildChart(currentLevel);
            AssignSession();
            currentBoss.ResetHealth(Mathf.Max(1, Chart.Hits.Length));
            SeekBeat(beat);
        }

        private void AssignSession()
        {
            _stage.BindScene();
            // 채보에서 선택한 소리만 미리 읽는다. 타격음 예약 중에는 파일을 열지 않는다.
            _stageSounds.Clear();
            foreach (var cue in Chart.Cues)
                if (cue.kind == CueKind.Sound) PrepareCueSound(cue.preset);
            var timing = isLevelEditor && Session != null ? Session.Timing : GameSettings.settings.timingMode;
            Session = new BattleSession(Chart, judgementTimeSettings, timing);
            Session.Resolved += Resolve;
        }

        private void ResetSession()
        {
            Pause();
            IsOver = false;
            BlockGameInput = false;
            _buttons.Clear();
            Hearts = MaxHearts;
            _assisted = false;
            _tutorialSeen.Clear();
            _tutorial = null;
            _retryPending = false;
            if (gameViewGUI)
            {
                gameViewGUI.CloseClearWindow();
                gameViewGUI.HideTutorial();
            }
            currentLevelPlayerData = new LevelPlayerData();
            AssignSession();
            currentBoss.ResetHealth(Mathf.Max(1, Chart.Hits.Length));
            var lead = Chart.Launches.Length == 0 ? 0 : -Chart.Launches[0].StartBeat;
            Seek(0, Mathf.Max(-BeatToPlayTime(-Mathf.Clamp(lead, 0, 64)), -BeatToPlayTime(-4) + 1));
            SetCheckpoint(0);
        }

        public void Stop()
        {
            if (isLoaded) ResetSession();
        }

        public void SetRate(float value)
        {
            if (!Level.Valid(value, .25f, 2)) return;
            var playing = isPlaying;
            Pause();
            PlaybackRate = value;
            if (playing) Play();
        }

        public void Play()
        {
            if (!isLoaded || isPlaying || WaitingForTutorial || IsOver || BlockGameInput) return;
            // 정지 중 속성 창에서 들은 소리가 첫 정박음과 겹치지 않도록 예약 전에 비운다.
            if (isLevelEditor && SoundManager.instance) SoundManager.instance.StopAllSfx();
            if (_sampledPreview)
            {
                // 정지 화면에서는 접촉 프레임을 먼저 보여 주고, 재생 시 그 박의 소리와 판정은 한 번만 보낸다.
                if (player.autoPlay || PreviewFailure) Session.PreviewFrame(currentPlayTime - .0001f, PreviewFailure);
                else Session.Seek(currentBeat, true);
                _sampledPreview = false;
            }
            if (isLevelEditor && !player.autoPlay && Session.PreviewHold)
                SeekBeat(Session.Holding.Note.HitBeat - 1);
            ResetDspOrigin();
            isPlaying = true;
            Session.PrepareResume(currentPlayTime);
            StartAudio();
        }

        private void ResetDspOrigin()
        {
            // 곡 디코딩이나 파일 선택에 걸린 시간을 다음 재생의 첫 프레임에 더하지 않는다.
            _startDsp = _dsp = _lastAudioTime = AudioSettings.dspTime;
            _clockReadAt = Time.unscaledTimeAsDouble;
            _previousWall = _wallReadAt = Time.realtimeSinceStartupAsDouble;
            _firstClockFrame = true;
            _stalledSeconds = 0;
        }

        private void StartAudio()
        {
            _audio.Stop();
            if (!MusicClip) return;
            _audio.pitch = PlaybackRate * (_tutorial?.Speed(ClockTime(_storedSeconds)) ?? 1);
            _audio.volume = PlaybackVolume;
            var start = new AudioStart(currentPlayTime + currentLevel.startOffset, PlaybackRate,
                AudioOffsetSeconds, Math.Max(.02, 2 * _bufferSeconds));
            if (start.FilePosition >= MusicClip.length) return;
            _startDsp = _dsp + start.ClockDelay;
            _audio.timeSamples = Mathf.Clamp((int)(start.FilePosition * MusicClip.frequency), 0, MusicClip.samples - 1);
            _audio.PlayScheduled(_dsp + start.MusicDelay);
        }

        public void Pause()
        {
            if (!isPlaying) return;
            // 멈추기 직전에 들어온 입력은 같은 프레임의 LateUpdate에서 판정한다.
            if (!WaitingForTutorial && _buttons.Count > 0) ReadButtons(double.PositiveInfinity);
            _storedSeconds = currentPlayTime;
            isPlaying = false;
            _audio.Stop();
            _foley.Stop();
            if (SoundManager.instance) SoundManager.instance.StopAllSfx();
            ResetAudioCursors(currentPlayTime);
        }

        public void Seek(double time, float prepareTime = 0) => SeekTo(time, prepareTime, null);

        private void SeekTo(double time, float prepareTime, int? priorHits)
        {
            if (!isLoaded || double.IsNaN(time) || double.IsInfinity(time)) return;
            _buttons.Clear();
            _foley.Stop();
            if (SoundManager.instance) SoundManager.instance.StopAllSfx();
            var position = Chart.Clock.BeatAt(time);
            _storedSeconds = time - prepareTime;
            ResetDspOrigin();
            _prepareUntil = prepareTime > 0 ? position : float.NegativeInfinity;
            _reviveUntil = float.NegativeInfinity;
            _nextCount = 4;
            _counterHitBeats.Clear();
            _waitingSounds.Clear();
            _retryPending = false;
            _tutorial = null;
            if (gameViewGUI) gameViewGUI.HideTutorial();
            _pendingCheckpoint = null;
            _checkpointAt = float.NegativeInfinity;
            var previewMiss = isLevelEditor && PreviewFailure;
            _sampledPreview = isLevelEditor && !isPlaying && prepareTime == 0 && (player.autoPlay || previewMiss);
            if (_sampledPreview) Session.PreviewFrame((float)time, previewMiss);
            else Session.Seek(position, isLevelEditor && !previewMiss, previewMiss ? 0 : priorHits);
            currentBoss.hp = Mathf.Max(1, Chart.Hits.Length - Session.HitCount);
            _nextCue = 0;
            var checkpoint = 0f;
            while (_nextCue < Chart.Cues.Length && Chart.Cues[_nextCue].TriggerBeat < position - .00025f)
            {
                var e = Chart.Cues[_nextCue++];
                if (e.Checkpoint) checkpoint = e.TriggerBeat;
            }
            if (isLevelEditor) SetCheckpoint(checkpoint);
            ResetAudioCursors((float)time);
            _stage.Seek(_sampledPreview ? 4 : 0);
            if (isPlaying) StartAudio();
        }

        public void SetCheckpoint(float beat)
        {
            CheckpointBeat = beat;
            if (isLevelEditor) return;
            (_checkpointScore, _checkpointHits) = Session.Before(beat, currentLevelPlayerData);
        }

        public void GotoCheckpoint()
        {
            if (!isLoaded) return;
            var misses = currentLevelPlayerData.missCount;
            var respawns = currentLevelPlayerData.respawnCount + 1;
            currentLevelPlayerData = _checkpointScore?.Clone() ?? new LevelPlayerData();
            currentLevelPlayerData.respawnCount = respawns;
            currentLevelPlayerData.missCount = misses;
            var prepare = Chart.Clock.Duration(CheckpointBeat - 4, CheckpointBeat) + 1;
            SeekTo(BeatToPlayTime(CheckpointBeat), prepare, _checkpointHits);
            Hearts = MaxHearts;
            // 네 박을 세기 전의 여유 시간에 착지한다. 일시정지하면 복귀 동작과 하트도 함께 멈춘다.
            _reviveUntil = (float)_storedSeconds + ReturnSeconds;
        }

        private void DispatchCues()
        {
            while (_nextCue < Chart.Cues.Length && Chart.Cues[_nextCue].TriggerBeat <= currentBeat)
            {
                var e = Chart.Cues[_nextCue++];
                if (!Mix.Enabled(e.Track)) continue;
                if (e.Checkpoint) _pendingCheckpoint = e.TriggerBeat;
                if (_tutorial == null && NeedsTutorial(e))
                    _tutorial = TutorialStep.Create(Chart, e, currentPlayTime);
            }
            if (_pendingCheckpoint is not float point || Session.Holding != null || _retryPending) return;
            var pending = Session.Next();
            if (pending != null && pending.Note.HitBeat < point - .00025f) return;
            _pendingCheckpoint = null;
            SetCheckpoint(point);
            // 탐색과 재시도는 저장 위치만 바꾼다. 긴 방어 중에 지난 지점은 손을 뗀 뒤에 터진다.
            _checkpointAt = currentPlayTime;
            if (gameViewGUI) gameViewGUI.TriggerCheckpointVFX().Forget();
        }

        private string TutorialKey(LevelEvent cue) => $"BeatMonster.Tutorial.{currentLevel.levelUuid}.{cue.id}";

        private bool NeedsTutorial(LevelEvent cue)
        {
            if (cue.kind != CueKind.Tutorial || isLevelEditor || player.autoPlay || _tutorialSeen.Contains(cue.id))
                return false;
            if (IsTesting || !PlayerPrefs.HasKey(TutorialKey(cue))) return true;
            _tutorialSeen.Add(cue.id);
            return false;
        }

        private void RememberTutorial()
        {
            if (!_tutorialSeen.Add(_tutorial.Cue.id) || IsTesting) return;
            PlayerPrefs.SetInt(TutorialKey(_tutorial.Cue), 1);
            if (WaitingForTutorial) PlayerPrefs.Save();
        }

        private void UpdateTutorial()
        {
            if (player.autoPlay)
            {
                EndTutorial();
                return;
            }
            // 소리는 출력 지연만큼 먼저 속도를 바꾼다. 매 프레임 음원을 다시 재생하지 않는다.
            _audio.pitch = PlaybackRate * _tutorial.Speed(MusicClock);
            if (currentPlayTime < _tutorial.Stop) return;
            _tutorial.Frozen = true;
            Pause();
            RememberTutorial();
        }

        private void EndTutorial()
        {
            // 감속 중 이미 맞힌 경우에도 같은 곡 위치에서 원래 속도로 이어 간다.
            if (!player.autoPlay && _tutorial.Target.State is HitState.Hit or HitState.Holding) RememberTutorial();
            if (isPlaying)
            {
                _storedSeconds = currentPlayTime;
                _startDsp = _dsp;
                _audio.pitch = PlaybackRate;
            }
            _tutorial = null;
        }

        private void PlayReadySounds()
        {
            for (var i = _waitingSounds.Count - 1; i >= 0; i--)
            {
                var e = _waitingSounds[i];
                var status = Session.EvaluateCue(e, out var start);
                if (status == CueResult.Pending) continue;
                _waitingSounds.RemoveAt(i);
                if (status != CueResult.Ready || !Mix.Enabled(e.Track)) continue;
                // 이미 판정이 난 뒤의 박은 음악과 같은 시계로 예약한다. 박을 지나서 결과가 나면 바로 들려준다.
                var at = BeatToPlayTime(start);
                PlayCueSound(e, at > currentPlayTime ? SoundTime(at) : 0);
            }
        }

        private void PrepareCueSound(string preset)
        {
            if (string.IsNullOrEmpty(preset) || _stageSounds.ContainsKey(preset)) return;
            var path = StageSounds.Lookup(preset)?.Resource;
            if (path == null) return;
            var clip = Resources.Load<AudioClip>(path);
            if (!clip) Debug.LogWarning("내장 효과음을 찾을 수 없습니다. " + preset);
            _stageSounds.Add(preset, clip);
        }

        internal void AuditionCue(LevelEvent cue)
        {
            if (!isLevelEditor || !isLoaded || isPlaying || !SoundManager.instance ||
                cue == null || cue.kind is not (CueKind.Sound or CueKind.BossCue)) return;
            SoundManager.instance.StopAllSfx();
            PlayCueSound(cue, 0, true);
        }

        private AudioClip CueClip(string preset, bool audition)
        {
            if (preset is "Attack" or "Defend") return ClipFor(preset);
            if (preset != null && _stageSounds.TryGetValue(preset, out var clip)) return clip;
            // 목록에서 잠깐 들어 본 소리는 다음 곡의 캐시에 남기지 않는다.
            if (audition && StageSounds.Lookup(preset)?.Resource is string path) return Resources.Load<AudioClip>(path);
            if (StageSounds.UsesCatalog(preset)) return null;
            return _foley.Effect(preset) ?? prepareSound;
        }

        internal float PreviewLength(StageSounds.Entry entry)
        {
            // 새 음원은 미리 기록한 길이를 쓰고, 보스에 따라 달라지는 소리는 현재 클립에서 읽는다.
            if (entry.ms > 0) return entry.ms * .001f;
            var clip = CueClip(entry.Preset, true);
            return clip ? clip.length : 0;
        }

        private void PlayCueSound(LevelEvent e, double dsp, bool audition = false)
        {
            var clip = e.kind == CueKind.BossCue
                ? _foley.Effect(e.preset == "Attack" ? "CueCut" : "CueGuard")
                : CueClip(e.preset, audition);
            if (clip && SoundManager.instance)
                SoundManager.instance.PlaySfxScheduled(clip, dsp, Mathf.Clamp01(e.value) * HitVolume,
                    e.secondary > 0 ? Mathf.Clamp(e.secondary, .5f, 2f) : 1);
        }

        private void UpdatePrepare()
        {
            if (_prepareUntil > currentBeat)
            {
                if (_nextCount > 0)
                {
                    var at = BeatToPlayTime(_prepareUntil - _nextCount);
                    var wait = Math.Max(0, _startDsp - _dsp) + (at - currentPlayTime) / PlaybackRate - AudioOffsetSeconds;
                    if (wait < .10f)
                    {
                        if (wait >= -.05f && prepareSound && SoundManager.instance)
                            SoundManager.instance.PlaySfxScheduled(prepareSound,
                                Math.Max(_dsp + .002, _dsp + wait), prepareSoundVolume);
                        _nextCount--;
                    }
                }
            }
            if (gameViewGUI)
            {
                var countdown = _prepareUntil > currentBeat ? Mathf.CeilToInt(_prepareUntil - currentBeat) : 0;
                gameViewGUI.SetPrepareCountdown(countdown <= 4 ? countdown : 0);
            }
        }

        private void ResetAudioCursors(float seconds)
        {
            _nextGuide = 0;
            _nextSoundCue = 0;
            _finisherScheduled = seconds > BeatToPlayTime(Chart.FinisherHitBeat) + .0001f;
            _sustains.Clear();
            while (_nextGuide < Chart.Hits.Length && Chart.Hits[_nextGuide].HitSeconds < seconds - .0001f)
            {
                var t = Chart.Hits[_nextGuide++];
                if (t.Note.IsHold && t.EndSeconds >= seconds - .0001f)
                {
                    var elapsed = PlayTimeToBeat(seconds - .0001f) - t.Note.HitBeat;
                    _sustains.Add((t, Mathf.Max(1, Mathf.CeilToInt(elapsed * 2))));
                }
            }
            while (_nextSoundCue < Chart.Cues.Length &&
                   BeatToPlayTime(Chart.Cues[_nextSoundCue].TriggerBeat) < seconds - .0001f)
                _nextSoundCue++;
            // 멈추기 전에 읽은 미래 구간을 다시 가져온다. 시작 박을 지나 판정을 기다리는 소리는 남긴다.
            for (var i = _waitingSounds.Count - 1; i >= 0; i--)
                if (BeatToPlayTime(_waitingSounds[i].TriggerBeat) >= seconds - .0001f) _waitingSounds.RemoveAt(i);
            _clickAfter = seconds - .0001f;
        }

        private void ScheduleGuides()
        {
            var now = currentPlayTime;
            var ahead = now + (Mathf.Max(0, AudioOffsetSeconds) + .16f) * PlaybackRate;
            if (_tutorial != null) ahead = Mathf.Min(ahead, _tutorial.Stop - .0001f);
            if (isLevelEditor && Loop && LoopEnd > LoopStart)
                ahead = Mathf.Min(ahead, BeatToPlayTime(LoopEnd) - .0001f);
            while (_nextSoundCue < Chart.Cues.Length)
            {
                var e = Chart.Cues[_nextSoundCue];
                var at = BeatToPlayTime(e.TriggerBeat);
                if (at > ahead) break;
                if (at > now && e != _tutorial?.Cue && NeedsTutorial(e) && Mix.Enabled(e.Track))
                {
                    ahead = at - .0001f;
                    break;
                }
                _nextSoundCue++;
                if (e.kind is not (CueKind.Sound or CueKind.BossCue) || !Mix.Enabled(e.Track)) continue;
                if (e.condition == CueCondition.Beat) PlayCueSound(e, SoundTime(at));
                else if (e.kind == CueKind.Sound) _waitingSounds.Add(e);
            }
            // 원본 CheckHitSound처럼 타격음은 악보를 따라간다. 판정 결과나 누른 시각으로 다시 틀지 않는다.
            while (_nextGuide < Chart.Hits.Length && Chart.Hits[_nextGuide].HitSeconds <= ahead)
            {
                var t = Chart.Hits[_nextGuide++];
                if (t.Note.IsHold)
                {
                    var clip = _foley.ContactSound(t.Note, out var gain);
                    Schedule(clip, t.HitSeconds, gain * HitVolume);
                    _sustains.Add((t, 1));
                }
                else Schedule(_foley.ForHit(t.Note, ClipFor(t.Note.noteType)), t.HitSeconds, HitVolume);
                if (GuideVolume > 0) Schedule(_guideTick, t.HitSeconds, GuideVolume, t.Note.IsGuard ? .82f : 1.23f);
            }
            ScheduleSustains(ahead);
            if (!_finisherScheduled && Chart.Hits.Length > 0 && Session.CanFinishBoss)
            {
                var finish = BeatToPlayTime(Chart.FinisherHitBeat);
                if (finish <= ahead)
                {
                    _finisherScheduled = true;
                    if (Mix.Enabled(CueTrack.Sound))
                        Schedule(_foley.Effect("Finisher"), finish, Mathf.Min(1, 1.25f * HitVolume));
                }
            }
            if (!isLevelEditor || ClickBpm <= 0) return;
            var period = 60f / ClickBpm;
            var next = GridClick ? BeatToPlayTime(Mathf.Ceil(PlayTimeToBeat(_clickAfter))) :
                ClickOrigin + Mathf.Ceil((_clickAfter - ClickOrigin) / period) * period;
            if (next <= ahead)
            {
                if (next >= now - .04f) Schedule(prepareSound, next, prepareSoundVolume);
                _clickAfter = Mathf.Max(next + .001f, now);
            }
        }

        private void ScheduleSustains(float ahead)
        {
            for (var i = _sustains.Count - 1; i >= 0; i--)
            {
                var (t, pulse) = _sustains[i];
                var n = t.Note;
                while (n.HasHoldAccent(pulse))
                {
                    var beat = n.HitBeat + .5f * pulse;
                    var at = BeatToPlayTime(beat);
                    if (at > ahead) break;
                    if (!t.CutAt(beat))
                        Schedule(_foley.ContactSound(n, out _), at, _foley.AccentGain(n) * HitVolume,
                            pulse % 2 == 0 ? .84f : 1.16f);
                    pulse++;
                }
                if (t.EndSeconds <= ahead)
                {
                    Schedule(_foley.ForHit(n, null), t.EndSeconds, HitVolume);
                    _sustains.RemoveAt(i);
                }
                else _sustains[i] = (t, pulse);
            }
        }

        private double SoundTime(float seconds) =>
            Math.Max(_dsp + .003, _startDsp + (ClockTime(seconds) - ClockTime(_storedSeconds)) / PlaybackRate - AudioOffsetSeconds);

        private void Schedule(AudioClip clip, float seconds, float volume, float pitch = 1)
        {
            if (clip && volume > 0 && SoundManager.instance)
                SoundManager.instance.PlaySfxScheduled(clip, SoundTime(seconds), volume, pitch);
        }

        private AudioClip ClipFor(string action)
        {
            if (!currentBoss.noteMap.TryGetValue(action, out var own)) return null;
            // 원본은 보스 프리팹에 지정한 음색을 쓴다. 새 채보에서 겹치는 머쉬-붐의 방어음만 구분한다.
            if (currentLevel.formatVersion == 1 || currentBoss.bossId != "MushBoom" || action != "Defend" ||
                !currentBoss.noteMap.TryGetValue("Attack", out var attack) || own.hitSound != attack.hitSound)
                return own.hitSound;
            var baseBoss = Bosses.Find(b => b.bossId == "Slime");
            return baseBoss && baseBoss.noteMap.TryGetValue(action, out var template) && template.hitSound
                ? template.hitSound : own.hitSound;
        }

        public bool OverGameMenu(Vector2 position) => gameViewGUI && gameViewGUI.OverMenu(position);

        private float InputSeconds(double eventTime) => Time.captureDeltaTime > 0 ? currentPlayTime :
            BeatClock.InputSeconds(eventTime, _previousWall, _wallReadAt, _previousSeconds, currentPlayTime);

        // 키보드, 마우스, 터치를 한 줄에 둔다. 방어에서 손을 떼는 동작은 guard가 null이다.
        // 프레임 경계에 걸쳐 두 키를 눌러도 판정과 타격음의 기준 시각은 처음 누른 순간이다.
        private const double ChordSeconds = .015;
        private readonly List<(bool? guard, double time, float seconds, int finger)> _buttons = new(8);

        internal void QueueButton(bool? guard, double time = 0, int finger = 0)
        {
            if (!isLoaded || player.autoPlay || IsOver || BlockGameInput || _retryPending ||
                isLevelEditor && (BlockEditorInput || PreviewFailure) || !isPlaying && !WaitingForTutorial) return;
            if (WaitingForOutput && Session.Holding == null) return;
            var seconds = InputSeconds(time);
            if (time <= 0) time = Time.realtimeSinceStartupAsDouble;
            var i = _buttons.Count;
            while (i > 0 && _buttons[i - 1].time > time) --i;
            _buttons.Insert(i, (guard, time, seconds, finger));
        }

        private void ReadButtons(double now)
        {
            while (_buttons.Count > 0)
            {
                if (player.autoPlay || _retryPending || BlockGameInput || isLevelEditor && (BlockEditorInput || PreviewFailure))
                {
                    _buttons.Clear();
                    return;
                }
                var first = _buttons[0];
                if (first.guard == null)
                {
                    _buttons.RemoveAt(0);
                    if (isPlaying) Session.Release(first.seconds, first.finger);
                    continue;
                }
                // 이미 누르고 있는 방어는 목록에 없다. 버티며 이음새를 벨 때는 J만 새로 들어온다.
                var until = first.time + ChordSeconds;
                float? otherSeconds = null;
                var end = 1;
                while (end < _buttons.Count && _buttons[end].time <= until)
                {
                    var next = _buttons[end++];
                    if (next.guard.HasValue && next.guard != first.guard) otherSeconds ??= next.seconds;
                }
                if (!otherSeconds.HasValue && now < until) return;
                if (otherSeconds.HasValue)
                {
                    // 같은 순간에 여러 장치로 눌러도 한 번만 실패한다. 이전 방어의 해제는 보존한다.
                    for (var j = end - 1; j >= 0; j--)
                        if (_buttons[j].guard.HasValue) _buttons.RemoveAt(j);
                    if (!GuidingNextInput) Session.MissChord(first.seconds, otherSeconds.Value);
                    continue;
                }
                _buttons.RemoveAt(0);
                Press(first.guard.Value, first.seconds, first.finger);
            }
        }

        public bool InputDown(bool guard, int finger = 0) => Press(guard, currentPlayTime, finger);

        private bool GuidingNextInput => WaitingForTutorial || _tutorial != null &&
            _tutorial.Visible(currentPlayTime) && Session.Next() == _tutorial.Target;

        private bool Press(bool guard, float seconds, int finger)
        {
            if (!isLoaded || player.autoPlay || IsOver || BlockGameInput || (isLevelEditor && PreviewFailure)) return false;
            if (WaitingForTutorial)
            {
                var target = _tutorial.Target;
                if (target.Note.IsGuard != guard) return false;
                EndTutorial();
                Play();
                // 안내를 닫는 키가 첫 입력이다. 버티기에서도 같은 손가락의 해제가 이어진다.
                return Session.Press(guard, target.HitSeconds, finger);
            }
            if (!isPlaying || _retryPending || (WaitingForOutput && Session.Holding == null)) return false;
            if (GuidingNextInput && _tutorial.Target.Note.IsGuard != guard) return false;
            if (Session.Press(guard, seconds, finger)) return true;
            if (Session.Holding == null && currentBeat < Chart.LastBeat + 1)
            {
                _foley.EmptySwing(guard);
                _stage.EmptySwing(guard);
            }
            return false;
        }

        public void InputUp(int finger = 0)
        {
            if (isPlaying && !player.autoPlay && !_retryPending) Session.Release(currentPlayTime, finger);
        }

        private bool TakesDamage => !player.autoPlay && UsesHearts;

        private void Resolve(Target target)
        {
            if (!player.autoPlay && !PreviewFailure) Practice?.Record(target, Chart.Clock);
            // 긴 방어도 최종 판정이 한 번만 온다. 헛스윙과 유지 중의 반 박 소리는 생명에 영향을 주지 않는다.
            if (target.State == HitState.Missed && TakesDamage && Hearts > 0)
            {
                Hearts--;
                _retryPending = Hearts == 0;
                if (_retryPending) _retryAt = Mathf.Max(currentPlayTime, target.HitSeconds) + KnockbackSeconds;
            }
            currentLevelPlayerData.AddJudgement(target.Judgement);
            if (target.State == HitState.Missed)
            {
                if (!isLevelEditor || (!PreviewFailure && !player.autoPlay)) player.PlayHurtSound(HitVolume);
                return;
            }
            _counterHitBeats.Add(target.CounterBeat);
        }
    }
}
