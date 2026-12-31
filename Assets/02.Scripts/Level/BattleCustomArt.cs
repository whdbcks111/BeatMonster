using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using NoteData = _02.Scripts.Manager.Note;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        private StageLayer CustomNote(NoteData note) => Images.Clip(Score.Level.ArtFor(note));

        // 전투와 타임라인이 같은 칸을 쓴다. 노트의 소환 박부터 재생하므로 이동하면 시작점도 따라간다.
        private int NoteFrame(StageLayer clip, NoteData note, float beat)
        {
            if (clip.frames <= 1) return 0;
            var chart = Score;
            var start = chart.TargetWithId(note.id)?.StartBeat ?? note.HitBeat - note.leadBeats - note.windupBeats;
            return clip.LoopFrame(chart.Clock, start, beat);
        }

        private Texture2D BossPose(Texture2D fallback, bool ready, float launch, out Vector4 frame)
        {
            frame = new Vector4(0, 0, 1, 1);
            var cue = _fx.Animation;
            var boss = Score.Level.customBoss;
            if (cue == null && boss == null) return fallback;
            var clip = Images.Clip(cue?.layerId);
            int index;
            if (clip != null)
            {
                index = cue.repeat ? clip.LoopFrame(Score.Clock, cue.TriggerBeat, _beat)
                    : clip.PoseFrame((_beat - cue.TriggerBeat) / cue.durationBeats);
            }
            else
            {
                if (boss == null) return fallback;
                if (_hitBoss > 0 && !string.IsNullOrEmpty(boss.hit))
                {
                    clip = Images.Clip(boss.hit);
                    index = clip.PoseFrame(1 - _hitBoss);
                }
                else if (launch > 0 && !string.IsNullOrEmpty(boss.strike))
                {
                    clip = Images.Clip(boss.strike);
                    index = clip.PoseFrame(1 - launch);
                }
                else if (ready && !string.IsNullOrEmpty(boss.ready))
                {
                    clip = Images.Clip(boss.ready);
                    index = clip.PoseFrame(_readyProgress);
                }
                else
                {
                    clip = Images.Clip(boss.idle);
                    index = clip.LoopFrame(Score.Clock, 0, _beat);
                }
            }
            frame = clip.Frame(index);
            return Images.Picture(clip);
        }

        // 생성 시각을 일정한 간격에 고정한다. 프레임 수가 달라도 같은 시각에 같은 위치의 꼬리를 그린다.
        private void NoteParticles(StageLayer clip, Target shot, float left, float size, float alpha)
        {
            if (clip == null || clip.trail is ProjectileTrail.None or ProjectileTrail.Default ||
                left <= 0 || left >= shot.Lead || _game.Mix.ReduceMotion || !_game.Mix.Enabled(CueTrack.Effects)) return;
            var clock = Score.Clock;
            var start = clock.SecondsAt(shot.ReleaseBeat);
            var now = clock.SecondsAt(_beat);
            var life = StageLayer.ParticleLife(shot.HitSeconds - start);
            var step = life / clip.particleCount;
            var last = FloorToInt((now - start) / step);
            var tint = shot.Note.mechanic == Mechanic.Split ? new Color(.86f, .38f, 1) : shot.Note.IsGuard ? Cold : Warm;
            var image = Images.Clip(clip.particleId);
            var texture = image != null ? Images.Picture(image) : null;
            for (var i = Max(0, last - clip.particleCount + 1); i <= last; i++)
            {
                var born = start + step * i;
                var age = Clamp01((now - born) / life);
                var at = Point(shot, Clamp(shot.Note.HitBeat - clock.BeatAt(born), 0, shot.Lead));
                var direction = Sin((i + 1) * 2.4f);
                var scale = size * clip.particleSize * (1 - .62f * age);
                var opacity = alpha * (1 - age * age);
                var x = at.x + 12 * size * age;
                var y = at.y + direction * 18 * size * age;
                switch (clip.trail)
                {
                    case ProjectileTrail.Sparks:
                        _canvas.Dot(x, y, 17 * scale, 4 * scale, Alpha(tint, .91f * opacity), direction * 24);
                        _canvas.Dot(x, y, 9 * scale, 2 * scale, Alpha(Color.white, .89f * opacity), direction * 24);
                        break;
                    case ProjectileTrail.Stars:
                        var angle = direction * 32 + 90 * age;
                        _canvas.Dot(x, y, 14 * scale, 4 * scale, Alpha(tint, opacity), angle);
                        _canvas.Dot(x, y, 3 * scale, 16 * scale, Alpha(Color.white, .86f * opacity), angle);
                        break;
                    case ProjectileTrail.Mist:
                        y -= 21 * size * age;
                        var d = 24 * size * clip.particleSize * (1 + age);
                        _canvas.Light(x, y, d * 1.8f, d, Alpha(tint, .53f * opacity));
                        break;
                    case ProjectileTrail.Picture when texture:
                        var frame = image.Frame(image.PoseFrame(age));
                        var w = 21 * scale;
                        _canvas.Draw(texture, x, y, w, w * texture.height * frame.w / (texture.width * frame.z),
                            Alpha(Color.white, opacity), frame: frame, own: true);
                        break;
                }
            }
        }
    }
}
