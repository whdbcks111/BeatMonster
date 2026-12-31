using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        private readonly StageLayer _bladeLock = PixelFxSheet.BladeLock();

        // 맞댈 때는 앞쪽 선을 한 톤 낮추고 밀려나며 지운다. 남은 길이는 플레이어의 검에만 표시한다.
        private float HoldOpacity(Target target)
        {
            if (Released(target)) return target.State == HitState.Missed ? 0 : .72f * SmoothStep(1, 0, Retreat(target) * 4);
            if (target.State != HitState.Holding) return 1;
            return SmoothStep(1, .72f, (_beat - target.ContactBeat) / .23f);
        }

        private static BattleCanvas.Brush HoldBrush(float width, float opacity, bool downward = false) =>
            new(3, width, 0, holdOpacity: opacity, downward: downward);

        private void DrawBladeEdge(float progress, float alpha)
        {
            // Hold 원화에서 잰 칼날의 양 끝을 잇는다. 남은 길이에 따라 선이 손잡이 쪽으로 짧아진다.
            const float angle = -55;
            var hilt = new Vector2(_hero - 12, _contact + 16);
            var tip = new Vector2(_hero + 16, _contact - 24);
            var end = Vector2.Lerp(tip, hilt, progress);
            var center = (hilt + end) * .5f;
            var length = 49 * (1 - progress);
            var fade = alpha * SmoothStep(0, 1, length / 5);
            var side = new Vector2(-5.8f, -4);
            var edge = center + side;
            _canvas.Dot(edge.x, edge.y, length, 6, Alpha(new Color(.51f, .22f, 1), .91f * fade), angle);
            _canvas.Dot(edge.x, edge.y, length, 1.7f, Alpha(new Color(1, .94f, 1), .96f * fade), angle);
        }

        // 탄 위에 칼을 그린다. 양손은 물러나도 날이 맞닿는 자리는 고정한다.
        private void DrawHold(Target target)
        {
            var n = target.Note;
            var elapsed = Max(0, _beat - n.HitBeat);
            var halfBeat = Repeat(elapsed * 2, 1);
            var still = _game.Mix.ReduceMotion;
            var muted = _game.Mix.HideFlashes;
            var alpha = (_game.Mix.DimNotes ? .38f : 1) * (muted ? .63f : 1);
            var progress = Clamp01(elapsed / n.durationBeats);
            var weapon = n.HeldWeapon(_game.currentBoss.bossId);
            var move = target.Motion;
            var electric = move == HoldMotion.Dive || move == HoldMotion.None && weapon == Skin.Snake;
            var pulse = still || muted ? .34f : .5f + .5f * Cos(2 * PI * halfBeat);
            var pressure = still ? 1 : .87f + .23f * pulse + .15f * progress;
            var rim = move switch
            {
                HoldMotion.Jelly => new Color(.29f, .97f, .48f),
                HoldMotion.Water or HoldMotion.Owl => new Color(.23f, .84f, 1),
                HoldMotion.Toll or HoldMotion.Silk or HoldMotion.Reflection => new Color(.83f, .49f, 1),
                HoldMotion.Boulder => new Color(.57f, .59f, .63f),
                HoldMotion.Root => new Color(.7f, .32f, .10f),
                _ => electric ? Cold : Warm
            };
            var hot = muted ? rim : electric || move is HoldMotion.Water or HoldMotion.Owl or HoldMotion.Jelly
                ? new Color(.87f, 1, 1) : new Color(1, .97f, .72f);

            var effects = _game.Mix.Enabled(CueTrack.Effects);
            if (effects && !muted)
                _canvas.Light(_hero, _contact, 77 * pressure, 65 * pressure, Alpha(rim, .73f * _glow * alpha));
            DrawBladeEdge(progress, alpha);
            Pose("Hold", still ? .5f : halfBeat, _hero, _floor);
            if (target.FirstCut != null) CutWhileBraced(target);
            if (!effects) return;
            // 두 무기가 맞닿은 순간부터 곡 시간으로 계산한다. 정지나 편집기 탐색 뒤에 이전 불꽃이 남지 않는다.
            var age = Max(0, Score.Clock.Duration(target.ContactBeat, _beat));
            var index = still || muted ? 0 : FloorToInt(age * _bladeLock.framesPerSecond) % _bladeLock.frames;
            var uv = _bladeLock.FrameUV(index);
            var size = 60 * pressure;
            _canvas.Draw(Images[_bladeLock.source], _hero, _contact, size, size, Alpha(hot, alpha),
                frame: new Vector4(uv.x, uv.y, uv.width, uv.height));
            if (still) return;

            if (move is HoldMotion.Jelly or HoldMotion.Water or HoldMotion.Fire or HoldMotion.Toll
                or HoldMotion.Root or HoldMotion.Boulder or HoldMotion.Owl)
                ContactFragments(move, age, alpha, hot, rim);
            else
                HoldSparks(weapon, age, alpha, hot, rim);
            // 보조 타격이 울릴 때 칼끝에서 두 줄기씩 튄다. 손을 늦게 댄 경우에는 접촉 전의 불티를 그리지 않는다.
            var accent = FloorToInt(elapsed * 2);
            if (!muted && _beat >= n.HitBeat && (accent == 0 || n.HasHoldAccent(accent)) &&
                n.HitBeat + accent * .5f >= target.InputBeat - .001f)
            {
                var turn = accent % 2 == 0 ? 1 : -1;
                var basePoint = new Vector2(_hero, _contact);
                var side = electric ? 16 : 26;
                var travel = 1 - (1 - halfBeat) * (1 - halfBeat);
                for (var i = -1; i <= 1; i += 2)
                {
                    var ray = new Vector2(side * i + turn * 13, i == turn ? -82 : 45);
                    var tip = basePoint + ray * (.17f + .82f * travel);
                    var tail = basePoint + ray * (.87f * travel);
                    _canvas.Line(tail, tip, 4 - 2 * halfBeat, Alpha(hot, alpha * (1 - halfBeat)));
                }
            }
            for (var i = 0; i < 4; i++)
            {
                var p = Repeat(age * (2.7f + i * .25f) + .25f * i, 1);
                if (p > age * 3.5f) continue;
                var height = (i % 2 == 0 ? 7 : 16) * p * (2 - p);
                _canvas.Dot(_hero - 97 - 43 * p, _floor - height, 9 + p * 14, 3 + 8 * p,
                    Alpha(Color.white, alpha * .57f * (1 - p)), -9);
            }
        }

        // 흙과 물방울은 아래로, 불씨는 위로 흩어진다. 불티의 나이는 실제 접촉 시점부터 센다.
        private void ContactFragments(HoldMotion move, float age, float alpha, Color hot, Color rim)
        {
            var splash = move is HoldMotion.Water or HoldMotion.Jelly;
            var rock = move is HoldMotion.Root or HoldMotion.Boulder;
            var breath = move is HoldMotion.Owl or HoldMotion.Fire;
            var count = move is HoldMotion.Fire or HoldMotion.Water ? 6 : 10;
            for (var i = 0; i < count; ++i)
            {
                var life = (rock ? .42f : .27f) + .11f * Repeat(i * .71f, 1);
                var u = age / life + i * .618f;
                var p = Repeat(u, 1);
                if (age < p * life) continue;
                var seed = Repeat(Floor(u) * .317f + i * .456f, 1);
                var dx = Lerp(-33, 72, seed);
                var dy = i % 3 == 0 ? 27 : -(rock ? 118 : 78) * (.69f + .6f * seed);
                var gravity = breath ? -31 : rock ? 177 : splash ? 94 : 12;
                var height = (dy + gravity * p) * p;
                if (height > 44) height = 44 - .38f * (height - 44);
                var x = _hero + dx * p;
                var y = _contact + height;
                var tone = Color.Lerp(hot, rim, Clamp01(p * 1.3f));
                var tint = Alpha(tone, alpha * (1 - p * p));
                var radius = (rock ? 8 : 6) * (1 - .58f * p);
                if (rock)
                {
                    _canvas.Dot(x, y, radius + 3, radius + 1, Alpha(Ink, tint.a), 197 * p);
                    _canvas.Dot(x, y, radius, radius * .77f, tint, 197 * p);
                }
                else
                {
                    var arc = Atan2(dy + 2 * gravity * p, dx) * Rad2Deg;
                    var length = splash ? 1.73f : move == HoldMotion.Toll ? 3.3f : 2.5f;
                    _canvas.Dot(x, y, radius * length, radius * (splash ? 1 : .58f), tint, arc);
                    if (splash) _canvas.Dot(x, y - radius * .31f, radius * .72f, radius * .35f, Alpha(hot, tint.a));
                }
            }
        }

        private void HoldSparks(Skin weapon, float age, float alpha, Color hot, Color rim)
        {
            var chain = weapon == Skin.Cable;
            var wood = weapon == Skin.Lance;
            var electric = weapon == Skin.Snake;
            var origin = new Vector2(_hero, _contact);
            // 불티마다 수명과 발사 시점을 달리해서 한꺼번에 사라지지 않게 한다.
            for (var i = 0; i < 11; i++)
            {
                var lifetime = (chain ? .35f : electric ? .14f : .22f) + .083f * Repeat(i * .38f, 1);
                var time = age / lifetime + .618f * i;
                var p = Repeat(time, 1);
                if (age < p * lifetime - .001f) continue;
                var seed = Repeat(.413f * Floor(time) + i * .721f, 1);
                var down = i % 3 == 1;
                // 위로 튀는 조각은 캐릭터의 얼굴을 지나지 않게 한다.
                var x = down ? (seed - .38f) * 108 : Lerp(-26, wood ? 86 : 63, seed);
                var y = (down ? 48 : -82) * (.86f + .46f * Repeat(i * .73f + seed, 1));
                if (chain) y = down ? 38 : -101 - 39 * seed;
                var gravity = chain ? 111 : electric ? 0 : 14;
                var offset = new Vector2(x * p, p * (y + gravity * p));
                var tangent = new Vector2(x, y + 2 * gravity * p).normalized;
                var tint = Color.Lerp(hot, rim, p);
                var opacity = alpha * Clamp01((1 - p) * 2.3f);
                var width = (chain ? 4.7f : wood ? 2.55f : 3.2f) * (1 - p * .51f);
                var length = (wood ? 22 : chain ? 9 : 17) * (1 - p * .63f);
                if (offset.y > 46)
                {
                    offset.y = 46 - .32f * (offset.y - 46);
                    tangent.y = -tangent.y;
                }
                var head = origin + offset;
                var tail = head - tangent * Min(length, offset.magnitude);
                if (electric && i % 3 == 0)
                {
                    // 용의 비늘을 스칠 때 검에서 짧게 전기가 뻗는다.
                    var bend = origin + offset * .55f + new Vector2(8, 2);
                    _canvas.Line(origin, bend, width, Alpha(rim, opacity));
                    tail = bend;
                }
                _canvas.Line(tail, head, width, Alpha(tint, opacity));
                if (i % 2 == 0)
                    _canvas.Dot(head.x, head.y, 2.1f * width, width * 1.35f, Alpha(hot, opacity), seed * 180);
            }
        }
    }
}
