using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using System.Collections.Generic;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        private readonly List<Target> _obstacles = new();
        // 발사구의 중심과 난간의 윗면을 해당 그림의 실제 크기에서 구한다.
        private Vector2 RackSize => _canvas.Fit(Images["Journey/Rack"], 253, 210);
        private Vector2 Nest => new(_source - 118, _floor - .684f * RackSize.y + 3);
        private Vector2 TowerSize => _canvas.Fit(Images["Journey/Lookout"], 258, 287);
        private Vector2 Platform => new(_boss - 14, _floor - .606f * TowerSize.y + 6);
        private Vector2 ArcherRelease => Platform + new Vector2(-44, -43);
        private float PierEdge => _boss - 152;
        private bool OnJetty => Score.Level.customBoss == null && !Score.Level.hideTerrain &&
            _game.currentBoss.bossId == "RiverSerpent";
        private Vector2 LookingGlass => new(_boss, _floor - 107);

        // 발사대와 궁수는 보스가 자리를 비워도 남는다. 보스 동작을 바꾼 맵은 원래의 배경만 쓴다.
        private void DrawEmplacement(int first, int last)
        {
            var level = Score.Level;
            if (level.customBoss != null) return;
            var still = _game.Mix.ReduceMotion;
            var boss = _game.currentBoss.bossId;
            var pulse = still ? .4f : 1 - Repeat(_beat, 1);
            var defeated = ShowEnding && Performance.CanFinishBoss && _beat >= Score.FinisherHitBeat;
            switch (boss)
            {
                case "Sparrow":
                    var rack = RackSize;
                    var kick = still || defeated ? 0 : _strike * 4;
                    _canvas.Draw(Images["Journey/Rack"], Nest.x + kick, _floor + 3 - rack.y * .5f,
                        rack.x, rack.y, Color.white, kick * .38f);
                    break;
                case "DrumBoar":
                case "IronRam":
                    DrawArcher(first, last, defeated);
                    break;
                case "BriarTree":
                    if (level.hideTerrain) return;
                    var open = PassedObstacles() * 86;
                    for (var i = 0; i < 3; i++)
                        Body(Images["Journey/Thicket"], _boss + 32 - 118 * i + open, _floor - 41 + i * 10,
                            185 - 18 * i, 0, Alpha(Color.white, .84f));
                    break;
                case "Toadstool":
                    _canvas.Prop(Images["Journey/SpringCap"], _source - 17, _floor + 4, 58, 44 + 4 * pulse,
                        Color.white, grounded: true);
                    break;
                case "RiverSerpent":
                    if (!level.hideTerrain)
                    {
                        // 세로로 긴 창에서도 뒤쪽의 판자가 수면과 물 밑으로 비치지 않게 한다.
                        _canvas.Fill(PierEdge, _floor - 1, _w, _h, new Color32(2, 46, 68, 255));
                        Body(Images["Journey/Pier"], _boss + 85, _floor - 38, 168, 0, Color.white);
                    }
                    break;
                case "StormDrake":
                    if (_pressure?.Motion == HoldMotion.Dive)
                    {
                        Body(Images["Journey/Cloud"], _boss, SkyPoint(_boss, 129).y, 159, 0, Alpha(Color.white, .81f));
                        if (MotionDetails && Retreat(_pressure) > 0)
                            Body(Images["Journey/Thunderbolt"], _boss - 37, _contact - 73, 89, -59,
                                Alpha(Color.white, Sin(PI * Retreat(_pressure))));
                    }
                    break;
                case "SiegeTurtle":
                    if (!level.hideTerrain) DrawBridge();
                    break;
                case "MoonOwl":
                    var moon = SkyPoint(_boss - 18, 131);
                    var shade = _pressure?.Motion == HoldMotion.Owl ?
                        SmoothStep(0, 1, InverseLerp(_pressure.StartBeat, _pressure.ReleaseBeat, _beat)) *
                        (1 - SmoothStep(0, 1, (_beat - _pressure.ReleaseBeat) / .67f)) : 0;
                    if (!_game.Mix.HideFlashes)
                        _canvas.Light(moon.x, moon.y, 265, 265, Alpha(Gold, .63f));
                    _canvas.Dot(moon.x, moon.y, 142, 142, new Color(1, .93f, .71f));
                    if (shade > 0) Body(Images["Journey/Eclipse"], moon.x, moon.y, 166, 0, Alpha(Color.white, shade));
                    break;
                case "SilkWeaver":
                    DrawWeb(defeated);
                    break;
                case "MirrorShade":
                    DrawReflections(defeated);
                    _canvas.Prop(Images["Journey/TallGlass"], LookingGlass.x, _floor + 4, 182, 222, Color.white, grounded: true);
                    var fissure = .15f * PassedObstacles();
                    for (var i = first; i < last; i++)
                    {
                        var t = Score.Launches[i];
                        if (t.Note.mechanic != Mechanic.Split || t.Note.spell != BossSpell.GlassBreak) continue;
                        fissure = Max(fissure, SmoothStep(0, 1, InverseLerp(t.StartBeat, t.Note.HitBeat, _beat)) *
                            (1 - Clamp01(_beat - t.Note.HitBeat)));
                    }
                    if (fissure > 0) Crack(LookingGlass, fissure, .89f);
                    break;
                case "BellWraith":
                    HallOfKnights(first, last, defeated);
                    break;
            }
        }

        private float RoyalStep => HasHangingBell && !Score.Level.hideTerrain ? 56 : 0;
        private Vector2 KnightPost(int index) => new(_source - 320 + (index & 3) * 91, _floor - RoyalStep - 29);

        private void HallOfKnights(int first, int last, bool defeated)
        {
            var bell = Resonator;
            if (RoyalStep > 0)
            {
                // 대기열은 왕좌 앞 단 위에, 달려오는 기사는 그 아래에 둔다.
                var x = KnightPost(0).x + 136;
                var step = Images["Journey/Royal"];
                var height = 377 / Layers.Aspect(step);
                _canvas.Draw(step, x, _floor - RoyalStep + height * .5f, 377, height, new Color(.85f, .89f, 1));
                _canvas.Line(new Vector2(x - 189, _floor - RoyalStep), new Vector2(x + 189, _floor - RoyalStep),
                    3, Alpha(Gold, .82f));
            }
            var strike = 0f;
            var seats = 0;
            var stagger = 0f;
            for (var i = first; i < last; ++i)
            {
                var t = Score.Launches[i];
                if (!defeated && !_missPreview && t.Motion == HoldMotion.Toll && t.State == HitState.Hit)
                {
                    // 되돌아간 울림이 종에 닿을 때 그 아래 갑옷이 무릎을 꿇는다.
                    var age = _beat - t.CounterBeat;
                    stagger = Max(stagger, SmoothStep(0, 1, (age + .26f) / .43f) * (1 - SmoothStep(0, 1, (age - .65f) / .63f)));
                }
                if (t.State == HitState.Skipped || !IsKnight(t) || !t.CanGather) continue;
                // 한 줄의 갑옷 넷이 차례대로 눈을 뜬다. 이미 일어선 기사의 자리에는 빈 갑옷을 겹쳐 놓지 않는다.
                if (_beat >= KnightRises(t) && _beat < t.ReleaseBeat + .6f) seats |= 1 << (t.CastIndex & 3);
                if (t.CastIndex == 0) strike = Max(strike, 1 - Abs(_beat - t.TellBeat) / .46f);
            }
            var end = defeated ? Score.Clock.Duration(Score.FinisherHitBeat, _beat) : 0;
            var still = _game.Mix.ReduceMotion;
            var wave = _pressure?.Motion == HoldMotion.Toll;
            var swing = still ? 0 : Sin(_beat * PI) * (wave ? 12 : 3) - 13 * strike;
            var drop = SmoothStep(0, 1, (end - .05f) / .53f);
            var anchor = new Vector2(bell.x, -8);
            var chainEnd = Vector2.Lerp(bell, new Vector2(bell.x, bell.y * .21f), drop);
            if (!still) chainEnd.x += 36 * Sin(drop * PI);
            Links(anchor, chainEnd, 13, .92f);
            if (!defeated || end < .052f)
            {
                Body(Images["Journey/Bell"], bell.x, bell.y, 109, swing, Color.white);
                // 울림을 한 번 막을 때마다 금이 같은 길이만큼 자란다. 뒤에 노트를 붙여도 이미 낸 금은 그대로다.
                var cracks = Clamp01(PassedObstacles() / TollLimit);
                if (cracks > 0) Crack(bell, cracks, .97f);
                if (wave) RingOut(bell);
                if (strike > 0 && !_game.Mix.HideFlashes && MotionDetails)
                    _canvas.Light(bell.x, bell.y, 145, 135, Alpha(Gold, strike * _glow * .56f));
            }
            else
            {
                if (end < .69f && MotionDetails)
                {
                    Fracture(Images["Journey/Bell"], bell, 112, drop, 1, false);
                    if (drop < .55f) Sparks(bell.x, bell.y, drop / .55f, Gold);
                }
                var rest = Clamp01((end - .53f) / .24f);
                var fall = still ? 1 : drop;
                var wreck = Vector2.Lerp(bell, new Vector2(_boss - 236, _floor - 43), fall * fall);
                if (!still) wreck.y -= Sin(PI * rest) * 16;
                Body(Images["Journey/BrokenBell"], wreck.x, wreck.y, 101, still ? 0 : 126 * (fall - 1),
                    Alpha(Color.white, still ? 1 : SmoothStep(0, 1, (drop - .12f) * 2)));
            }
            for (var slot = 0; slot < 4; ++slot)
            {
                if ((seats & (1 << slot)) != 0 && !defeated) continue;
                var post = KnightPost(slot);
                var down = defeated ? Clamp01((end - .08f - .089f * (3 - slot)) / .49f) : 0;
                if (slot == 3 && !still) down += .39f * stagger;
                var wake = 0f;
                if (!defeated && wave && Score.Level.movement != BattleMovement.Legacy)
                {
                    var from = _pressure.ReleaseBeat + slot * .14f;
                    var lift = SmoothStep(0, 1, (_beat - from) / .42f);
                    wake = lift * (1 - SmoothStep(0, 1, Retreat(_pressure) * 1.48f));
                }
                var wreck = down >= .46f;
                var tint = new Color(.71f, .72f, .91f, defeated ? .91f : .68f);
                var bounce = still || !defeated ? 0 : 17 * Sin(PI * down);
                var kneel = defeated ? 0 : down;
                var standing = wake > .54f && !wreck;
                var blade = standing ? "Journey/KnightAim" : wreck ? "Journey/KnightFall" : "Journey/KnightRest";
                var armor = Images[blade];
                var width = standing ? 87 : 66;
                var rise = standing ? width * .5f / Layers.Aspect(armor) - 29 : 0;
                if (!still) rise += 6 * Sin(PI * wake);
                Body(armor, post.x - bounce - 24 * kneel, post.y + (wreck ? 13 : 0) - bounce + 20 * kneel - rise,
                    width, .79f * bounce - 65 * kneel, tint);
            }
        }

        // 작은 파동과 긴 울림 모두 같은 종채를 쓴다. 손잡이는 항상 천장의 사슬에 매달려 있다.
        private void SwingMallet(Vector2 bell, float width, float lift, float alpha)
        {
            var angle = 4 + lift;
            var center = bell + new Vector2(width * .64f + lift * .73f, width * .12f - lift * 1.16f);
            var grip = center + new Vector2(Cos(angle * Deg2Rad), Sin(angle * Deg2Rad)) * (width * .32f);
            Links(new Vector2(bell.x + width * 1.1f, -6), grip, 11, alpha);
            Body(Images["Journey/Mallet"], center.x, center.y, width * .85f, angle, Alpha(Color.white, alpha));
        }

        private void RingOut(Vector2 bell)
        {
            var age = _beat - _pressure.ReleaseBeat;
            var intensity = age < 0 ? Clamp01(1 + age / .6f) : Clamp01(1 - age / .47f);
            if (intensity <= 0) return;
            var swing = _game.Mix.ReduceMotion ? 0 : (1 - intensity) * 36;
            SwingMallet(bell, 109, swing, Clamp01(intensity * 3));
            if (age > 0 && MotionDetails) KickDust(bell.x - 135 * age, intensity, intensity);
        }

        private void DrawArcher(int first, int last, bool defeated)
        {
            var draw = 0f;
            var loose = false;
            for (var i = first; i < last; ++i)
            {
                var shot = Score.Launches[i];
                if (ShieldBash(shot)) continue;
                if (shot.State == HitState.Skipped || shot.Note.IsHold || shot.BracedBy != null ||
                    !shot.Note.Required) continue;
                var age = _beat - shot.ReleaseBeat;
                if (age is >= 0 and <= .27f) loose = true;
                if (age < 0) draw = Max(draw, Clamp01(1 + age / .57f));
            }
            var stage = Platform;
            var tower = TowerSize;
            _canvas.Draw(Images["Journey/Lookout"], stage.x, _floor + 3 - tower.y * .5f, tower.x, tower.y,
                new Color(.88f, .84f, .79f));
            if (defeated) return;
            var archer = Images[loose ? "Journey/BowLoose" : draw > .28f ? "Journey/BowDraw" : "Journey/BowReady"];
            var recoil = _game.Mix.ReduceMotion ? 0 : loose ? -7 : 6 * draw;
            _canvas.Prop(archer, stage.x + recoil, stage.y + 2, 94, 82, Color.white, grounded: true);
        }

        private float PassedObstacles()
        {
            var count = 0f;
            foreach (var target in _obstacles)
            {
                if (target.Note.EndBeat > _beat) break;
                if (target.Cleared && !_missPreview)
                    count += SmoothStep(0, 1, (_beat - target.Note.EndBeat) / .78f);
            }
            return count;
        }

        private void DrawBridge()
        {
            var raised = 1 - Clamp01(PassedObstacles() / Max(1, _obstacles.Count));
            var hinge = new Vector2(_source - 56, _floor + 9);
            var angle = raised * 32;
            var direction = new Vector2(Cos(angle * Deg2Rad), Sin(angle * Deg2Rad));
            var tip = hinge - BridgeSpan * direction;
            var center = (tip + hinge) * .5f;
            Strand(tip, WinchCenter, 5, .69f, false);
            _canvas.Line(new Vector2(WinchCenter.x + 6, _floor + 1), WinchCenter, 15, Alpha(Ink, .86f));
            if (_pressure?.Motion != HoldMotion.Harpoon)
                Body(Images["Journey/Winch"], WinchCenter.x, WinchCenter.y, 77, 0, Color.white);
            _canvas.Prop(Images["Journey/Deck"], center.x, center.y, 253, 62, Color.white, angle);
        }

        private void BrazierFire()
        {
            var held = _pressure?.Motion == HoldMotion.Fire;
            var age = float.PositiveInfinity;
            foreach (var t in _obstacles)
            {
                if (t.Note.EndBeat > _beat) break;
                if (t.State is HitState.Skipped or HitState.Hit && !_missPreview)
                    age = _beat - t.Note.EndBeat;
            }
            // 화로에 남은 재 위로 여우가 등불을 옮긴다. 다음 불씨가 날아오면 불길도 되살아난다.
            var outCold = ShowEnding && Performance.CanFinishBoss && _beat >= Score.FinisherHitBeat;
            var heat = outCold ? 0 : SmoothStep(0, 1, (age - .33f) / 1.16f);
            var tilt = held && !_game.Mix.ReduceMotion
                ? -23 * (1 - _pressure.Remaining(_pressure.Note.HitBeat - _beat)) * (1 - SmoothStep(0, 1, Retreat(_pressure))) : 0;
            var key = heat < .1f ? "Journey/HearthAsh" : heat < .78f ? "Journey/HearthEmber" : "Journey/CoalPan";
            var h = heat < .78f ? 54 : held ? 81 - 13 * Clamp01(_beat - _pressure.Note.HitBeat) : 79;
            _canvas.Prop(Images[key], Brazier.x, _floor, 79, h, Color.white, tilt, grounded: true);
            if (!_game.Mix.Enabled(CueTrack.Effects) || _game.Mix.HideFlashes) return;
            if (MotionDetails && _carried && age is > .22f and < 1.32f)
            {
                var p = Clamp01((age - .22f) / 1.1f);
                var light = Vector2.Lerp(_campGrip, Brazier, p) - new Vector2(0, 29 * Sin(p * PI));
                _canvas.Light(light.x, light.y, 32, 39, Alpha(Warm, .78f));
            }
            _canvas.Light(Brazier.x, Brazier.y, 98, 84, Alpha(Warm, .81f * heat));
        }

        private void DrawFooting()
        {
            if (Score.Level.customBoss != null) return;
            if (_game.currentBoss.bossId == "BeaconFox")
            {
                BrazierFire();
                return;
            }
            if (!OnJetty) return;
            // 판자 끝을 교각에 걸치고 물 그림의 흰 포말을 수면에 맞춘다. 파도 탄과 배경을 구분한다.
            var river = Images["Journey/River"];
            var aspect = Layers.Aspect(river);
            var h = Max(Clamp(.33f * _h + 52, 188, 238), (_w - PierEdge + 196) / aspect);
            var width = h * aspect;
            var swell = _game.Mix.ReduceMotion ? 0 : Sin(PI * _beat);
            _canvas.Draw(river, PierEdge + width * .5f + swell * 4, _floor + h * .332f + 2 * swell,
                width, h, Color.white);
            RiverFoam(PierEdge, _floor + 7);
            var pier = Images["Journey/Pier"];
            var foot = _canvas.Fit(pier, 397, Max(166, _h * .26f + 17));
            _canvas.Draw(pier, PierEdge - .285f * foot.x, _floor + foot.y * .482f, foot.x, foot.y, Color.white);
        }
    }
}
