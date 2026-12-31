using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using _02.Scripts.Manager;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using SFB;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Stage = _02.Scripts.Manager.Level;
using NoteData = _02.Scripts.Manager.Note;

namespace _02.Scripts.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class LevelEditorGUI : MonoBehaviour
    {
        [SerializeField] private LoadingScreenGUI loadingScreenGUI;
        [SerializeField] private AudioClip buttonSoundClip;
        [SerializeField] private float buttonSoundVolume = .5f;
        private UiFeedback _ui;

        private enum Tab { Level, Properties, Stage, Analysis, Settings }
        private static readonly string[] Tabs = { "LevelMenuSelector", "PropsMenuSelector", "StageArtSelector", "AnalysisSelector", "EditorMenuSelector" };
        private static readonly float[] Snaps = { 1, .5f, 1f / 3, .25f, 1f / 6, .125f, 1f / 12, .0625f };
        private static readonly float[] Speeds = { .5f, .75f, 1, 1.25f, 1.5f };
        private LevelManager _game;
        private VisualElement _panel, _root, _view, _fields, _timeline, _modal;
        private ScrollView _inspector, _modalBody;
        private Label _toast, _clockLabel, _beatLabel, _status, _caption, _viewHint;
        private Button _play;
        private float _toastUntil;
        private ChartDocument _doc;
        private Tab _tab;
        private List<ChartIssue> _issues = new();
        private List<ChartIssue> _reviewRows = new();
        private bool _busy, _modalShown, _changed, _rebuild, _viewDirty, _restartInspector;
        private int _speedIndex = 2;
        private int _previewRatio;
        private float _lastPaint = float.NegativeInfinity;
        private int _countIn = 4;
        private bool _safeArea;
        private bool _follow = true;
        private bool _isPlaying;
        private float _shownTempo;
        private bool _previewOriginal;
        private bool _returning;
        private Stage Data => _doc.Data;
        private float Cursor => _game.currentBeat;
        private float InsertAt => _doc.SnapOn ? _doc.Quantize(Cursor) : Cursor;
        private bool ReadOnly => Sampling || _busy || _draft != null || _doc == null;
        public bool BlocksShortcuts => Sampling || _movingArt || _busy || _doc == null || _modalShown || TextFocused;
        private bool TextFocused
        {
            get
            {
                if (_root?.focusController?.focusedElement is not VisualElement focus) return false;
                return focus is TextField || focus.GetFirstAncestorOfType<TextField>() != null;
            }
        }

        private void OnEnable()
        {
            _game = LevelManager.instance;
            _panel = GetComponent<UIDocument>().rootVisualElement;
            _root = _panel.Q("Root");
            _ui = new UiFeedback(_root, buttonSoundClip, buttonSoundVolume, true);
            _view = _root.Q("GameView");
            _timeline = _root.Q("Timeline");
            _inspector = _root.Q<ScrollView>("Inspector");
            _fields = _root.Q("Fields");
            _modal = _root.Q("SelectWindow");
            _modalBody = _root.Q<ScrollView>("ModalBody");
            _toast = Label("ToastLabel");
            _status = Label("Status");
            _caption = Label("ViewCaption");
            _viewHint = Label("ViewHint");
            _clockLabel = Label("TimeDisplay");
            _beatLabel = Label("BeatDisplay");
            _play = Btn("PlayAndPauseButton");
            _isPlaying = false;
            _panel.RegisterCallback<GeometryChangedEvent>(OnLayout);
            _view.RegisterCallback<GeometryChangedEvent>(OnPreviewSize);
            BindMenu();
            _modal.RegisterCallback<PointerDownEvent>(CloseFileMenu);
            BindTimeline();
            BindSymbols();
            BindSample();
            BindStageView();
            _game.onLoaded += OnLoad;
            _game.onMessage += Toast;
            _root.Q("DraftActions").style.display = DisplayStyle.None;
            if (loadingScreenGUI) loadingScreenGUI.Revealing += RevealStudio;
            else RevealStudio();
            Layout();
            if (_game.isLoaded) OnLoad();
        }

        private void RevealStudio()
        {
            _ui.Reveal(_root.Q("HeaderMenu"), y: -5, delay: .085f);
            _ui.Reveal(_root.Q("SideMenu"), 7, 0, .125f);
            _ui.Reveal(_root.Q("EditorMain"), y: 6, delay: .11f);
            _ui.Reveal(_root.Q("StatusBar"), y: 4, delay: .13f);
        }

        private void OnDisable()
        {
            CloseSongPicker();
            HideToolHint();
            EndSample();
            CancelAnalysis();
            DisposePaint();
            if (loadingScreenGUI) loadingScreenGUI.Revealing -= RevealStudio;
            _ui?.Dispose();
            if (_game)
            {
                _game.onLoaded -= OnLoad;
                _game.onMessage -= Toast;
                _game.BlockEditorInput = true;
            }
            _modal?.UnregisterCallback<PointerDownEvent>(CloseFileMenu);
            _panel?.UnregisterCallback<GeometryChangedEvent>(OnLayout);
            _view?.UnregisterCallback<GeometryChangedEvent>(OnPreviewSize);
            UnbindStageView();
            UnbindTimeline();
        }

        private bool _layoutPending;
        private void OnLayout(GeometryChangedEvent e) => _layoutPending = true;

        private void Layout()
        {
            var size = _panel.contentRect.size;
            if (size.x < 10 || size.y < 10) return;
            var stacked = size.x < size.y;
            var compact = size.x < 1200 || size.y < 715;
            _root.EnableInClassList("compact", compact);
            _root.EnableInClassList("stacked", stacked);
            var minWidth = compact ? 1040f : 1210f;
            var minHeight = compact ? 600f : 740f;
            var scale = Mathf.Min(size.x / minWidth, size.y / minHeight, Mathf.Max(1, size.x / 1810f));
            _root.style.width = size.x / scale;
            _root.style.height = size.y / scale;
            _root.style.scale = new Scale(new Vector3(scale, scale, 1));
            var side = _root.Q("SideMenu");
            side.style.width = stacked ? Length.Percent(100) : new Length(Mathf.Clamp(size.x / scale * .281f, 350, 435));
            _viewDirty = true;
        }

        private void OnPreviewSize(GeometryChangedEvent e) => _viewDirty = true;

        private void AdjustCamera()
        {
            if (RhythmOnly)
            {
                _game.playingViewportStart = _game.playingViewportEnd = Vector2.zero;
                _viewDirty = false;
                return;
            }
            var bounds = _view.worldBound;
            var panel = _panel.worldBound;
            if (panel.width < 1 || panel.height < 1 || bounds.width < 1) return;
            if (_previewRatio != 0)
            {
                var ratio = _previewRatio == 1 ? 16f/9 : _previewRatio == 2 ? 21f/9 : 4f/3;
                var center = bounds.center;
                bounds.width = Mathf.Min(bounds.width, bounds.height * ratio);
                bounds.height = bounds.width / ratio;
                bounds.center = center;
            }
            _game.playingViewportStart = new Vector2(bounds.xMin / panel.width, 1 - bounds.yMax / panel.height);
            _game.playingViewportEnd = new Vector2(bounds.xMax / panel.width, 1 - bounds.yMin / panel.height);
            _viewDirty = false;
        }

        private Label Label(string name) => _root.Q<Label>(name);
        private Button Btn(string name) => _root.Q<Button>(name);

        private void Wire(string name, Action action, string tip = null)
        {
            var button = Btn(name);
            button.clicked += () =>
            {
                HideToolHint();
                if (_busy) return;
                Run(action);
            };
            if (tip == null) return;
            button.tooltip = tip;
            button.RegisterCallback<PointerEnterEvent>(_ => { _status.text = button.tooltip; ToolHint(button); });
            button.RegisterCallback<PointerLeaveEvent>(_ => { HideToolHint(); Status(); });
        }

        private void BindMenu()
        {
            for (var i = 0; i < Tabs.Length; i++)
            {
                var tab = (Tab)i;
                Wire(Tabs[i], () =>
                {
                    if (tab == Tab.Stage && _tab != Tab.Stage) _doc?.Selection.Clear();
                    SelectTab(tab);
                }, tab switch
                {
                    Tab.Level => "보스와 음악, 맵의 기본 규칙",
                    Tab.Properties => "빈 박에서 노트를 추가하거나 선택한 항목을 고칩니다.",
                    Tab.Stage => "배경과 바닥, 그림의 움직임과 화면 효과",
                    Tab.Analysis => "박자 찾기, 자동 채보 만들기와 MIDI 불러오기",
                    _ => "화면과 소리, 키 설정과 단축키"
                });
            }
            Wire("PlayAndPauseButton", TogglePlay, "재생   Space");
            Wire("PlayInGameButton", Test, "현재 박부터 전투를 시작합니다. 테스트를 마치면 이 박으로 돌아옵니다.   F5");
            Wire("StopButton", Stop, "정지하고 시작점으로 돌아가기");
            Wire("AutoPlayButton", ToggleAuto, "자동 연주 켜기 또는 끄기   O");
            Wire("ClickButton", ToggleClick, "박자음 켜기 또는 끄기");
            Wire("LoopButton", ToggleLoop, "선택 구간 반복   L");
            Wire("SpeedButton", () =>
            {
                _speedIndex = (_speedIndex + 1) % Speeds.Length;
                _game.SetRate(Speeds[_speedIndex]);
                RefreshMenu();
            });
            Wire("RhythmView", ToggleRhythm, "파형과 입력만 크게 보거나 전투 화면으로 돌아갑니다.");
            Wire("Expand", ToggleTrackLayout, "연출을 종류별로 펼쳐 보기");
            Wire("Files", FileCommands, "새 맵, 다른 이름으로 저장, 그림과 음악 내보내기");
            Wire("ExamplesButton", Examples, "내장 스테이지와 음악 불러오기");
            Wire("OpenButton", Open, "맵 열기   Ctrl + O");
            Wire("SaveCopyButton", () => Save(true), "다른 이름으로 저장   Ctrl + Shift + S");
            Wire("SaveButton", () => Save(false), "저장   Ctrl + S");
            Wire("ExitButton", () => ConfirmReplace(() => loadingScreenGUI.ShowLoadingPanel(() =>
                SceneManager.LoadSceneAsync("TitleScene"))), "편집기를 닫고 처음 화면으로 돌아가기");
            Wire("Undo", () => History(-1), "Ctrl + Z   되돌리기");
            Wire("Redo", () => History(1), "Ctrl + Y   다시 실행");
            Wire("MoveLeftButton", () => Nudge(-1), "선택을 왼쪽으로 한 칸 이동");
            Wire("MoveRightButton", () => Nudge(1), "선택을 오른쪽으로 한 칸 이동");
            Wire("SnapEnableButton", ToggleSnap, "가까운 눈금에 맞춰 놓기   N");
            Wire("SnapSize", () =>
            {
                _doc.Snap = Snaps[(Array.IndexOf(Snaps, _doc.Snap) + 1) % Snaps.Length];
                RefreshMenu();
            }, "한 박을 나눌 간격을 고릅니다. 셋잇단음표도 쓸 수 있습니다.");
            Wire("ZoomOutButton", () => Zoom(.8f), "시간축 축소");
            Wire("ZoomInButton", () => Zoom(1.25f), "시간축 확대");
            Wire("AddNoteButton", () => AddNote(false), "위 방향키   베기 추가");
            Wire("AddGuard", () => AddNote(true), "G   방어 추가");
            Wire("AddHold", () => AddNote(true, 2), "H   긴 방어 추가");
            Wire("AddEventButton", ShowCues, "아래 방향키   연출과 진행 이벤트 추가");
            Wire("AddSoundButton", AddSound, "S   현재 박에 효과음 추가");
            Wire("StageKey", () =>
            {
                if (_artTab == ArtTab.Screen) AddFilterKey(_filter);
                else AddMotionKey(_motion);
            }, "현재 박에 선택한 속성의 변화를 넣습니다.");
            Wire("CompareLayers", () =>
            {
                _game.Mix.BypassLayers = !_game.Mix.BypassLayers;
                RefreshMenu();
            }, "미리보기에서만 레이어를 숨깁니다.");
            Wire("CompareFilters", () =>
            {
                _game.Mix.BypassFilters = !_game.Mix.BypassFilters;
                RefreshMenu();
            }, "미리보기에서만 화면 효과를 끕니다.");
            Wire("CopyButton", Copy, "Ctrl + C   선택한 입력과 연출 복사");
            Wire("DuplicateNoteButton", Duplicate, "Ctrl + Shift + D   원본 뒤에 복제");
            Wire("PasteButton", Paste, "Ctrl + V   현재 박에 붙여넣기");
            Wire("DeleteButton", Delete, "Delete   선택한 항목 삭제");
            Wire("QuantizeBtn", Quantize, "시작과 끝을 가까운 눈금에 맞추기   Q");
            Wire("Join", () => Command(() => _doc.Join(Cursor)), "두 방어를 버티기로 잇기");
            Wire("ModalClose", CancelWindow);
            Wire("Warnings", Review, "입력 충돌, 겹친 탄과 도착 시각을 점검합니다.");
            Wire("Practice", ShowPractice, "직접 연주한 입력의 오차와 놓친 박을 확인합니다.");
            Wire("Listen", ListenDraft);
            Wire("ApplyDraft", AcceptDraft);
            Wire("CancelDraft", RejectDraft);
        }

        private void OnLoad()
        {
            if (_songs != null) HideWindow();
            CancelAnalysis();
            CancelStageDrag();
            _layerId = null;
            _layerSearch = "";
            _game.Mix.BypassLayers = _game.Mix.BypassFilters = false;
            _artTab = ArtTab.Layers;
            _draft = null;
            _game.Pause();
            _game.player.autoPlay = true;
            _game.PreviewFailure = false;
            var saved = SceneTransitionData.editorDocument;
            SceneTransitionData.editorDocument = null;
            _returning = saved != null && SceneTransitionData.editorReturnLevel != null;
            _doc = _returning ? saved : new ChartDocument(_game.currentLevel);
            SetRhythmLayout();
            _game.Practice = _doc.Practice;
            if (_returning) _game.Preview(Data, SceneTransitionData.editorReturnBeat);
            else _game.SeekBeat(0);
            _game.ClickBpm = 0;
            _game.GridClick = false;
            _game.GuideVolume = 0;
            _game.SetRate(1);
            _speedIndex = 2;
            _analysis = null;
            _analysisPage = AnalysisPage.Tempo;
            ScoreForSong();
            _candidateTempo = Data.defaultBpm;
            _candidateOrigin = Data.startOffset;
            _game.Loop = _doc.Loop;
            ApplyRange();
            if (_returning && _doc.StagePage >= 0)
            {
                _artTab = (ArtTab)_doc.StagePage;
                _layerId = _doc.EditingLayer;
                SelectTab(Tab.Stage);
            }
            else SelectTab(Tab.Properties);
            Changed();
            if (_game.MusicClip) BeginAnalysis();
        }

        private void Update()
        {
            if (_layoutPending)
            {
                _layoutPending = false;
                Layout();
            }
            if (_viewDirty) AdjustCamera();
            if (_doc == null || !_game || !_game.isLoaded) return;
            if (Sampling)
            {
                UpdateSample();
                return;
            }
            if (_shownPractice != _doc.Practice.Count) RefreshPractice();
            _paint?.Flush();
            RefreshStageHandle();
            _game.BlockEditorInput = _movingArt || _modalShown || _busy || TextFocused;
            // 분석 완료 등으로 속성 목록이 바뀌어도 입력 중인 숫자는 확정할 때까지 보존한다.
            if (_rebuild && !RhythmOnly && (!TextFocused || _modalShown))
            {
                _rebuild = false;
                BuildInspector();
            }
            if (_changed)
            {
                _changed = false;
                RefreshMenu();
                ValidateLevel();
            }
            if (_toastUntil > 0 && Time.unscaledTime > _toastUntil)
            {
                _ui.Hide(_toast);
                _toastUntil = 0;
            }
            if (_isPlaying != _game.isPlaying)
            {
                _isPlaying = _game.isPlaying;
                _ui.Pulse(_clockLabel, .034f);
                TransportSymbols();
            }
            var beat = Cursor;
            var tempo = 60f / _game.Chart.Clock.PeriodAt(beat);
            if (_shownTempo != tempo)
            {
                _shownTempo = tempo;
                _caption.text = $"{_game.BossName}   ({tempo:0.##} BPM)";
            }
            if (_lastPaint != beat)
            {
                _lastPaint = beat;
                var sec = Mathf.Abs(_game.currentPlayTime);
                _clockLabel.text = $"{(_game.currentPlayTime < 0 ? "-" : "")}{(int)sec / 60:00}:{sec % 60:00.00}";
                if (_atLabel?.panel != null) _atLabel.text = PlacementTitle();
                _beatLabel.text = $"{beat:0.00}박   ({1 + Mathf.FloorToInt(beat / Data.beatsPerMeasure)}마디)";
                if (_follow && _game.isPlaying && (X(beat) > _timeline.contentRect.width - 50 || X(beat) < Gutter))
                {
                    _doc.LeftBeat = beat - WidthInBeats * .19f;
                    InvalidateTimeline();
                }
            }
            UpdateTimeline();
            if (_accentUntil > 0)
            {
                _timeline.MarkDirtyRepaint();
                if (_accentUntil <= Time.unscaledTime) _accentUntil = 0;
            }
        }

        private void RefreshMenu()
        {
            if (_doc == null) return;
            Label("FileName").text = Data.levelName + (_doc.Dirty ? "   (저장 안 함)" : "");
            Label("FileName").tooltip = Data.loadedPath ?? "";
            _shownTempo = 0;
            _viewHint.text = _draft != null ? (_previewOriginal ? "원본 비교" : "생성 초안") :
                _game.PreviewFailure ? "실패 연출" : _game.player.autoPlay ? "자동 연주" : "F  방어     J  베기";
            RefreshPractice();
            Btn("SpeedButton").text = $"{_game.PlaybackRate:0.##}x";
            RefreshTrackSymbol();
            Btn("LoopButton").EnableInClassList("chosen", _doc.Loop);
            Btn("SnapEnableButton").EnableInClassList("chosen", _doc.SnapOn);
            Btn("SnapSize").text = $"1/{Mathf.RoundToInt(1 / _doc.Snap)}";
            Btn("AutoPlayButton").EnableInClassList("chosen", _game.player.autoPlay);
            Btn("ClickButton").EnableInClassList("chosen", _game.ClickBpm > 0);
            Btn("Undo").SetEnabled(!ReadOnly && _doc.CanUndo);
            Btn("Redo").SetEnabled(!ReadOnly && _doc.CanRedo);
            _root.Q("FooterMenu").SetEnabled(!ReadOnly);
            Btn("AddSoundButton").SetEnabled(!ReadOnly && !_doc.IsLocked(CueTrack.Sound));
            Btn("RhythmView").SetEnabled(!ReadOnly);
            Btn("SaveButton").SetEnabled(!ReadOnly);
            Btn("SaveCopyButton").SetEnabled(!ReadOnly);
            RefreshTools();
            Btn("PlayInGameButton").SetEnabled(!ReadOnly);
            var actions = _root.Q("DraftActions");
            if (_draft != null && actions.style.display == DisplayStyle.None) _ui.Reveal(actions, y: 6);
            actions.style.display = _draft != null ? DisplayStyle.Flex : DisplayStyle.None;
            _root.Q("SafeArea").style.display = _safeArea ? DisplayStyle.Flex : DisplayStyle.None;
            if (_draft != null)
            {
                Label("DraftSummary").text = $"새 노트 {_draft.Inputs}개   버티기 {_draft.Holds}개   묶음 공격 {_draft.Casts}회   교체 {_draft.Removed.Count}개   유지 {_draft.Protected}개";
                Btn("Listen").text = _previewOriginal ? "초안 듣기" : "원본 듣기";
            }
            Status();
            InvalidateTimeline();
        }

        private void RefreshTools()
        {
            var stage = StageTracks;
            _root.Q("ChartTools").style.display = stage ? DisplayStyle.None : DisplayStyle.Flex;
            _root.Q("StageTools").style.display = stage ? DisplayStyle.Flex : DisplayStyle.None;
            if (stage)
            {
                var screen = _artTab == ArtTab.Screen;
                ToolCaption("StageKey", screen ? "화면 효과 추가" : "움직임 추가");
                Btn("StageKey").SetEnabled(screen ? !_doc.IsLocked(CueTrack.Effects) : !Locked(ActiveLayer));
                ToolCaption("CompareLayers", _game.Mix.BypassLayers ? "레이어 보이기" : "레이어 숨기기");
                ToolCaption("CompareFilters", _game.Mix.BypassFilters ? "효과 켜기" : "효과 끄기");
                Btn("CompareLayers").EnableInClassList("chosen", _game.Mix.BypassLayers);
                Btn("CompareFilters").EnableInClassList("chosen", _game.Mix.BypassFilters);
                Btn("CompareLayers").SetEnabled(Data.layers.Exists(l => !l.IsClip) || _game.Mix.BypassLayers);
                Btn("CompareFilters").SetEnabled(_game.Mix.BypassFilters || Data.events.Exists(e => e.kind == CueKind.PostProcess));
            }
            var selected = _doc.Selection.Count > 0;
            var twoGuards = !stage && _doc.Selection.Count == 2 &&
                Data.pattern.Count(n => _doc.Selection.Contains(n.id) && n.IsGuard && !n.IsHold && _doc.CanChange(n)) == 2;
            Btn("Join").style.display = twoGuards ? DisplayStyle.Flex : DisplayStyle.None;
            Btn("QuantizeBtn").SetEnabled(selected);
            Btn("CopyButton").SetEnabled(selected);
            Btn("DuplicateNoteButton").SetEnabled(selected);
            Btn("DeleteButton").SetEnabled(selected);
            Btn("MoveLeftButton").SetEnabled(selected);
            Btn("MoveRightButton").SetEnabled(selected);
            Btn("PasteButton").SetEnabled(_doc.Clipboard is { Count: > 0 });
        }

        private void Status()
        {
            if (_doc == null) return;
            if (RhythmOnly)
            {
                _status.text = _doc.Selection.Count == 0
                    ? "노트를 넣을 줄을 두 번 누르세요. 파형을 끌면 반복할 구간을 고릅니다."
                    : "Shift로 묶음 선택   끌어서 박 이동   버티기는 오른쪽 끝을 끌어 조절";
                return;
            }
            if (StageTracks)
            {
                _status.text = _artTab == ArtTab.Screen ? "원하는 박의 효과 트랙을 두 번 눌러 추가하세요." :
                    "그림을 끌어 이동하세요. 위쪽 원은 회전, 모서리 네모는 크기 조절입니다. 트랙을 두 번 누르면 움직임이 들어갑니다.";
                return;
            }
            _status.text = _doc.Selection.Count > 0
                ? $"{_doc.Selection.Count}개 선택     Ctrl로 더 선택     Shift로 묶음 선택     겹치면 오른쪽 클릭"
                : "빈 박을 눌러 위치를 정하세요. 두 번 누르면 베기, Shift와 함께 두 번 누르면 방어가 들어갑니다.";
        }

        private void Changed()
        {
            _changed = _rebuild = true;
            _lastPaint = float.NegativeInfinity;
        }

        private void ValidateLevel()
        {
            _issues = ChartReview.Inspect(_game.Chart, _game.MusicClip ? _game.MusicClip.length : 0);
            _reviewRows = ChartReview.Summarize(_issues);
            var errors = _reviewRows.Count(e => e.Blocking);
            var warnings = _reviewRows.Count(e => !e.Blocking && !e.FastHalfBeat);
            var quick = _issues.Count(e => e.FastHalfBeat);
            Label("Counts").text = $"노트 {_game.Chart.Hits.Length}개(버티기 {_game.Chart.Hits.Count(t => t.Note.IsHold)}개)   연출 {_game.Chart.Cues.Length}개";
            ToolCaption("Warnings", errors + warnings > 0 ? $"오류 {errors}   주의 {warnings}" :
                quick > 0 ? $"반 박 연타 {quick}곳" : "채보 점검");
            Btn("Warnings").EnableInClassList("attack", errors > 0);
            Btn("ApplyDraft").SetEnabled(errors == 0);
        }

        private bool CheckBeforeUse()
        {
            if (ReadOnly) return false;
            ValidateLevel();
            if (!_issues.Any(e => e.Blocking)) return true;
            _ui.Sound(UiSound.Warn);
            Review();
            return false;
        }

        private void Run(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                Warn(ex.Message);
                _rebuild = true;
            }
        }

        private void Warn(string message)
        {
            if (!this || !isActiveAndEnabled) return;
            _ui.Sound(UiSound.Warn);
            Toast(message);
        }

        private void Toast(string message)
        {
            if (this == null) return;
            _toast.text = message;
            _toast.style.display = DisplayStyle.Flex;
            _ui.Reveal(_toast, y: 7);
            _toastUntil = Time.unscaledTime + 3;
        }

        private void SelectTab(Tab tab)
        {
            if (_tab != tab) _ui.Reveal(_fields, (int)tab < (int)_tab ? -6 : 6, 0);
            if (tab != _tab)
            {
                if (tab != Tab.Stage && _game) _game.Mix.BypassLayers = _game.Mix.BypassFilters = false;
                CancelStageDrag();
                InvalidateTimeline();
                _changed = true;
            }
            _tab = tab;
            for (var i = 0; i < Tabs.Length; i++) Btn(Tabs[i]).EnableInClassList("chosen", i == (int)tab);
            _restartInspector = _rebuild = true;
        }

        private void Command(Action command)
        {
            if (ReadOnly) return;
            Run(() =>
            {
                _game.Pause();
                command();
                _game.Preview(Data, _doc.Cursor);
                AccentTimeline();
                Changed();
            });
        }

        private void Edit(string label, Action<Stage, HashSet<string>> edit, float? after = null) =>
            Command(() => _doc.Apply(label, Cursor, edit, after));

        public void History(int direction)
        {
            if (ReadOnly || (direction < 0 ? !_doc.CanUndo : !_doc.CanRedo)) return;
            var next = _doc.Peek(direction);
            if (next == null) return;
            if (LevelFiles.AudioPath(next) != LevelFiles.AudioPath(Data))
            {
                SwitchMusic(next, direction).Forget();
                return;
            }
            Command(() => _doc.Navigate(direction, Cursor));
        }

        public void AddNote(bool guard, float duration = 0) => InsertNote(guard, duration, null);

        private void InsertNote(bool guard, float duration, string artId)
        {
            if (ReadOnly || _doc.LockNotes) return;
            var note = new NoteData { HitBeat = InsertAt, noteType = guard ? "Defend" : "Attack",
                durationBeats = duration, artId = artId, spell = duration > 0 ? BossSpell.None : SpellPreset.Basic(Data.bossId) };
            _game.Chart.Clock.SetFlightTime(note, duration > 0 ? .99f : guard ? .8f : .73f, .21f);
            Edit(duration > 0 ? "긴 방어" : guard ? "방어" : "베기", (data, ids) =>
            {
                data.pattern.Add(note);
                ids.Clear();
                ids.Add(note.id);
            });
            SelectTab(Tab.Properties);
        }

        public void Delete()
        {
            if (_doc.Selection.Count > 0) Command(() => _doc.Delete(Cursor));
        }

        public void Copy()
        {
            Run(() =>
            {
                _doc.Clipboard = _doc.Capture("복사");
                RefreshTools();
                Toast($"{_doc.Clipboard.Count}개 복사");
            });
        }

        public void Paste() => Command(() => _doc.Paste(InsertAt, _doc.Clipboard));
        private void Duplicate()
        {
            Command(() =>
            {
                var ids = _doc.CopyIds();
                var copy = PatternBundle.Capture(Data, ids, "복제", RhythmOnly);
                var end = Data.pattern.Where(n => ids.Contains(n.id)).Select(n => n.EndBeat)
                    .Concat(Data.events.Where(e => ids.Contains(e.id)).Select(e => e.EndBeat)).Max();
                _doc.Paste(end + _doc.Snap, copy);
            });
        }

        private void Nudge(int direction) => Command(() => _doc.Move(Cursor, direction * _doc.Snap));
        public void Quantize() => Command(() => _doc.Move(Cursor, 0, true));
        public void ToggleSnap() { _doc.SnapOn = !_doc.SnapOn; RefreshMenu(); }

        public void TogglePlay()
        {
            if (_game.isPlaying) _game.Pause();
            else
            {
                _timeline.Focus();
                if (_doc.Loop && (Cursor < _doc.RangeStart - _countIn || Cursor >= _doc.RangeEnd))
                    _game.SeekBeat(_doc.RangeStart - _countIn);
                _game.Play();
            }
        }

        private void Stop()
        {
            _game.Pause();
            Jump(_doc.Loop ? _doc.RangeStart : 0);
        }

        public void ToggleAuto()
        {
            _game.player.autoPlay = !_game.player.autoPlay;
            if (!_game.player.autoPlay) RewindHold();
            RefreshMenu();
        }

        private void RewindHold()
        {
            var hold = _game.Session.Holding;
            if (hold != null) _game.SeekBeat(hold.Note.HitBeat - 1);
        }

        public void ToggleLoop()
        {
            _doc.Loop = !_doc.Loop;
            ApplyRange();
        }

        private void ToggleClick()
        {
            _game.ClickBpm = _game.ClickBpm > 0 ? 0 : Data.defaultBpm;
            _game.GridClick = true;
            _game.ClickOrigin = 0;
            RefreshMenu();
        }

        private void ApplyRange()
        {
            _game.Loop = _doc.Loop;
            _game.LoopStart = _doc.RangeStart;
            _game.LoopEnd = _doc.RangeEnd;
            RefreshMenu();
            _rebuild = true;
        }

        private void Jump(float beat, bool center = true)
        {
            _game.SeekBeat(beat);
            if (center) _doc.LeftBeat = beat - WidthInBeats * .22f;
            InvalidateTimeline();
        }

        private void Test()
        {
            if (!CheckBeforeUse()) return;
            _game.Pause();
            SceneTransitionData.editorReturnLevel = Data.Copy();
            SceneTransitionData.editorReturnBeat = Cursor;
            SceneTransitionData.editorLeftBeat = _doc.LeftBeat;
            _doc.StagePage = StageTracks ? (int)_artTab : -1;
            _doc.EditingLayer = _layerId;
            SceneTransitionData.editorDocument = _doc;
            var hold = _game.Session.Holding;
            SceneTransitionData.previewStartBeat = Mathf.Max(0, hold != null ? hold.Note.HitBeat - 1 : Cursor);
            SceneTransitionData.testingLevel = true;
            SceneTransitionData.levelData = Data.Copy();
            loadingScreenGUI.ShowLoadingPanel(() => SceneManager.LoadSceneAsync("GameScene"));
        }
    }
}
