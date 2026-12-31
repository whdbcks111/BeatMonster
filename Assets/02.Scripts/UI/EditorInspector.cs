using System;
using System.Globalization;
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
        private static readonly string[] Themes = { "Meadow", "Ember", "Dusk", "Moon", "Storm", "Frost",
            "Fair", "Foundry", "Lake", "Belfry" };
        private static readonly string[] ThemeNames = { "초원", "노을", "해질녘", "달밤", "폭풍", "서리",
            "꽃 축제", "주조소", "호수", "종탑" };
        private static readonly string[] PlaceNames = { "기본 풍경", "풍차 마을", "물레방앗간", "사과밭", "버섯 숲",
            "나루터", "무너진 돌다리", "옛 광산", "산마루", "성문", "기사의 정원", "거울 회랑", "왕좌",
            "군영 초소", "깃발 공방", "봉화대", "도개교" };
        private static readonly string[] SpellNames = { "사용 안 함", "보스 기본 탄", "불꽃 세 발", "점액 튀기기",
            "가시 덩굴", "불꽃 분열", "밀려오는 파도", "바위 뽑기", "폐광의 포격", "벼락 내리기",
            "성벽의 궁수", "돌아오는 칼바람", "거울 반사", "기사단 소집", "세 갈래 포탄", "방패 깨기",
            "깃살 펼치기", "늘어나는 주먹", "휘어지는 가지", "포자 터뜨리기", "뜀버섯", "발도", "둘로 갈라지는 물살",
            "물수제비", "돌바퀴 세 개", "지면 강타", "수정 쏟아내기", "집게 조이기", "칼바람", "뿔에 맺힌 불꽃",
            "급강하하는 벼락", "방패 돌진과 철창", "성문 틈새 사격", "깃털 비", "월식", "교차하는 발톱", "깨진 거울",
            "거울 파편", "파편 사이로 베기", "분신의 세 번 찌르기", "종 치기", "망령 기사단", "흔들리는 종채", "봉인 깨기", "왕의 사슬",
            "진군 북소리", "무거운 화살 세 발", "두 발씩 쏘기", "초소의 속사",
            "엇갈리는 독침", "독침 사이의 고치", "거미줄 끊기", "세 개의 매듭",
            "화로에서 튄 불씨", "여우불 세 줄기", "불붙은 단풍잎", "밤의 봉화",
            "쇠뇌 일제사격", "떨어지는 가시 철구", "작살 줄 끊기", "도르래 부수기" };

        // 이전 보스로 저장한 맵은 당시 그림을 그대로 쓴다.
        private string SpellName(BossSpell spell) => (Data.bossId, spell) switch
        {
            ("FlowerHare", BossSpell.SeedSling) => "밤송이 새총",
            ("LakeKoi", BossSpell.FryPod) => "물방울 속 날치",
            ("MirrorJester", BossSpell.CardTrick) => "카드 펼치기",
            ("MirrorJester", BossSpell.Juggle) => "칼 저글링",
            ("MirrorJester", BossSpell.HatTrick) => "모자 속 단검",
            (_, BossSpell.GateDrop) when Data.bossId != "IronRam" || Data.customBoss != null => "떨어지는 철창",
            _ => SpellNames[(int)spell]
        };

        private static readonly string[] FlightNames = { "자동", "곧게 날기", "포물선", "돌진", "멈췄다 돌진", "두 번 튀기", "물결", "박자에 맞춰 가속", "속공" };
        private static readonly string[] SkinNames = { "보스 기본", "슬라임", "버섯 기사", "바위", "검 맞대기", "바위 사슬", "뱀", "젤리 창" };
        private static readonly string[] CompareSprites =
            { null, "SlimeBall", "SlimeArrow", "MiniMushroomWarrior", "MushroomPoison", "Stone", "Flower" };
        private static readonly string[] MechanicNames = { "기본", "갑옷", "갑옷 파괴", "갈라질 탄", "조각", "장식" };
        private static readonly string[] CueNames =
        {
            "먼지", "체크포인트", "첫 입력 안내", "보스 시범", "보스 자세", "카메라 확대", "카메라 이동",
            "흔들림", "하늘 전환", "채도", "발광", "날씨", "파편", "효과음", "장식 탄막", "추격 속도", "BPM 전환", "섬광", "레이어 움직임", "화면 효과", "보스 동작"
        };
        private static readonly string[] Curves = { "부드럽게", "직선", "가속", "감속", "갔다 오기" };
        private string _presetName = "새 패턴";
        private static string CueTitle(CueKind kind) => CueNames[(int)kind];

        private VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            parent.Add(row);
            return row;
        }

        private Label Help(VisualElement parent, string text, string style = "hint")
        {
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        private void Section(string text) => Help(_fields, text, "section");

        private Button ActionButton(VisualElement parent, string text, Action callback, string style = null, Tool? icon = null)
        {
            var button = new Button(() =>
            {
                if (!_busy) Run(callback);
            }) { text = text, enableRichText = false };
            if (!string.IsNullOrEmpty(style)) button.AddToClassList(style);
            if (parent.ClassListContains("row")) button.AddToClassList("flex");
            if (icon.HasValue)
                WithTool(button, icon.Value, style == "main" ? new Color32(23, 45, 61, 255) : (Color?)null);
            parent.Add(button);
            return button;
        }

        private TextField Entry(string name, string value, Action<string> change, bool mixed = false)
        {
            var field = new TextField(name) { isDelayed = true, maxLength = 180 };
            field.AddToClassList("field");
            field.SetValueWithoutNotify(mixed ? "" : value ?? "");
            if (mixed) field.textEdition.placeholder = "여러 값";
            field.RegisterValueChangedCallback(e => Run(() => change(e.newValue)));
            _fields.Add(field);
            return field;
        }

        private TextField Number(string name, float value, Action<float> change,
            float min = -10000, float max = 10000, bool mixed = false)
        {
            return Entry(name, value.ToString("0.####", CultureInfo.InvariantCulture), text =>
            {
                if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ||
                    !Manager.Level.Valid(n, min, max)) throw new InvalidOperationException($"{name} 범위는 {min} ~ {max}입니다.");
                change(n);
            }, mixed);
        }

        private void Pick(string label, string[] options, int selected, Action<int> change, bool mixed = false)
        {
            if (options.Length == 0) return;
            var list = options.ToList();
            if (mixed) list.Insert(0, "여러 값");
            var field = new DropdownField(label, list, mixed ? 0 : Mathf.Clamp(selected, 0, list.Count - 1));
            field.AddToClassList("field");
            field.RegisterValueChangedCallback(evt =>
            {
                var index = list.IndexOf(evt.newValue) - (mixed ? 1 : 0);
                if (index >= 0) Run(() => change(index));
            });
            _fields.Add(field);
        }

        private void Check(string name, bool value, Action<bool> change, VisualElement row = null)
        {
            var toggle = new Toggle(name);
            toggle.AddToClassList("field");
            toggle.AddToClassList("check-option");
            toggle.SetValueWithoutNotify(value);
            toggle.RegisterValueChangedCallback(e => Run(() => change(e.newValue)));
            if (row != null) toggle.AddToClassList("flex");
            (row ?? _fields).Add(toggle);
        }

        private void BuildInspector()
        {
            var scroll = _restartInspector ? 0 : _inspector.scrollOffset.y;
            _restartInspector = false;
            _fields.Clear();
            _fields.SetEnabled(true);
            switch (_tab)
            {
                case Tab.Level: LevelFields(); break;
                case Tab.Properties: SelectionFields(); break;
                case Tab.Stage: StageFields(); break;
                case Tab.Analysis: AnalysisFields(); break;
                case Tab.Settings: SettingsFields(); break;
            }
            if (_draft != null && (_tab == Tab.Properties || _tab == Tab.Level || _tab == Tab.Stage)) _fields.SetEnabled(false);
            _inspector.scrollOffset = new Vector2(0, scroll);
        }

        private void LevelFields()
        {
            Help(_fields, "스테이지", "title");
            Entry("맵 이름", Data.levelName, v => Edit("이름 변경", (l,_) => l.levelName = v));
            Pick(Data.customBoss == null ? "보스" : "기본 무기와 공격", _game.Bosses.Select(b => b.bossName).ToArray(), _game.Bosses.FindIndex(b => b.bossId == Data.bossId),
                i => Edit("보스 교체", (l,_) =>
                {
                    var boss = _game.Bosses[i];
                    if (l.pattern.Any(n => !boss.noteMap.ContainsKey(n.noteType))) throw new InvalidOperationException("대응하는 탄이 없는 보스입니다.");
                    l.bossId = boss.bossId;
                }));
            if (Data.customBoss != null) Help(_fields, "직접 고른 그림이 없을 때 쓸 무기와 추천 공격을 정합니다.");
            BossFields();
            Fold("장소와 곡 정보", () =>
            {
                Entry("장소 소개", Data.story ?? "", v => Edit("장소 소개", (l,_) => l.story = v));
                Entry("곡 제목", Data.musicName, v => Edit("곡 정보", (l,_) => l.musicName = v));
                Entry("아티스트", Data.authorName, v => Edit("작곡자", (l,_) => l.authorName = v));
            });
            Section("음악");
            Help(_fields, !string.IsNullOrWhiteSpace(Data.musicName) ? Data.musicName :
                string.IsNullOrEmpty(Data.musicPath) ? "음원을 선택하세요." : System.IO.Path.GetFileName(Data.musicPath));
            var row = Row(_fields);
            ActionButton(row, "음원 열기", OpenMusic, icon: Tool.Folder);
            ActionButton(row, "내장곡 선택", SongPicker, icon: Tool.Music).name = "ChooseMusic";
            Number("BPM", Data.defaultBpm, v => Edit("BPM", (l,_) => l.defaultBpm = v), 1, 1000);
            Number("첫 박 (초)", Data.startOffset, v => Edit("음원 첫 박", (l,_) => l.startOffset = v), -36000, 36000);
            Number("마디당 박", Data.beatsPerMeasure, v => Edit("박자", (l,_) => l.beatsPerMeasure = Mathf.RoundToInt(v)), 1, 64);
            if (Data.formatVersion == 1)
            {
                Number("이전 맵의 탄 속도", Data.baseScrollSpeed, v => Edit("기존 탄 속도", (l,_) => l.baseScrollSpeed = v), .01f, 1000);
                Help(_fields, "기존 탄은 일정한 속도로 날아옵니다. 아래 버튼을 누르면 베기는 2.5박 동안 돌진하고 방어는 3박 동안 포물선을 그립니다. 맞힐 박은 그대로입니다.");
                ActionButton(_fields, "역할별 비행으로 전환", () =>
                    Edit("역할별 비행", (level, _) =>
                    {
                        if (level.pattern.Any(n => n.flight == Flight.Auto && n.leadBeats == 0 && !_doc.CanChange(n)))
                            throw new InvalidOperationException("자동 비행 노트의 잠금을 먼저 풀어 주세요.");
                        level.formatVersion = Manager.Level.CurrentFormat;
                    }));
            }
            ActionButton(_fields, "박자 찾기와 자동 탄막", () => SelectTab(Tab.Analysis), icon: Tool.Tempo);
            Fold("곡을 끝낼 때", () =>
            {
                Number("종료 박", Data.endBeat, v => Edit("종료 위치", (l,_) => l.endBeat = v), 0, 10000000);
                Number("소리를 줄일 박 수", Data.fadeBeats, v => Edit("페이드", (l,_) => l.fadeBeats = v), 0, 128);
                Help(_fields, "종료 박을 0으로 두면 마지막 입력 뒤에 끝납니다.");
            });
            Section("전투 규칙");
            Pick("이동 방식", new[] { "결투", "자리 지키기", "전진", "추격" }, (int)Data.Movement - 1,
                i => Edit("이동 방식", (level, _) => level.SetMovement((BattleMovement)(i + 1))));
            Help(_fields, Data.Movement switch
            {
                BattleMovement.Duel => "제자리에서 기회를 엿보다가 벨 때 한 발 내딛습니다.",
                BattleMovement.Stand => "바닥을 고정하고 발을 디뎌 공격을 받아냅니다.",
                BattleMovement.Advance => Data.pattern.Any(n => n.Required && n.IsHold)
                    ? "버티기에 성공할 때마다 보스에게 한 걸음 다가갑니다."
                    : "버티기가 없으면 체크포인트를 지날 때 전진합니다. 둘 중 하나를 놓아 보세요.",
                _ => "계속 달리다가 버티는 동안 멈춥니다. 추격 속도로 빠르기를 바꿀 수 있습니다."
            });
            Check("하트 3개로 시작", Data.retryOnMiss, v => Edit("플레이어 체력", (l,_) => l.retryOnMiss = v));
            Help(_fields, Data.retryOnMiss ? "세 번 놓치면 마지막 체크포인트에서 하트 3개로 다시 시작합니다." :
                "몇 번을 놓쳐도 곡 끝까지 연주합니다.");
            Number("처치 기준 (%)", Data.clearHitPercent, n => Edit("처치 기준", (l,_) =>
                l.clearHitPercent = Mathf.RoundToInt(n)), 0, 100);
            Help(_fields, Data.clearHitPercent == 0 ? "처치 기준 없음. 곡을 끝까지 연주하면 통과합니다." :
                $"{_game.Chart.Hits.Length}타 중 {_game.Chart.RequiredHits}타를 맞히면 곡 끝에서 보스를 쓰러뜨립니다.");
        }

        private void SelectionFields()
        {
            var notes = Data.pattern.Where(n => _doc.Selection.Contains(n.id)).OrderBy(n => n.HitBeat).ToArray();
            var events = Data.events.Where(e => _doc.Selection.Contains(e.id)).OrderBy(e => e.TriggerBeat).ToArray();
            var count = notes.Length + events.Length;
            var header = Row(_fields);
            _atLabel = null;
            if (count == 0)
            {
                _atLabel = Help(header, PlacementTitle(), "title");
                _atLabel.AddToClassList("flex");
                ActionButton(header, "맵에서 찾기", FindSpells, icon: Tool.Search).name = "FindSpells";
                ShowRecipes();
                return;
            }

            var title = notes.Length == 0 ? count == 1 ? CueTitle(events[0].kind) : $"연출 {count}개" :
                count == 1 ? notes[0].mechanic == Mechanic.Split ? "갈라질 탄" :
                $"{notes[0].HitBeat:0.###}박 {ActionName(notes[0])}" :
                events.Length == 0 ? $"노트 {notes.Length}개" : $"노트 {notes.Length}개와 연출 {events.Length}개";
            Help(header, title, "title").AddToClassList("flex");
            var deselect = ActionButton(header, "선택 해제", () => { Deselect(); SelectTab(Tab.Properties); });
            deselect.name = "Deselect";
            WithTool(deselect, Tool.Close);
            var editableNotes = notes.Where(_doc.CanChange).ToArray();
            var editableCues = events.Where(_doc.CanChange).ToArray();
            var unlocked = editableNotes.Length + editableCues.Length;
            if (unlocked == 0)
            {
                Help(_fields, "선택한 항목이나 트랙의 잠금을 풀면 수정할 수 있습니다.");
                ActionButton(_fields, "잠금 해제", () => LockSelection(false), icon: Tool.Unlock);
                return;
            }
            if (unlocked < count) Help(_fields, "잠긴 항목은 그대로 둡니다.");

            var split = notes.Length > 0 && notes.All(n => n.mechanic is Mechanic.Split or Mechanic.Fragment &&
                n.groupId == notes[0].groupId) && SplitFields(notes);
            if (!split && events.Length == 0 && notes.Length >= 2 && notes.All(_doc.CanSplit))
            {
                var burst = notes[0].HitBeat - 2;
                Number("탄이 깨질 박", burst, value => burst = value, -1024, notes[0].HitBeat).name = "WrapBeat";
                var wrap = ActionButton(_fields, "선택한 노트를 조각으로 연결", () =>
                {
                    Command(() => _doc.StartSplit(Cursor, burst, true));
                    if (Data.pattern.Any(n => _doc.Selection.Contains(n.id) && n.mechanic == Mechanic.Split)) Jump(burst);
                });
                WithTool(wrap, Tool.Split);
                wrap.name = "WrapSplit";
                if (notes.Length is 2 or 3)
                    ActionButton(_fields, "예시에서 깨질 탄 고르기", () => PreviewWrap(notes), icon: Tool.Pattern).name = "WrapPreset";
                if (notes.Length == 2 && notes.All(n => n.IsGuard))
                    ActionButton(_fields, "두 방어를 버티기로 잇기", () => Command(() => _doc.Join(Cursor)));
            }
            if (count > 1 && !split)
            {
                Number("함께 옮길 박 수", 0, d => Command(() => _doc.Move(Cursor, d)));
                if (notes.Length == 1 && events.Length > 0)
                    ActionButton(_fields, "선택한 연출을 이 노트에 연결", () => EditEvents(e => e.ownerId = notes[0].id), icon: Tool.Link);
                if (notes.Length > 1)
                    Fold("각 노트 고치기", () =>
                    {
                        foreach (var note in notes)
                            PartButton(note, false, "NotePart");
                    });
            }
            if (editableNotes.Length > 0 && count == 1) NoteFields(editableNotes);
            else if (editableNotes.Length > 0 && !split) Fold("노트 한꺼번에 고치기", () => NoteFields(editableNotes));
            if (editableCues.Length > 0)
            {
                if (count == 1) EventFields(editableCues);
                else Fold($"연출 {editableCues.Length}개 고치기", () => EventFields(editableCues));
            }
            var actions = Row(_fields);
            if (notes.Length > 0)
            {
                ActionButton(actions, "맵에서 찾기", FindSpells, icon: Tool.Search).name = "FindSpells";
                var store = ActionButton(actions, "공격으로 저장", StoreAttack);
                store.name = "StoreAttack";
                WithOriginal(store, Btn("SaveButton").iconImage);
            }
            else ActionButton(actions, "연출 보관", StoreAttack).name = "StoreAttack";
            Fold("선택한 항목 관리", () =>
            {
                var row = Row(_fields);
                ActionButton(row, "잠금", () => LockSelection(true), icon: Tool.Lock);
                if (notes.Any(n => n.locked) || events.Any(e => e.locked))
                    ActionButton(row, "잠금 해제", () => LockSelection(false), icon: Tool.Unlock);
                var remove = ActionButton(row, "삭제", Delete);
                remove.name = "DeleteAction";
                WithOriginal(remove, Btn("DeleteButton").iconImage);
                ActionButton(_fields, "패턴 보관함", ShowPatterns, icon: Tool.Folder);
            });
        }

        private void LockSelection(bool locked)
        {
            Edit(locked ? "잠금" : "잠금 해제", (data, ids) =>
            {
                if (!_doc.LockNotes)
                    foreach (var n in data.pattern) if (ids.Contains(n.id)) n.locked = locked;
                foreach (var e in data.events) if (!_doc.IsLocked(e.Track) && ids.Contains(e.id)) e.locked = locked;
            });
        }

        private void EditNotes(Action<NoteData> change)
        {
            Edit("노트 속성", (data, ids) =>
            {
                foreach (var n in data.pattern) if (ids.Contains(n.id) && _doc.CanChange(n)) change(n);
            });
        }

        private void PartButton(NoteData item, bool selected, string prefix)
        {
            var b = ActionButton(_fields, $"{item.HitBeat:0.###}박    {ActionName(item)}", () =>
            {
                _doc.ChangeSelection(item.id, false, false);
                SelectionChanged();
                Jump(item.HitBeat);
            });
            b.name = prefix + item.id;
            b.AddToClassList("part");
            b.EnableInClassList("chosen", selected);
            WithImage(b, Thumbnail(item));
        }

        private bool SplitFields(NoteData[] notes)
        {
            var group = notes[0].groupId;
            if (string.IsNullOrEmpty(group)) return false;
            var shots = _game.Chart.Launches.Where(t => t.Note.groupId == group &&
                t.Note.mechanic is Mechanic.Split or Mechanic.Fragment).OrderBy(t => t.Note.HitBeat).ToList();
            if (shots.Count == 0 || shots[0].Note.mechanic != Mechanic.Split) return false;
            var shell = shots[0].Note;
            var single = _doc.Selection.Count == 1;
            Help(_fields, $"큰 탄은 {shell.HitBeat:0.###}박에 깨집니다. 조각이 닿을 때만 누르세요.");
            foreach (var shot in shots) PartButton(shot.Note, single && _doc.Selection.Contains(shot.Note.id), "SplitPart");
            var actions = Row(_fields);
            ActionButton(actions, "전체 선택", () =>
            {
                _doc.ChangeSelection(shell.id, false, true);
                SelectionChanged();
            }, icon: Tool.Focus).name = "SelectSplit";
            var repeat = ActionButton(actions, "이 구간 반복", () => VisitSpell(shots, true));
            repeat.name = "LoopSplit";
            WithTool(repeat, Tool.Loop);
            if (!single)
                Number("함께 옮길 박 수", 0, d => Command(() => _doc.Move(Cursor, d)));
            if (_doc.CanChange(shell) && (!single || shell.id == notes[0].id))
            {
                Section("조각 추가");
                var next = shots[^1].Note.HitBeat + (shots.Count == 1 ? 2 : 1);
                var field = Number("도착할 박", next, beat => next = beat, shell.HitBeat, shell.HitBeat + 64);
                field.name = "FragmentBeat";
                void Add(bool guard)
                {
                    if (!float.TryParse(field.value, NumberStyles.Float, CultureInfo.InvariantCulture, out var when) ||
                        !Manager.Level.Valid(when, shell.HitBeat, shell.HitBeat + 64))
                    {
                        Warn("탄이 깨진 뒤 64박 안에서 도착할 박을 정하세요.");
                        return;
                    }
                    Command(() => _doc.AppendFragment(Cursor, shell.id, when, guard));
                }
                var row = Row(_fields);
                var cut = ActionButton(row, "베기 추가", () => Add(false), "attack");
                cut.name = "FragmentCut";
                WithMarker(cut, CutIcon, Attack);
                var guard = ActionButton(row, "방어 추가", () => Add(true), "defend");
                guard.name = "FragmentGuard";
                WithMarker(guard, GuardIcon, Defend);
            }
            return true;
        }

        private void NoteFields(NoteData[] notes)
        {
            var first = notes[0];
            var single = notes.Length == 1;
            var shot = single ? _game.Chart.Launches.FirstOrDefault(t => t.Note.id == first.id) : null;
            var clock = _game.Chart.Clock;
            if (first.mechanic == Mechanic.Split) Section("깨지기 전의 탄");
            else if (first.mechanic == Mechanic.Fragment) Section("선택한 조각");
            if (single)
            {
                var label = first.mechanic == Mechanic.Split ? "깨질 박" : first.Required ? "검에 닿을 박" : "끝나는 박";
                Number(label, first.HitBeat, v => EditNotes(n => n.HitBeat = v), -1024, 10000000).name = "ArrivalBeat";
                if (first.IsHold)
                    Number("손을 뗄 박", first.EndBeat, v => EditNotes(n => n.durationBeats = v - n.HitBeat),
                        first.HitBeat, first.HitBeat + 1024).name = "ReleaseBeat";
            }
            if (notes.All(n => n.Required))
            {
                var actions = Row(_fields);
                void Input(int index)
                {
                    var b = InputOption(actions, index, () => EditNotes(n =>
                    {
                        n.noteType = index == 0 ? "Attack" : "Defend";
                        n.durationBeats = index == 2 ? Mathf.Max(n.durationBeats, n.IsHold ? 0 : 2) : 0;
                    }));
                    b.name = "ChangeInput" + index;
                    b.EnableInClassList("current-input", notes.All(n => (n.IsHold ? 2 : n.IsGuard ? 1 : 0) == index));
                }
                Input(0);
                Input(1);
                if (notes.All(n => n.mechanic == Mechanic.Normal && !SpellPreset.Counter(n.spell))) Input(2);
                if (!single && notes.All(n => n.IsGuard))
                    Number("버틸 박 수", first.durationBeats, v => EditNotes(n => n.durationBeats = v), 0, 1024,
                        notes.Any(n => n.durationBeats != first.durationBeats));
            }
            if (shot?.BracedBy != null)
                Help(_fields, $"{shot.BracedBy.Note.EndBeat:0.###}박까지 방어를 유지하면서 베세요.");

            var art = Data.layers.Find(l => l.id == Data.ArtFor(first));
            var hold = BossHolds.Resolve(Data, first);
            var artName = art?.name ?? (hold != HoldMotion.None ? hold.Title() : first.skin == Skin.Boss && first.spell > BossSpell.Bolt
                ? SpellName(first.spell) : SkinNames[(int)first.skin]);
            Choice(_fields, "ChoosePicture", first.IsHold ? "버티기 동작 고르기" : "탄 그림 바꾸기", single ? artName : "선택한 노트의 그림", Thumbnail(first),
                _ => BrowseSkin(notes));
            var linked = notes.Any(n => n.mechanic is Mechanic.Break or Mechanic.Fragment);
            if (single && hold == HoldMotion.Grille)
                Help(_fields, "철창은 위에서 떨어집니다. 아래 ‘속도와 크기 조절’에서 떨어지는 시간을 바꿀 수 있습니다.");
            else if (shot?.ReboundFrom == null && first.mechanic != Mechanic.Break)
            {
                var motion = shot != null && (hold != HoldMotion.None || shot.CanGather || first.mechanic == Mechanic.Fragment &&
                    SpellPreset.Fragments(first.spell) > 0);
                var path = shot?.Path ?? first.flight;
                var timing = shot == null ? "선택한 노트에 적용" :
                    $"{clock.Duration(shot.FlightStartBeat, first.HitBeat):0.##}초 동안 이동";
                var title = motion ? "공격 속도 비교" : "날아오는 길 바꾸기";
                var detail = hold != HoldMotion.None ? timing : motion ? $"{SpellName(first.spell)}   {timing}" : $"{FlightNames[(int)path]}   {timing}";
                var picture = shot == null || motion ? SmallImage(_tools, ToolTile(Tool.Motion), Color.white) : FlightPicture(shot);
                Choice(_fields, "BrowseFlight", title, detail, picture, _ => BrowseFlight(notes));
            }
            else if (shot != null) Help(_fields, $"{shot.FlightStartBeat:0.###}박에 튕겼다가 {first.HitBeat:0.###}박에 돌아옵니다.");
            if (single)
            {
                var preview = Row(_fields);
                var play = ActionButton(preview, "준비부터 재생", () =>
                {
                    var origin = shot?.Parent ?? shot;
                    while (origin?.PreviousRush != null) origin = origin.PreviousRush;
                    var start = origin?.StartBeat ?? first.HitBeat;
                    if (!string.IsNullOrEmpty(first.groupId))
                        start = _game.Chart.Launches.Where(t => t.Note.groupId == first.groupId).Min(t => t.StartBeat);
                    start -= .5f;
                    if (_doc.Loop && (start < _doc.RangeStart || first.EndBeat >= _doc.RangeEnd)) ToggleLoop();
                    Jump(start);
                    _timeline.Focus();
                    _game.Play();
                });
                play.name = "PreviewTell";
                WithOriginal(play, _playIcon);
                ActionButton(preview, "연출 연결", ShowCues, icon: Tool.Link);
            }
            Fold("그림과 파티클 편집", () => MyNotes(notes));
            Fold("속도와 크기 조절", () =>
            {
                if (!linked && shot?.ReboundFrom == null)
                {
                    var speeds = Row(_fields);
                    ActionButton(speeds, "느리게", () => EditNotes(n => SetSpeed(n, 1)));
                    ActionButton(speeds, "보통", () => EditNotes(n => SetSpeed(n, .73f)));
                    if (notes.All(n => n.Required && !n.IsHold))
                        ActionButton(speeds, "속공", () => EditNotes(n => SetSpeed(n, BeatClock.DartSeconds)));
                    var travel = hold.Charges() ? "돌진할 박 수" : hold == HoldMotion.Grille ? "떨어질 박 수" : "날아올 박 수";
                    Number(travel, first.leadBeats, v => EditNotes(n => n.leadBeats = v), 0, 64, notes.Any(n => n.leadBeats != first.leadBeats));
                    Number("준비할 박 수", first.windupBeats, v => EditNotes(n => n.windupBeats = v), 0, 32, notes.Any(n => n.windupBeats != first.windupBeats));
                    Help(_fields, $"{travel}가 0이면 맵의 기본 속도를 씁니다.");
                }
                else Help(_fields, "앞의 탄과 연결되어 있습니다. 도착할 박을 바꾸면 속도가 달라집니다.");
                Number("크기 배율", first.size, v => EditNotes(n => n.size = v), .25f, 4, notes.Any(n => n.size != first.size));
                Number("높이 배율", first.height, v => EditNotes(n => n.height = v), -3, 3, notes.Any(n => n.height != first.height));
            });
            if (notes.All(n => n.mechanic == Mechanic.Normal && !n.IsHold && !SpellPreset.Binds(n.spell)))
                ActionButton(_fields, "지금 노트에 다른 공격 입히기", () => StyleAttacks(notes), icon: Tool.Pattern).name = "StyleAttacks";
            if (notes.All(n => !n.IsHold && string.IsNullOrEmpty(n.groupId) &&
                n.mechanic is Mechanic.Normal or Mechanic.Decoration))
                Check("입력 없이 지나가는 장식", first.mechanic == Mechanic.Decoration,
                    on => EditNotes(n => n.mechanic = on ? Mechanic.Decoration : Mechanic.Normal));
            if (shot != null && first.Required)
                Fold("판정과 연주 기록", () =>
                {
                    var w = shot.Windows(_game.Session.Timing, _game.judgementTimeSettings);
                    Help(_fields, $"준비 {shot.StartBeat:0.###}박    발사 {shot.FlightStartBeat:0.###}박    도착 {shot.HitSeconds:0.000}초");
                    Help(_fields, $"완벽 ±{w.perfect * 1000:0}ms    좋음 ±{w.good * 1000:0}ms    허용 ±{w.bad * 1000:0}ms");
                    if (first.IsHold)
                        Help(_fields, $"끝나기 {shot.ReleaseMargin(_game.Session.Timing) * 1000:0}ms 전부터 손을 떼도 됩니다.");
                    if (_doc.Practice.TryGet(first.id, out var record))
                        Help(_fields, $"직접 연주 {record.Attempts}회 중 {record.Misses}회 놓침    최근 {PracticeResult(record)}");
                });
        }

        private enum SettingsPage { Preview, Audio, Keys }
        private SettingsPage _settingsPage;

        private void SettingsFields()
        {
            var pages = Row(_fields);
            pages.AddToClassList("subtabs");
            void Page(string label, SettingsPage page, Tool icon) =>
                ActionButton(pages, label, () =>
                {
                    _settingsPage = page;
                    _restartInspector = _rebuild = true;
                    _ui.Reveal(_fields, y: 3);
                }, _settingsPage == page ? "chosen" : null, icon).name = "Settings" + page;
            Page("미리 보기", SettingsPage.Preview, Tool.Monitor);
            Page("연주와 소리", SettingsPage.Audio, Tool.Sound);
            Page("단축키", SettingsPage.Keys, Tool.Keyboard);
            if (_settingsPage == SettingsPage.Audio) { AudioFields(); return; }
            if (_settingsPage == SettingsPage.Keys) { KeyFields(); return; }
            Section("재생 화면");
            var frame = Row(_fields);
            ActionButton(frame, "이전 프레임", () => _game.StepFrame(-1), icon: Tool.FrameBack);
            ActionButton(frame, "다음 프레임", () => _game.StepFrame(1), icon: Tool.FrameNext);
            Help(_fields, "쉼표와 마침표로 한 프레임씩 앞뒤로 움직입니다.");
            Check("재생 위치 추적", _follow, v => _follow = v);
            Pick("화면비", new[] { "창에 맞춤", "16 대 9", "21 대 9", "4 대 3" }, _previewRatio, i =>
            {
                _previewRatio = i;
                _viewDirty = true;
            });
            Check("안전 영역", _safeArea, v => { _safeArea = v; RefreshMenu(); });
            Check("실패 연출", _game.PreviewFailure, SetFailurePreview);
            ActionButton(_fields, "마지막 일격 시점 보기", () =>
            {
                _game.Pause();
                Jump(_game.Chart.FinisherHitBeat + .1f);
                _game.StepFrame(0);
            }, icon: Tool.Flag).SetEnabled(_game.Chart.Hits.Length > 0);
            Fold("탄막 구분", () =>
            {
                Check("탄이 날아올 길 표시", _game.Mix.ShowPaths, v => _game.Mix.ShowPaths = v);
                Check("탄 흐리게", _game.Mix.DimNotes, v => _game.Mix.DimNotes = v);
                Pick("짧은 탄 그림", new[] { "원래 그림", "슬라임", "화살", "버섯 기사", "독", "바위", "꽃" },
                    Array.IndexOf(CompareSprites, _game.Mix.CompareSprite), i => _game.Mix.CompareSprite = CompareSprites[i]);
                Check("흑백으로 보기", _game.Mix.Monochrome, v => _game.Mix.Monochrome = v);
                Help(_fields, "그림이나 색이 달라도 테두리만 보고 베기와 방어를 구분할 수 있는지 확인하세요. 레벨에는 저장하지 않습니다.");
            });
            Check("움직임 줄이기", _game.Mix.ReduceMotion, v =>
            {
                _game.Mix.ReduceMotion = v;
                _ui.RefreshMotion();
            });
            Check("섬광 끄기", _game.Mix.HideFlashes, v => _game.Mix.HideFlashes = v);
        }

        private void AudioFields()
        {
            Section("판정과 준비");
            Pick("판정", new[] { "여유", "표준", "정밀" }, (int)_game.Session.Timing,
                i => _game.Session.Timing = (TimingMode)i);
            Number("준비 (박)", _countIn, n => _countIn = Mathf.RoundToInt(n), 0, 16);
            Section("음량");
            Number("음악", _game.MusicVolume, v => _game.MusicVolume = v, 0, 1);
            Number("가이드음", _game.GuideVolume, v => _game.GuideVolume = v, 0, 1);
            Number("타격음과 효과음", _game.HitVolume, v => _game.HitVolume = v, 0, 1);
            Section("출력 지연");
            var output = GameSettings.settings;
            Pick("소리 출력", new[] { "기본", "블루투스" }, output.useBluetooth ? 1 : 0,
                i => ChangeOutput(i == 1));
            Number("기기 보정  ms", output.OutputDelayMs, n => ChangeOutput(output.useBluetooth, Mathf.RoundToInt(n)),
                output.useBluetooth ? 0 : -AudioCalibration.LimitMs, AudioCalibration.LimitMs);
            Help(_fields, "소리가 늦으면 값을 올리세요. 기기별 보정은 게임과 공유하며 채보에 저장하지 않습니다.");
        }

        private void KeyFields()
        {
            void ShortcutRow(string keys, string action)
            {
                var row = Row(_fields);
                row.AddToClassList("shortcut");
                Help(row, keys, "keys");
                Help(row, action, "action");
            }
            Section("연주");
            ShortcutRow("Space", "재생과 일시정지");
            ShortcutRow("L / O", "반복 / 자동 연주");
            ShortcutRow("F / J", "방어 / 베기");
            ShortcutRow("쉼표 / 마침표", "이전 / 다음 프레임");
            ShortcutRow("F5", "실제 전투 테스트");
            Section("입력과 연출");
            ShortcutRow("위 / G / H", "베기 / 방어 / 버티기");
            ShortcutRow("아래 / S", "연출 / 효과음");
            ShortcutRow("Tab / Shift + Tab", "다음 / 이전 노트");
            ShortcutRow("좌우 / Ctrl + 좌우", "한 박 / 한 칸 이동");
            ShortcutRow("Shift + 좌우", "선택한 항목 이동");
            ShortcutRow("Shift + 휠", "시간축 확대와 축소");
            ShortcutRow("N / Q", "눈금에 맞춰 놓기 / 선택한 박 정렬");
            Section("편집과 파일");
            ShortcutRow("Ctrl + Z / Ctrl + Y", "되돌리기 / 다시 실행");
            ShortcutRow("Ctrl + C / Ctrl + V", "복사 / 붙여넣기");
            ShortcutRow("Ctrl + Shift + D", "복제");
            ShortcutRow("Delete", "선택한 항목 지우기");
            ShortcutRow("Ctrl + S", "저장");
            ShortcutRow("Ctrl + Shift + S", "다른 이름으로 저장");
            ShortcutRow("Ctrl + O", "열기");
            ShortcutRow("Ctrl + Shift + O", "경로로 열기");
            Section("트랙 왼쪽 버튼");
            ShortcutRow("L / M / S", "잠금 / 숨김 / 단독 재생");
        }

        private void ChangeOutput(bool bluetooth, int? milliseconds = null)
        {
            var playing = _game.isPlaying;
            _game.Pause();
            var data = GameSettings.settings;
            data.useBluetooth = bluetooth;
            if (milliseconds.HasValue) data.SetOutputDelay(milliseconds.Value);
            GameSettings.settings = data;
            if (playing) _game.Play();
            RefreshMenu();
        }

        private void SetFailurePreview(bool fail)
        {
            var playing = _game.isPlaying;
            _game.PreviewFailure = fail;
            _game.StepFrame(0);
            if (playing) _game.Play();
            RefreshMenu();
        }
    }
}
