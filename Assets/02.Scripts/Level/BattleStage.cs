using System;
using System.Collections.Generic;
using _02.Scripts.Manager;
using UnityEngine;
using static UnityEngine.Mathf;
using static _02.Scripts.Level.BattleLandscape;

namespace _02.Scripts.Level
{
    // 전투와 편집기 양쪽의 표시 계층. 피해, 점수, 오디오와 시간은 변경하지 않는다.
    internal sealed partial class BattleStage : IDisposable
    {
        private readonly LevelManager _game;
        // 편집 전 시연에는 별도 세션을 쓴다. 실제 음악 커서와 판정 기록에는 접근하지 않는다.
        private BattleSession _sample;
        private float _sampleBeat;
        private BeatChart Score => _sample?.Chart ?? _game.Chart;
        private BattleSession Performance => _sample ?? _game.Session;
        internal bool Sampling => _sample != null;

        internal void SetSample(BattleSession session)
        {
            if (session == null && _sample == null) return;
            _sample = session;
            _sampleBeat = float.PositiveInfinity;
            Images.Prepare(Score.Level.layers);
            Images.BindClips(Score.Level.layers);
            Layers.Bind(Score, Images);
            Images.Trim();
            if (session == null) Seek(4);
        }

        internal void SampleAt(float beat)
        {
            if (_sample == null) return;
            // 미리 보기 전용 세션에는 점수나 효과음 콜백이 없다. 되감았을 때만 앞부분을 다시 계산한다.
            var seconds = Score.Clock.SecondsAt(beat);
            if (beat < _sampleBeat) _sample.PreviewFrame(seconds, false);
            else _sample.Tick(seconds, true, false);
            _sampleBeat = beat;
            _lastSeek = beat - 4;
            _swingBeat = float.NegativeInfinity;
        }

        private readonly BattleCanvas _canvas;
        private readonly BattleLandscape _landscape;
        internal StageArtwork Images { get; }
        internal StageLayers Layers => _canvas.Layers;
        private readonly Texture2D _slash = BattleCanvas.Texture("SlashArc");
        private readonly Dictionary<string, Texture2D[]> _poses = new();
        private readonly Dictionary<string, Texture2D> _art = new();
        private readonly Dictionary<Texture2D, Vector4> _originalCrops = new();
        private StageEffects _fx;
        public ScreenLook Look => _fx.Look;
        internal Vector2 HeroCenter => _canvas.ViewportPoint(new Vector2(_hero - 52, _floor - 55));
        internal Vector2 HeartAnchor { get; private set; }
        private float _w, _h, _floor, _beat, _lastSeek, _hero, _contact, _source, _boss, _bossY;
        private float _glow;
        private float _hitBoss, _windup, _strike, _readyProgress;
        private bool _charging;
        private bool _missPreview;
        private bool ShowEnding => !Sampling && float.IsPositiveInfinity(_game.TimeToRetry) && Score.Hits.Length > 0 &&
            (!_game.isLevelEditor || _beat <= Score.ResultBeat + .25f);
        private float _swingBeat = float.NegativeInfinity;
        private bool _bracing;
        private int _emptyAttack = -1;
        private static readonly Color Warm = new(1, .56f, .12f);
        private static readonly Color Cold = new(.31f, .9f, 1f);
        private static readonly Color Gold = new(1, .85f, .37f);
        private static readonly Color Ink = new(.09f, .145f, .23f);

        public BattleStage(LevelManager game, Camera camera)
        {
            _game = game;
            _canvas = new BattleCanvas(camera, game.transform);
            Images = new StageArtwork(_canvas);
            _landscape = new BattleLandscape(_canvas, game);
            foreach (var texture in Resources.LoadAll<Texture2D>("BeatArt/Poses"))
            {
                var key = texture.name;
                if (key.Length < 3 || !int.TryParse(key.Substring(key.Length - 2), out var i)) continue;
                var name = key.Substring(0, key.Length - 2);
                _poses.TryGetValue(name, out var frames);
                if (frames == null || frames.Length <= i) Array.Resize(ref frames, i + 1);
                frames[i] = texture;
                _poses[name] = frames;
            }
        }

        public void Seek(float history = 0)
        {
            _travelBeforeSeek = _fx.Travel;
            _lastSeek = _game.currentBeat - history;
            _swingBeat = float.NegativeInfinity;
            _emptyAttack = -1;
        }

        public void EmptySwing(bool guard)
        {
            _bracing = guard;
            if (!guard) _emptyAttack = (_emptyAttack + 1) & 3;
            _swingBeat = _game.currentBeat;
        }
        public void BindScene()
        {
            if (_art.Count == 0)
            {
                foreach (var b in _game.Bosses)
                {
                    if (b.weaponSprite) continue;
                    foreach (var entry in b.noteMap.Values)
                    {
                        var sprite = entry.spriteRenderer.sprite;
                        if (!sprite) continue;
                        var image = sprite.texture;
                        var key = image.name;
                        _art[key] = image;
                        _originalCrops[image] = Crop(key);
                    }
                }
            }
            Images.Catalog(_game, _art, _poses);
            Images.Prepare(Score.Level.layers);
            Images.BindClips(Score.Level.layers);
            Layers.Bind(Score, Images);
            Images.Trim();
            _fx.Look = ScreenLook.Neutral;
        }

