using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;
using Brush = _02.Scripts.Level.BattleCanvas.Brush;
using ProjectileData = _02.Scripts.Manager.Note;

namespace _02.Scripts.Level
{
    internal sealed partial class BattleStage
    {
        // 타임라인도 전투의 무기와 자르기 영역을 쓴다. 단타 그림 비교 옵션은 전투 화면에만 적용한다.
        internal Texture2D TimelineImage(ProjectileData note, out Rect uv)
        {
            var clip = CustomNote(note);
            if (clip != null)
            {
                uv = clip.FrameUV(NoteFrame(clip, note, note.HitBeat));
                return Images.Picture(clip);
            }
            var image = Art(note, false);
            uv = _originalCrops.TryGetValue(image, out var crop)
                ? new Rect(crop.x, crop.y, crop.z, crop.w)
                : new Rect(0, 0, 1, 1);
            return Layers.TimelineImage(image, note.HitBeat, ref uv);
        }

        private Texture2D Art(ProjectileData note, bool compareSprites = true)
        {
            // 판독 시험에서는 단타의 그림만 통일한다. 타이밍과 긴 탄의 진행 표시는 그대로 둔다.
            var compare = _game.Mix.CompareSprite;
            if (compareSprites && _game.isLevelEditor && note.Required && !note.IsHold && !string.IsNullOrEmpty(compare) &&
                _art.TryGetValue(compare, out var test)) return test;
            if (note.IsHold) return LongHead(note);
            var custom = CustomNote(note);
            if (custom != null) return Images.Picture(custom);
            var key = SpellKey(note, Score);
            if (key != null) return Images[key];
            string name = note.skin switch
            {
                Skin.Slime or Skin.Snake => "SlimeBall",
                Skin.Sword or Skin.Mushroom => "MiniMushroomWarrior",
                Skin.Stone or Skin.Cable => "Stone",
                Skin.Lance => "SlimeArrow",
                _ => null
            };
            if (name != null && _art.TryGetValue(name, out var image)) return image;
            return _game.currentBoss.noteMap[note.noteType].spriteRenderer.sprite.texture;
        }

        // 투명 여백을 뺀 그림 영역. 실제 표시 폭과 판정 여유가 같은 단위를 쓰게 한다.
        private static Vector4 Crop(string name) => name switch
        {
            "SlimeBall" => new Vector4(.285f, .28f, .44f, .43f),
            "SlimeArrow" => new Vector4(.06f, .164f, .621f, .65f),
            "MiniMushroomWarrior" => new Vector4(.315f, 0, .61f, .88f),
            "MushroomPoison" => new Vector4(.195f, .27f, .68f, .46f),
            "Stone" => new Vector4(.134f, .154f, .731f, .702f),
            "Flower" => new Vector4(.08f, .1f, .84f, .8f),
            _ => new Vector4(0, 0, 1, 1)
        };

        private void Body(Texture2D img, float x, float y, float width, float angle, Color color,
            Brush brush = default, float squash = 1, ProjectileData note = null)
        {
            // Texture.name을 매 프레임 읽으면 탄 하나마다 새 문자열이 생긴다.
            if (!_originalCrops.TryGetValue(img, out var rect)) rect = new Vector4(0, 0, 1, 1);
            var clip = note != null ? CustomNote(note) : null;
            if (clip != null && img == Images.Picture(clip))
                rect = clip.Frame(NoteFrame(clip, note, _beat));
            var height = Abs(width) / Layers.Aspect(img, rect);
            _canvas.Draw(img, x, y, width * squash, height / squash, color, angle, brush, rect);
        }

