using _02.Scripts.Manager;
using UnityEngine;
using Projectile = _02.Scripts.Manager.Note;

namespace _02.Scripts.Level
{
    // 마찰음은 풀의 단발음과 분리한다. 탐색, 일시정지, 조기 해제 시 같은 프레임에 끊어야 한다.
    internal sealed class BattleAudio
    {
        private readonly AudioClip _cueCut = Load("CueCut");
        private readonly AudioClip _cueGuard = Load("CueGuard");
        private readonly AudioClip _hilt = Load("Hilt");
        private readonly AudioClip _grind = Load("Grind");
        private readonly AudioClip _chainRattle = Load("ChainRattle");
        private readonly AudioClip _shaftDrag = Load("ShaftDrag");
        private readonly AudioClip _scaleCrackle = Load("ScaleCrackle");
        private readonly AudioClip _stoneRoll = Load("StoneRoll");
        private readonly AudioClip _riverRush = Load("RiverRush");
        private readonly AudioClip _furnace = Load("Furnace");
        private readonly AudioClip _hooves = Load("Hooves");
        private readonly AudioClip _silkPull = Load("SilkPull");
        private readonly AudioClip _gelPull = Load("GelPull");
        private readonly AudioClip _wingRush = Load("WingRush");
        private readonly AudioClip _bellRing = Load("BellRing");
        private readonly AudioClip _woodKnock = Load("WoodKnock");
        private readonly AudioClip _splashHit = Load("SplashHit");
        private readonly AudioClip _tollHit = Load("TollHit");
        private readonly AudioClip _counter = Load("Counter");
        private readonly AudioClip _jelly = Load("Jelly");
        private readonly AudioClip _stone = Load("Stone");
        private readonly AudioClip _crack = Load("Break");
        private readonly AudioClip _swing = Load("Whoosh");
        private readonly AudioClip _finisher = Load("Finisher");
        private readonly AudioClip _clear = Load("Clear");
        private readonly LevelManager _level;
        private readonly AudioSource _friction;
        private Target _braced;
        private float _lastSwing = float.NegativeInfinity;

        private static AudioClip Load(string name) => Resources.Load<AudioClip>("BeatFoley/" + name);

        public BattleAudio(LevelManager manager)
        {
            _level = manager;
            _friction = manager.gameObject.AddComponent<AudioSource>();
            _friction.playOnAwake = false;
            _friction.loop = true;
        }

        private bool Stone(Projectile n) => n.UsesCable(_level.currentLevel.bossId);

        private AudioClip Contact(Projectile n) => BossHolds.Resolve(_level.currentLevel, n) switch
        {
            HoldMotion.Shield or HoldMotion.Root or HoldMotion.Tusks => _woodKnock,
            HoldMotion.Water or HoldMotion.Fire or HoldMotion.Owl => _splashHit,
            HoldMotion.Boulder or HoldMotion.Ram => _stone,
            HoldMotion.Toll => _tollHit,
            HoldMotion.Silk or HoldMotion.Harpoon or HoldMotion.Dive => _hilt,
            _ => n.ClashesSword(_level.currentLevel.bossId) ? _hilt : Stone(n) ? _stone : _jelly
        };

        public AudioClip Effect(string preset) => preset switch
        {
            "CueCut" => _cueCut,
            "CueGuard" => _cueGuard,
            "Clash" => _hilt,
            "Counter" => _counter,
            "Stone" => _stone,
            "Jelly" => _jelly,
            "Break" => _crack,
            "Swing" => _swing,
            "Finisher" => _finisher,
            "Clear" => _clear,
            _ => null
        };

        public AudioClip ForHit(Projectile note, AudioClip fallback)
        {
            if (note.mechanic == Mechanic.Armor) return _crack;
            if (note.IsHold) return BossHolds.Resolve(_level.currentLevel, note) switch
            {
                HoldMotion.Boulder or HoldMotion.Root => _crack,
                HoldMotion.Water => _splashHit,
                HoldMotion.Jelly => _jelly,
                HoldMotion.Toll => _tollHit,
                _ => _counter
            };
            return fallback;
        }

        public AudioClip ContactSound(Projectile n, out float gain)
        {
            gain = n.ClashesSword(_level.currentLevel.bossId) ? .95f : Stone(n) ? .84f : .83f;
            return Contact(n);
        }

        public float AccentGain(Projectile n) =>
            n.ClashesSword(_level.currentLevel.bossId) ? .41f : Stone(n) ? .34f : .32f;

