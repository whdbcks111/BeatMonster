using System;
using System.Collections.Generic;
using _02.Scripts.Manager;
using _02.Scripts.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    // 한 UIDocument의 입력을 위에서 받아 동적으로 만든 목록과 속성에도 같은 반응을 준다.
    // 클릭을 다시 보내거나 포인터를 캡처하지 않는다. 입력 처리와 판정은 원래 소유자가 맡는다.
    internal sealed class UiFeedback : IDisposable
    {
        private readonly VisualElement _root;
        private readonly AudioClip _fallback;
        private readonly float _level;
        private readonly bool _studio;
        private VisualElement _pressed, _hover;
        private int _pointer;
        private double _keyboardUntil;
        private readonly IVisualElementScheduledItem _timer;
        private readonly List<Motion> _motions = new(12);

        private enum Kind { Tap, Enter, Pulse, Exit }

        private struct Motion
        {
            public VisualElement Target;
            public Kind Kind;
            public double Start;
            public float Duration, X, Y, Amount;
            public StyleScale Scale;
            public StyleTranslate Position;
            public StyleFloat Opacity;
            public Action Hidden;
        }

        public UiFeedback(VisualElement root, AudioClip fallback = null, float gain = 1, bool studio = false)
        {
            _root = root;
            _studio = studio;
            _fallback = fallback;
            _level = gain;
            _timer = root.schedule.Execute(Advance).Every(12);
            _timer.Pause();
            RefreshMotion();
            root.RegisterCallback<PointerOverEvent>(Over, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerDownEvent>(Down, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(Up, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCancelEvent>(Cancel, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationMoveEvent>(Navigate, TrickleDown.TrickleDown);
            root.RegisterCallback<FocusInEvent>(Focus, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(Submit, TrickleDown.TrickleDown);
            root.RegisterCallback<ChangeEvent<bool>>(ToggleChanged, TrickleDown.TrickleDown);
            // 효과음 음량을 0에서 올린 첫 칸도 들리도록 슬라이더의 믹서 적용 뒤에 듣는다.
            root.RegisterCallback<ChangeEvent<int>>(SliderChanged);
            root.RegisterCallback<ChangeEvent<float>>(FloatChanged, TrickleDown.TrickleDown);
            root.RegisterCallback<ChangeEvent<string>>(TextChanged, TrickleDown.TrickleDown);
            root.RegisterCallback<WheelEvent>(Wheel, TrickleDown.TrickleDown);
        }

        public void Dispose()
        {
            ReleasePressed();
            Finish();
            _root.UnregisterCallback<GeometryChangedEvent>(Resize);
            _root.UnregisterCallback<PointerOverEvent>(Over, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerDownEvent>(Down, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerUpEvent>(Up, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerCancelEvent>(Cancel, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationMoveEvent>(Navigate, TrickleDown.TrickleDown);
            _root.UnregisterCallback<FocusInEvent>(Focus, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationSubmitEvent>(Submit, TrickleDown.TrickleDown);
            _root.UnregisterCallback<ChangeEvent<bool>>(ToggleChanged, TrickleDown.TrickleDown);
            _root.UnregisterCallback<ChangeEvent<int>>(SliderChanged);
            _root.UnregisterCallback<ChangeEvent<float>>(FloatChanged, TrickleDown.TrickleDown);
            _root.UnregisterCallback<ChangeEvent<string>>(TextChanged, TrickleDown.TrickleDown);
            _root.UnregisterCallback<WheelEvent>(Wheel, TrickleDown.TrickleDown);
        }

        // 게임 패널은 짧은 변을 기준으로 확대한다. 남는 공간에 맞춰 메뉴 배치만 바꾼다.
        public void FitScreen()
        {
            _root.RegisterCallback<GeometryChangedEvent>(Resize);
            Arrange(_root.contentRect);
        }

        private void Resize(GeometryChangedEvent e) => Arrange(e.newRect);

        private void Arrange(Rect rect)
        {
            if (!(rect.width > 0 && rect.height > 0)) return;
            var aspect = rect.width / rect.height;
            _root.EnableInClassList("tall", aspect < 1.36f);
            _root.EnableInClassList("portrait", aspect < 1f);
            _root.EnableInClassList("wide", aspect > 2f);
        }

        public bool QuietHover { get; set; }
        public bool Reduced => GameSettings.settings.reduceMotion ||
            (_studio && LevelManager.instance && LevelManager.instance.Mix.ReduceMotion);

        public void RefreshMotion()
        {
            _root.EnableInClassList("still", Reduced);
            if (Reduced) Finish();
        }

        public void Sound(UiSound cue)
        {
            if (!SoundManager.instance || (cue == UiSound.Hover && QuietHover)) return;
            var playing = _studio && LevelManager.instance && LevelManager.instance.isPlaying;
            SoundManager.instance.PlayUi(cue, _level * (playing ? .42f : 1f), _fallback);
        }

        private static VisualElement Control(IEventHandler target)
        {
            for (var e = target as VisualElement; e != null; e = e.parent)
            {
                if (!e.enabledInHierarchy) return null;
                if (e is Button or Toggle or TextField or DropdownField or SliderInt or Slider ||
                    e.name is "GoToTitleBtn" or "ExitBtn" or "PrevStageBtn" or "NextStageBtn") return e;
            }
            return null;
        }

        private void Over(PointerOverEvent e)
        {
            if (e.pointerType != UnityEngine.UIElements.PointerType.mouse || e.pressedButtons != 0) return;
            var item = Control(e.target);
            if (_hover == item) return;
            _hover = item;
            if (item != null && !item.ClassListContains("audition")) Sound(UiSound.Hover);
        }

        private void Navigate(NavigationMoveEvent e) => _keyboardUntil = Time.unscaledTimeAsDouble + .14;

        private void Focus(FocusInEvent e)
        {
            if (_keyboardUntil > Time.unscaledTimeAsDouble && Control(e.target) != null) Sound(UiSound.Hover);
        }

        private void Down(PointerDownEvent e)
        {
            if (e.button != 0 || !e.isPrimary) return;
            ReleasePressed();
            _pointer = e.pointerId;
            _pressed = Control(e.target);
            if (_pressed == null) return;
            // Button이 포인터를 잡으면 부모는 Up을 받지 못한다. 누른 동안에만 대상에서도 듣는다.
            _pressed.RegisterCallback<PointerUpEvent>(Up, TrickleDown.TrickleDown);
            _pressed.RegisterCallback<PointerCancelEvent>(Cancel, TrickleDown.TrickleDown);
            _pressed.RegisterCallback<PointerCaptureOutEvent>(LostCapture);
            if (_pressed is DropdownField or TextField) Press(_pressed, UiSound.Push);
        }

        private void ReleasePressed()
        {
            if (_pressed == null) return;
            _pressed.UnregisterCallback<PointerUpEvent>(Up, TrickleDown.TrickleDown);
            _pressed.UnregisterCallback<PointerCancelEvent>(Cancel, TrickleDown.TrickleDown);
            _pressed.UnregisterCallback<PointerCaptureOutEvent>(LostCapture);
            _pressed = null;
        }

        private void Cancel(PointerCancelEvent e)
        {
            if (_pointer == e.pointerId) ReleasePressed();
        }

        private void LostCapture(PointerCaptureOutEvent e)
        {
            if (_pointer == e.pointerId) ReleasePressed();
        }

        private void Up(PointerUpEvent e)
        {
            if (_pointer != e.pointerId || e.button != 0) return;
            var item = _pressed;
            ReleasePressed();
            if (item == null || !item.enabledInHierarchy || item.panel == null ||
                !item.ContainsPoint(item.WorldToLocal(e.position))) return;
            if (item is Button or Image) Activate(item);
            else if (item is SliderInt or Slider) Press(item, UiSound.Tick);
        }

        private void Submit(NavigationSubmitEvent e)
        {
            var item = Control(e.target);
            if (item is Button or DropdownField) Activate(item);
        }

        private void Wheel(WheelEvent e)
        {
            if (e.target is VisualElement target && (target is ScrollView ||
                target.GetFirstAncestorOfType<ScrollView>() != null)) Sound(UiSound.Tick);
        }

        private void ToggleChanged(ChangeEvent<bool> e)
        {
            if (e.target is Toggle item) Press(item, UiSound.Step);
        }

        private void SliderChanged(ChangeEvent<int> e)
        {
            if (e.target is SliderInt item) Press(item, UiSound.Tick);
        }

        private void FloatChanged(ChangeEvent<float> e)
        {
            // ScrollView 갱신 중에는 Slider가 코드로도 바뀐다.
            if (e.target is Slider item && _pressed == item) Sound(UiSound.Tick);
        }

        private void TextChanged(ChangeEvent<string> e)
        {
            if (e.target is DropdownField item) Press(item, UiSound.Step);
            else if (e.target is TextField field) Press(field, field.isDelayed ? UiSound.Push : UiSound.Tick);
        }

        public void Activate(VisualElement item)
        {
            if (item.ClassListContains("audition"))
            {
                Tap(item);
                if (SoundManager.instance) SoundManager.instance.StopUi();
                return;
            }
            var cue = item.name switch
            {
                "ExitBtn" or "GoToTitleBtn" or "OptionsDone" or "ExitButton" or "StageMenu" or
                    "ModalClose" or "PaintCancel" or "PaintUndo" or "Skip" or "CancelDraft" or "Undo" => UiSound.Back,
                "GameStartBtn" or "StageEnterBtn" or "PlayInGameButton" or "Apply" or "ApplyDraft" or
                    "SaveButton" or "SaveAsButton" or "SaveStage" or "SaveStageJson" or "ExportPng" or "ClearWindowContinueBtn" => UiSound.Confirm,
                "PlayBtn" or "PlayClip" or "ClearWindowRestartBtn" or "Restart" or "Retry" => UiSound.Play,
                "PlayAndPauseButton" => LevelManager.instance && LevelManager.instance.isPlaying ? UiSound.Pause : UiSound.Play,
                "Pause" or "StopButton" => UiSound.Pause,
                "DeleteButton" or "DeleteAction" or "PaintDiscard" => UiSound.Erase,
                "AddMotion" or "AddFilter" or "Crt" or "Moonlight" or "CloneLayer" => UiSound.Add,
                "ArtLayers" or "ArtMotion" or "ArtScreen" or "CompareLayers" or "CompareFilters" or "PaintRedo" => UiSound.Step,
                _ when item.name?.StartsWith("Layer_", StringComparison.Ordinal) == true => UiSound.Step,
                _ when item.name?.StartsWith("Add_", StringComparison.Ordinal) == true => UiSound.Add,
                "AddNoteButton" or "AddGuard" or "AddHold" or "PasteButton" or "DuplicateNoteButton" => UiSound.Add,
                "Earlier" or "Later" or "MoveLeftButton" or "MoveRightButton" or
                    "ZoomInButton" or "ZoomOutButton" => UiSound.Tick,
                "PrevStageBtn" or "NextStageBtn" or "AudioOutput" or "Wired" or "Bluetooth" or
                    "Timing" or "Motion" or "Flash" or "ScreenMode" or "SpeedButton" or "Redo" => UiSound.Step,
                _ when item.ClassListContains("main") => UiSound.Confirm,
                _ when item.ClassListContains("tab") || item.parent?.name is "WorldTabs" or "StageSteps" => UiSound.Step,
                _ => UiSound.Push
            };
            Press(item, cue);
        }

        public void Press(VisualElement element, UiSound cue)
        {
            Sound(cue);
            Tap(element);
        }

        private void Tap(VisualElement element) => Begin(element, Kind.Tap, .057f);
        public void Pulse(VisualElement element, float amount = .1f, float delay = 0) =>
            Begin(element, Kind.Pulse, _studio ? .115f : .18f, amount: amount, delay: delay);
        public void Reveal(VisualElement element, float x = 0, float y = 10, float delay = 0) =>
            Begin(element, Kind.Enter, _studio ? .135f : .235f, x, y, delay: delay);

        public void Hide(VisualElement element, Action hidden = null)
        {
            if (Reduced || element.panel == null)
            {
                element.style.display = DisplayStyle.None;
                hidden?.Invoke();
            }
            else Begin(element, Kind.Exit, .094f, y: 7, hidden: hidden);
        }

        private void Begin(VisualElement element, Kind kind, float duration, float x = 0, float y = 0,
            float amount = 0, float delay = 0, Action hidden = null)
        {
            if (element == null || element.panel == null || Reduced) return;
            for (var i = _motions.Count - 1; i >= 0; i--)
            {
                if (_motions[i].Target != element) continue;
                Restore(_motions[i], false);
                _motions.RemoveAt(i);
                break;
            }
            var motion = new Motion
            {
                Target = element, Kind = kind, Duration = duration, X = x, Y = y, Amount = amount,
                Start = Time.unscaledTimeAsDouble + delay,
                Scale = element.style.scale, Position = element.style.translate, Opacity = element.style.opacity,
                Hidden = hidden
            };
            if (kind == Kind.Tap) element.AddToClassList("ui-tap");
            else Paint(motion, 0);
            if (_motions.Count == 0) _timer.Resume();
            _motions.Add(motion);
        }

        private static void Paint(Motion m, float t)
        {
            if (m.Kind == Kind.Tap) return;
            var remaining = 1 - t;
            if (m.Kind == Kind.Pulse)
            {
                var s = 1 + m.Amount * remaining * remaining * Mathf.Cos(t * Mathf.PI * 1.65f);
                m.Target.style.scale = new Scale(new Vector3(s, s, 1));
                return;
            }
            var exit = m.Kind == Kind.Exit;
            var offset = exit ? t * t : remaining * remaining * (1 - 1.46f * t);
            m.Target.style.translate = new Translate(m.X * offset, m.Y * offset);
            m.Target.style.opacity = exit ? remaining : 1 - .72f * remaining * remaining;
        }

        private static void Restore(Motion m, bool complete)
        {
            if (m.Kind == Kind.Tap) m.Target.RemoveFromClassList("ui-tap");
            else if (m.Kind == Kind.Pulse) m.Target.style.scale = m.Scale;
            else
            {
                m.Target.style.translate = m.Position;
                m.Target.style.opacity = m.Opacity;
                if (complete && m.Kind == Kind.Exit)
                {
                    m.Target.style.display = DisplayStyle.None;
                    m.Hidden?.Invoke();
                }
            }
        }

        private void Advance()
        {
            var now = Time.unscaledTimeAsDouble;
            for (var i = _motions.Count - 1; i >= 0; i--)
            {
                var m = _motions[i];
                var t = (float)((now - m.Start) / m.Duration);
                if (t >= 1 || m.Target.panel == null || Reduced)
                {
                    Restore(m, true);
                    _motions.RemoveAt(i);
                }
                else if (t >= 0) Paint(m, t);
            }
            if (_motions.Count == 0) _timer.Pause();
        }

        private void Finish()
        {
            _timer.Pause();
            foreach (var m in _motions) Restore(m, true);
            _motions.Clear();
        }
    }
}