        private Vector2 Point(Target target, float left)
        {
            var q = Max(0, left);
            if (target.Motion != HoldMotion.None) return PressurePoint(target, q);
            if (ShieldBash(target))
                return Vector2.Lerp(new Vector2(_hero, _contact), new Vector2(_boss - 79, _contact - 4), target.Remaining(q));
            if (target.ReboundFrom != null || target.ReboundTo != null && target.Note.spell == BossSpell.Pendulum)
                return ReturnPoint(target, q);
            if (target.CanGather) return SpellPoint(target, q);
            var u = target.Remaining(q);
            var lift = target.Lift(q);
            switch (target.Note.mechanic)
            {
                case Mechanic.Split:
                    var bomb = target.Note.spell == BossSpell.Shrapnel;
                    lift += bomb ? Lerp(131, 104, u) :
                        (target.FirstFragment != null ? 82 : 36) * (1 - u);
                    u = Lerp(bomb ? .62f : .53f, 1, u);
                    break;
                case Mechanic.Fragment when target.Parent != null:
                    if (target.Parent.Note.spell == BossSpell.Shrapnel)
                    {
                        // 하나의 폭발점에서 위, 정면, 아래로 벌어진다. 파편마다 제 판정 박에 검에 닿는다.
                        var branch = 1 - target.FragmentIndex % 3;
                        lift = 131 * u + branch * Sin(PI * u) * 67 * target.Note.height;
                        u *= .62f;
                        break;
                    }
                    if (SpellPreset.Fragments(target.Parent.Note.spell) == 0)
                    {
                        // 직접 만든 조각도 한 점에서 출발한다. 선택한 곡선과 높이는 그대로 더한다.
                        var lane = target.FragmentIndex % 2 == 0 ? 1 : -1;
                        lift += 82 * u + lane * Sin(PI * u) * 44 * target.Note.height;
                    }
                    else if (SpellPreset.Fragments(target.Parent.Note.spell) == 2)
                    {
                        var lane = target.FragmentIndex % 2 == 0 ? 1 : -1;
                        lift = 82 * u + lane * Sin(PI * u) * (lane > 0 ? 64 : 46) * target.Note.height;
                    }
                    else lift += 36 * u;
                    u *= .53f;
                    break;
                case Mechanic.Break when target.Parent != null:
                    u = .15f * Sin(PI * u);
                    lift *= .53f;
                    break;
                case Mechanic.Decoration:
                    u = .19f + .81f * u;
                    lift += 95;
                    break;
            }
            var at = new Vector2(Lerp(_hero, _source, u), Lerp(StrikeY(target), _contact, u) - lift);
            if (Score.Level.customBoss == null && target.Note.skin == Skin.Boss &&
                target.Note.mechanic == Mechanic.Normal && target.Note.spell == BossSpell.Bolt)
            {
                var source = _game.currentBoss.bossId switch
                {
                    "Sparrow" => Nest,
                    "DrumBoar" or "IronRam" => ArcherRelease,
                    "BeaconFox" => Brazier,
                    "SiegeTurtle" => new Vector2(_boss - 54, _floor - 117),
                    "MirrorShade" => LookingGlass,
                    "RiverSerpent" => new Vector2(_boss - 42, _floor - 21),
                    _ => new Vector2(_source, _contact)
                };
                at += (source - new Vector2(_source, _contact)) * u;
            }
            return q > target.Lead && target.HasTell ? DrawPosition(target, at, target.Note.HitBeat - q) : at;
        }

        private float ProjectileScale(Target target, float beat)
        {
            var note = target.Note;
            var left = note.HitBeat - beat;
            var grow = left <= target.Lead ? 1 :
                Lerp(.32f, 1, Clamp01((beat - target.StartBeat) / Max(.01f, note.windupBeats)));
            var windBack = target.WindBack(beat);
            if (target.HasTell && left > target.Lead)
            {
                // 앞뒤 탄을 셀 수 있도록 대열을 일찍 펼친다. 당기는 동작과 이탈은 같은 자리에서 잇는다.
                var formed = SmoothStep(0, 1, InverseLerp(target.StartBeat,
                    Min(target.StartBeat + .42f, target.TellBeat), beat));
                grow = Lerp(.30f, .88f, formed) + .12f * SmoothStep(0, 1, 1 + (target.Lead - left) / .27f);
            }
            return note.size * grow * (1 + (_game.Mix.ReduceMotion ? .08f : .27f) * windBack);
        }

        private float CogHole => Layers.HasReplacements && Layers.CustomCog ? 0 : .17f;

        // 두 박의 중간을 넘기면 J는 심에 더 가깝다. 놓친 날이 돌아오는 심과 다시 합쳐 보이지 않게 한다.
        private float ShellOpacity(Target shell)
        {
            var progress = (_beat - shell.Note.HitBeat) / shell.OtherCut.Lead;
            return SmoothStep(1, 0, (progress - .5f) * 2);
        }