        private void Play(AudioClip clip, float gain, float pitch = 1)
        {
            if (SoundManager.instance) SoundManager.instance.PlaySfx(clip, gain * _level.HitVolume, pitch);
        }

        public void EmptySwing(bool guard)
        {
            if (Time.unscaledTime - _lastSwing < .09f) return;
            _lastSwing = Time.unscaledTime;
            Play(_swing, .24f, guard ? .72f : 1.16f);
        }

        public void Stop()
        {
            _friction.Stop();
            _friction.volume = 0;
            _braced = null;
        }

        // 정박에 예약한 접촉음과 반격음은 그대로 두고, 실제로 맞댄 시간에만 이 소리를 겹친다.
        private (AudioClip clip, float gain) Friction(Target hit) => hit.Motion switch
        {
            HoldMotion.Jelly => (_gelPull, .34f),
            HoldMotion.Water => (_riverRush, .51f),
            HoldMotion.Fire => (_furnace, .47f),
            HoldMotion.Boulder => (_stoneRoll, .45f),
            HoldMotion.Tusks or HoldMotion.Ram => (_hooves, .35f),
            HoldMotion.Silk => (_silkPull, .36f),
            HoldMotion.Owl => (_wingRush, .45f),
            HoldMotion.Toll => (_bellRing, .32f),
            HoldMotion.Shield or HoldMotion.Root => (_shaftDrag, .44f),
            HoldMotion.Harpoon or HoldMotion.Chains or HoldMotion.Grille or HoldMotion.Pincer => (_chainRattle, .50f),
            _ => Friction(hit.Note.HeldWeapon(_level.currentLevel.bossId))
        };

        private (AudioClip clip, float gain) Friction(Skin weapon) => weapon switch
        {
            Skin.Sword => (_grind, .35f),
            Skin.Cable => (_chainRattle, .50f),
            Skin.Snake => (_scaleCrackle, .44f),
            _ => (_shaftDrag, .44f)
        };

        public void Update(float beat)
        {
            var t = _level.Session.Holding;
            if (!_level.isPlaying || t == null || _level.WaitingForOutput || _level.HitVolume <= 0)
            {
                if (_braced != null) Stop();
                return;
            }
            // 실제 입력보다 먼저 버티는 소리를 낼 수는 없다. 반격음보다 늦게 남지 않도록
            // 현재 생성하는 소리가 장치에 도달할 때 남은 시간만 쓴다.
            var now = _level.currentPlayTime;
            var rate = _level.PlaybackRate;
            var delay = Mathf.Max(0, _level.AudioOffsetSeconds);
            var remaining = (t.EndSeconds - now) / rate - delay;
            var n = t.Note;
            var (clip, gain) = Friction(t);
            if (!clip || remaining <= 0 || now + delay * rate < t.HitSeconds)
            {
                if (_braced != null) Stop();
                return;
            }

            var contact = Mathf.Max(0, now + delay * rate - _level.BeatToPlayTime(t.ContactBeat)) / rate;
            var audibleBeat = delay > 0 ? _level.PlayTimeToBeat(now + delay * rate) : beat;
            var elapsed = Mathf.Max(0, audibleBeat - n.HitBeat);
            var progress = Mathf.Clamp01(elapsed / n.durationBeats);
            var pitch = .96f + .10f * progress;
            if (_braced != t || _friction.clip != clip)
            {
                Stop();
                _braced = t;
                if (SoundManager.instance) _friction.outputAudioMixerGroup = SoundManager.instance.sfxGroup;
                _friction.clip = clip;
                // 중간부터 이어서 듣는 경우에도 첫 마찰부터 다시 시작하지 않는다.
                var at = contact * (.96f + .05f * progress);
                _friction.timeSamples = Mathf.FloorToInt(Mathf.Repeat(at, clip.length) * clip.frequency) % clip.samples;
                _friction.pitch = pitch;
                _friction.Play();
            }

            // 반 박마다 나는 타격음 아래에서는 마찰음을 낮춘다. 끝박 직전에 힘을 빼서 반격음의 첫머리를 살린다.
            var between = Mathf.Sin(elapsed * Mathf.PI * 2);
            var attack = Mathf.SmoothStep(.25f, 1, contact / .052f);
            var release = Mathf.Clamp01(remaining / .064f);
            var tension = (.86f + .27f * progress) * (.73f + .27f * between * between);
            _friction.volume = _level.HitVolume * gain * attack * release * tension;
            _friction.pitch = pitch;
        }
    }
}
