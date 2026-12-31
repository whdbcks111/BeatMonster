using System;
using _02.Scripts.Manager;
using _02.Scripts.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    // 타이틀과 일시정지에서 같은 믹서와 설정 파일을 쓴다.
    internal sealed class MenuControls : IDisposable
    {
        private readonly SliderInt _music, _sound;
        private readonly Label _musicLabel, _soundLabel;
        private readonly Button _screen;
        private bool _dirty;
        private bool? _fullscreen;

        internal MenuControls(VisualElement menu)
        {
            _music = menu.Q<SliderInt>("MusicGain");
            _sound = menu.Q<SliderInt>("SoundGain");
            _musicLabel = menu.Q<Label>("MusicLabel");
            _soundLabel = menu.Q<Label>("SoundLabel");
            _screen = menu.Q<Button>("ScreenMode");
            _music.RegisterValueChangedCallback(Change);
            _sound.RegisterValueChangedCallback(Change);
            _screen.clicked += SwitchScreen;
            if (Application.isEditor || Application.isMobilePlatform)
                _screen.style.display = DisplayStyle.None;
        }

        internal void Open()
        {
            var data = GameSettings.settings;
            _music.SetValueWithoutNotify(data.Music);
            _sound.SetValueWithoutNotify(data.Sound);
            UpdateLabels();
            RefreshScreen();
        }

        private void Change(ChangeEvent<int> e)
        {
            _dirty = true;
            UpdateLabels();
            if (SoundManager.instance) SoundManager.instance.ApplyMix(_music.value, _sound.value);
        }

        private void UpdateLabels()
        {
            _musicLabel.text = $"음악   {_music.value}%";
            _soundLabel.text = $"효과음   {_sound.value}%";
        }

        private static void SwitchScreen() => Screen.fullScreenMode = Screen.fullScreen
            ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;

        internal void RefreshScreen()
        {
            // Alt+Enter로도 모드가 바뀌며 실제 전환은 프레임 끝에 일어난다.
            if (_fullscreen == Screen.fullScreen) return;
            _fullscreen = Screen.fullScreen;
            _screen.text = Screen.fullScreen ? "창 모드로" : "전체 화면으로";
        }

        internal void Save()
        {
            // 드래그 중 디스크에 계속 기록하지 않는다. 화면을 나갈 때 한 번만 저장한다.
            if (!_dirty) return;
            _dirty = false;
            var data = GameSettings.settings;
            if (data.Music == _music.value && data.Sound == _sound.value) return;
            data.musicPercent = _music.value;
            data.soundPercent = _sound.value;
            GameSettings.settings = data;
        }

        public void Dispose()
        {
            Save();
            _music.UnregisterValueChangedCallback(Change);
            _sound.UnregisterValueChangedCallback(Change);
            _screen.clicked -= SwitchScreen;
        }
    }
}
