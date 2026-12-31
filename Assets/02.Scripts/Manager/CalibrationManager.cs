using System;
using System.Collections.Generic;
using _02.Scripts.Settings;
using _02.Scripts.UI;
using _02.Scripts.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace _02.Scripts.Manager
{
    public class CalibrationManager : MonoBehaviour
    {
        [SerializeField] private UIDocument calibrationUIDoc;
        [SerializeField] private LoadingScreenGUI loadingScreenGUI;
        [SerializeField] private Sprite emptyMarkerSprite, filledMarkerSprite;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip beatClip;
        [SerializeField] private float beatVolume;
        [SerializeField] private float bpm = 120f;

        private readonly List<Image> _markers = new();
        private VisualElement _root, _rail, _dot;
        private Label _instruction, _guide, _offset, _hint;
        private Button _wired, _wireless;
        private SliderInt _slider;
        private AudioCalibration _test;
        private double _origin, _interval;
        private long _scheduled;
        private InputAction _tap;
        private double _dsp, _wall, _bufferSeconds;
        private int _adjustment;
        private bool _review, _leaving, _deviceChanged;
        private AudioClip _click;
        private UiFeedback _ui;

        private void Start()
        {
            _root = calibrationUIDoc.rootVisualElement;
            // 측정용 클릭 사이로 포인터가 지나가도 박이 추가된 것처럼 들리지 않게 한다.
            _ui = new UiFeedback(_root) { QuietHover = true };
            _ui.FitScreen();
            _root.Q("MarkerContainer").Query<Image>().ForEach(img =>
            {
                img.tintColor = new Color(.14f, .26f, .49f);
                _markers.Add(img);
            });
            _instruction = _root.Q<Label>("Instruction");
            _guide = _root.Q<Label>("Guide");
            _hint = _root.Q<Label>("Hint");
            _offset = _root.Q<Label>("OffsetLabel");
            _rail = _root.Q("Rail");
            _dot = _root.Q("Dot");
            _slider = _root.Q<SliderInt>("Adjust");
            _slider.RegisterValueChangedCallback(e => { if (_review) Adjust(e.newValue); });
            _wired = _root.Q<Button>("Wired");
            _wireless = _root.Q<Button>("Bluetooth");
            _wired.clicked += () => Measure(false);
            _wireless.clicked += () => Measure(true);
            _root.Q<Button>("Earlier").clicked += () => Adjust(_adjustment - 10);
            _root.Q<Button>("Later").clicked += () => Adjust(_adjustment + 10);
            _root.Q<Button>("Retry").clicked += () => Measure(_test.Bluetooth);
            _root.Q<Button>("Manual").clicked += () => Review(Saved(_test.Bluetooth));
            _root.Q<Button>("Apply").clicked += () => Leave(true);
            _root.Q<Button>("Skip").clicked += () => Leave(false);
            _root.Q<Image>("ExitBtn").RegisterCallback<ClickEvent>(_ => Leave(false, true));
            _click = Resources.Load<AudioClip>("BeatFoley/Measure") ?? beatClip;
            if (_click) _click.LoadAudioData();
            var input = GetComponent<PlayerInput>();
            input.SwitchCurrentActionMap("Calibration");
            _tap = input.currentActionMap.FindAction("AnyInput", true);
            _tap.performed += RecordPress;
            loadingScreenGUI.HideLoadingPanel(() =>
            {
                _ui.Reveal(_root.Q(className: "cal-panel"), y: 18);
                Measure(GameSettings.settings.useBluetooth);
            });
        }

        private void DeviceChanged(bool changed) => _deviceChanged = true;

        private void OnEnable()
        {
            AudioSettings.OnAudioConfigurationChanged += DeviceChanged;
            if (_tap == null) return;
            _tap.performed += RecordPress;
            _deviceChanged = true;
        }

        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= DeviceChanged;
            if (_tap != null) _tap.performed -= RecordPress;
            if (_test != null && !_leaving) StopSounds();
        }

        private void OnDestroy() => _ui?.Dispose();

        private void ResetClock()
        {
            AudioSettings.GetDSPBufferSize(out var size, out _);
            _bufferSeconds = Math.Max(.004, (double)size / Math.Max(1, AudioSettings.outputSampleRate));
            _dsp = AudioSettings.dspTime;
            _wall = Time.realtimeSinceStartupAsDouble;
        }

        private double Now(double wall)
        {
            _dsp = BeatClock.InterpolateDspTime(_dsp, AudioSettings.dspTime, wall - _wall, _bufferSeconds);
            _wall = wall;
            return _dsp;
        }

        private bool Audible => GameSettings.settings.Sound > 0 && SoundManager.instance && _click && beatVolume > 0;

        private static int Saved(bool bluetooth)
        {
            var data = GameSettings.settings;
            data.useBluetooth = bluetooth;
            return data.OutputDelayMs;
        }

        private void Measure(bool bluetooth)
        {
            if (_leaving) return;
            StopSounds();
            _deviceChanged = false;
            ResetClock();
            _test = new AudioCalibration(bluetooth, bpm, _dsp + .7);
            _origin = _test.Origin;
            _interval = _test.Interval;
            _scheduled = 0;
            _review = false;
            _slider.lowValue = bluetooth ? 0 : -AudioCalibration.LimitMs;
            _wired.text = $"1    기본     {Saved(false):+0;-0;0} ms";
            _wireless.text = GameSettings.settings.bluetoothOffset.HasValue
                ? $"2    블루투스     {Saved(true):+0;-0;0} ms" : "2    블루투스     미설정";
            _wired.EnableInClassList("active", !bluetooth);
            _wireless.EnableInClassList("active", bluetooth);
            _instruction.text = Audible ? $"소리에 맞춰 {_test.Required}번 눌러 주세요." : "보정음을 들을 수 없습니다.";
            _guide.text = !Audible ? "직접 맞추기에서 보정값을 입력할 수 있습니다." :
                bluetooth ? $"약 {_interval:0.0}초마다 소리가 나면 키를 누르거나 화면을 두드리세요."
                : "키를 누르거나 화면을 두드리세요. 무선 이어폰을 쓰신다면 블루투스를 고르세요.";
            for (var i = 0; i < _markers.Count; i++)
            {
                _markers[i].style.display = i < _test.Required ? DisplayStyle.Flex : DisplayStyle.None;
                _markers[i].image = emptyMarkerSprite.texture;
            }
            ShowReview(false);
            _ui.Reveal(_root.Q("MarkerContainer"), y: -7);
            _ui.Reveal(_instruction, y: 6);
            RefreshMeasurement();
            if (!bluetooth && Audible) audioSource.PlayScheduled(_origin);
        }

        private void RefreshMeasurement()
        {
            _offset.text = !Audible ? $"현재 보정값   {Saved(_test.Bluetooth):+0;-0;0} ms" :
                _test.Count == 0 ? "첫 소리를 기다려 주세요." :
                $"{_test.Required}번 중 {_test.Count}번 입력     {_test.OffsetMs:+0;-0;0} ms";
            _hint.text = GameSettings.settings.Sound == 0 ? "타이틀의 설정에서 효과음을 켜면 다시 측정할 수 있습니다." :
                !_test.Bluetooth && _test.OffsetMs <= -100 ? "무선 이어폰을 쓰신다면 2를 눌러 다시 측정하세요." :
                "저장하기 전까지 기존 보정값은 유지됩니다.";
        }

        private void ShowReview(bool on)
        {
            void Show(string name, bool show) => _root.Q(name).style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            Show("MarkerContainer", !on);
            Show("Manual", !on);
            Show("Rail", on && Audible);
            Show("Fine", on);
            Show("Retry", on);
            Show("Apply", on);
        }

        private void Review(int milliseconds)
        {
            StopSounds();
            _review = true;
            _interval = 1.2;
            ResetClock();
            _origin = _dsp + .5 + Math.Max(0, -milliseconds * .001);
            _scheduled = 0;
            _instruction.text = Audible ? "점이 원을 지날 때 소리가 나도록 맞추세요." : "보정값을 직접 맞추세요.";
            _guide.text = Audible ? "소리가 늦게 들리면 값을 높이고, 먼저 들리면 낮추세요." : "좌우 방향키로 10 ms씩, Shift를 누른 채로는 1 ms씩 바뀝니다.";
            ShowReview(true);
            _ui.Reveal(_rail, y: -8);
            _ui.Reveal(_root.Q("Fine"), y: 8, delay: .035f);
            _ui.Reveal(_instruction, y: 6);
            _hint.text = !Audible ? "소리 없이 저장합니다. Enter를 누르면 적용됩니다." :
                !_test.Bluetooth && milliseconds <= -100 ? "무선 이어폰이라면 블루투스로 바꿔 다시 측정해 보세요." :
                _test.Complete && _test.ScatterMs > 65 ? "입력 간격이 많이 달랐습니다. 한 번 더 측정해 보세요." :
                "좌우 방향키로 10 ms씩, Shift와 함께 1 ms씩 바꿉니다. Enter로 저장하세요.";
            Adjust(milliseconds);
        }

        private void Adjust(int milliseconds)
        {
            _adjustment = Mathf.Clamp(milliseconds, _slider.lowValue, _slider.highValue);
            _slider.SetValueWithoutNotify(_adjustment);
            _ui.Pulse(_offset, .04f);
            _offset.text = (_test.Complete ? $"측정   {_test.OffsetMs:+0;-0;0} ms      " : "") +
                $"저장할 값   {_adjustment:+0;-0;0} ms";
        }

        private void Update()
        {
            if (_leaving || _test == null) return;
            if (_deviceChanged)
            {
                _deviceChanged = false;
                if (_review) Review(_adjustment);
                else Measure(_test.Bluetooth);
                if (Audible) _hint.text = _review ? "출력 장치가 바뀌었습니다. 소리가 맞는지 다시 확인하세요." :
                    "출력 장치가 바뀌어 처음부터 다시 측정합니다.";
                return;
            }
            var keys = Keyboard.current;
            if (keys?.escapeKey.wasPressedThisFrame == true) { _ui.Sound(UiSound.Back); Leave(false); return; }
            if (keys?.digit1Key.wasPressedThisFrame == true) { _ui.Press(_wired, UiSound.Step); Measure(false); }
            if (keys?.digit2Key.wasPressedThisFrame == true) { _ui.Press(_wireless, UiSound.Step); Measure(true); }
            if (_review)
            {
                if (keys?.enterKey.wasPressedThisFrame == true && !keys.altKey.isPressed) { _ui.Sound(UiSound.Confirm); Leave(true); return; }
                var direction = keys?.leftArrowKey.wasPressedThisFrame == true ? -1 :
                    keys?.rightArrowKey.wasPressedThisFrame == true ? 1 : 0;
                if (direction != 0)
                {
                    _ui.Press(_root.Q(direction < 0 ? "Earlier" : "Later"), UiSound.Tick);
                    Adjust(_adjustment + (keys.shiftKey.isPressed ? 1 : 10) * direction);
                }
            }
            else if (_test.Complete) Review(_test.OffsetMs);

            if (!Audible) return;
            var now = Now(Time.realtimeSinceStartupAsDouble);
            var earliest = Math.Max(now, AudioSettings.dspTime) + _bufferSeconds;
            if (earliest > _origin + _scheduled * _interval)
            {
                // 백그라운드에서 복귀해 놓친 클릭을 한꺼번에 내지 않는다.
                _scheduled = (long)Math.Floor((earliest - _origin) / _interval) + 1;
            }
            var next = _origin + _scheduled * _interval;
            if (now + .36 >= next)
            {
                SoundManager.instance.PlaySfxScheduled(_click, next, Mathf.Clamp01(beatVolume));
                if (!_review) _test.RecordScheduled(_scheduled);
                _scheduled++;
            }
            if (!_review) return;
            // 아직 들리지 않은 첫 클릭보다 먼저 원을 통과하지 않게 한다.
            var phase = (now - _origin - _adjustment * .001) / _interval;
            var x = Math.Max(-.5, phase - Math.Max(0, Math.Floor(phase + .5)));
            if (!float.IsNaN(_rail.contentRect.width))
                _dot.style.translate = new Translate((float)x * _rail.contentRect.width, 0);
        }

        private void RecordPress(InputAction.CallbackContext context)
        {
            if (_test == null || _review || _leaving || _deviceChanged || _test.Complete || !Audible ||
                !context.ReadValueAsButton()) return;
            var wall = Time.realtimeSinceStartupAsDouble;
            var dsp = Now(wall);
            var keys = Keyboard.current;
            if (keys != null && (keys.altKey.isPressed || keys.escapeKey.isPressed || keys.digit1Key.isPressed || keys.digit2Key.isPressed)) return;
            if (context.control.device is UnityEngine.InputSystem.Pointer pointer)
            {
                var pos = pointer.position.ReadValue();
                pos.y = Screen.height - pos.y;
                var picked = _root.panel.Pick(RuntimePanelUtils.ScreenToPanel(_root.panel, pos));
                if (picked is Button || picked?.GetFirstAncestorOfType<Button>() != null || picked?.name == "ExitBtn") return;
            }
            // Input System의 입력 시각을 DSP 초로 옮긴다. 화면 한 장이 늦게 그려져도 그만큼 늦게 누른 셈이 되지 않는다.
            if (!_test.TapInput(context.time, wall, dsp)) return;
            _markers[_test.Count - 1].image = filledMarkerSprite.texture;
            _ui.Pulse(_markers[_test.Count - 1], .27f);
            RefreshMeasurement();
        }

        private void StopSounds()
        {
            audioSource.Stop();
            if (SoundManager.instance) SoundManager.instance.StopAllSfx();
        }

        private void Leave(bool save, bool returnToTitle = false)
        {
            if (_leaving || loadingScreenGUI.IsVisible || (save && (!_review || _deviceChanged))) return;
            _leaving = true;
            StopSounds();
            if (save)
            {
                var data = GameSettings.settings;
                data.useBluetooth = _test.Bluetooth;
                data.SetOutputDelay(_adjustment);
                GameSettings.settings = data;
            }
            var scene = returnToTitle ? "TitleScene" : SceneTransitionData.returnSceneName ?? "TitleScene";
            SceneTransitionData.returnSceneName = null;
            loadingScreenGUI.ShowLoadingPanel(() => SceneManager.LoadScene(scene));
        }
    }
}