        public void Dispose()
        {
            Images.Dispose();
            _canvas.Dispose();
        }

        public void Draw(float beat)
        {
            if (Sampling) beat = _sampleBeat;
            if (!_canvas.Begin(_game.playingViewportStart, _game.playingViewportEnd, beat))
            {
                _canvas.End();
                return;
            }
            _w = _canvas.Width;
            _h = _canvas.Height;
            _floor = _h * .76f;
            _beat = beat;
            _lastSeek = Min(_lastSeek, beat);
            _hero = .17f * _w;
            _contact = _floor - 47;
            _source = .794f * _w;
            _boss = .867f * _w;
            _bossY = _floor - 81;
            _missPreview = !Sampling && _game.isLevelEditor && _game.PreviewFailure;
            _canvas.Monochrome = _game.isLevelEditor && _game.Mix.Monochrome;
            _fx = StageEffects.Evaluate(Score, beat, _game.Mix, _lastSeek, Performance);
            if (_game.Reviving && !_game.Mix.ReduceMotion)
            {
                // 멀리 떨어진 깃발에서도 배경이 여러 장씩 넘어가지 않게 이동량을 제한한다.
                _fx.Travel += Clamp(_travelBeforeSeek - _fx.Travel, 0, 4.2f) *
                    SmoothStep(0, 1, -_game.LandingAge / LevelManager.ReturnSeconds);
            }
            else if (!_game.Mix.ReduceMotion && ShowEnding && Performance.Finished &&
                     _beat >= Score.FinisherHitBeat)
                _fx.Travel = Score.Travel.Sample(Score.FinisherHitBeat, Performance.ClearedHolds,
                    _game.Mix.Enabled(CueTrack.Background), out _);
            _glow = Clamp(Score.Level.rimStrength * _fx.Bloom, 0, 2);
            StageCasts(Score);
            if (Score.Level.Movement == BattleMovement.Advance)
            {
                // 발밑과 다리 경첩, 상대가 같은 거리만큼 다가온다. 검이 맞닿는 자리는 고정한다.
                var approach = _fx.Travel * StageTravel.UnitsPerBeat;
                _boss -= approach;
                _source -= approach;
            }
            var launches = Score.Launches;
            var first = Score.FirstVisible(beat);
            _pressure = _bash = null;
            _actorHand = new Vector2(_source, _contact);
            _windup = _hitBoss = _strike = _readyProgress = 0;
            _charging = false;
            _drawBack = _fastDraw = 0;
            var recovery = .126f / Score.Clock.PeriodAt(beat);
            Target nextLaunch = null;
            Target contact = null;
            Target buffered = null;
            var last = first;
            while (last < launches.Length && launches[last].StartBeat <= beat)
            {
                var t = launches[last++];
                ReadPressure(t);
                if (_bash == null && t.State != HitState.Skipped && ShieldBash(t) && Retreat(t) < 1) _bash = t;
                // 다음 탄을 먼저 눌러도 지금 부딪히는 탄의 동작을 덮지 않는다.
                if (t.Approaching(beat) && (buffered == null || t.HitSeconds < buffered.HitSeconds))
                    buffered = t;
                if (t.State is HitState.Hit or HitState.Missed && t.ReactionBeat <= beat &&
                    (contact == null || t.ReactionBeat > contact.ReactionBeat))
                    contact = t;
                var elapsed = beat - t.CounterBeat;
                if (!_missPreview && elapsed >= 0 && t.State == HitState.Hit)
                    _hitBoss = Max(_hitBoss, Clamp01(1 - elapsed / .38f));
                if (t.Parent != null || t.State == HitState.Skipped) continue;
                // 박에서 다시 구하므로 편집기 탐색과 일시정지에도 발사 자세가 일치한다.
                var sinceLaunch = beat - t.FlightStartBeat;
                if (sinceLaunch >= 0)
                    _strike = Max(_strike, Clamp01(1 - sinceLaunch / recovery));
                else if (t.FirstRelease > t.StartBeat)
                {
                    var q = Clamp01((beat - t.StartBeat) / (t.FirstRelease - t.StartBeat));
                    if (nextLaunch == null || t.ReleaseBeat < nextLaunch.ReleaseBeat) nextLaunch = t;
                    _charging = true;
                    _readyProgress = Max(_readyProgress, q);
                    ReadPose(t);
                    _windup = Max(_windup, Sin(q * PI));
                }
            }
            ReadVenue();
            CameraMotion();
            Layers.Evaluate(beat, _fx.Travel, _game.Mix);
            var locked = Performance.Holding is { } hold && beat >= hold.ContactBeat;
            var emphasis = locked ? .19f : .035f;
            _landscape.Back(_fx, _floor, beat, emphasis);
            Layers.Draw(LayerSlot.BehindActors);
            Decoration();
            DrawEmplacement(first, last);
            DrawBoss(nextLaunch);
            if (AwayFromPost(_bash)) DrawBash(_bash);
            DrawFooting();
            // 팔과 물줄기 위로 다음에 누를 탄을 그린다.
            for (var i = first; i < last; i++)
            {
                var t = launches[i];
                if (t.Motion != HoldMotion.None && t.State != HitState.Skipped && beat <= t.VisibleThrough)
                    DrawPressure(t);
            }
            for (var i = first; i < last; i++)
            {
                var shot = launches[i];
                if (shot.Note.spell == BossSpell.Toll && shot.NextInCast == null && shot.CanGather)
                    DrawBell(shot.FirstInCast ?? shot, shot);
                if (shot.Note.spell == BossSpell.CardTrick && shot.CastIndex == 0 && shot.CanGather)
                    DrawSleight(shot);
                if (shot.Note.spell == BossSpell.Counterweight && shot.NextInCast == null && shot.CanGather)
                    DrawWinch(shot.FirstInCast ?? shot);
                if (shot.Note.spell == BossSpell.Bulwark && shot.CastIndex == 0 && shot.CanGather)
                    DrawShield(shot);
                if (shot.Note.spell == BossSpell.Seal && shot.CastIndex == 0 && shot.CanGather)
                    DrawSeal(shot);
                if ((shot.CanGather || shot.Note.spell == BossSpell.Shrapnel && shot.Note.mechanic == Mechanic.Split) &&
                    (shot.State == HitState.Waiting || shot.Approaching(beat))) CastSource(shot);
            }
            DrawHero(contact, buffered, locked);
            for (var i = last - 1; i >= first; i--)
            {
                var target = launches[i];
                if (beat > target.VisibleThrough || target.State == HitState.Skipped || target.BracedBy != null) continue;
                if (target == _bash || target.Motion != HoldMotion.None)
                {
                    if (Released(target) && (target.State == HitState.Missed || _missPreview))
                        DrawMiss(target, _hero - LateSlip(target, target.ReactionBeat),
                            Score.Clock.Duration(target.ReactionBeat, _beat));
                    continue;
                }
                Projectile(target);
            }
            // 사슬과 그 위의 이음새가 겹치면 이음새 쪽 외곽선을 살린다.
            for (var i = last - 1; i >= first; i--)
            {
                var cut = launches[i];
                if (cut.BracedBy != null && beat <= cut.VisibleThrough && cut.State != HitState.Skipped)
                    Projectile(cut);
            }
            if (locked) DrawHold(Performance.Holding);
            _landscape.Front(_floor);
            Layers.Draw(LayerSlot.Foreground);
            Layers.Draw(LayerSlot.Screen);
            if (_fx.Flash > 0) _canvas.Fill(-_w, -_h, _w * 3, _h * 3, Alpha(Color.white, _fx.Flash));
            DrawRetryFade();
            _canvas.End();
        }

