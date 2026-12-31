using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        // 원화의 투명 여백까지 포함한 북 가죽, 실을 쥔 손과 등불 중심이다.
        // 보스의 반동과 화면비 보정까지 끝난 뒤 그 프레임의 그림을 기준으로 위치를 잡는다.
        private Vector2 _campGrip;
        private bool _carried;
        private Vector2 WinchCenter => SkyPoint(_boss + 21, 143);

        private void ReadyCampTool(Target next, Vector2 center, float w, float h, float angle, bool crouch, bool striking)
        {
            var boss = _game.currentBoss.bossId;
            _carried = Score.Level.customBoss == null && _fx.Animation == null;
            Vector2 point;
            switch (boss)
            {
                case "DrumBoar":
                    point = striking ? new Vector2(.414f, .72f) : crouch ? new Vector2(.34f, .625f) : new Vector2(.355f, .65f);
                    break;
                case "SilkWeaver":
                    point = striking ? new Vector2(.165f, .68f) : crouch ? new Vector2(.37f, .66f) : new Vector2(.32f, .78f);
                    break;
                case "BeaconFox":
                    point = striking ? new Vector2(.12f, .804f) : crouch ? new Vector2(.18f, .238f) : new Vector2(.149f, .548f);
                    break;
                default:
                    _carried = false;
                    point = Vector2.zero;
                    break;
            }
            if (_carried)
            {
                var right = new Vector2(Cos(angle * Deg2Rad), Sin(angle * Deg2Rad));
                var down = new Vector2(-right.y, right.x);
                _campGrip = center + right * ((point.x - .5f) * w) + down * ((point.y - .5f) * h);
            }

            if (next == null || !next.Note.IsGuard || next.Note.spell is not
                (BossSpell.LampRelay or BossSpell.PaperFlock or BossSpell.NightSignal)) return;
            var hand = _carried && boss == "BeaconFox";
            var lantern = hand ? _campGrip : SkyPoint(_source + 14, 121);
            var alpha = SmoothStep(0, 1, InverseLerp(next.StartBeat, next.StartBeat + .31f, _beat));
            if (_game.Mix.DimNotes) alpha *= .33f;
            if (_game.Mix.Enabled(CueTrack.Effects) && !_game.Mix.HideFlashes)
                _canvas.Light(lantern.x, lantern.y, 116, 99, Alpha(Cold, alpha * .81f * _glow));
            _canvas.Prop(Images["Journey/NightLamp"], lantern.x, lantern.y, hand ? w * .235f : 34,
                hand ? h * .311f : 53, Alpha(Color.white, alpha), hand ? angle : 0);
        }

        // 북은 멧돼지의 손에 남기고, 시위와 실은 한 발씩 놓는다.
        private void DrawCampWeapon(Target shot, Vector2 at, Color tint, float build, float fade)
        {
            var spell = shot.Note.spell;
            var last = shot.NextInCast == null;
            var first = shot.FirstInCast ?? shot;
            var still = _game.Mix.ReduceMotion;
            var pull = still ? 0 : shot.WindBack(_beat);
            var anchor = SkyPoint(_source - 76, 10) + StageOffset(shot);
            var opacity = tint.a;
            switch (spell)
            {
                case BossSpell.RimCall:
                case BossSpell.DrumRoll:
                case BossSpell.DrumBreak:
                case BossSpell.CymbalEcho:
                    if (!last) return;
                    var press = 0f;
                    for (var t = first; t != null; t = t.NextInCast)
                    {
                        // 두 박 전에 눌렸다가 발사할 때 한 번 더 울린다.
                        var accent = Max(t.WindBack(_beat), 1 - Abs(_beat - t.ReleaseBeat) / .28f);
                        press = Max(press, accent);
                    }
                    if (still) press = 0;
                    if (_carried && _game.currentBoss.bossId == "DrumBoar")
                    {
                        if (press > 0 && _game.Mix.Enabled(CueTrack.Effects) && !_game.Mix.HideFlashes)
                            _canvas.Light(_campGrip.x, _campGrip.y, 99, 50, Alpha(Gold, opacity * press * _glow));
                    }
                    else if (_game.currentBoss.bossId != "DrumBoar")
                    {
                        var drum = Images["Journey/WarDrum"];
                        Body(drum, anchor.x, anchor.y + 13 + 6 * press, 47 * build, 0, tint);
                    }
                    break;
                case BossSpell.CrossStitch:
                case BossSpell.Shuttle:
                case BossSpell.RibbonKnot:
                    var held = _carried && _game.currentBoss.bossId == "SilkWeaver";
                    var bobbin = held ? _campGrip : anchor + new Vector2(40, 9);
                    var bent = Vector2.Lerp(bobbin, at, .51f);
                    bent.y += 18 * (1 - pull);
                    Strand(bobbin, bent, 3, opacity * .75f, true);
                    Strand(bent, at, 3, opacity * .75f, true);
                    if (last && !held)
                        Body(Images["Journey/SilkTie"], bobbin.x, bobbin.y, 37 * build,
                            still ? 0 : 15 * Sin(PI * (_beat - first.FirstRelease)), tint);
                    break;
                case BossSpell.LampRelay:
                case BossSpell.PaperFlock:
                case BossSpell.NightSignal:
                case BossSpell.LeafFall:
                    if (!MotionDetails || _game.Mix.HideFlashes) return;
                    var source = _carried && _game.currentBoss.bossId == "BeaconFox" ? _campGrip : anchor;
                    var split = Repeat(_beat + shot.CastIndex * .35f, 1);
                    var point = Vector2.Lerp(source, at, split);
                    var burn = shot.Note.IsGuard ? Cold : Warm;
                    _canvas.Light(point.x, point.y - 16 * Sin(PI * split), 34, 29, Alpha(burn, opacity * .7f));
                    break;
                case BossSpell.BoltRain:
                case BossSpell.IronRain when !shot.Note.IsGuard:
                    if (!last) return;
                    var yoke = new Vector2(_boss - 39, _floor - 116);
                    var notch = yoke + new Vector2(30 + 29 * pull, 0);
                    _canvas.Line(yoke + new Vector2(21, -32), notch, 2, Alpha(Gold, opacity));
                    _canvas.Line(yoke + new Vector2(-4, 23), notch, 2, Alpha(Gold, opacity));
                    break;
                case BossSpell.Counterweight:
                    Strand(WinchCenter, at, 4, opacity * .76f, false);
                    break;
            }
        }

        // 발사한 구슬이 실제로 도르래에 닿을 때만 줄 길이를 바꾼다. 되감아도 같은 상태를 그린다.
        private void DrawWinch(Target first)
        {
            var state = Performance.ShieldAt(first, _beat);
            if (state.total == 0) return;
            var age = _beat - state.lastImpact;
            var cleared = state.returned == state.total && !_missPreview;
            var fade = cleared ? 1 - Clamp01(age / .66f) :
                1 - Clamp01((_beat - state.finalBeat - Target.ReturnBeats) / .85f);
            var alpha = Charge(first, _beat) * fade * (_game.Mix.DimNotes ? .33f : 1);
            if (alpha <= .001f) return;
            var center = WinchCenter;
            var bounce = _game.Mix.ReduceMotion ? 0 : 1 - Clamp01(age / .4f);
            var length = 12 + 22 * state.returned;
            var end = center + new Vector2(-25 - length, 19 + .22f * length);
            Strand(center, end, 6, alpha, false);
            Body(Images["Journey/Winch"], center.x + bounce * 7, center.y, 85,
                bounce * 16 + (cleared && !_game.Mix.ReduceMotion ? (1 - fade) * 54 : 0),
                Alpha(Color.white, alpha));
        }

        private void Strand(Vector2 from, Vector2 to, float width, float alpha, bool silk)
        {
            if (alpha <= .001f || (to - from).sqrMagnitude < 4) return;
            var fiber = silk ? new Color(.89f, .93f, 1) : new Color(.94f, .67f, .32f);
            _canvas.Line(from, to, width + 2.3f, Alpha(Ink, alpha));
            _canvas.Line(from, to, width, Alpha(fiber, alpha));
        }
    }
}