        private void Projectile(Target target)
        {
            if (CogPair(target, _game.currentBoss.bossId))
            {
                // 먼저 날을 그리고 그 위에 심을 한 번만 그린다. 중간부터 재생하면 남은 심만 처리한다.
                var shell = target.Parent ?? target;
                if (shell.State != HitState.Skipped && _beat <= shell.VisibleThrough)
                {
                    if (target != shell) return;
                    DrawProjectile(shell);
                    var core = shell.OtherCut;
                    if (core.State != HitState.Skipped && _beat >= core.StartBeat)
                        DrawProjectile(core);
                    return;
                }
            }
            if (target.State == HitState.Waiting && target.Parent?.Note.mechanic == Mechanic.Armor &&
                target.Parent.State == HitState.Waiting) return;
            DrawProjectile(target);
        }

        // 같은 물체가 튕겨 돌아올 때는 이전 타가 끝나야 다음 키가 보인다.
        internal bool TryTutorialAnchor(Target target, out Vector2 anchor)
        {
            anchor = default;
            if (target.State != HitState.Waiting || _beat < target.StartBeat ||
                target.ReboundFrom != null && _beat < target.FlightStartBeat ||
                target.Parent?.Note.mechanic == Mechanic.Armor && target.Parent.State == HitState.Waiting)
                return false;

            var note = target.Note;
            var left = note.HitBeat - _beat;
            var point = Point(target, left);
            if (left < 0) point.x -= LateSlip(target, _beat);
            // 버티기 좌표는 긴 탄의 앞 끝이다. 매듭과 조각은 각각의 그림 중심을 따른다.
            if (note.IsHold) point.x += 32;
            point.y -= target.BracedBy != null ? 23 : note.IsHold && target.FirstCut == null ? 62 : 35 * note.size;
            anchor = _canvas.ViewportPoint(point);
            return true;
        }