        private void CameraMotion()
        {
            var shake = _fx.Shake;
            // 단타마다 화면 전체를 흔들면 다음 탄이 역방향으로 튄다. 명시한 카메라 이벤트만 적용한다.
            var margin = shake + 2;
            var zoom = Min(1 + _fx.Zoom, (_w - 34 - 112 - 2 * margin) / (_source - _hero));
            _canvas.Scale = zoom;
            _canvas.Pivot = new Vector2(_w * .43f, _contact);
            // 카메라 이동 중에도 검과 발사점은 안전 영역에 둔다.
            var left = _hero - .26f * _w * (zoom - 1);
            var right = _source + .364f * _w * (zoom - 1);
            var dx = Clamp(_fx.PanX * _w, 112 + margin - left, _w - right - 34 - margin);
            _canvas.Offset = new Vector2(dx + shake * Sin(_beat * 15),
                Clamp(_fx.PanY * _h, -.09f * _h, .08f * _h) + shake * Cos(_beat * 11));
            if (_game.Mix.ReduceMotion || !_game.Mix.Enabled(CueTrack.Camera) || !ShowEnding ||
                !Performance.CanFinishBoss || _beat < Score.DashStartBeat) return;
            var dash = SmoothStep(0, 1, Clamp01((_beat - Score.DashStartBeat) / BeatChart.DashBeats));
            var age = Score.Clock.Duration(Score.FinisherHitBeat, _beat);
            var focus = dash * (1 - .33f * SmoothStep(0, 1, Clamp01((age - .31f) / .68f)));
            _canvas.Scale = Lerp(zoom, 1.20f, focus);
            _canvas.Offset = Vector2.Lerp(_canvas.Offset, new Vector2(-.27f * _w, 0), focus);
        }

