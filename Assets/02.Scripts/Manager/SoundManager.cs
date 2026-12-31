using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Pool;
using _02.Scripts.Settings;

namespace _02.Scripts.Manager
{
    internal enum UiSound { Hover, Push, Step, Tick, Confirm, Back, Play, Pause, Add, Erase, Warn }

    public class SoundManager : MonoBehaviour
    {
        public static SoundManager instance { get; private set; }
        public AudioMixerGroup sfxGroup;
        private ObjectPool<AudioSource> _pool;
        private readonly List<(AudioSource source, double startsAt)> _active = new();
        private AudioSource _interface;
        private AudioClip[] _uiClips;
        private double _uiAt = -1;
        private int _uiFrame = -1;
        private UiSound _lastUi;
        private bool _silent;

        private void Awake()
        {
            instance = this;
            // 별도 소스 하나만 쓴다. 일시정지나 곡 이동으로 전투 예약을 비워도 버튼 소리는 남는다.
            var host = new GameObject("UI");
            host.transform.SetParent(transform, false);
            _interface = host.AddComponent<AudioSource>();
            _interface.playOnAwake = false;
            _interface.outputAudioMixerGroup = sfxGroup;
            var names = Enum.GetNames(typeof(UiSound));
            _uiClips = new AudioClip[names.Length];
            for (var i = 0; i < names.Length; i++)
                _uiClips[i] = Resources.Load<AudioClip>("BeatFoley/UI/" + names[i]);
            _silent = GameSettings.settings.Sound == 0;
            _pool = new ObjectPool<AudioSource>(
                () =>
                {
                    var source = gameObject.AddComponent<AudioSource>();
                    source.outputAudioMixerGroup = sfxGroup;
                    source.playOnAwake = false;
                    return source;
                },
                source => source.enabled = true,
                source =>
                {
                    source.Stop();
                    source.clip = null;
                    source.enabled = false;
                }, Destroy);
        }

        private void Start()
        {
            var data = GameSettings.settings;
            ApplyMix(data.Music, data.Sound);
        }

        public void ApplyMix(int music, int sound)
        {
            _silent = sound <= 0;
            if (_silent && _interface) _interface.Stop();
            if (!sfxGroup) return;
            // 전체 레벨에 공통으로 적용한다. 음악과 동시에 여러 효과음이 겹칠 공간을 남긴다.
            float Volume(int percent) => percent <= 0 ? -80f : -8f + 20f * Mathf.Log10(Mathf.Min(1, percent / 100f));
            sfxGroup.audioMixer.SetFloat("BGM", Volume(music));
            sfxGroup.audioMixer.SetFloat("SFX", Volume(sound));
        }

        internal void PlayUi(UiSound cue, float gain, AudioClip fallback = null)
        {
            if (_silent || gain <= 0 || !_interface) return;
            var time = Time.realtimeSinceStartupAsDouble;
            // 포인터가 목록을 가로지를 때, 또는 키보드 포커스가 이동할 때 직전 확정음을 자르지 않는다.
            if (cue == UiSound.Hover && time - _uiAt < .135) return;
            if (cue == UiSound.Tick && _lastUi != UiSound.Hover && time - _uiAt < .065) return;
            if (_uiFrame == Time.frameCount && _lastUi != UiSound.Hover &&
                (cue == _lastUi || cue is UiSound.Push or UiSound.Tick or UiSound.Step)) return;
            var clip = _uiClips[(int)cue];
            if (!clip) clip = fallback;
            if (!clip) return;
            _uiFrame = Time.frameCount;
            _uiAt = time;
            _lastUi = cue;
            _interface.volume = Mathf.Clamp01(gain * (cue == UiSound.Hover ? .4f : cue == UiSound.Tick ? .63f : .92f));
            _interface.clip = clip;
            _interface.Play();
        }

        internal void StopUi()
        {
            if (_interface) _interface.Stop();
            _uiAt = Time.realtimeSinceStartupAsDouble;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f) =>
            PlaySfxScheduled(clip, 0, volume, pitch);

        public void PlaySfxScheduled(AudioClip clip, double dspTime, float volume = 1f, float pitch = 1f)
        {
            if (!clip || volume <= 0) return;
            var source = _pool.Get();
            source.volume = volume;
            source.pitch = pitch;
            source.clip = clip;
            if (dspTime > AudioSettings.dspTime) source.PlayScheduled(dspTime);
            else source.Play();
            _active.Add((source, Math.Max(AudioSettings.dspTime, dspTime)));
        }

        private void Update()
        {
            // 예약된 소리는 재생 시작 후에만 반환한다. 이전 예약이 재사용된 소스를 끊지 않게 한다.
            var now = AudioSettings.dspTime;
            for (var i = _active.Count - 1; i >= 0; i--)
            {
                var entry = _active[i];
                if (now <= entry.startsAt + .02 || entry.source.isPlaying) continue;
                _active.RemoveAt(i);
                _pool.Release(entry.source);
            }
        }

        public void StopAllSfx()
        {
            foreach (var entry in _active) _pool.Release(entry.source);
            _active.Clear();
        }
    }
}