        private void DrawProjectile(Target target)
        {
            var note = target.Note;
            var left = note.HitBeat - _beat;
            // 이어 받는 무기는 앞 타가 검에 닿는 순간부터 한 개만 그린다.
            if (target.ReboundFrom != null && _beat < target.FlightStartBeat) return;
            if (!note.Required && left < 0)
            {
                if (note.mechanic == Mechanic.Split && left > -.41f)
                {
                    var center = Point(target, 0);
                    var burst = -left / .41f;
                    if (note.spell == BossSpell.Shrapnel && _game.Mix.Enabled(CueTrack.Effects) &&
                        !_game.Mix.HideFlashes && !_game.Mix.ReduceMotion)
                        Body(Images["Journey/Blast"], center.x, center.y, 78 + burst * 68, -12,
                            Alpha(Color.white, .83f * (1 - burst)));
                    Sparks(center.x, center.y, burst, Warm);
                }
                return;
            }
            if (target.State is HitState.Hit or HitState.Missed && _beat >= target.ReactionBeat)
            {
                Reaction(target);
                return;
            }
            if (target.ReboundTo != null && left < 0) return;
            var lockBlade = target.State == HitState.Holding && _beat >= target.ContactBeat;
            var p = Point(target, lockBlade ? 0 : left);
            if (left < 0 && !lockBlade) p.x -= LateSlip(target, _beat);
            if (_game.Mix.ShowPaths && note.Required && !lockBlade)
            {
                for (var i = 1; i < 12; i++)
                {
                    var dot = Point(target, i * (note.HitBeat - target.FlightStartBeat) / 12);
                    _canvas.Dot(dot.x, dot.y, 4, 4, Alpha(Ink, .45f));
                }
            }

            if (ShieldBash(target))
            {
                if (_game.Mix.HideFlashes || _beat >= target.ReleaseBeat) return;
                _canvas.Light(p.x, p.y, 131, 117, Alpha(Cold, .82f * _glow * Charge(target, _beat)));
                return;
            }
            var core = note.mechanic == Mechanic.Break && CogPair(target, _game.currentBoss.bossId);
            var s = core ? note.size : ProjectileScale(target, _beat);
            var alpha = _game.Mix.DimNotes ? .38f : 1;
            if (Linked(target))
            {
                if (target.ReboundFrom != null) s = note.size;
                NoteParticles(CustomNote(note), target, left, s, alpha);
                DrawReturningWeapon(target, p, left, s, alpha);
                return;
            }
            if (!core && target.Path == Flight.Dart && !note.IsHold && note.Required)
            {
                // 준비 중에는 보스의 손에서 모이고, 실제로 날아가는 동안에만 짧은 속도선을 남긴다.
                if (left > target.Lead) QuickDraw(target, p, s, alpha);
                else if (left > 0 && left <= target.Lead && !_game.Mix.ReduceMotion && _game.Mix.Enabled(CueTrack.Effects))
                {
                    var tail = Vector2.ClampMagnitude(Point(target, target.Lead) - p, 86);
                    var tint = note.IsGuard ? Cold : Warm;
                    if (tail.sqrMagnitude > 36)
                    {
                        _canvas.Line(p, p + tail, 6 * s, Alpha(tint, alpha * .58f));
                        _canvas.Line(p, p + .83f * tail, 2 * s, Alpha(Color.white, alpha * .93f));
                        var offset = new Vector2(0, (note.IsGuard ? -16 : 13) * s);
                        _canvas.Line(p + offset, p + offset + .6f * tail, 2, Alpha(tint, alpha * .84f));
                    }
                }
            }
            var custom = CustomNote(note);
            NoteParticles(custom, target, left, s, alpha);
            if (note.IsHold)
            {
                var progress = lockBlade ? Clamp01(-left / note.durationBeats) : 0;
                if (BindHead(note) != null && custom == null)
                    DrawBinding(target, p, s, alpha, lockBlade);
                else if (IsSword(note))
                    Clash(target, p, s, progress, lockBlade, alpha);
                else
                    Chain(target, left, p, s, alpha);
                return;
            }
            var img = Art(note);
            if (IsKnight(target))
            {
                Knight(target, img, p, s, alpha, -1);
                return;
            }
            var decorative = !note.Required;
            var w = (note.IsGuard ? 48 : 36) * s;
            if (note.spell == BossSpell.Toll && !note.IsGuard && custom == null)
                w *= 1 + .58f * SmoothStep(0, 1, (target.Lead - left) / Max(.01f, target.Lead * .53f));
            var angle = core ? 0 : FlightAngle(target, left);
            if (target.HasTell) angle = WeaponAngle(target, left, angle);
            if (core && img == Images[CogCore])
            {
                // 튕겨 나오는 동안만 겉날 속 크기에서 두 번째 탄의 크기로 키운다.
                var startWidth = 36 * 1.24f * target.Parent.Note.size * .36f;
                var flight = target.Lead;
                w = SmoothStep(startWidth, w, (flight - left) / Min(.16f, flight * .4f));
            }
            if (note.spell != BossSpell.None) SpellTrail(target, p, left, s, alpha, custom);
            if (decorative)
            {
                if (target.FirstFragment != null && note.mechanic == Mechanic.Split)
                {
                    _canvas.Light(p.x, p.y, w * 2, w * 1.7f, new Color(.82f, .27f, 1, alpha * _glow * .68f));
                    Body(img, p.x, p.y, w, angle, Alpha(Color.white, alpha), note: note);
                    LoadedShell(target, p, w, alpha);
                }
                else Body(img, p.x, p.y, w, angle, Alpha(Color.white, note.mechanic == Mechanic.Split ? .93f : .35f), note: note);
                return;
            }
            DrawJoint(target, p, w, alpha);
            var arrival = Clamp01(1 - left);
            var color = note.IsGuard ? Cold : Warm;
            var armor = note.mechanic == Mechanic.Armor;
            var open = armor && left <= 0 && img == Images[Cog];
            if (open) alpha *= ShellOpacity(target);
            var brush = new Brush(note.IsGuard ? 2 : 1, note.IsGuard ? 2.8f : 1.7f, _glow, arrival,
                armor: armor, holeRadius: open ? CogHole : 0);
            _canvas.Light(p.x, p.y, w * 2.38f, w * 2.1f, Alpha(color, .5f * _glow * alpha));
            var flex = armor || note.IsGuard || _game.Mix.ReduceMotion ? 1 : 1 + .038f * Cos(2 * PI * left);
            Body(img, p.x, p.y, armor ? w * 1.24f : w, angle, Alpha(Color.white, alpha), brush, flex, note);
        }

        private bool IsSword(ProjectileData note) => note.ClashesSword(_game.currentBoss.bossId);