        private void DrawBoss(Target nextLaunch)
        {
            _carried = false;
            var boss = _game.currentBoss;
            var custom = Score.Level.customBoss;
            var high = custom == null && boss.bossId == "GuardianOfGrassland";
            var tall = custom?.height ?? (high ? 176f : boss.height);
            if (ShowEnding && Performance.CanFinishBoss && _beat >= Score.FinisherHitBeat)
            {
                DefeatBoss(boss, tall, high);
                return;
            }
            var brace = _bash != null && _beat < _bash.ReleaseBeat;
            var charge = _pressure != null && _pressure.Motion.Charges();
            if (AwayFromPost(_bash) || charge && AwayFromPost(_pressure)) return;
            var exert = custom == null && _pressure != null && !charge && _beat >= _pressure.ReleaseBeat;
            var strain = exert ? 1 - SmoothStep(0, 1, Retreat(_pressure)) : 0;
            var t = Mathf.Repeat(_beat, 1);
            var bob = _game.Mix.ReduceMotion ? 0 : 1 - Pow(1 - 2 * t, 2);
            var action = custom != null || _fx.Animation != null || boss.strikeSprite && boss.windupSprite;
            var launch = action ? _strike : 0;
            var anticipation = Max(_drawBack, _fastDraw);
            var crouch = action && _charging && (launch <= 0 || anticipation > .86f);
            if (crouch) launch = 0;
            var ready = .047f * bob - (action ? .031f : .085f) * _windup + .09f * _fx.Cue - .072f * _hitBoss;
            if (!_game.Mix.ReduceMotion) ready -= .083f * _fastDraw + .031f * _drawBack;
            if (exert && strain > .16f)
            {
                crouch = false;
                launch = 1;
                ready = _game.Mix.ReduceMotion ? 0 : .017f * Sin(PI * 4 * _beat);
            }
            if (brace || charge && _beat < _pressure.ReleaseBeat)
            {
                crouch = true;
                launch = 0;
            }
            var pose = launch > 0 ? boss.strikeSprite : crouch ? boss.windupSprite : boss.displaySprite;
            var texture = BossPose((pose ? pose : boss.displaySprite).texture, crouch, launch, out var frame);
            var h = tall * (1 + ready);
            var w = h * Layers.Aspect(texture, frame) * (1 - 1.65f * ready);
            var x = _boss + _hitBoss * 11 - _fx.Cue * 16 + _windup * 8 - 15 * _fx.Pose;
            if (action && !_game.Mix.ReduceMotion) x += 30 * _fastDraw + 14 * _drawBack - 18 * launch;
            var hover = (custom?.hover ?? boss.hovering) ? 17 + (_game.Mix.ReduceMotion ? 0 : Sin(PI * _beat) * 6) : 0;
            var y = _floor - h / 2 - 11 * Max(0, _fx.Pose) - hover;
            if (exert)
            {
                var force = _pressure.Motion;
                if (force == HoldMotion.Jelly)
                {
                    var stretch = (1 - _pressure.Remaining(_pressure.Note.HitBeat - _beat)) * strain;
                    w *= 1 - stretch * .22f;
                    y += h * .089f * stretch;
                    h *= 1 - .178f * stretch;
                    if (!_game.Mix.ReduceMotion)
                    {
                        var spring = Sin(PI * Retreat(_pressure));
                        y -= 33 * spring;
                        w *= 1 + .17f * spring;
                    }
                }
                x = Lerp(x, _boss, strain);
            }
            if (custom == null && boss.bossId == "RiverSerpent") y += 22;
            if (charge && _beat < _pressure.ReleaseBeat && !_game.Mix.ReduceMotion)
            {
                var wind = InverseLerp(_pressure.StartBeat, _pressure.ReleaseBeat, _beat);
                if (Airborne(_pressure.Motion)) y -= 63 * AirSpace * SmoothStep(0, 1, wind);
                else
                {
                    y += h * .07f * wind;
                    h *= 1 - .14f * wind;
                    x += 14 * wind;
                }
            }
            var lean = 0f;
            if (custom == null && _fx.Animation == null && !_game.Mix.ReduceMotion)
                MoveRival(boss.bossId, h, strain, ref x, ref y, ref lean);
            var shadow = Max(.26f, 1 - Max(0, _floor - y - h * .5f) * .008f);
            _canvas.Dot(x, _floor + 1, (action ? w * .72f : high ? 125 : 163) * shadow, 15, Alpha(Ink, .27f * shadow));
            if (_fastDraw > 0 && !_game.Mix.HideFlashes && _game.Mix.Enabled(CueTrack.Effects))
                _canvas.Light(x - w * .23f, y - h * .15f, 180, 131, Alpha(_fastGuard ? Cold : Warm, .64f * _glow * _fastDraw));
            if (_fx.Cue > 0 || _windup > 0)
            {
                var glow = _fx.Cue > 0 ? _fx.GuardCue ? Cold : Warm : Gold;
                _canvas.Light(x, y, 256, 237, Alpha(glow, (.84f * _fx.Cue + .24f * _windup) * _glow));
                x += _fx.Cue * (_fx.GuardCue ? 21 : -9);
                y -= _fx.Cue * (_fx.GuardCue ? 24 : 0);
            }
            // 4 대 3 화면과 카메라 확대에서도 몸통이 오른쪽 바깥으로 잘리지 않게 한다.
            if (action)
            {
                var maxX = _canvas.Pivot.x + (_w - _canvas.Pivot.x - _canvas.Offset.x - 3) / _canvas.Scale;
                x = Min(x, maxX - w * .5f);
            }
            var angle = lean + 6 * _fx.Pose + (_game.Mix.ReduceMotion ? 0 : 13 * _fastDraw + 5 * _drawBack - 6 * launch);
            if (exert) angle = Lerp(angle, 0, strain);
            if (custom == null && _pressure?.Motion == HoldMotion.Silk && !_game.Mix.ReduceMotion)
                angle += 172 * Sin(PI * Retreat(_pressure));
            var hand = boss.bossId switch
            {
                "RiverSerpent" => new Vector2(.12f, .54f),
                "SlimePrince" => new Vector2(.26f, .61f),
                "SteamCrab" => new Vector2(.25f, .67f),
                "SiegeTurtle" => new Vector2(.33f, .31f),
                _ => new Vector2(.17f, .55f)
            };
            // 팔은 주먹에, 물줄기는 벌린 입 안에 연결한다. 보스가 기울면 연결점도 함께 기울어진다.
            if (exert && _pressure.Motion == HoldMotion.Water) hand = new Vector2(.19f, .54f);
            var offset = new Vector2((hand.x - .5f) * w, (hand.y - .5f) * h);
            if (angle != 0)
            {
                var radians = angle * Deg2Rad;
                var c = Cos(radians);
                var s = Sin(radians);
                offset = new Vector2(c * offset.x - s * offset.y, s * offset.x + c * offset.y);
            }
            _actorHand = new Vector2(x, y) + offset;
            var outline = brace ? new BattleCanvas.Brush(2, 3, _glow, _bash.WindBack(_beat)) :
                charge && _beat < _pressure.ReleaseBeat ? HoldBrush(3.3f,
                    SmoothStep(0, 1, InverseLerp(_pressure.StartBeat, _pressure.ReleaseBeat, _beat))) : default;
            var opacity = 1 - SmoothStep(0, 1, (_diveDepth - .77f) / .22f);
            _canvas.Draw(texture, x, y, w, h, Alpha(Color.white, opacity), angle, outline, frame: frame,
                hit: _game.Mix.HideFlashes ? 0 : _hitBoss * (.48f - .31f * anticipation) + _fx.Cue * .32f);
            ReadyCampTool(nextLaunch, new Vector2(x, y), w, h, angle, crouch, launch > 0);
        }

