using System;
using System.Linq;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;
using NoteData = _02.Scripts.Manager.Note;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private static string ShelfTitle(LayerSlot slot) => slot switch
        {
            LayerSlot.Projectile => "내 노트",
            LayerSlot.Particle => "내 파티클",
            _ => "보스 동작"
        };

        private void ChooseClip(string label, LayerSlot slot, string selected, string fallback,
            Action<string> choose, bool mixed = false)
        {
            var choices = Data.layers.Where(l => l.slot == slot).ToList();
            if (choices.Count == 0) return;
            var names = choices.Select((l, i) => $"{i + 1}  {l.name}").ToList();
            var index = choices.FindIndex(l => l.id == selected);
            if (fallback != null)
            {
                names.Insert(0, fallback);
                choices.Insert(0, null);
                index++;
            }
            Pick(label, names.ToArray(), index, i => choose(choices[i]?.id), mixed);
        }

        private void BossFields()
        {
            var boss = Data.customBoss;
            var row = Row(_fields);
            if (boss == null)
                ActionButton(row, "새 보스 만들기", () => ShowClips(LayerSlot.BossAnimation, "대기로 쓰기", NewBoss), icon: Tool.Boss).name = "NewBoss";
            else
                Help(row, boss.name, "title").AddToClassList("flex");
            ActionButton(row, "보스 동작", () => ShowClips(LayerSlot.BossAnimation, "이 박에 재생", AnimateAtCursor), icon: Tool.Animate).name = "BossClips";
            if (boss == null) return;
            ActionButton(_fields, $"보스의 공격 관리   {boss.attacks.Count}개", ManageAttacks, icon: Tool.Pattern).name = "ManageAttacks";

            void Change(Action<BossArt> edit) => Edit("보스 설정", (level, _) => edit(level.customBoss));
            Fold("보스 설정", () =>
            {
                Entry("보스 이름", boss.name, name => Change(b => b.name = name.Trim()));
                Number("키", boss.height, v => Change(b => b.height = v), 32, 360);
                Check("공중에 띄우기", boss.hover, v => Change(b => b.hover = v));
                Section("기본 동작");
                LinkedPngButton(LayerSlot.BossAnimation);
                void Pose(string title, string current, Action<BossArt, string> set, bool idle = false) =>
                    ChooseClip(title, LayerSlot.BossAnimation, current, idle ? null : "대기 그림", id => Change(b => set(b, id)));
                Pose("대기", boss.idle, (b, id) => b.idle = id, true);
                Pose("준비", boss.ready, (b, id) => b.ready = id);
                Pose("발사", boss.strike, (b, id) => b.strike = id);
                Pose("피격", boss.hit, (b, id) => b.hit = id);
                Pose("쓰러짐", boss.defeat, (b, id) => b.defeat = id);
                ActionButton(_fields, "동작 추가", () => BrowseClip(LayerSlot.BossAnimation, null, "동작 저장", null), icon: Tool.Import);
                Section("기본 노트");
                void Shot(string title, string current, Action<BossArt, string> set) =>
                    ChooseClip(title, LayerSlot.Projectile, current, "내장 그림", id => Change(b => set(b, id)));
                Shot("베기", boss.attack, (b, id) => b.attack = id);
                Shot("방어", boss.guard, (b, id) => b.guard = id);
                Shot("버티기", boss.hold, (b, id) => b.hold = id);
                Help(_fields, "공격마다 다른 그림을 쓰려면 채보에서 탄을 고른 뒤 그림을 바꾸세요.");
                ActionButton(_fields, "내 노트 관리", () => ShowClips(LayerSlot.Projectile), icon: Tool.Library);
                ActionButton(_fields, "내장 보스로 돌아가기", () =>
                    Edit("내장 보스 복원", (level, _) => level.customBoss = null));
            });
        }

        private void NewBoss(string id)
        {
            var idle = _game.Artwork.Clip(id);
            if (idle == null) return;
            _unfolded.Add("보스 설정");
            Edit("새 보스", (level, _) => level.customBoss = new BossArt { name = idle.name, idle = id });
            SelectTab(Tab.Level);
        }

        private void MyNotes(NoteData[] notes)
        {
            var selected = notes.Length > 0;
            var id = selected ? notes[0].artId : null;
            if (selected)
            {
                var mixed = notes.Any(n => n.artId != id);
                ChooseClip("노트 그림", LayerSlot.Projectile, id, "공격에 지정한 그림",
                    key => EditNotes(n => n.artId = key), mixed);
            }
            void Apply(string key)
            {
                if (selected) EditNotes(n => n.artId = key);
                else InsertMyNote(key);
            }
            var label = selected ? "선택에 적용" : "노트 배치";
            LinkedPngButton(LayerSlot.Projectile);
            var row = Row(_fields);
            ActionButton(row, "내 노트", () => ShowClips(LayerSlot.Projectile, label, Apply), icon: Tool.Library).name = "MyNotes";
            // 보스 기본 탄에도 바로 접근한다. 사본은 선택한 노트만 바꾼다.
            var visible = selected ? Data.ArtFor(notes[0]) : null;
            var clip = visible != null && notes.All(n => Data.ArtFor(n) == visible) ? _game.Artwork.Clip(visible) : null;
            if (clip != null)
            {
                ActionButton(row, "그림과 파티클", () => SheetEditor(clip.Copy(), "저장", null), icon: Tool.Particles).name = "EditMyNote";
                ActionButton(_fields, "사본 편집", () =>
                {
                    var copy = clip.Copy();
                    copy.id = Guid.NewGuid().ToString("N");
                    copy.name += " 사본";
                    copy.linkedPng = null;
                    SheetEditor(copy, "선택에 적용", Apply);
                }, icon: Tool.Pen).name = "ForkMyNote";
            }
            else
                ActionButton(row, "노트 만들기", () => BrowseClip(LayerSlot.Projectile, null, label, Apply), icon: Tool.Import).name = "NewNote";
        }

        private void InsertMyNote(string id)
        {
            if (_doc.LockNotes) { Warn("노트 트랙의 잠금을 풀어 주세요."); return; }
            ShowWindow($"{InsertAt:0.###}박에 노트 추가");
            Help(_modalBody, _game.Artwork.Clip(id).name, "title");
            var row = Row(_modalBody);
            void Place(bool guard, float beats)
            {
                HideWindow();
                InsertNote(guard, beats, id);
            }
            ActionButton(row, "베기", () => Place(false, 0)).name = "InsertCut";
            ActionButton(row, "방어", () => Place(true, 0)).name = "InsertGuard";
            ActionButton(row, "버티기", () => Place(true, 2)).name = "InsertHold";
            Help(_modalBody, "버티기는 두 박으로 시작합니다. 끝을 드래그하면 길이가 바뀝니다.");
        }

        private void ChooseAnimation() => ShowClips(LayerSlot.BossAnimation, "이 박에 재생", AnimateAtCursor);

        private void AnimateAtCursor(string id)
        {
            PlaceCue(new LevelEvent
            {
                TriggerBeat = InsertAt, kind = CueKind.BossAnimation, layerId = id, durationBeats = 2
            });
        }

        private void AnimationFields(LevelEvent[] cues)
        {
            var first = cues[0];
            ChooseClip("보스 동작", LayerSlot.BossAnimation, first.layerId, null,
                id => EditEvents(e => e.layerId = id), cues.Any(e => e.layerId != first.layerId));
            Pick("재생", new[] { "길이에 맞춰 한 번", "지정한 속도로 반복" }, first.repeat ? 1 : 0,
                i => EditEvents(e => e.repeat = i == 1), cues.Any(e => e.repeat != first.repeat));
            ActionButton(_fields, "동작 선택과 편집", () => ShowClips(LayerSlot.BossAnimation, "바꾸기",
                id => EditEvents(e => e.layerId = id)));
            if (Data.events.Any(e => e.kind == first.kind && e.id != first.id &&
                first.TriggerBeat < e.EndBeat && e.TriggerBeat < first.EndBeat))
                Help(_fields, "동작이 겹치면 나중에 시작한 동작부터 보여 줍니다.");
        }

        private bool ClipInUse(string id) => Data.customBoss?.Uses(id) == true ||
            Data.pattern.Exists(n => n.artId == id) || Data.events.Exists(e => e.layerId == id) ||
            Data.layers.Exists(l => l.particleId == id);

        private void ShowClips(LayerSlot slot, string label = null, Action<string> choose = null)
        {
            ShowWindow(ShelfTitle(slot));
            Help(_modalBody, slot switch
            {
                LayerSlot.Projectile => "PNG 한 장이나 시트에 파티클을 붙여 보세요. 베기와 방어는 배치할 때 고릅니다.",
                LayerSlot.Particle => "한 장이나 여러 칸으로 그린 PNG를 선택하세요. 각 입자가 사라질 때까지 한 번 재생합니다.",
                _ when label == "대기로 쓰기" => "대기 그림 한 장이면 됩니다. 준비와 발사, 피격, 쓰러짐은 나중에 추가하세요.",
                _ => "포효나 변신처럼 원하는 동작을 등록하세요. 이벤트에서 시작 박과 길이를 정할 수 있습니다."
            });
            void Return(string _) => ShowClips(slot, label, choose);
            ActionButton(_modalBody, "그림 불러오기", () =>
                BrowseClip(slot, null, label ?? "저장", choose ?? Return), "main").name = "ImportClip";
            foreach (var clip in Data.layers.Where(l => l.slot == slot))
            {
                var row = Row(_modalBody);
                row.AddToClassList("clip-item");
                var picture = new Image
                {
                    image = _game.Artwork.Picture(clip), uv = clip.FrameUV(0), scaleMode = ScaleMode.ScaleToFit
                };
                picture.AddToClassList("clip-icon");
                row.Add(picture);
                var text = new VisualElement();
                text.AddToClassList("flex");
                row.Add(text);
                Help(text, clip.name, "title");
                Help(text, clip.frames == 1 ? "한 장" : $"{clip.frames}칸");
                var actions = Row(row);
                if (choose != null)
                {
                    var button = ActionButton(actions, label, () => { HideWindow(); choose(clip.id); }, "main");
                    button.name = "ChooseClip-" + clip.id;
                    button.SetEnabled(choose != AnimateAtCursor || !_doc.IsLocked(CueTrack.Boss));
                }
                ActionButton(actions, "편집", () => SheetEditor(clip.Copy(), "저장", Return)).name = "EditClip-" + clip.id;
            }
        }
    }
}