        private void Clash(Target target, Vector2 pivot, float size, float progress, bool locked, float alpha)
        {
            var note = target.Note;
            var opacity = HoldOpacity(target);
            if (_game.currentBoss.weaponSprite || note.skin == Skin.Sword || CustomNote(note) != null)
            {
                CrossBlades(note, pivot, size, progress, locked, alpha, opacity);
                return;
            }
            var sword = _art["MiniMushroomWarrior"];
            var k = size * .39f;
            var angle = _game.Mix.ReduceMotion ? 0 : locked
                ? -3f * Sin(PI * progress * 6) : -7f * Sin(PI * Clamp01((pivot.x - _hero) / (_source - _hero)));
            var a = angle * Deg2Rad;
            // 그림 안쪽의 칼날 (208,134)을 축으로 회전해도 플레이어 검에 닿는 자리는 변하지 않는다.
            var right = new Vector2(Cos(a), Sin(a)) * k;
            var down = new Vector2(-Sin(a), Cos(a)) * k;
            var center = pivot + 48 * right - 6 * down;
            _canvas.Draw(sword, center.x, center.y, 512 * k, 256 * k, Alpha(Color.white, alpha),
                angle, HoldBrush(4.8f, opacity));
        }

        // 무기 앞부분을 검의 접점에 고정해 버티는 동안 기울기만 바꾼다.
        private void CrossBlades(ProjectileData note, Vector2 contact, float size, float progress, bool locked, float alpha, float opacity)
        {
            var swing = _game.Mix.ReduceMotion ? 0 : locked
                ? Sin(PI * progress * 6) * 3 : Sin(PI * Clamp01((contact.x - _hero) / (_source - _hero))) * 9;
            var angle = 24 + swing;
            var width = 124 * size;
            var axis = new Vector2(Cos(angle * Deg2Rad), Sin(angle * Deg2Rad));
            var center = contact + .29f * width * axis;
            Body(LongHead(note), center.x, center.y, width, angle, Alpha(Color.white, alpha),
                HoldBrush(4.7f, opacity), note: note);
        }

        private Texture2D LongHead(ProjectileData n)
        {
            var boss = _game.currentBoss;
            var custom = CustomNote(n);
            if (custom != null) return Images.Picture(custom);
            var key = BindHead(n);
            if (key != null) return Images[key];
            var native = ProjectileData.Weapon(boss.bossId);
            if (boss.weaponSprite && (BossHolds.Resolve(Score.Level, n) != HoldMotion.None ||
                BossHolds.Native(boss.bossId) == HoldMotion.None && (n.skin == Skin.Boss || n.skin == native)))
                return Images.HoldWeapon;
            if (IsSword(n)) return Images["Journey/Sword"];
            if (n.UsesCable(boss.bossId)) return Images["Journey/Mace"];
            return Images[n.skin == Skin.Snake ? "Journey/Icicle" : "Journey/Arrow"];
        }