        private void DefeatBoss(Boss boss, float tall, bool high)
        {
            var age = Max(0, Score.Clock.Duration(Score.FinisherHitBeat, _beat));
            var reduced = _game.Mix.ReduceMotion;
            var effects = _game.Mix.Enabled(CueTrack.Effects);
            var light = !_game.Mix.HideFlashes && effects;
            var launch = Clamp01((age - .078f) / .554f);
            var ground = Clamp01((age - .632f) / .23f);
            var fall = 4 * launch * (1 - launch);
            var bounce = Sin(PI * ground) * (1 - ground);
            var custom = Score.Level.customBoss;
            var fallen = age >= .078f && (custom != null || boss.deadSprite);
            var art = fallen && boss.deadSprite ? boss.deadSprite.texture : boss.displaySprite.texture;
            var frame = new Vector4(0, 0, 1, 1);
            if (custom != null)
            {
                var clip = Images.Clip(custom.defeat) ?? Images.Clip(custom.idle);
                art = Images.Picture(clip);
                frame = clip.Frame(clip.PoseFrame(age / .86f));
            }
            // 자세를 바꾸는 순간에만 원화의 여백을 보정한다. 착지 반동은 크기 대신 높이와 기울기로 표현한다.
            var h = tall * (fallen && custom == null ? boss.DefeatScale : 1);
            var w = h * Layers.Aspect(art, frame);
            var x = _boss + (reduced ? 0 : 47 * launch + 19 * fall);
            var lift = reduced ? 0 : (high ? 51 : 78) * fall + 15 * bounce;
            var hover = (custom?.hover ?? boss.hovering) ? 17 * (1 - launch) : 0;
            var y = _floor - h * .5f - lift - hover;
            if (OnJetty) y += 9 * SmoothStep(0, 1, launch);
            var angle = reduced ? 0 : 19 * fall - 5 * bounce;
            if (custom != null || boss.strikeSprite)
            {
                var maxX = _canvas.Pivot.x + (_w - _canvas.Pivot.x - _canvas.Offset.x - 3) / _canvas.Scale;
                x = Min(x, maxX - w * .5f);
            }
            else if (fallen) x -= w * (high ? .21f : .15f);
            _canvas.Dot(x, _floor + 1, (high ? 115 : 150) * (1 - .34f * fall), 14,
                Alpha(Ink, .27f - .12f * fall));
            _canvas.Draw(art, x, y, w, h, Color.white, angle, frame: frame,
                hit: light ? .91f * Clamp01(1 - age / .145f) : 0);
            if (!effects || age > 1.21f) return;

            // 참격과 반동, 착지는 음악을 멈추지 않고 경과 시간으로 복원한다.
            var cut = Clamp01(age / .24f);
            if (cut < 1)
            {
                var center = new Vector2(_boss - 10, _floor - tall * .52f);
                var blade = new Vector2(122, -63) * (reduced ? .67f : .58f + .5f * cut);
                var fade = 1 - cut * cut;
                if (light) _canvas.Light(center.x, center.y, 283, 213, Alpha(Gold, fade * _glow));
                _canvas.Line(center - blade, center + blade, 13 * fade, Alpha(Ink, .83f * fade));
                _canvas.Line(center - blade, center + blade, 9 * fade, Alpha(Gold, fade));
                _canvas.Line(center - blade, center + blade, 4 * fade, Alpha(Color.white, fade));
                Sparks(center.x, center.y, cut, Gold);
            }
            if (age < .078f || reduced) return;

            var debris = high ? "Flower" : boss.bossId == "MushBoom" ? "MushroomPoison" : "SlimeBall";
            _art.TryGetValue(debris, out var shard);
            if (custom != null || boss.bossId is "BellWraith" or "DrumBoar" or "IronRam" or "SiegeTurtle") shard = null;
            else if (boss.weaponSprite && boss.CutSprite) shard = boss.CutSprite.texture;
            for (var j = 0; j < 14; j++)
            {
                var t = Clamp01((age - .078f) / (.72f + j % 5 * .093f));
                if (t >= 1) continue;
                var px = _boss + (j % 2 == 0 ? -1 : 1) * (26 + j * 10) * t;
                var py = _floor - (1 - t) * tall * .47f - t * (1 - t) * (310 + j % 4 * 81);
                var alpha = 1 - SmoothStep(0, 1, Clamp01((t - .55f) * 2.25f));
                if (shard && j % 3 == 0)
                    Body(shard, px, py, 19 + j % 4 * 3, 288 * t + j * 98, Alpha(Color.white, alpha));
                else
                {
                    var tint = Alpha(j % 2 == 0 ? Color.white : Gold, .96f * alpha);
                    _canvas.Dot(px, py, 4, 14, tint, j * 32 + 170 * t);
                    _canvas.Dot(px, py, 12, 4, tint, j * 32 + 170 * t);
                }
            }
            if (age < .632f) return;
            var dust = Clamp01((age - .632f) / .46f);
            for (var i = 0; i < 10; i++)
            {
                var px = x + (i % 2 == 0 ? -1 : 1) * (19 + (59 + i * 6) * dust);
                var py = _floor - dust * (1 - dust) * (47 + i % 3 * 21);
                _canvas.Dot(px, py, 17 + 22 * dust, 9 + 7 * dust, Alpha(Color.white, .68f * (1 - dust)));
            }
        }

