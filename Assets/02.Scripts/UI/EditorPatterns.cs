using System;
using System.Linq;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private void StoreAttack()
        {
            var hasNotes = Data.pattern.Exists(n => _doc.Selection.Contains(n.id));
            var local = Data.customBoss != null && hasNotes;
            var bundle = hasNotes ? _doc.SelectedAttack(_presetName) : _doc.Capture(_presetName);
            ShowWindow(hasNotes ? "공격으로 저장" : "연출 보관");
            var name = new TextField("이름") { name = "AttackName", value = _presetName, maxLength = 80 };
            name.AddToClassList("field");
            _modalBody.Add(name);
            Help(_modalBody, PatternSummary(bundle), "section");
            PatternStrip(_modalBody, bundle);
            if (hasNotes) Help(_modalBody, "같은 묶음의 탄과 연결한 연출도 함께 저장합니다. 꺼내 쓸 때 첫 입력이 선택한 박에 옵니다.");
            if (local)
            {
                var boss = Data.customBoss;
                Help(_modalBody, $"{boss.name}의 공격은 이 맵에 저장됩니다. 그림과 동작은 맵에 있는 파일을 같이 씁니다.");
                ActionButton(_modalBody, "이 보스의 공격에 추가", () =>
                {
                    _doc.SaveAttack(Cursor, name.value);
                    HideWindow();
                    _game.Preview(Data, Cursor);
                    Changed();
                    Toast($"{name.value.Trim()} 저장 완료");
                }, "main", Tool.Insert).name = "SaveBossAttack";
                if (boss.attacks.Count > 0)
                    ActionButton(_modalBody, "기존 공격 수정", () => ReplaceAttack(name.value), icon: Tool.Pen);
            }
            Help(_modalBody, "보관함에 넣어 두면 이 컴퓨터의 다른 맵에서도 꺼내 쓸 수 있습니다.");
            ActionButton(_modalBody, "패턴 보관함에 저장", () =>
            {
                bundle.name = name.value;
                new PatternLibrary(PatternLibrary.Location).Add(bundle);
                HideWindow();
                Toast($"{bundle.name} 저장 완료");
            }, local ? null : "main").name = "SavePattern";
        }

        private void ReplaceAttack(string name)
        {
            ShowWindow("수정할 공격 선택");
            Help(_modalBody, "목록에서 고른 공격을 지금 선택한 노트와 연출로 교체합니다. 이미 배치한 노트는 그대로 남습니다.");
            foreach (var attack in Data.customBoss.attacks)
            {
                var index = Data.customBoss.attacks.IndexOf(attack);
                ActionButton(_modalBody, attack.name, () =>
                {
                    _doc.SaveAttack(Cursor, name == _presetName ? attack.name : name, index);
                    HideWindow();
                    _game.Preview(Data, Cursor);
                    Changed();
                });
            }
        }

        private void ManageAttacks()
        {
            ShowWindow("보스의 공격");
            Help(_modalBody, "채보에서 노트와 연출을 선택해 ‘공격으로 저장’을 누르세요. 목록에서 지워도 배치한 공격은 남습니다.");
            foreach (var attack in Data.customBoss.attacks)
            {
                var index = Data.customBoss.attacks.IndexOf(attack);
                var field = new TextField("이름") { value = attack.name, maxLength = 80 };
                field.AddToClassList("field");
                _modalBody.Add(field);
                var actions = Row(_modalBody);
                ActionButton(actions, "미리 보기", () => BrowseAttacks(AttackPage.Suggested, "MyAttack" + index), icon: Tool.Monitor);
                ActionButton(actions, "이름 변경", () =>
                {
                    Edit("공격 이름 변경", (l, _) => l.customBoss.attacks[index].name = field.value.Trim());
                    ManageAttacks();
                });
                ActionButton(actions, "목록에서 삭제", () =>
                {
                    Edit("보스 공격 삭제", (l, _) => l.customBoss.attacks.RemoveAt(index));
                    ManageAttacks();
                });
            }
        }

        private void PreviewWrap(Manager.Note[] notes)
        {
            SamplePage("깨질 탄 선택");
            var at = notes[0].HitBeat;
            Action first = null;
            foreach (var id in new[] { BossSpell.SporePod, BossSpell.FryPod, BossSpell.Shrapnel, BossSpell.GlassBreak, BossSpell.TwinFlame })
            {
                if (SpellPreset.Fragments(id) != notes.Length) continue;
                var example = SpellPreset.Create(id, _game.Chart.Clock, at);
                void Try(Button selected)
                {
                    var data = SampleBase();
                    data.pattern.AddRange(notes.Select(n => n.Copy()));
                    var preview = new ChartDocument(data);
                    preview.Selection.UnionWith(notes.Select(n => n.id));
                    preview.WrapSplit(at, id);
                    var locked = _doc.IsLocked(CueTrack.Sound);
                    PlaySample(selected, preview.Data, SpellName(id),
                        locked ? "이 예시를 쓰려면 효과음 트랙의 잠금을 푸세요." : "선택한 노트가 이 탄에서 갈라집니다. 각 조각은 원래 박에 닿습니다.",
                        StrikeSequence(preview.Data.pattern, 0), "조각으로 연결", locked ? null : () =>
                        {
                            Command(() => _doc.WrapSplit(Cursor, id));
                            SelectTab(Tab.Properties);
                        });
                }
                var card = Choice(_choices, "Wrap" + id, SpellName(id), $"{at + example.notes[0].HitBeat:0.###}박에 갈라짐",
                    Thumbnail(example.notes[0]), Try);
                first ??= () => Try(card);
            }
            first?.Invoke();
        }

        private static string PatternSummary(PatternBundle bundle)
        {
            var required = bundle.notes.Count(n => n.Required);
            var holds = bundle.notes.Count(n => n.IsHold);
            return $"입력 {required}타    버티기 {holds}회    연출 {bundle.cues.Count}개";
        }

        private void ShowPatterns()
        {
            if (ReadOnly) return;
            ShowWindow("패턴 보관함");
            PatternLibrary library;
            try { library = new PatternLibrary(PatternLibrary.Location); }
            catch (Exception ex)
            {
                Help(_modalBody, "보관함을 열 수 없습니다. 파일을 그대로 두었습니다.");
                Help(_modalBody, PatternLibrary.Location);
                Help(_modalBody, ex.Message);
                return;
            }
            if (library.Items.Count == 0)
                Help(_modalBody, "노트를 고르고 ‘공격으로 저장’을 누르세요. 연출만 골랐다면 ‘연출 보관’을 누르세요.");
            else Help(_modalBody, "패턴을 고르면 입력 순서와 연결한 연출을 확인할 수 있습니다.");
            var index = 0;
            foreach (var bundle in library.Items.Reverse())
            {
                var icon = bundle.notes.Count == 0 ? Tool.Stage : Tool.Pattern;
                Choice(_modalBody, "SavedPattern" + index++, bundle.name, PatternSummary(bundle),
                    SmallImage(_tools, ToolTile(icon), Color.white), _ => ShowPattern(library, bundle));
            }
        }

        private static void PatternStrip(VisualElement parent, PatternBundle bundle)
        {
            var strip = new VisualElement { name = "PatternStrip" };
            parent.Add(strip);
            var start = Mathf.Floor(bundle.notes.Select(n => n.HitBeat)
                .Concat(bundle.cues.Select(e => e.TriggerBeat)).Append(0f).Min());
            var span = Mathf.Max(1, bundle.End - start);
            strip.generateVisualContent += context =>
            {
                var p = context.painter2D;
                var width = strip.contentRect.width;
                if (width <= 22) return;
                var scale = (width - 22) / span;
                float X(float beat) => 11 + (beat - start) * scale;
                var step = Mathf.Max(1, Mathf.CeilToInt(span / 36));
                for (var i = start; i <= start + span; i += step)
                    RectFill(p, X(i), 6, 1, 64, Guide);
                foreach (var e in bundle.cues)
                    RectFill(p, X(e.TriggerBeat) - 2, 50 + 4 * (int)e.Track,
                        Mathf.Max(4, e.durationBeats * scale), 3, LaneColors[(int)e.Track]);
                foreach (var n in bundle.notes)
                {
                    var x = X(n.HitBeat);
                    var y = n.IsGuard ? 30 : 11;
                    var color = !n.Required ? Neutral : n.IsGuard ? Defend : Attack;
                    if (n.IsHold)
                    {
                        RectFill(p, x, y + 3, n.durationBeats * scale, 7, Fade(color, .65f));
                        RectFill(p, X(n.EndBeat) - 2, y, 4, 13, color);
                    }
                    RectFill(p, x - 4, y, 8, 13, color);
                }
            };
        }

        private void PreviewSaved(PatternBundle bundle, bool alternatives)
        {
            var at = InsertAt;
            SamplePage("보관함에서 꺼내기");
            void Option(bool current, string title, string hint)
            {
                void Try(Button choice) => PreviewAttack(choice, bundle, at, bundle.name, hint, current);
                var item = AttackChoice(_choices, current ? "CurrentArt" : "KeepArt", title, bundle,
                    SmallImage(_tools, ToolTile(current ? Tool.Stage : Tool.Pattern), Color.white), Try);
                if (!current) Try(item);
            }
            Option(false, "저장한 그림", "저장해 둔 그림과 동작을 함께 가져옵니다.");
            if (alternatives)
                Option(true, "현재 보스의 그림", "일반 탄과 버티기는 이 보스의 그림을 씁니다. 갑옷과 분열탄은 그대로 둡니다.");
        }

        private void ShowPattern(PatternLibrary library, PatternBundle bundle)
        {
            ShowWindow(bundle.name);
            Help(_modalBody, PatternSummary(bundle), "section");
            PatternStrip(_modalBody, bundle);
            Help(_modalBody, "위쪽은 베기, 아래쪽은 방어와 버티기입니다. 연출은 맨 아래에 표시합니다.");
            var origin = _game.Bosses.Find(b => b.bossId == bundle.sourceBossId);
            var boss = _game.currentBoss;
            var source = bundle.sourceBossName ?? (origin ? origin.bossName : "기존 패턴");
            Help(_modalBody, $"{source} 패턴을 {_game.BossName}의 {InsertAt:0.###}박에 복사합니다.", "section");
            var missing = bundle.notes.Where(n => !boss.noteMap.ContainsKey(n.noteType))
                .Select(n => n.noteType).Distinct().ToArray();
            var locked = (_doc.LockNotes && bundle.notes.Count > 0) || bundle.cues.Any(e => _doc.IsLocked(e.Track));
            if (missing.Length > 0) Help(_modalBody, "이 보스에게 없는 탄입니다.    " + string.Join(", ", missing));
            else if (locked) Help(_modalBody, "사용할 트랙의 잠금을 먼저 풀어 주세요.");
            else
            {
                foreach (var move in bundle.notes.Where(n => n.IsHold)
                    .Select(n => BossHolds.Resolve(Data, n)).Distinct())
                    Help(_modalBody, move == HoldMotion.None ? "직접 고른 그림으로 버팁니다." : move.Title());
                if (bundle.layers.Any(l => l.IsClip))
                    Help(_modalBody, "그림 설정을 유지하면 직접 만든 노트와 파티클, 이벤트에 쓰인 보스 동작도 복사합니다.");
                if (bundle.cues.Any(e => e.NeedsTarget && !bundle.notes.Any(n => n.id == e.ownerId)))
                    Help(_modalBody, "대상이 빠진 반응은 정해진 박에 재생합니다.");
                var alternatives = bundle.notes.Any(n => n.mechanic == Mechanic.Normal &&
                    (n.skin != Skin.Boss || !string.IsNullOrEmpty(n.artId)));
                var choices = Row(_modalBody);
                if (!RhythmOnly && bundle.notes.Any(n => n.Required))
                {
                    var preview = ActionButton(choices, "공격 미리 보기", () => PreviewSaved(bundle, alternatives), "main");
                    preview.name = "PreviewSaved";
                    WithOriginal(preview, _playIcon);
                }
                else
                {
                    ActionButton(choices, $"{InsertAt:0.###}박에 놓기", () =>
                    {
                        HideWindow();
                        Command(() => _doc.Paste(InsertAt, bundle));
                        SelectTab(Tab.Properties);
                    }, "main");
                }
            }
            var field = new TextField("이름") { name = "PatternName", value = bundle.name };
            field.AddToClassList("field");
            _modalBody.Add(field);
            var tools = Row(_modalBody);
            ActionButton(tools, "목록", ShowPatterns);
            ActionButton(tools, "이름 변경", () =>
            {
                library.Rename(bundle, field.value);
                ShowPatterns();
            });
            ActionButton(tools, "삭제", () =>
            {
                ShowWindow("패턴을 보관함에서 삭제할까요?");
                Help(_modalBody, $"{bundle.name} 패턴을 이미 붙여 넣은 레벨은 바뀌지 않습니다.");
                ActionButton(_modalBody, "취소", () => ShowPattern(library, bundle), "main");
                ActionButton(_modalBody, "보관함에서 삭제", () =>
                {
                    library.Remove(bundle);
                    ShowPatterns();
                });
            });
        }
    }
}
