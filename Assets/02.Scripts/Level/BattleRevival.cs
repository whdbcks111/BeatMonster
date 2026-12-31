using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        private readonly Texture2D _flag = BattleCanvas.Texture("UI/Checkpoint");
        private readonly StageLayer _hurt = PixelFxSheet.Hurt();
        private float _travelBeforeSeek;

        private void DrawRetryFade()
        {
            if (!_game.Mix.Enabled(CueTrack.Effects) || _game.Mix.HideFlashes) return;
            var edge = _game.Reviving ? LevelManager.ReturnSeconds + _game.LandingAge : _game.TimeToRetry;
            if (edge >= .115f) return;
            _canvas.Fill(-_w, -_h, _w * 3, _h * 3, Alpha(Ink, .38f * SmoothStep(1, 0, edge / .115f)));
        }

        // 칼을 지나 몸에 닿고 뒤로 튕긴다. 다음 입력이 들어와도 앞 탄의 피격은 끝까지 보인다.
        private void DrawMiss(Target hit, float strikeX, float seconds)
        {
            const float contact = .045f;
            const float tail = .225f;
            if (seconds < 0 || seconds >= contact + tail) return;
            var n = hit.Note;
            var quiet = _game.Mix.ReduceMotion;
            var at = Clamp01(seconds / contact);
            var after = Clamp01((seconds - contact) / tail);
            var alpha = (_game.Mix.DimNotes ? .38f : 1) * (1 - SmoothStep(0, 1, after / .88f));
            var origin = new Vector2(_hero - (quiet ? 58 : 73), _contact - 8);
            var p = Vector2.Lerp(new Vector2(strikeX, StrikeY(hit)), origin, at);
            if (!quiet) p += new Vector2(-74 * after, after * (54 * after - 26));
            var left = n.HitBeat - _beat;
            if (hit.ReboundTo != null || hit.Motion != HoldMotion.None || ShieldBash(hit))
            {
                // 되돌아간 무기를 한 번 더 그리지 않고 스친 궤적만 몸까지 잇는다.
                var mark = new Vector2(strikeX, StrikeY(hit));
                _canvas.Line(Vector2.Lerp(mark, origin, after), p, 7, Alpha(Ink, alpha));
                _canvas.Line(Vector2.Lerp(mark, origin, after), p, 4, Alpha(new Color(1, .33f, .2f), alpha));
            }
            else if (n.IsHold)
            {
                // 도중에 놓친 무기도 원래 남은 길이와 마디를 유지한다.
                if (BindHead(n) != null && CustomNote(n) == null)
                    DrawBinding(hit, p, n.size, alpha, false);
                else if (IsSword(n))
                    Clash(hit, p, n.size, Clamp01(-left / n.durationBeats), false, alpha);
                else
                    Chain(hit, left, p, n.size, alpha);
            }
            else
            {
                var img = Art(n);
                var shell = n.mechanic == Mechanic.Armor && img == Images[Cog];
                var width = (n.IsGuard ? 48 : n.mechanic == Mechanic.Armor ? 44.64f : 36) * n.size;
                var angle = shell ? 0 : FlightAngle(hit, 0);
                if (hit.HasTell) angle = WeaponAngle(hit, 0, angle);
                if (!quiet) angle -= after * 92;
                if (shell) alpha *= ShellOpacity(hit);
                Body(img, p.x, p.y, width, angle, Alpha(Color.white, alpha),
                    new BattleCanvas.Brush(n.IsGuard ? 2 : 1, 1.8f, _glow * (1 - at), 1,
                        holeRadius: shell ? CogHole : 0), note: n);
            }
            if (at >= 1 && _game.Mix.Enabled(CueTrack.Effects)) Wound(origin, after, quiet);
        }

        private void Wound(Vector2 center, float age, bool quiet)
        {
            var muted = _game.Mix.HideFlashes;
            var red = new Color(1, .22f, .17f);
            var opacity = (1 - age * age) * (_game.Mix.DimNotes ? .55f : 1);
            var spread = quiet ? .55f : 1 - Pow(1 - age, 3);
            if (!muted) _canvas.Light(center.x, center.y, 152, 96, Alpha(red, .91f * opacity));
            // 시트의 발밑 기준점에서 26픽셀 위가 충돌 중심이다. 다음 반 박을 가리지 않게 잔광은 일찍 걷는다.
            var frame = quiet ? 4 : FloorToInt(Lerp(muted ? 4 : 0, 17, age));
            var uv = _hurt.FrameUV(frame);
            var scale = quiet ? .83f : 1.25f;
            _canvas.Draw(Images[_hurt.source], center.x + 24 * scale, center.y - 12 * scale,
                216 * scale, 136 * scale, Alpha(muted ? red : new Color(1, .65f, .55f), opacity),
                frame: new Vector4(uv.x, uv.y, uv.width, uv.height));
            for (var i = 0; i < (quiet ? 3 : 7); i++)
            {
                var dx = -13 - (i * 13 % 53) * spread;
                var dy = (i % 2 == 0 ? -1 : 1) * (12 + i * 4) * spread + 16 * age * age;
                var shard = center + new Vector2(dx, dy);
                var width = (i % 3 == 0 ? 22 : 13) * (1 - age);
                var angle = Atan2(dy, dx) * Rad2Deg;
                _canvas.Dot(shard.x, shard.y, width + 3, 6, Alpha(Ink, opacity), angle);
                _canvas.Dot(shard.x, shard.y, width, 4, Alpha(i % 2 == 0 ? red : Color.white, opacity), angle);
            }
        }

        private void DrawFlag(float approach, float age)
        {
            var opacity = 1 - SmoothStep(0, 1, (age - .17f) / .28f);
            var x = _hero - 120 - 106 * (1 - approach);
            // 카메라가 왼쪽으로 붙은 맵도 깃발 끝이 잘리지 않게 한다.
            var left = _canvas.ViewportPoint(new Vector2(_hero - 120, _floor)).x * _w;
            x += Max(0, 30 * _canvas.Scale - left) / _canvas.Scale;
            _canvas.Dot(x + 12, _floor, 36, 6, Alpha(Ink, .3f * opacity));
            _canvas.Draw(_flag, x, _floor - 40, 51, 83, Alpha(Color.white, opacity));
        }

        // 00~08은 공중, 09가 착지, 10~11에서 무릎을 편다. 렌더링 외의 상태는 바꾸지 않는다.
        private bool DrawReturn(float age)
        {
            var reduced = _game.Mix.ReduceMotion;
            var t = Clamp01(1 + age / LevelManager.ReturnSeconds);
            var effects = _game.Mix.Enabled(CueTrack.Effects);
            if (effects && _game.CheckpointBeat > 0)
                DrawFlag(reduced ? 1 : SmoothStep(0, 1, (t - .24f) / .76f), age);

            const float recovery = LevelManager.ReturnSeconds / 3;
            if (age >= recovery) return false;
            var left = _canvas.ViewportPoint(new Vector2(_hero - 106, _floor)).x * _w;
            var room = _canvas.ViewportPoint(new Vector2(_hero, _floor - 136)).y;
            var distance = reduced ? 0 : Clamp((left - 10) / _canvas.Scale, 0, 43);
            var height = reduced ? 0 : Clamp(((1 - room) * _h - 28) / _canvas.Scale, 0, 74);
            var arc = 4 * t * (1 - t);
            var x = _hero - distance * arc;
            var y = _floor - height * arc;
            var foot = x - 63;
            var lean = reduced ? 0 : 23 * (1 - SmoothStep(0, 1, (t - .44f) / .44f));
            HeartAnchor = _canvas.ViewportPoint(new Vector2(x - 55 - lean, y - 129));
            _canvas.Dot(foot, _floor + 1, 79 - 28 * arc, 10 - 4 * arc, Alpha(Ink, .29f - .14f * arc));
            _canvas.Light(foot, y - 52, 186, 184, Alpha(Color.white, .33f));
            if (!reduced && effects && t > .12f && t < .96f)
            {
                for (var i = 2; i >= 1; i--)
                {
                    var q = Max(0, t - i * .082f);
                    var trail = 4 * q * (1 - q);
                    Pose("Recover", .75f * q, _hero - distance * trail + 9 * i,
                        _floor - height * trail, (.26f - .08f * i) * arc);
                }
            }
            var frame = reduced ? .78f : .75f + age / (LevelManager.ReturnSeconds + recovery);
            Pose("Recover", frame, x, y);
            if (effects && !reduced && age >= 0)
            {
                var p = age / recovery;
                for (var i = 0; i < 8; i++)
                {
                    var side = (i & 1) == 0 ? 1 : -1;
                    var dust = foot + side * (17 + i * 2 + p * (24 + i * 3));
                    _canvas.Dot(dust, _floor - 3 - (28 + i * 6) * p * (1 - p), 12 - i, 6 - i * .4f,
                        Alpha(i % 3 == 0 ? Gold : Color.white, .82f * (1 - p)), side * (14 * p - 9));
                }
            }
            return true;
        }
    }
}