        private void Pose(string name, float progress, float x, float floor, float opacity = 1)
        {
            if (!_poses.TryGetValue(name, out var frames)) return;
            var index = Clamp(FloorToInt(Clamp01(progress) * frames.Length), 0, frames.Length - 1);
            _canvas.Draw(frames[index], x - 39, floor - 68, 192, 160, Alpha(Color.white, opacity));
        }

        private static string AttackAction(int index) => (index & 3) switch
        {
            1 => "Rise",
            3 => "Cross",
            _ => "Slash"
        };

        // 내려베기는 준비 원화가 따로 있다. 나머지는 같은 묶음 안에 준비와 접촉이 모두 있다.
        private static float ContactFrame(string action) => action switch
        {
            "Rise" => 2f / 10,
            "Guard" => 2f / 8,
            "Cross" => 3f / 12,
            _ => 0
        };

        private void DrawHero(Target last, Target buffered, bool locked)
        {
            if (_game.LandingAge < .45f && DrawReturn(_game.LandingAge)) return;
            if (_game.FlagAge >= 0 && _game.FlagAge < .8f && !_game.Reviving)
                DrawFlag(1, _game.FlagAge - .35f);
            var session = Performance;
            var next = session.Next();
            if (buffered != null && (next == null || buffered.HitSeconds < next.HitSeconds)) next = buffered;
            var clock = Score.Clock;
            var age = last == null ? 100 : clock.Duration(last.ReactionBeat, _beat);
            var running = _fx.Stride >= 0;
            var action = Footwork(running);
            var p = running ? _fx.Stride : Repeat(_beat * .5f, 1);
            var x = _hero;
            var finish = ShowEnding && session.CanFinishBoss
                ? _beat - Score.DashStartBeat : -100;
            var impact = -1f;
            var strike = _hero;
            var period = clock.PeriodAt(_beat);
            var duration = last != null && last.Note.IsGuard ? Clamp(.67f * period, .175f, .255f)
                : Clamp(.69f * period, .17f, .265f);
            var prepTime = Clamp(.34f * period, .085f, .146f);
            var until = next == null ? 100 : next.HitSeconds - _game.BeatToPlayTime(_beat);
            if (buffered != null && next == buffered)
                prepTime = Max(prepTime, buffered.HitSeconds - clock.SecondsAt(buffered.InputBeat));
            var preparing = until <= prepTime && age >= .63f * duration;
            if (ShowEnding && session.Finished && !session.CanFinishBoss && _beat >= Score.DashStartBeat)
            {
                action = "Recoil";
                p = .52f;
            }
            else if (finish >= 0)
            {
                var dash = Clamp01(finish / BeatChart.DashBeats);
                // 화면 끝에서는 보스가 뒤로 밀릴 자리가 좁아도 쓰러진 몸과 양발이 겹치지 않게 한다.
                var closeUp = !_game.Mix.ReduceMotion && _game.Mix.Enabled(CueTrack.Camera);
                var stop = _boss - (closeUp && !OnJetty ? 50 : 97);
                x = Lerp(_hero, stop, dash * dash);
                var elapsed = clock.Duration(Score.FinisherHitBeat, _beat);
                if (elapsed < .38f)
                {
                    action = "Cross";
                    p = dash * ContactFrame(action);
                    if (dash >= 1)
                    {
                        impact = elapsed / .38f;
                        p = Lerp(ContactFrame(action), 1, impact);
                    }
                    else if (!_game.Mix.ReduceMotion && dash > .24f)
                    {
                        for (var j = 1; j <= 3; j++)
                        {
                            var trail = Max(0, dash - j * .055f);
                            Pose(action, p, Lerp(_hero, stop, trail * trail), _floor, .33f - j * .08f);
                        }
                    }
                }
                else action = "Idle";
            }
            else if (locked)
            {
                action = "Hold";
            }
            else if (_beat >= _swingBeat && _swingBeat > (last?.ReactionBeat ?? float.NegativeInfinity)
                     && clock.Duration(_swingBeat, _beat) < duration)
            {
                action = _bracing ? "Guard" : AttackAction(_emptyAttack);
                impact = clock.Duration(_swingBeat, _beat) / duration;
                p = Lerp(ContactFrame(action), 1, impact);
            }
            else if (last != null && age >= 0 && age < duration && !preparing &&
                     !(action == "Step" && last.Note.IsHold && last.State == HitState.Hit))
            {
                impact = age / duration;
                action = _missPreview || last.State == HitState.Missed ? "Recoil" :
                    last.Note.IsHold ? "Push" : last.Note.IsGuard ? "Guard" : AttackAction(last.AttackIndex);
                p = Lerp(ContactFrame(action), 1, impact);
                if (action == "Recoil")
                {
                    if (!_game.Mix.ReduceMotion)
                        x -= .25f * LateSlip(last, last.ReactionBeat) * (1 - impact) + 13 * Sin(PI * Pow(impact, .65f));
                }
                else
                {
                    var slip = LateSlip(last, last.ReactionBeat);
                    strike -= slip;
                    x -= slip * .25f * (1 - SmoothStep(0, 1, impact));
                }
                if (action == "Guard" && !_game.Mix.ReduceMotion)
                    x -= 6 * Sin(PI * Min(1, impact * 1.65f));
            }
            else if (preparing)
            {
                action = next.Note.IsGuard ? "Guard" : AttackAction(next.AttackIndex);
                if (action == "Slash") action = "Draw";
                p = Clamp01(1 - until / prepTime) * (action == "Draw" ? 1 : ContactFrame(action));
                if (until < 0) x -= .25f * LateSlip(next, _beat);
            }
            if (!_game.Mix.ReduceMotion && finish < 0 && !running)
                PlantFeet(action, impact, ref x);
            HeartAnchor = _canvas.ViewportPoint(new Vector2(x - 55, _floor - 129));
            var foot = x - 63;
            _canvas.Light(foot, _floor - 52, 186, 184, Alpha(Color.white, .33f));
            _canvas.Dot(foot, _floor + 1, 79, 10, Alpha(Ink, .27f));
            if (action == "Run" && _game.Mix.Enabled(CueTrack.Effects))
                _landscape.Footfall(foot, _floor);
            if (action == "Step" && MotionDetails && p > .5f)
                HeelDust(x - 19, (p - .5f) * 2, 1);
            var showImpact = impact >= 0 && _game.Mix.Enabled(CueTrack.Effects);
            if (showImpact && action is "Slash" or "Rise") SwordTrail(action, x, impact);
            if (action != "Hold") Pose(action, p, x, _floor);
            if (!showImpact) return;
            if (action == "Guard" && last != null && last.State == HitState.Hit && last.Note.IsGuard
                && last.ReactionBeat > _swingBeat && !_missPreview)
            {
                var wave = _game.player.GuardSplash(impact);
                if (wave) _canvas.Draw(wave, strike + 19, _floor - 60, 240, 120,
                    Alpha(Color.white, 1 - .48f * impact * impact), brush: new BattleCanvas.Brush(-1, 0, 0));
                if (impact < .44f)
                    _canvas.Line(new Vector2(x - 9, _contact + 19), new Vector2(x + 20, _contact - 25),
                        3, Alpha(Cold, .9f * (1 - impact / .44f)));
            }
            else if (action == "Cross")
                SwordTrail(action, x, impact);
        }

