using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;
using NoteData = _02.Scripts.Manager.Note;
using Stage = _02.Scripts.Manager.Level;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private static string FlightHint(Flight path) => path switch
        {
            Flight.Linear => "처음부터 끝까지 같은 속도로 옵니다.",
            Flight.Arc => "위로 솟았다가 검을 향해 떨어집니다.",
            Flight.Rush => "처음에는 느리게 오다 속도를 냅니다.",
            Flight.StopAndDash => "중간에 잠깐 느려진 뒤 파고듭니다.",
            Flight.Bounce => "두 번 튀어 오릅니다.",
            Flight.Wave => "위아래로 굽이치며 날아옵니다.",
            Flight.Step => "박을 따라 조금씩 속도가 변합니다.",
            Flight.Dart => "뒤로 당겼다가 짧고 빠르게 쏩니다.",
            _ => "맵과 입력에 맞는 길을 고릅니다."
        };

        private void SetSpeed(NoteData n, float seconds)
        {
            if (n.mechanic is Mechanic.Break or Mechanic.Fragment) return;
            var clock = _game.Chart.Clock;
            if (seconds < .5f) n.flight = Flight.Dart;
            else if (n.flight == Flight.Dart) n.flight = n.IsGuard ? Flight.Arc : Flight.Rush;
            clock.SetFlightTime(n, seconds, n.flight == Flight.Dart ? BeatClock.DartPrepareSeconds : .2f);
            if (n.flight == Flight.Dart) n.windupBeats = SpellPreset.Preparation(clock, n.HitBeat, n.leadBeats);
        }

        private void SetFlight(NoteData note, Flight path)
        {
            if (path == note.flight) return;
            if (note.flight == Flight.Dart && path != Flight.Dart && note.mechanic == Mechanic.Normal)
                SetSpeed(note, note.IsGuard ? .8f : .73f);
            note.flight = path;
            if (path == Flight.Dart) SetSpeed(note, BeatClock.DartSeconds);
        }

        private readonly List<(VisualElement dot, Target shot, bool speedOnly)> _flightDots = new();

        // 오른쪽의 후보들도 왼쪽과 같은 판정 박에 맞춘다. 각자 출발하는 박이 다르다.
        private void MoveFlightDots()
        {
            foreach (var (dot, shot, speedOnly) in _flightDots)
            {
                var area = dot.parent.contentRect;
                if (area.width < 9 || area.height < 9) continue;
                var point = FlightMarker(shot, speedOnly, area.width, area.height,
                    Mathf.Clamp(shot.Note.HitBeat - _sampleBeat, 0, shot.Lead));
                dot.style.translate = new Translate(point.x - 4, point.y - 4);
            }
        }

        private static Vector2 FlightMarker(Target shot, bool speedOnly, float w, float h, float left)
        {
            var y = speedOnly ? h * .5f : h * .63f - shot.Lift(left) * h / 150;
            return new Vector2(5 + (w - 10) * shot.Remaining(left), Mathf.Clamp(y, 4, h - 4));
        }

        private VisualElement FlightPicture(Target shot, bool compare = false, bool speedOnly = false)
        {
            var art = new VisualElement();
            if (compare && !_game.Mix.ReduceMotion)
            {
                var dot = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                dot.AddToClassList("flight-dot");
                art.Add(dot);
                _flightDots.Add((dot, shot, speedOnly));
            }
            art.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                var w = art.contentRect.width;
                var h = art.contentRect.height;
                var ink = shot.Note.IsHold ? Sustain : shot.Note.IsGuard ? Defend : Attack;
                Vector2 At(float fraction) => FlightMarker(shot, speedOnly, w, h, shot.Lead * (1 - fraction));
                p.strokeColor = ink;
                p.lineWidth = 1.7f;
                p.BeginPath();
                p.MoveTo(At(0));
                for (var i = 1; i <= 32; i++) p.LineTo(At(i / 32f));
                p.Stroke();
                for (var i = 0; i <= 4; i++)
                {
                    var at = At(i / 4f);
                    var r = i == 4 ? 3 : 1.7f;
                    RectFill(p, at.x - r, at.y - r, 2 * r, 2 * r, ink);
                }
            };
            return art;
        }

        // 새 공격뿐 아니라 이미 놓은 탄도 연결된 동작과 함께 비교한다.
        private Stage ExampleOf(NoteData[] notes, Action<NoteData> change)
        {
            var data = SampleBase();
            var selected = new HashSet<string>(notes.Select(n => n.id));
            var groups = new HashSet<string>(notes.Select(n => n.groupId).Where(id => !string.IsNullOrEmpty(id)));
            foreach (var item in Data.pattern)
            {
                var edit = selected.Contains(item.id);
                if (!edit && !groups.Contains(item.groupId)) continue;
                var note = item.Copy();
                if (edit) change?.Invoke(note);
                data.pattern.Add(note);
            }
            var owners = new HashSet<string>(data.pattern.Select(n => n.id));
            foreach (var e in Data.events)
                if (owners.Contains(e.ownerId) && e.kind is not (CueKind.Tempo or CueKind.LayerMotion))
                    data.events.Add(e.Copy());
            return data;
        }

        private void ChangeExample(Button choice, NoteData[] notes, string title, string hint, Action<NoteData> change)
        {
            var data = ExampleOf(notes, change);
            PlaySample(choice, data, title, hint, StrikeSequence(data.pattern, 0), "선택에 적용", () => EditNotes(change));
        }

        private void BrowseFlight(NoteData[] notes)
        {
            var first = notes[0];
            var target = _game.Chart.Launches.FirstOrDefault(t => t.Note.id == first.id);
            var gathering = target != null && (target.CanGather || target.Motion != HoldMotion.None);
            var fromParent = notes.Any(n => n.mechanic is Mechanic.Fragment or Mechanic.Break);
            var fromPattern = gathering || first.mechanic == Mechanic.Fragment && SpellPreset.Fragments(first.spell) > 0;
            SamplePage(fromPattern ? "공격 속도 비교" : "날아오는 길");
            if (fromPattern) Help(_choices, _game.Mix.ReduceMotion ? "이 공격은 같은 길을 따라옵니다." :
                "이 공격은 같은 길을 따라옵니다. 흰 점은 검까지 남은 거리를 보여 줍니다.");
            Action start = null;
            foreach (Flight path in Enum.GetValues(typeof(Flight)))
            {
                if (path != first.flight && ((fromPattern && path is Flight.Arc or Flight.Bounce or Flight.Wave) ||
                    (path == Flight.Dart && (fromParent || first.IsHold || !first.Required)))) continue;
                var note = first.Copy();
                SetFlight(note, path);
                var sample = new Target(note, _game.Chart.Clock, Data, 41);
                var title = FlightNames[(int)path];
                var description = FlightHint(path);
                if (path == Flight.Auto && target != null && first.flight == Flight.Auto)
                    description = $"이 탄은 ‘{FlightNames[(int)target.Path]}’으로 날아옵니다.";
                if (fromPattern && (path is Flight.Arc or Flight.Bounce or Flight.Wave))
                    description = "이 공격의 원래 속도를 씁니다.";
                void Try(Button button)
                {
                    var label = fromPattern ? "이 공격의 움직임을 유지하고 속도만 바꿉니다." : description;
                    if (path == Flight.Dart && path != first.flight) label += " 도착 박은 그대로입니다.";
                    ChangeExample(button, notes, title, label, n => SetFlight(n, path));
                }
                var duration = _game.Chart.Clock.Duration(first.HitBeat - sample.Lead, first.HitBeat);
                var item = Choice(_choices, "Flight" + path, $"{title}    {duration:0.##}초", description,
                    FlightPicture(sample, true, fromPattern), Try);
                if (path == first.flight || start == null) start = () => Try(item);
            }
            start?.Invoke();
        }

        private void BrowseSkin(NoteData[] notes)
        {
            var first = notes[0];
            SamplePage(first.IsHold ? "버티기 동작 고르기" : "탄 그림 고르기");
            var options = first.IsHold ? new[] { Skin.Boss, Skin.Sword, Skin.Cable, Skin.Snake, Skin.Lance } :
                new[] { Skin.Boss, Skin.Slime, Skin.Mushroom, Skin.Stone, Skin.Lance };
            Action start = null;
            void Offer(string key, string title, string info, string id, Skin skin)
            {
                void Set(NoteData n)
                {
                    n.artId = id;
                    if (id == null) n.skin = skin;
                }
                var example = first.Copy();
                Set(example);
                var motion = BossHolds.Resolve(Data, example);
                if (motion != HoldMotion.None)
                {
                    title = motion.Title();
                    info = motion.Charges() ? "보스가 직접 달려듭니다." : "보스의 버티기 공격";
                }
                void Try(Button button) => ChangeExample(button, notes, title,
                    motion.Charges() ? "보스가 검에 닿을 때부터 튕겨 나갈 때까지 방어를 누르세요." :
                    "그림을 바꿔도 도착할 박과 누를 키는 그대로입니다.", Set);
                var item = Choice(_choices, key, title, info, Thumbnail(example), Try);
                if (start == null || (first.artId == id && (id != null || skin == first.skin))) start = () => Try(item);
            }
            foreach (var skin in options)
            {
                var title = skin == Skin.Boss ? "공격의 기본 그림" : !first.IsHold && skin == Skin.Lance ? "슬라임 화살" : SkinNames[(int)skin];
                Offer("Skin" + skin, title, first.IsHold ? "버티기" : "기본 그림", null, skin);
            }
            foreach (var layer in Data.layers.Where(l => l.slot == LayerSlot.Projectile))
                Offer("Skin" + layer.id, layer.name, layer.frames > 1 ? $"내 그림   {layer.frames}프레임" : "내 그림", layer.id, first.skin);
            start?.Invoke();
        }

        private void StyleAttacks(NoteData[] notes)
        {
            SamplePage("지금 노트에 입힐 공격");
            Help(_choices, "준비 동작과 탄이 날아오는 모습을 바꿉니다. 누르는 박과 키는 유지합니다.");
            var group = Guid.NewGuid().ToString("N");
            Action start = null;
            foreach (BossSpell spell in Enum.GetValues(typeof(BossSpell)))
            {
                if (SpellPreset.Fragments(spell) != 0 || SpellPreset.Binds(spell) ||
                    SpellPreset.Counter(spell) && notes.Any(n => !n.IsGuard)) continue;
                void Set(NoteData n)
                {
                    n.spell = spell;
                    if (spell != BossSpell.None) n.skin = Skin.Boss;
                    n.groupId = spell <= BossSpell.Bolt ? null : group;
                }
                var title = spell == BossSpell.None ? "기본 동작으로 되돌리기" : SpellName(spell);
                var example = notes[0].Copy();
                Set(example);
                var usual = spell > BossSpell.Bolt ? SpellPreset.HitCount(spell) : 0;
                var hint = usual > 0 && notes.Length != usual
                    ? $"원래는 {usual}타인 공격입니다. 여기서는 선택한 {notes.Length}타만 날아옵니다."
                    : "왼쪽에서 준비 동작부터 검에 닿는 순간까지 확인하세요.";
                void Try(Button b) => ChangeExample(b, notes, title, hint, Set);
                var item = Choice(_choices, "Appearance" + spell, title, usual > 0 ? $"기본 {usual}타" : "한 발씩 발사", Thumbnail(example), Try);
                if (start == null || notes[0].spell == spell) start = () => Try(item);
            }
            start?.Invoke();
        }
    }
}
