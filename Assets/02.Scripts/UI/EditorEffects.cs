using System;
using System.Linq;
using _02.Scripts.Manager;
using _02.Scripts.Settings;
using UnityEngine;
using UnityEngine.UIElements;
using NoteData = _02.Scripts.Manager.Note;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private static readonly string[] ConditionNames = { "항상", "입력 성공", "입력 실패", "버티기 시작", "처치 성공", "처치 실패" };

        private void ShowCues() => ShowCueTrack(CueTrack.Camera);

        private void ShowCueTrack(CueTrack track)
        {
            if (ReadOnly) return;
            if (track == CueTrack.Sound) { AddSound(); return; }
            ShowWindow($"{InsertAt:0.###}박에 연출 추가");
            var tabs = Row(_modalBody);
            tabs.AddToClassList("subtabs");
            var choices = new VisualElement();
            choices.AddToClassList("cue-options");
            _modalBody.Add(choices);
            foreach (var tab in new[] { CueTrack.Camera, CueTrack.Boss, CueTrack.Background, CueTrack.Effects, CueTrack.Progress })
            {
                var icon = tab switch
                {
                    CueTrack.Camera => Tool.Camera,
                    CueTrack.Boss => Tool.Boss,
                    CueTrack.Background => Tool.Stage,
                    CueTrack.Effects => Tool.Particles,
                    _ => Tool.Flag
                };
                var button = ActionButton(tabs, LaneTitles[(int)tab], () => Select(tab), icon: icon);
                button.name = "CueTab" + tab;
            }

            void Select(CueTrack lane)
            {
                choices.Clear();
                foreach (var tab in tabs.Children())
                    tab.EnableInClassList("chosen", tab.name == "CueTab" + lane);
                if (lane == CueTrack.Camera)
                {
                    var head = Row(choices);
                    head.AddToClassList("camera-row");
                    Help(head, "바로 넣기", "title").AddToClassList("flex");
                    var compare = ActionButton(head, "움직임 비교", CompareShots);
                    compare.name = "CompareShots";
                    compare.RemoveFromClassList("flex");
                    WithOriginal(compare, _playIcon);
                    var camera = Row(choices);
                    for (var i = 0; i < CameraMoves.Length; i++)
                    {
                        if (i == 3) camera = Row(choices);
                        var index = i;
                        var move = CameraMoves[i];
                        ActionButton(camera, move.title, () => PlaceShot(CameraEvents(index)), icon: move.icon).name = "CameraShot" + i;
                    }
                }
                Help(choices, LaneTitles[(int)lane] + " 트랙", "section");
                var row = Row(choices);
                var count = 0;
                foreach (CueKind kind in Enum.GetValues(typeof(CueKind)))
                {
                    if (new LevelEvent { kind = kind }.Track != lane) continue;
                    if (count > 0 && count % 3 == 0) row = Row(choices);
                    count++;
                    var action = ActionButton(row, CueTitle(kind), () =>
                    {
                        HideWindow();
                        AddCue(kind);
                    });
                    WithMarker(action, Symbol(new LevelEvent { kind = kind }), Color.white);
                    action.name = "Cue" + kind;
                    action.SetEnabled(!_doc.IsLocked(lane));
                }
            }
            Select(track);
        }

        private static readonly (string title, Tool icon, string detail)[] CameraMoves =
        {
            ("칼끝 확대", Tool.Focus, "검이 닿는 쪽으로 당겨 보기"),
            ("보스 등장", Tool.Boss, "보스 동작에 맞춰 다가가기"),
            ("무대 전경", Tool.Stage, "화면을 넓히고 빛 번짐 추가"),
            ("한 박 충격", Tool.Tremor, "잠깐 흔들며 빠르게 확대"),
            ("추격 가속", Tool.Speed, "배경을 빠르게 흘려보내기"),
            ("기본 구도로", Tool.Reset, "화면 크기와 위치 되돌리기")
        };

        private NoteData ShotOwner => _doc.Selection.Count == 1 ? Data.pattern.Find(n => _doc.Selection.Contains(n.id)) : null;
        private float ShotSpan => ShotOwner is { IsHold: true } note ? note.durationBeats : 2;

        private void CompareShots()
        {
            var at = InsertAt;
            SamplePage("카메라 연출 비교");
            void Preview(Button button, int index)
            {
                var original = index < 0;
                var cues = original ? Array.Empty<LevelEvent>() : CameraEvents(index);
                var scene = Data.Copy();
                scene.events.AddRange(cues.Select(e => e.Copy()));
                var title = original ? "현재 화면" : CameraMoves[index].title;
                var detail = original ? "지금 맵에 있는 연출만 재생합니다." :
                    $"{string.Join(", ", cues.Select(e => CueTitle(e.kind)))}   {cues.Max(e => e.durationBeats):0.###}박";
                var canPlay = index != 4 || Data.Movement == BattleMovement.Pursuit;
                if (!canPlay) detail = "맵에서 이동 방식을 추격으로 바꾸면 쓸 수 있습니다.";
                var locked = cues.Any(e => _doc.IsLocked(e.Track));
                if (locked) detail = "이 연출에 쓰는 트랙의 잠금을 먼저 풀어 주세요.";
                var summary = original ? "원래 구도와 비교해 보세요." : ShotOwner != null ? "선택한 노트에 연결" : $"{at:0.###}박부터 재생";
                PlaySample(button, scene, title, detail, summary, "이 연출 넣기",
                    original || locked || !canPlay ? null : () => PlaceShot(cues), cues);
            }

            Choice(_choices, "CameraOriginal", "현재 화면", "추가하기 전", SmallImage(_tools, ToolTile(Tool.Monitor), Color.white),
                b => Preview(b, -1));
            Button first = null;
            for (var i = 0; i < CameraMoves.Length; i++)
            {
                var index = i;
                var move = CameraMoves[i];
                var option = Choice(_choices, "CameraExample" + i, move.title, move.detail,
                    SmallImage(_tools, ToolTile(move.icon), Color.white), b => Preview(b, index));
                first ??= option;
            }
            Preview(first, 0);
        }

        private LevelEvent[] CameraEvents(int style)
        {
            var bundle = new PatternBundle();
            var owner = ShotOwner;
            var at = InsertAt;
            void Add(CueKind kind, float value, float duration, float y = 0, Transition ease = Transition.Pulse)
            {
                bundle.cues.Add(new LevelEvent
                {
                    kind = kind, value = value, durationBeats = duration, easing = ease, secondary = y,
                    ownerId = owner?.id, TriggerBeat = at
                });
            }
            switch (style)
            {
                case 0:
                    var span = ShotSpan;
                    Add(CueKind.CameraZoom, .19f, span);
                    Add(CueKind.CameraPan, .083f, span, -.024f);
                    break;
                case 1:
                    Add(CueKind.CameraZoom, .07f, 3);
                    Add(CueKind.CameraPan, -.06f, 3, .045f);
                    Add(CueKind.BossPose, 1.4f, 3);
                    break;
                case 2:
                    Add(CueKind.CameraZoom, -.096f, 4);
                    Add(CueKind.CameraPan, -.045f, 4, .042f);
                    Add(CueKind.Bloom, 1.35f, 4);
                    break;
                case 3:
                    Add(CueKind.Shake, 6, .32f);
                    Add(CueKind.CameraZoom, .14f, 1);
                    break;
                case 4:
                    Add(CueKind.TravelSpeed, 2.1f, 4);
                    Add(CueKind.CameraPan, -.041f, 4, -.024f);
                    Add(CueKind.CameraZoom, -.054f, 4);
                    break;
                default:
                    Add(CueKind.CameraZoom, 0, 1, ease: Transition.Smooth);
                    Add(CueKind.CameraPan, 0, 1, ease: Transition.Smooth);
                    break;
            }
            return bundle.cues.ToArray();
        }

        private void PlaceShot(LevelEvent[] cues)
        {
            if (ReadOnly) return;
            if (cues.Any(c => _doc.IsLocked(c.Track)))
            {
                Warn("이 연출에 쓰는 트랙의 잠금을 먼저 풀어 주세요.");
                return;
            }
            if (_modalShown) HideWindow();
            Edit("카메라 연출", (level, ids) =>
            {
                ids.Clear();
                foreach (var cue in cues)
                {
                    level.events.Add(cue);
                    ids.Add(cue.id);
                }
            });
            SelectTab(Tab.Properties);
        }

        private void AddCue(CueKind kind)
        {
            if (kind == CueKind.Sound) { AddSound(); return; }
            if (kind == CueKind.BossAnimation) { ChooseAnimation(); return; }
            if (kind == CueKind.LayerMotion) { AddMotionKey(_motion); return; }
            if (kind == CueKind.PostProcess) { AddFilterKey(_filter); return; }
            var cue = new LevelEvent { TriggerBeat = InsertAt, kind = kind };
            switch (kind)
            {
                case CueKind.State: cue.playDustParticle = true; break;
                case CueKind.BossCue: cue.preset = "Defend"; cue.value = .5f; cue.durationBeats = .72f; break;
                case CueKind.BossPose: cue.durationBeats = 2; cue.easing = Transition.Pulse; break;
                case CueKind.CameraZoom: cue.durationBeats = 2; cue.value = .12f; cue.easing = Transition.Pulse; break;
                case CueKind.CameraPan: cue.durationBeats = 2; cue.value = .07f; cue.easing = Transition.Pulse; break;
                case CueKind.Shake: cue.durationBeats = .4f; cue.value = 5; break;
                case CueKind.Palette: cue.durationBeats = 4; cue.preset = "Dusk"; break;
                case CueKind.Saturation: cue.durationBeats = 2; cue.value = .55f; break;
                case CueKind.Bloom: cue.durationBeats = 2; cue.value = 1.35f; break;
                case CueKind.Weather: cue.durationBeats = 16; cue.preset = "Petal"; cue.value = .72f; break;
                case CueKind.Burst: cue.durationBeats = .85f; cue.value = 21; cue.preset = "Boss"; break;
                case CueKind.Barrage: cue.durationBeats = 2; cue.value = 18; cue.preset = "Fan"; cue.secondary = 1; break;
                case CueKind.TravelSpeed: cue.durationBeats = 2; cue.value = .2f; cue.easing = Transition.Pulse; break;
                case CueKind.Tempo: cue.value = Data.defaultBpm; break;
                case CueKind.Flash: cue.durationBeats = .35f; cue.value = .19f; break;
            }
            PlaceCue(cue);
        }

        private void PlaceCue(LevelEvent cue)
        {
            var owners = Data.pattern.Where(n => _doc.Selection.Contains(n.id)).ToArray();
            if (owners.Length == 1) cue.ownerId = owners[0].id;
            if (cue.kind == CueKind.Tutorial)
            {
                var hit = owners.Length == 0
                    ? _game.Chart.Hits.FirstOrDefault(t => t.Note.HitBeat >= cue.TriggerBeat)
                    : _game.Chart.Hits.FirstOrDefault(t => _doc.Selection.Contains(t.Note.id) ||
                        t.Parent != null && _doc.Selection.Contains(t.Parent.Note.id));
                if (hit == null || hit.BracedBy != null)
                {
                    Warn("처음 누를 탄을 골라 주세요. 버티며 벨 때는 버티기의 시작을 고르세요.");
                    return;
                }
                var note = hit.Note;
                cue.ownerId = note.id;
                cue.preset = note.noteType;
                cue.text = note.IsHold ? "검에 남은 선이 사라지면 놓으세요." : note.IsGuard ? "이 탄을 막으세요." : "이 탄을 베세요.";
                cue.TriggerBeat = Mathf.Max(hit.FlightStartBeat, note.HitBeat - 1);
            }
            Edit(CueTitle(cue.kind), (data, ids) =>
            {
                if (_doc.IsLocked(cue.Track)) throw new InvalidOperationException("잠긴 트랙입니다.");
                data.events.Add(cue);
                ids.Clear();
                ids.Add(cue.id);
            });
            SelectTab(Tab.Properties);
        }

        private void EditEvents(Action<LevelEvent> edit)
        {
            Edit("연출 속성", (data, ids) =>
            {
                foreach (var e in data.events)
                {
                    if (!ids.Contains(e.id) || !_doc.CanChange(e)) continue;
                    if (StageTracks && _artTab != ArtTab.Layers && StageLane(e) < 0) continue;
                    if (StageTracks && _artTab == ArtTab.Motion && e.kind != CueKind.LayerMotion) continue;
                    edit(e);
                }
            });
        }

        private void EventFields(LevelEvent[] cues)
        {
            var first = cues[0];
            var mixed = cues.Any(e => e.kind != first.kind);
            if (cues.Length > 1 || _doc.Selection.Count > 1)
                Section(mixed ? "공통 연출 속성" : CueTitle(first.kind));
            if (cues.Length == 1)
            {
                Number("시작 박", first.TriggerBeat, v => EditEvents(e => e.TriggerBeat = v), -1024, 10000000);
                if (!string.IsNullOrEmpty(first.ownerId))
                {
                    var owner = Data.pattern.Find(n => n.id == first.ownerId);
                    var links = Row(_fields);
                    if (owner != null)
                    {
                        var back = ActionButton(links, $"{owner.HitBeat:0.###}박 {ActionName(owner)}로 이동", () =>
                        {
                            _doc.ChangeSelection(owner.id, false, false);
                            Jump(owner.HitBeat);
                            SelectionChanged();
                        });
                        WithImage(back, Thumbnail(owner));
                        back.name = "EventOwner";
                    }
                    ActionButton(links, "연결 해제", () => EditEvents(e => e.Unlink()));
                }
            }
            if (mixed)
            {
                Help(_fields, "같은 종류끼리 선택하면 강도와 지속 시간을 한 번에 바꿀 수 있습니다.");
                return;
            }
            if (first.kind is not (CueKind.State or CueKind.Checkpoint or CueKind.Tutorial or CueKind.Sound or CueKind.Tempo))
                Number("길이 (박)", first.durationBeats, v => EditEvents(e => e.durationBeats = v),
                    first.kind == CueKind.BossAnimation ? .01f : 0, 100000, cues.Any(e => e.durationBeats != first.durationBeats));
            if (first.kind is CueKind.CameraZoom or CueKind.CameraPan or CueKind.Palette or CueKind.TravelSpeed or
                CueKind.Saturation or CueKind.Bloom or CueKind.BossPose or CueKind.LayerMotion or CueKind.PostProcess)
                Pick("변화 방식", Curves, (int)first.easing, i => EditEvents(e => e.easing = (Transition)i),
                    cues.Any(e => e.easing != first.easing));
            void Amount(string title, float min, float max) =>
                Number(title, first.value, v => EditEvents(e => e.value = v), min, max, cues.Any(e => e.value != first.value));
            void Second(string title, float min, float max) =>
                Number(title, first.secondary, v => EditEvents(e => e.secondary = v), min, max, cues.Any(e => e.secondary != first.secondary));
            void Presets(string title, string[] keys, string[] names) =>
                Pick(title, names, Array.IndexOf(keys, first.preset), i => EditEvents(e => e.preset = keys[i]),
                    cues.Any(e => e.preset != first.preset));
            if (first.CanReact)
            {
                Pick("재생 조건", ConditionNames,
                    (int)first.condition, i => EditEvents(e => e.condition = (CueCondition)i),
                    cues.Any(e => e.condition != first.condition));
                if (first.NeedsTarget)
                    Help(_fields, "연결한 입력의 결과를 기다립니다. Ctrl로 입력과 연출을 함께 선택하면 연결할 수 있습니다.");
                else if (first.condition != CueCondition.Beat)
                    Help(_fields, "마지막 판정이 끝난 뒤 처치 결과에 따라 재생합니다.");
            }
            switch (first.kind)
            {
                case CueKind.LayerMotion:
                case CueKind.PostProcess: ArtKeyAmounts(cues); break;
                case CueKind.BossAnimation: AnimationFields(cues); break;
                case CueKind.State:
                    Pick("먼지", new[] { "이전 상태 유지", "켜기", "끄기" },
                        !first.playDustParticle.HasValue ? 0 : first.playDustParticle.Value ? 1 : 2,
                        i => EditEvents(e => e.playDustParticle = i == 0 ? null : i == 1),
                        cues.Any(e => e.playDustParticle != first.playDustParticle));
                    if (first.playDustParticle == true)
                    {
                        Amount("먼지 양", 0, 1.8f);
                        Help(_fields, "날씨와 함께 떠다닙니다. 먼지를 끌 박에는 먼지 연출을 하나 더 넣고 끄기를 고르세요.");
                    }
                    Pick("체크포인트", new[] { "없음", "설정" }, first.Checkpoint ? 1 : 0,
                        i => EditEvents(e => e.isCheckpoint = i == 1), cues.Any(e => e.Checkpoint != first.Checkpoint));
                    break;
                case CueKind.Checkpoint:
                    Help(_fields, "다시 도전할 때는 이 지점보다 네 박 앞에서 시작합니다.");
                    break;
                case CueKind.Tutorial:
                    if (string.IsNullOrEmpty(first.ownerId))
                        Presets("다음 입력", new[] { "Attack", "Defend" }, new[] { "베기", "방어" });
                    Help(_fields, "전투에서 이 탄이 다가오면 느려집니다. 표시된 키를 누르면 바로 판정합니다.");
                    break;
                case CueKind.BossCue:
                    Presets("시범 동작", new[] { "Attack", "Defend" }, new[] { "베기", "방어" });
                    Amount("음량", 0, 1);
                    break;
                case CueKind.CameraZoom:
                    Amount("확대 비율", -.1f, .3f);
                    Help(_fields, "0.1은 10% 확대입니다. 0을 넣으면 원래 구도로 돌아옵니다.");
                    break;
                case CueKind.CameraPan: Amount("가로 비율", -.16f, .16f); Second("세로 비율", -.1f, .1f); break;
                case CueKind.Shake: Amount("세기", 0, 12); break;
                case CueKind.BossPose: Amount("기울기 배율", -2, 2); break;
                case CueKind.Saturation: Amount("채도", 0, 1.8f); break;
                case CueKind.Bloom: Amount("발광 배율", 0, 2); break;
                case CueKind.TravelSpeed:
                    Amount("속도 배율", 0, 5);
                    if (Data.Movement != BattleMovement.Pursuit)
                        Help(_fields, "맵에서 이동 방식을 추격으로 바꾸면 속도가 적용됩니다.");
                    break;
                case CueKind.Flash: Amount("불투명도", 0, .35f); break;
                case CueKind.Palette: Presets("하늘", Themes, ThemeNames); break;
                case CueKind.Weather:
                    Presets("날씨", new[] { "Snow", "Rain", "Petal", "Embers", "Mist" }, new[] { "눈", "비", "꽃잎", "불씨", "물안개" });
                    Amount("양", 0, 1.8f);
                    Second("바람", -1, 1);
                    Number("배치 번호", first.seed, v => EditEvents(e => e.seed = Mathf.RoundToInt(v)), 0, 100000,
                        cues.Any(e => e.seed != first.seed));
                    Help(_fields, "바람은 음수면 왼쪽, 양수면 오른쪽으로 붑니다. 배치 번호를 바꾸면 입자가 다른 자리에서 출발합니다.");
                    break;
                case CueKind.Sound:
                    SoundFields(cues);
                    Amount("음량", 0, 1);
                    Second("음높이", .5f, 2);
                    break;
                case CueKind.Burst:
                case CueKind.Barrage:
                    if (first.kind == CueKind.Burst)
                        Presets("위치", new[] { "Boss", "Player" }, new[] { "보스", "플레이어" });
                    else
                    {
                        Presets("흐름", new[] { "Fan", "Spiral", "Rain", "Wave" }, new[] { "부채꼴", "나선", "빗줄기", "파동" });
                        Number("퍼짐 배율", first.secondary > 0 ? first.secondary : 1, v => EditEvents(e => e.secondary = v),
                            .25f, 2, cues.Any(e => e.secondary != first.secondary));
                        Help(_fields, "배경 입자입니다. 검에 닿기 전에 사라지고 판정은 없습니다.");
                    }
                    Amount("개수", 1, 56);
                    Number("시드", first.seed, v => EditEvents(e => e.seed = Mathf.RoundToInt(v)), 0, 100000,
                        cues.Any(e => e.seed != first.seed));
                    break;
                case CueKind.Tempo:
                    Amount("새 BPM", 1, 1000);
                    Help(_fields, "입력 박은 고정하고 이 지점부터 초 단위 시각을 다시 계산합니다.");
                    break;
            }
            if (cues.Length == 1 && first.kind == CueKind.BossCue)
                ActionButton(_fields, "소리 미리 듣기", () => ListenToCue(first), "audition");
            Entry(first.kind == CueKind.Tutorial ? "안내 문구" : "구간 이름", first.text,
                v => EditEvents(e => e.text = v), cues.Any(e => e.text != first.text));
            ActionButton(_fields, "직전부터 보기", () => { Jump(first.TriggerBeat - 1); _game.Play(); }).name = "PlayClip";
        }

        private PatternBundle Recipe(int index)
        {
            var bundle = new PatternBundle();
            var group = Guid.NewGuid().ToString("N");
            NoteData Add(float offset, string type, Skin skin, Mechanic mechanic, Flight flight, float size = 1)
            {
                var note = new NoteData
                {
                    HitBeat = offset, noteType = type, skin = skin, mechanic = mechanic,
                    flight = flight, leadBeats = 3, groupId = group, size = size
                };
                bundle.notes.Add(note);
                return note;
            }
            if (index == 0)
            {
                var skin = Data.bossId == "SteamCrab" ? Skin.Boss : Skin.Mushroom;
                Add(0, "Attack", skin, Mechanic.Armor, Flight.Step, 1.5f);
                Add(1, "Attack", skin, Mechanic.Break, Flight.Arc, 1.2f);
            }
            else if (index == 1)
            {
                Add(0, "Attack", Skin.Slime, Mechanic.Split, Flight.Arc, 1.9f);
                Add(2, "Attack", Skin.Slime, Mechanic.Fragment, Flight.Rush);
                Add(3, "Defend", Skin.Slime, Mechanic.Fragment, Flight.Arc);
            }
            else if (index == 2 || index == 3)
            {
                var hold = Add(0, "Defend", index == 2 ? Skin.Sword : Skin.Cable, Mechanic.Normal, Flight.Arc);
                hold.durationBeats = index == 2 ? 1.5f : 4;
                bundle.cues.Add(new LevelEvent { kind = CueKind.CameraZoom, value = .1f, durationBeats = hold.durationBeats,
                    easing = Transition.Pulse, ownerId = hold.id });
                bundle.cues.Add(new LevelEvent { kind = CueKind.Burst, TriggerBeat = hold.durationBeats,
                    durationBeats = .6f, value = 15, preset = "Player", ownerId = hold.id, condition = CueCondition.Hit });
            }
            else if (index == 4)
                Add(0, "Attack", Skin.Boss, Mechanic.Normal, Flight.StopAndDash, 1.5f).leadBeats = 4;
            else
            {
                for (var i = 0; i < 4; i++)
                    Add(i, i < 2 ? "Defend" : "Attack", Skin.Boss, Mechanic.Normal, i < 2 ? Flight.Arc : Flight.Rush);
                bundle.cues.Add(new LevelEvent { kind = CueKind.Barrage, durationBeats = 3, value = 28, preset = "Spiral", secondary = 1 });
                bundle.cues.Add(new LevelEvent { kind = CueKind.BossPose, durationBeats = 4, value = 1, easing = Transition.Pulse });
            }
            return bundle;
        }
    }
}