        private void SwordTrail(string action, float x, float progress)
        {
            if (progress >= .75f) return;
            var p = progress / .75f;
            var opacity = (1 - p * p) * (_game.Mix.HideFlashes ? .52f : 1);
            if (action == "Cross")
            {
                // 회전하며 칼이 화면 앞으로 나올 때만 궤적 폭과 두께가 함께 커진다.
                var depth = Sin(PI * p);
                var center = x - 49 + 17 * Cos(PI * p);
                _canvas.Draw(_slash, center, _contact - 7 + p * 14, 174 + 34 * depth, 34 + 33 * depth,
                    Alpha(Warm, opacity), 8 - p * 13);
                _canvas.Draw(_slash, center - 3, _contact - 10 + p * 14, 166 + 36 * depth, 31 + 30 * depth,
                    Alpha(Color.white, opacity), 9 - p * 13);
            }
            else
            {
                var dir = action == "Rise" ? -1 : 1;
                var y = _contact + dir * (-15 + p * 28);
                var angle = dir * (-32 + p * 56);
                _canvas.Draw(_slash, x - 26, y, 120, dir * 127, Alpha(Warm, opacity), angle);
                _canvas.Draw(_slash, x - 31, y - dir, 110, dir * 126, Alpha(Color.white, opacity), angle + 3 * dir);
            }
        }