        private void Chain(Target target, float left, Vector2 contact, float size, float alpha)
        {
            var n = target.Note;
            var bossId = _game.currentBoss.bossId;
            var weapon = n.HeldWeapon(bossId);
            var cable = weapon == Skin.Cable;
            var dragon = weapon == Skin.Snake;
            var link = Images[cable ? "Journey/Chain" : dragon ? "Journey/Scales" : "Journey/Shaft"];
            var joint = Images[cable ? "Journey/Cuff" : dragon ? "Journey/Fin" : "Journey/Grip"];
            var end = Images[cable ? "Journey/Weight" : dragon ? "Journey/Barb" : "Journey/Pommel"];
            var height = (cable ? 19 : dragon ? 23 : 16) * size;
            var tint = Alpha(Color.white, alpha);
            // 마디마다 실제로 날아온 부분만 잇는다. 길게 눌러도 화면에 보이는 구간만 그린다.
            var lead = target.Lead;
            var count = Max(1, CeilToInt(n.durationBeats / lead * (_source - _hero) / (54 * size)));
            var step = n.durationBeats / count;
            var first = Clamp(FloorToInt(-left / step), 0, count);
            var last = Clamp(CeilToInt((lead - left) / step), 0, count);
            var cursor = contact;
            var normal = new Vector2(1, 0);
            for (var i = first; i < last; i++)
            {
                var q = Min(lead, left + (i + 1) * step);
                var node = Point(target, q);
                var phase = Clamp01(q / lead);
                if (dragon && !_game.Mix.ReduceMotion)
                    node.y -= 12 * Sin(PI * phase) * Sin(phase * 3 * PI - _beat * 3.6f);
                var delta = node - cursor;
                var length = delta.magnitude;
                if (length < .1f) continue;
                normal = delta / length;
                var angle = Atan2(delta.y, delta.x) * Rad2Deg;
                var center = (node + cursor) * .5f;
                // 서로 물리는 고리와 창대의 이음새가 굽은 곳에서도 벌어지지 않도록 양끝을 겹친다.
                var special = i % 4 == 3;
                var bodyHeight = (special ? 1.21f : 1) * height;
                var overlap = Min(length * .27f, height * (cable && !special ? .58f : .26f));
                _canvas.Draw(special ? joint : link, center.x, center.y - (special && dragon ? 3 * size : 0),
                    length + overlap, bodyHeight, tint, angle);
                cursor = node;
            }
            var tailLeft = n.durationBeats + left;
            var atEnd = tailLeft <= lead;
            if (atEnd)
            {
                // 마지막 금속 장식은 끝박에 칼에 닿는다. 비행 중 일반 탄이나 방어탄으로 바뀌지 않는다.
                var tail = cursor + normal * (14 * size);
                var angle = Atan2(normal.y, normal.x) * Rad2Deg;
                var length = (cable ? 47 : 62) * size;
                Body(end, tail.x, tail.y, length, angle, tint);
            }
            var grip = atEnd ? Clamp01((cursor - contact).magnitude / (86 * size)) : 1;
            var head = LongHead(n);
            var pivot = contact + new Vector2(28 * size, 0);
            Body(head, pivot.x, pivot.y, 86 * size, 0, Alpha(Color.white, alpha * grip),
                HoldBrush(4.5f, HoldOpacity(target)), note: n);
        }

        // 늦은 입력을 기다리는 동안 탄이 칼을 밀고 들어온다. 반격과 피격은 이 위치에서 잇는다.
        private float LateSlip(Target t, float beat)
        {
            if (t.ReboundTo != null || beat <= t.Note.HitBeat || t.Note.IsHold && !float.IsNegativeInfinity(t.InputBeat)) return 0;
            var window = t.Windows(Performance.Timing, Performance.Precise).bad;
            var u = Clamp01(Score.Clock.Duration(t.Note.HitBeat, beat) / Max(.001f, window));
            var distance = t.Note.IsHold ? 12 : _game.Mix.ReduceMotion ? 18 : 32;
            return distance * u * (1 + .72f * (1 - u));
        }

