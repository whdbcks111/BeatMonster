using System.Collections.Generic;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace _02.Scripts.Input
{
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputBindings : MonoBehaviour
    {
        private InputAction _attack, _defend;
        private bool _guardDown;
        private bool _wasPlaying;

        private readonly List<(ButtonControl button, double time, bool down)> _edges = new(8);

        private InputSettings _originalSettings, _playSettings;

        private void OnEnable()
        {
            // 한 프레임 안에서 버튼을 누른 직후 움직이면 두 이벤트가 합쳐져 클릭 시각이 바뀔 수 있다.
            // 마우스로 연주하는 전투에서만 설정 사본을 쓴다. 편집기와 프로젝트 설정은 그대로 둔다.
            if (LevelManager.instance && !LevelManager.instance.isLevelEditor &&
                !InputSystem.settings.disableRedundantEventsMerging)
            {
                _originalSettings = InputSystem.settings;
                _playSettings = Instantiate(_originalSettings);
                _playSettings.disableRedundantEventsMerging = true;
                InputSystem.settings = _playSettings;
            }
            EnhancedTouchSupport.Enable();
            InputSystem.onEvent += RememberTime;
        }

        private void OnDisable()
        {
            InputSystem.onEvent -= RememberTime;
            _edges.Clear();
            _guardDown = _wasPlaying = false;
            EnhancedTouchSupport.Disable();
            if (_playSettings)
            {
                if (InputSystem.settings == _playSettings) InputSystem.settings = _originalSettings;
                Destroy(_playSettings);
                _playSettings = _originalSettings = null;
            }
        }

        // 다른 키나 마우스 이동이 뒤따라도 각 버튼을 누른 시각을 따로 남긴다.
        // 어떤 입력을 받을지는 기존 바인딩과 메뉴 상태를 확인한 뒤 Update에서 정한다.
        private void RememberTime(InputEventPtr evt, InputDevice device)
        {
            if (device is not (Keyboard or Mouse) || evt.handled ||
                (!evt.IsA<StateEvent>() && !evt.IsA<DeltaStateEvent>())) return;
            // onEvent는 장치의 시간 순서 검사보다 먼저 온다. Unity가 버린 눌림을 다음 타격에 섞지 않는다.
            // Android 키보드는 Input System에서도 순서가 뒤바뀐 이벤트를 받는다.
            if (evt.time < device.lastUpdateTime && (device is Mouse || Application.platform != RuntimePlatform.Android))
                return;

            foreach (var control in evt.EnumerateChangedControls(device: device))
            {
                if (control is not ButtonControl button || !button.ReadValueFromEvent(evt, out var value)) continue;
                _edges.Add((button, evt.time, value >= button.pressPointOrDefault));
            }
        }

        // 화면이 한 프레임 늦게 그려지는 동안 같은 버튼을 두 번 누를 수 있다.
        // 바인딩을 통과한 물리 입력만 순서대로 보내고 마지막에 손을 뗀 시각을 돌려준다.
        private double SendButton(LevelManager manager, ButtonControl button, bool guard)
        {
            var sent = false;
            var up = 0d;
            foreach (var edge in _edges)
            {
                if (edge.button != button) continue;
                if (!edge.down) up = edge.time;
                else if (button.wasPressedThisFrame)
                {
                    manager.QueueButton(guard, edge.time);
                    sent = true;
                }
            }
            if (!sent && button.wasPressedThisFrame) manager.QueueButton(guard);
            return up;
        }

        private void Start()
        {
            // 메뉴의 GameView 맵과 별개로 Player의 실제 바인딩을 읽어 같은 버튼의 교대 연타도 받는다.
            var actions = GetComponent<PlayerInput>().actions;
            _attack = actions.FindAction("Player/Attack", true);
            _defend = actions.FindAction("Player/Defend", true);
        }

        private static bool CanUse(ButtonControl button, LevelManager manager)
        {
            if (!manager.isLevelEditor)
                return button.device is not Mouse mouse || !manager.OverGameMenu(mouse.position.ReadValue());
            var keyboard = Keyboard.current;
            return keyboard != null && !keyboard.ctrlKey.isPressed && !keyboard.altKey.isPressed &&
                   (button == keyboard.fKey || button == keyboard.jKey);
        }

        private void Update()
        {
            ReadInputs();
            _edges.Clear();
        }

        private void ReadInputs()
        {
            var manager = LevelManager.instance;
            if (!manager || !manager.isLoaded || (manager.isLevelEditor && manager.BlockEditorInput)) return;
            var resumed = manager.isPlaying && !_wasPlaying && manager.Session.Holding != null;
            _wasPlaying = manager.isPlaying;
            var guardPressed = false;
            var guardHeld = false;
            var releaseAt = 0d;
            foreach (var control in _attack.controls)
            {
                if (control is not ButtonControl button || !button.wasPressedThisFrame || !CanUse(button, manager)) continue;
                SendButton(manager, button, false);
            }
            foreach (var control in _defend.controls)
            {
                if (control is not ButtonControl button || !CanUse(button, manager)) continue;
                var up = SendButton(manager, button, true);
                if (up > releaseAt) releaseAt = up;
                guardPressed |= button.wasPressedThisFrame;
                guardHeld |= button.isPressed;
                if (resumed && button.isPressed && !button.wasPressedThisFrame) manager.InputDown(true);
            }
            // 한 프레임 사이에 눌렀다 놓은 단타가 끝까지 버틴 것으로 처리되지 않게 한다.
            if (!guardHeld && (_guardDown || guardPressed)) manager.QueueButton(null, releaseAt);
            _guardDown = guardHeld;

            if (manager.isLevelEditor) return;
            foreach (var touch in Touch.activeTouches)
            {
                var id = touch.touchId + 1;
                if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled) manager.QueueButton(null, touch.time, id);
                else if (!manager.OverGameMenu(touch.startScreenPosition))
                {
                    var guard = touch.startScreenPosition.x < Screen.width * .5f;
                    if (touch.phase == TouchPhase.Began) manager.QueueButton(guard, touch.time, id);
                    else if (resumed && guard) manager.InputDown(true, id);
                }
            }
        }
    }
}