        private void Decoration()
        {
            if (!_game.Mix.Enabled(CueTrack.Effects)) return;
            var chart = Score;
            var first = chart.FirstDecoration(_beat);
            // 예정된 박이 지나도 늦게 막거나 맞았을 때 처음 터질 수 있다. 원래 그리기 순서를 유지한다.
            foreach (var index in chart.ReactiveDecorations)
            {
                if (index >= first) break;
                DrawDecoration(chart.Decorations[index]);
            }
            for (var i = first; i < chart.Decorations.Length && chart.Decorations[i].TriggerBeat <= _beat; i++)
                DrawDecoration(chart.Decorations[i]);
        }

        private void DrawDecoration(LevelEvent e)
        {
            if (Performance.EvaluateCue(e, out var start) != CueResult.Ready || start > _beat) return;
            var age = _beat - start;
            if (age > Max(.4f, e.durationBeats)) return;
            if (e.kind == CueKind.Burst && start < _lastSeek) return;
            var count = Clamp(RoundToInt(e.value), 1, 56);
            var t = age / Max(.4f, e.durationBeats);
            if (e.kind == CueKind.Barrage)
            {
                if (!_game.Mix.ReduceMotion) Barrage(e, count, t);
                return;
            }
            var x = e.preset == "Player" ? _hero : _boss;
            var y = e.preset == "Player" ? _contact : _bossY;
            for (var j = 0; j < count; j++)
            {
                var phase = j * 2.39f + e.seed;
                var radius = (.72f + .28f * Sin(j * 4.37f + e.seed)) * t * (_game.Mix.ReduceMotion ? .24f : 1);
                var tint = Alpha(j % 2 == 0 ? Gold : Color.white, .8f * (1 - t));
                _canvas.Dot(x + Cos(phase) * 162 * radius, y + Sin(phase) * 120 * radius + t * t * 54,
                    7, 4, tint, phase * 57);
            }
        }

        // 장식은 판정선보다 멀리서 사라진다. 같은 박으로 이동하면 입자 배치도 동일해야 한다.
        private void Barrage(LevelEvent e, int count, float elapsed)
        {
            var spread = e.secondary > 0 ? Clamp(e.secondary, .25f, 2) : 1;
            var color = new Color(.82f, .8f, 1f);
            for (var j = 0; j < count; j++)
            {
                var lane = (j + .5f) / count;
                var row = j % 3;
                var seed = Repeat(e.seed * .137f + j * .618034f, 1);
                var lag = e.preset switch
                {
                    "Rain" => seed * .52f,
                    "Spiral" => lane * .48f,
                    "Wave" => lane * .36f,
                    _ => row * .08f
                };
                var t = (elapsed - lag) / (1 - lag);
                if (t <= 0 || t >= 1) continue;
                var arc = Sin(PI * t);
                var x = Lerp(_source, _hero + (_source - _hero) * .13f, t);
                var y = _bossY - 144 * arc;
                var angle = -16f;
                switch (e.preset)
                {
                    case "Rain":
                        x = _source - .79f * (_source - _hero) * lane - t * 58 * spread;
                        y = -8 + (_floor + 2) * t * t;
                        angle = -77;
                        break;
                    case "Spiral":
                        var p = lane * PI * 8 + 6 * t + e.seed;
                        x += Cos(p) * 112 * arc * spread;
                        y += Sin(p) * 70 * arc * spread;
                        angle = p * Rad2Deg;
                        break;
                    case "Wave":
                        y += Sin(t * PI * 4 + row * PI * .67f + e.seed) * 52 * arc * spread;
                        angle = Cos(t * PI * 4) * 33;
                        break;
                    default:
                        x += (lane - .5f) * arc * 90;
                        y += (lane - .5f) * spread * 185 * arc;
                        angle = (lane - .5f) * 58;
                        break;
                }
                _canvas.Dot(x, y, 6 + seed * 9, 3, Alpha(row == 0 ? color : Color.white, .47f * arc), angle);
            }
        }
    }
}