        private void Reaction(Target t)
        {
            var elapsed = _beat - t.ReactionBeat;
            var note = t.Note;
            var strikeX = _hero - LateSlip(t, t.ReactionBeat);
            var strikeY = StrikeY(t);
            if (t.State == HitState.Missed || _missPreview)
            {
                DrawMiss(t, strikeX, Score.Clock.Duration(t.ReactionBeat, _beat));
                return;
            }
            if (elapsed > 1.17f) return;
            if (t.ReboundTo != null)
            {
                ReboundImpact(t, elapsed);
                return;
            }
            var img = Art(note);
            if (ShieldBash(t)) return;
            if (RetractJoint(t, elapsed, new Vector2(strikeX, strikeY))) return;
            if (IsKnight(t))
            {
                // 첫 타에서 방패가 깨진 뒤에는 같은 기사의 두 번째 자세만 남긴다.
                if (note.mechanic == Mechanic.Armor && t.OtherCut != null)
                {
                    Sparks(strikeX, strikeY, elapsed / .35f, Warm);
                    return;
                }
                if (elapsed < .66f)
                    Knight(t, img, new Vector2(strikeX, strikeY), note.size, _game.Mix.DimNotes ? .38f : 1, elapsed);
                return;
            }
            var p = Clamp01(elapsed / Target.ReturnBeats);
            if (note.IsGuard && !note.IsHold)
            {
                // 방어는 칼에 잠시 힘을 싣고 튕긴다. 곡과 다른 탄은 계속 진행하고 반격 도착 박도 같다.
                var brace = Min(.29f, .073f / Score.Clock.PeriodAt(t.ReactionBeat));
                var load = Clamp01(elapsed / brace);
                if (!_game.Mix.ReduceMotion) strikeX -= 6 * Sin(PI * load);
                p = Clamp01((elapsed - brace) / (Target.ReturnBeats - brace));
                if (load < 1)
                {
                    Body(img, strikeX, _contact, Lerp(48, 42, load) * note.size, 19 * load, Color.white,
                        squash: 1 - .24f * load, note: note);
                    Sparks(strikeX - 7, _contact, .64f * load, Cold);
                    return;
                }
            }
            var destination = note.spell == BossSpell.Counterweight ? WinchCenter :
                note.spell == BossSpell.Seal ? SealCenter : SpellPreset.Counter(note.spell) ? ShieldCenter : new Vector2(_boss, _bossY);
            var x = Lerp(strikeX, destination.x, p);
            var arc = Min(119, Min(_h * .32f, (strikeY + destination.y) * .5f - _h * .17f));
            var y = Lerp(strikeY, destination.y, p) - Sin(p * PI) * arc;
            var color = note.IsGuard ? Cold : Warm;
            if (elapsed < .34f) Sparks(strikeX, strikeY, elapsed / .34f, color);
            if (elapsed >= Target.ReturnBeats)
            {
                Sparks(destination.x, destination.y, (elapsed - Target.ReturnBeats) / .37f, color);
                return;
            }
            if (note.IsGuard)
            {
                var width = note.IsHold ? 67 : 42 * Lerp(note.size, 1, p);
                if (!_game.Mix.ReduceMotion && _game.Mix.Enabled(CueTrack.Effects))
                    _canvas.Line(new Vector2(x - Min(50, p * 235), y + 18 * Sin(PI * p * 2)),
                        new Vector2(x, y), 6 * (1 - p), Alpha(Cold, .76f * (1 - p)));
                Body(img, x, y, -width * (1 - .45f * p), note.IsHold ? p * 295 : 22 - p * 47,
                    Alpha(Color.white, 1 - p * p), squash: note.IsHold ? 1 : 1 - .24f * Exp(-20 * p), note: note);
                return;
            }
            if (elapsed < .48f)
            {
                var u = elapsed / .48f;
                var gear = note.mechanic == Mechanic.Armor && img == Images[Cog];
                var width = 36 * note.size * (gear ? 1.24f : 1) * (1 - .27f * u);
                var action = AttackAction(t.AttackIndex);
                var cut = action == "Rise" ? 2 : action == "Cross" ? 3 : 1;
                for (var side = -1; side <= 1; side += 2)
                {
                    var dx = strikeX + u * (27 + 18 * side * (action == "Rise" ? -1 : action == "Cross" ? 0 : 1));
                    var dy = strikeY - u * 38 * side - Sin(u * PI) * 24 + 27 * u * u;
                    Body(img, dx, dy, width, u * side * 41, Alpha(Color.white, 1 - u * u),
                        new Brush(1, 1, _glow * .52f, cut: cut * side, holeRadius: gear ? CogHole : 0), note: note);
                }
            }
            if (note.mechanic == Mechanic.Armor) return;
            _canvas.Light(x, y, 54, 54, Alpha(Warm, .77f * _glow));
            _canvas.Dot(x, y, 16, 16, Gold);
            _canvas.Dot(x - 2, y - 1, 10, 10, Color.white);
        }

        private void Sparks(float x, float y, float progress, Color color)
        {
            var u = Clamp01(progress);
            if (u >= 1) return;
            var pos = new Vector2(x, y);
            var muted = _game.Mix.HideFlashes;
            if (!muted) _canvas.Light(x, y, 82, 82, Alpha(color, .74f * (1 - u) * _glow));
            for (var j = 0; j < (muted ? 4 : 11); j++)
            {
                var a = j * 2.39f + .4f;
                var r = (8 + u * (31 + (j % 3) * 10)) * (_game.Mix.ReduceMotion ? .6f : 1);
                var ray = new Vector2(Cos(a), Sin(a)) * r;
                _canvas.Line(pos + ray * (.3f + u * .52f), pos + ray, 1.5f + j % 2,
                    Alpha(j % 2 == 0 ? Color.white : color, (1 - u) * (muted ? .52f : 1)));
            }
        }
    }
}
