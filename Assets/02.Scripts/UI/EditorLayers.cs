using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private enum ArtTab { Layers, Motion, Screen }
        private static readonly string[] Depths =
            { "하늘 뒤", "먼 산 뒤", "숲 뒤", "바닥 위", "보스 뒤", "맨 앞", "화면에 고정" };
        private ArtTab _artTab;
        private string _layerId;
        private readonly HashSet<string> _unfolded = new() { "위치와 크기" };
        private StageLayer ActiveLayer => _doc == null ? null : Data.layers.Find(l => !l.IsClip && l.id == _layerId);
        private bool StageTracks => _tab == Tab.Stage && _draft == null;
        private bool Locked(StageLayer layer) => layer == null || layer.locked || _doc.IsLocked(CueTrack.Background);

        private void SetArtTab(ArtTab next, string layerId = null, bool reset = true)
        {
            if (layerId != null) _layerId = layerId;
            _artTab = next;
            if (reset) _doc.Selection.Clear();
            if (_tab != Tab.Stage) SelectTab(Tab.Stage);
            else _ui.Reveal(_fields, y: 4);
            _rebuild = _restartInspector = _changed = true;
            InvalidateTimeline();
            Status();
        }

        private void StageFields()
        {
            if (_draft != null)
            {
                Help(_fields, "초안을 적용하거나 취소한 뒤 무대를 편집하세요.");
                return;
            }
            var row = Row(_fields);
            row.AddToClassList("subtabs");
            void Page(string title, ArtTab page)
            {
                var b = ActionButton(row, title, () => SetArtTab(page), page == _artTab ? "chosen" : null);
                WithTool(b, page == ArtTab.Layers ? Tool.Layers : page == ArtTab.Motion ? Tool.Motion : Tool.Filter);
                b.name = "Art" + page;
            }
            Page("레이어", ArtTab.Layers);
            Page("움직임", ArtTab.Motion);
            Page("화면 효과", ArtTab.Screen);
            var layer = ActiveLayer;
            if (layer == null)
            {
                layer = Data.layers.Find(l => !l.IsClip && !l.IsOriginal) ?? Data.layers.Find(l => !l.IsClip);
                _layerId = layer?.id;
            }
            if (_artTab == ArtTab.Screen) ScreenFields();
            else if (_artTab == ArtTab.Motion && layer == null)
            {
                Help(_fields, "움직일 그림을 먼저 고르세요.");
                ActionButton(_fields, "레이어로 이동", () => SetArtTab(ArtTab.Layers));
            }
            else if (_artTab == ArtTab.Motion && layer != null) MotionFields(layer);
            else LayersList(layer);
        }

        private void Fold(string title, Action build)
        {
            var item = new Foldout { text = title };
            item.AddToClassList("art-fold");
            item.SetValueWithoutNotify(_unfolded.Contains(title));
            item.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != item) return;
                if (evt.newValue)
                {
                    _unfolded.Add(title);
                    _ui.Reveal(item.contentContainer, y: -4);
                }
                else _unfolded.Remove(title);
            });
            _fields.Add(item);
            var prior = _fields;
            _fields = item.contentContainer;
            try { build(); }
            finally { _fields = prior; }
        }

        private string _layerSearch = "";

        // 그림을 모두 포함한 사본은 동작만 78장이다. 보이는 행만 만들고 스크롤할 때 다른 그림에 연결한다.
        private void ShowLayers(StageLayer selected)
        {
            var all = Data.layers.Where(l => !l.IsClip).Reverse().OrderByDescending(l => l.slot).ToArray();
            var list = new ListView { name = "LayersList", fixedItemHeight = 40,
                selectionType = SelectionType.None, showAlternatingRowBackgrounds = AlternatingRowBackground.None };
            list.AddToClassList("layer-list");
            list.makeItem = () =>
            {
                var row = new VisualElement();
                row.AddToClassList("row");
                void Choose()
                {
                    if (row.userData is StageLayer l) SetArtTab(ArtTab.Layers, l.id);
                }
                var pick = ActionButton(row, "", Choose);
                pick.AddToClassList("picture-row");
                pick.Insert(0, new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore });
                void Flag(string state, Tool tool, Action<StageLayer> change)
                {
                    var b = ActionButton(row, state, () =>
                    {
                        if (row.userData is StageLayer l) EditLayer(l.id, "레이어 표시와 잠금", change, true);
                    }, icon: tool);
                    b.RemoveFromClassList("flex");
                    b.AddToClassList("layer-flag");
                }
                Flag("표시", Tool.Visible, l => l.hidden = !l.hidden);
                Flag("편집", Tool.Unlock, l => l.locked = !l.locked);
                return row;
            };
            list.bindItem = (row, index) =>
            {
                var l = (StageLayer)list.itemsSource[index];
                row.userData = l;
                var pick = (Button)row[0];
                pick.name = "Layer_" + l.id;
                pick.text = l.name;
                pick.EnableInClassList("chosen", l == selected);
                pick.tooltip = l.name + " (" + (l.IsOriginal ? "원래 자리" : Depths[(int)l.slot - 1]) + ")";
                var icon = pick.Q<Image>();
                icon.image = _game.Artwork.Picture(l);
                icon.uv = l.FrameUV(l.frames / 6);
                row[1].Q<Image>().uv = ToolTile(l.hidden ? Tool.Hidden : Tool.Visible);
                row[1].Q<Label>("ToolCaption").text = l.hidden ? "숨김" : "표시";
                row[1].tooltip = l.hidden ? "레이어 보이기" : "레이어 숨기기";
                row[2].Q<Image>().uv = ToolTile(l.locked ? Tool.Lock : Tool.Unlock);
                row[2].Q<Label>("ToolCaption").text = l.locked ? "잠김" : "편집";
                row[2].tooltip = l.locked ? "잠금 풀기" : "편집 잠금";
                row[2].EnableInClassList("chosen", l.locked);
            };
            bool Matches(StageLayer l) => string.IsNullOrWhiteSpace(_layerSearch) ||
                l.name.IndexOf(_layerSearch, StringComparison.OrdinalIgnoreCase) >= 0 ||
                l.fileName?.IndexOf(_layerSearch, StringComparison.OrdinalIgnoreCase) >= 0 ||
                l.source?.IndexOf(_layerSearch, StringComparison.OrdinalIgnoreCase) >= 0;
            void Filter()
            {
                var rows = all.Where(Matches).ToArray();
                list.style.height = 4 + 40 * Mathf.Clamp(rows.Length, 1, 4);
                list.itemsSource = rows;
                list.RefreshItems();
                var i = Array.IndexOf(rows, selected);
                if (rows.Length > 0) list.schedule.Execute(() =>
                {
                    if (list.panel != null && list.itemsSource == rows) list.ScrollToItem(Mathf.Max(i, 0));
                });
            }
            if (all.Length < 9 || selected == null || !Matches(selected)) _layerSearch = "";
            if (all.Length >= 9)
            {
                var search = new TextField("그림 찾기") { name = "LayerSearch", maxLength = 80 };
                search.AddToClassList("field");
                search.textEdition.placeholder = "레이어 이름 또는 파일 이름";
                search.SetValueWithoutNotify(_layerSearch);
                search.RegisterValueChangedCallback(e =>
                {
                    _layerSearch = e.newValue.Trim();
                    Filter();
                });
                _fields.Add(search);
            }
            _fields.Add(list);
            Filter();
        }

        private void LayersList(StageLayer selected)
        {
            var add = Row(_fields);
            ActionButton(add, "내장 그림", () => Gallery("배경"), icon: Tool.Stage).name = "BuiltInArt";
            ActionButton(add, "그림 불러오기", () => PickPicture(null), "main", Tool.Import).name = "AddLayer";
            LinkedPngButton();
            if (Data.layers.Exists(l => !l.IsClip))
                ShowLayers(selected);
            else
            {
                Help(_fields, "배경과 바닥은 내장 그림에서 고르세요. 직접 만든 PNG나 애니메이션 시트의 JSON도 불러올 수 있습니다.");
                ActionButton(_fields, "예제 열기   달을 감는 숲",
                    () => ConfirmReplace(() => OpenForest().Forget())).name = "StageExample";
                Help(_fields, "시계가 움직이는 39박에서 시작합니다. 무대 탭에서 그림과 화면 효과를 바꿔 보세요.");
            }
            if (selected != null) LayerFields(selected);
            Fold("기본 무대", () =>
            {
                Pick("배경", _game.Backgrounds.Select(b => b.backgroundName).ToArray(),
                    _game.Backgrounds.FindIndex(b => b.backgroundId == Data.backgroundId),
                    i => Edit("배경 교체", (l,_) => l.backgroundId = _game.Backgrounds[i].backgroundId));
                Pick("바닥", _game.Grounds.Select(g => g.groundName).ToArray(), _game.Grounds.FindIndex(g => g.groundId == Data.groundId),
                    i => Edit("바닥 교체", (l,_) => l.groundId = _game.Grounds[i].groundId));
                Pick("장소", PlaceNames, (int)Data.landmark, i => Edit("장소 변경", (l,_) => l.landmark = (Landmark)i));
                Pick("빛과 색", ThemeNames, Array.IndexOf(Themes, Data.theme),
                    i => Edit("배경 색", (l,_) => l.theme = Themes[i]));
                Number("발광 세기", Data.rimStrength, v => Edit("발광 세기", (l,_) => l.rimStrength = v), 0, 2);
                Check("기본 배경 표시", !Data.hideLandscape, v => Edit("배경 표시", (data, _) => data.hideLandscape = !v));
                Check("해와 달 표시", !Data.hideSun, v => Edit("해와 달 표시", (data, _) => data.hideSun = !v));
                Check("기본 바닥 표시", !Data.hideTerrain, v => Edit("바닥 표시", (data, _) => data.hideTerrain = !v));
                Help(_fields, "기본 그림을 숨기면 직접 넣은 그림만 남습니다. 플레이어와 탄의 높이는 바뀌지 않습니다.");
            });
        }

        private void EditLayer(string id, string label, Action<StageLayer> change, bool flag = false)
        {
            Edit(label, (data, ids) =>
            {
                var layer = data.layers.Find(l => l.id == id);
                if (layer == null || (!flag && Locked(layer)))
                    throw new InvalidOperationException("레이어와 배경 트랙의 잠금을 먼저 풀어 주세요.");
                change(layer);
                ids.Clear();
            });
        }

        private static void Arrange(StageLayer l, LayerSlot slot)
        {
            l.slot = slot;
            l.x = 0;
            l.pivotX = .5f;
            l.repeatX = slot != LayerSlot.Horizon;
            l.repeatY = false;
            l.scaleX = l.scaleY = 1;
            l.angle = 0;
            l.fit = slot == LayerSlot.Horizon ? LayerFit.Cover : LayerFit.Height;
            l.pivotY = slot == LayerSlot.Horizon ? .5f : slot == LayerSlot.Floor ? 0 : 1;
            l.width = slot == LayerSlot.Horizon ? 114 : slot == LayerSlot.Floor ? 29 : 43;
            l.y = slot == LayerSlot.Horizon ? 0 : slot == LayerSlot.Floor ? 25 : 26;
            l.travel = slot == LayerSlot.Floor ? 1 : slot == LayerSlot.Distance ? .19f : 0;
        }

        private void ParentField(StageLayer layer)
        {
            bool CanFollow(StageLayer candidate)
            {
                if (candidate.IsClip || candidate.IsOriginal || (candidate.slot == LayerSlot.Screen) != (layer.slot == LayerSlot.Screen))
                    return false;
                for (var l = candidate; l != null; l = Data.layers.Find(p => p.id == l.parentId))
                {
                    if (l.id == layer.id) return false;
                    if (string.IsNullOrEmpty(l.parentId)) break;
                }
                return true;
            }
            var choices = Data.layers.Where(CanFollow).ToList();
            if (choices.Count == 0) return;
            var names = choices.Select((l, i) => $"{i + 1}  {l.name}").ToList();
            names.Insert(0, "없음");
            Pick("따라갈 레이어", names.ToArray(), choices.FindIndex(l => l.id == layer.parentId) + 1, i =>
                EditLayer(layer.id, "레이어 연결", l => l.parentId = i == 0 ? null : choices[i - 1].id));
            if (!string.IsNullOrEmpty(layer.parentId))
                Help(_fields, "따라가는 그림의 중심을 기준으로 움직입니다. 좌표를 0으로 맞추면 두 그림의 중심이 겹칩니다.");
        }

        private void LayerFields(StageLayer layer)
        {
            var id = layer.id;
            void Change(string name, Action<StageLayer> set) => EditLayer(id, name, set);
            void Field(string name, float value, Action<StageLayer, float> set, float min, float max) =>
                Number(name, value, n => Change(name, l => set(l, n)), min, max);
            if (Locked(layer))
            {
                Help(_fields, "편집하려면 레이어와 배경 트랙의 잠금을 풀어 주세요.");
                ActionButton(_fields, "그림 저장", () => ExportPicture(layer), icon: Tool.Export);
                return;
            }
            Entry("이름", layer.name, v => Change("레이어 이름", l => l.name = v.Trim()));
            if (!layer.IsOriginal)
                Pick("그리는 순서", Depths, (int)layer.slot - 1, i => Change("레이어 순서", l => l.slot = (LayerSlot)(i + 1)));
            else Help(_fields, "원래 그림의 위치와 움직임을 따릅니다. 새 레이어로 복제하면 다른 곳에 놓을 수 있습니다.");
            var ink = Row(_fields);
            ActionButton(ink, "그림 편집", () => OpenPaint(layer, false), icon: Tool.Pen).name = "EditPng";
            ActionButton(ink, "밑그림 대고 그리기", () => OpenPaint(layer, true), icon: Tool.Layers).name = "TracePng";
            var actions = Row(_fields);
            ActionButton(actions, "PNG 교체", () => PickPicture(layer), icon: Tool.Import).name = "ReplaceLayer";
            ActionButton(actions, "그림 저장", () => ExportPicture(layer), icon: Tool.Export).name = "ExportPng";
            var copies = Row(_fields);
            var duplicate = ActionButton(copies, "복제", () => DuplicateLayer(layer));
            duplicate.name = "CloneLayer";
            WithOriginal(duplicate, Btn("DuplicateNoteButton").iconImage);
            var remove = ActionButton(copies, layer.IsOriginal ? "초기화" : "삭제", () => RemoveLayer(layer));
            remove.name = "DeleteAction";
            if (layer.IsOriginal) WithTool(remove, Tool.Reset);
            else WithOriginal(remove, Btn("DeleteButton").iconImage);
            if (!layer.IsOriginal)
            {
                var place = Row(_fields);
                ActionButton(place, "하늘 채우기", () => Change("하늘 배치", l => Arrange(l, LayerSlot.Horizon))).name = "PlaceSky";
                ActionButton(place, "원경에 놓기", () => Change("원경 배치", l => Arrange(l, LayerSlot.Distance))).name = "PlaceFar";
                ActionButton(place, "바닥에 맞추기", () => Change("바닥 배치", l => Arrange(l, LayerSlot.Floor))).name = "PlaceFloor";
                var order = Row(_fields);
                ActionButton(order, "뒤로", () => StepLayer(layer, -1)).SetEnabled(Neighbor(layer, -1) >= 0);
                ActionButton(order, "앞으로", () => StepLayer(layer, 1)).SetEnabled(Neighbor(layer, 1) >= 0);
                ActionButton(order, "움직임 편집", () => SetArtTab(ArtTab.Motion));
            }
            else ActionButton(_fields, "움직임 편집", () => SetArtTab(ArtTab.Motion));
            // 효과를 넣자마자 시작 박과 반복 여부를 조정할 수 있게 한다.
            var sheet = layer.columns * layer.rows > 1;
            if (sheet) SheetFields();
            Fold("위치와 크기", () =>
            {
                if (!layer.IsOriginal) ParentField(layer);
                if (string.IsNullOrEmpty(layer.parentId))
                    Help(_fields, layer.IsOriginal ? "원래 위치에서 얼마나 옮길지 입력하세요." : "화면 중심이 0입니다. 오른쪽과 아래로 갈수록 값이 커집니다.");
                Field("가로 위치 (%)", layer.x, (l, n) => l.x = n, -2000, 2000);
                Field("세로 위치 (%)", layer.y, (l, n) => l.y = n, -2000, 2000);
                if (!layer.IsOriginal)
                {
                    Pick("크기 기준", new[] { "화면 너비", "화면 높이", "화면 채우기" }, (int)layer.fit,
                        i => Change("크기 기준", l => l.fit = (LayerFit)i));
                    Field("기준 크기 (%)", layer.width, (l, n) => l.width = n, .1f, 800);
                }
                Field("가로 배율", layer.scaleX, (l, n) => l.scaleX = n, .001f, 30);
                Field("세로 배율", layer.scaleY, (l, n) => l.scaleY = n, .001f, 30);
                Field("회전 (도)", layer.angle, (l, n) => l.angle = n, -36000, 36000);
                Field("가로 중심", layer.pivotX, (l, n) => l.pivotX = n, 0, 1);
                Field("세로 중심", layer.pivotY, (l, n) => l.pivotY = n, 0, 1);
                Check("좌우 뒤집기", layer.flipX, v => Change("좌우 뒤집기", l => l.flipX = v));
                Check("상하 뒤집기", layer.flipY, v => Change("상하 뒤집기", l => l.flipY = v));
            });
            Fold("색과 투명도", () =>
            {
                if (layer.IsOriginal) Check("기존 색 입히기", layer.keepOriginalTint, v => Change("기존 색", l => l.keepOriginalTint = v));
                Field("불투명도", layer.opacity, (l, n) => l.opacity = n, 0, 1);
                Field("빨강", layer.red, (l, n) => l.red = n, 0, 3);
                Field("초록", layer.green, (l, n) => l.green = n, 0, 3);
                Field("파랑", layer.blue, (l, n) => l.blue = n, 0, 3);
            });
            Fold("반복과 이동", () =>
            {
                Check("가로 반복", layer.repeatX, v => Change("가로 반복", l => l.repeatX = v));
                Check("세로 반복", layer.repeatY, v => Change("세로 반복", l => l.repeatY = v));
                Field("바닥 이동 배율", layer.travel, (l, n) => l.travel = n, -10, 10);
                Help(_fields, "전진과 추격에서 1이면 바닥과 함께 왼쪽으로 움직입니다. 내장 그림은 원래 움직임에 더합니다.");
                Field("한 박에 가로 (%)", layer.velocityX, (l, n) => l.velocityX = n, -500, 500);
                Field("한 박에 세로 (%)", layer.velocityY, (l, n) => l.velocityY = n, -500, 500);
                Field("한 박에 회전 (도)", layer.spin, (l, n) => l.spin = n, -3600, 3600);
                Field("회전 간격 (박)", layer.spinInterval, (l, n) => l.spinInterval = n, 0, 1024);
                Help(_fields, "간격이 0이면 계속 돌고 1이면 초침처럼 한 박마다 돕니다.");
                if (!sheet) Field("시작 박", layer.startBeat, (l, n) => l.startBeat = n, -1024, 10000000);
            });
            if (!sheet) SheetFields();

            void SheetFields() => Fold("스프라이트 시트", () =>
            {
                Pick("재생 방식", new[] { "첫 칸 표시 후 반복", "시작 박부터 반복", "한 번 재생" },
                    (int)layer.playback, i => Change("재생 방식", l =>
                    {
                        l.playback = (SheetPlayback)i;
                        if (l.playback == SheetPlayback.Once && l.framesPerBeat == 0 && l.framesPerSecond == 0)
                            l.framesPerBeat = 1;
                    }));
                Field("시작 박", layer.startBeat, (l, n) => l.startBeat = n, -1024, 10000000);
                var seek = Row(_fields);
                ActionButton(seek, "여기서 시작", () => Change("시작 박", l => l.startBeat = InsertAt));
                ActionButton(seek, "시작으로 이동", () => Jump(layer.startBeat));
                if (layer.Picture != null)
                    Check("픽셀을 선명하게", layer.pixelArt, v => Change("픽셀 표시", l => l.pixelArt = v));
                Help(_fields, layer.playback == SheetPlayback.Once
                    ? "시작 박부터 한 번 재생한 뒤 그림이 사라집니다."
                    : layer.playback == SheetPlayback.Loop
                        ? "시작 박 전에는 그림이 보이지 않습니다."
                        : "시작 박 전에는 첫 칸이 보입니다.");
                void Resize(StageLayer l, int cols, int rows)
                {
                    l.columns = cols;
                    l.rows = rows;
                    l.frames = cols * rows;
                }
                Field("가로 칸 수", layer.columns, (l, n) => Resize(l, Mathf.RoundToInt(n), l.rows), 1, 64);
                Field("세로 칸 수", layer.rows, (l, n) => Resize(l, l.columns, Mathf.RoundToInt(n)), 1, 64);
                Field("사용할 칸 수", layer.frames, (l, n) => l.frames = Mathf.RoundToInt(n), 1, layer.columns * layer.rows);
                var seconds = layer.framesPerSecond > 0;
                Pick("속도 기준", new[] { "박", "초" }, seconds ? 1 : 0, i => Change("시트 속도", l =>
                {
                    var period = _game.Chart.Clock.PeriodAt(l.startBeat);
                    if (i == 1) l.framesPerSecond = Mathf.Clamp(l.framesPerBeat / period, .01f, 240);
                    else
                    {
                        l.framesPerBeat = Mathf.Clamp(l.framesPerSecond * period, .01f, 128);
                        l.framesPerSecond = 0;
                    }
                }));
                if (seconds)
                    Field("초당 칸 수", layer.framesPerSecond, (l, n) => l.framesPerSecond = n, .01f, 240);
                else
                    Field("한 박에 넘길 칸", layer.framesPerBeat, (l, n) => l.framesPerBeat = n,
                        layer.playback == SheetPlayback.Once ? .01f : 0, 128);
            });
        }

        private int Neighbor(StageLayer layer, int step)
        {
            for (var i = Data.layers.IndexOf(layer) + step; i >= 0 && i < Data.layers.Count; i += step)
                if (Data.layers[i].slot == layer.slot) return i;
            return -1;
        }

        private void StepLayer(StageLayer layer, int step)
        {
            var target = Neighbor(layer, step);
            if (target < 0) return;
            if (Data.layers[target].locked) { Warn("이웃 레이어의 잠금을 풀어 주세요."); return; }
            var index = Data.layers.IndexOf(layer);
            Edit("그리는 순서", (l, _) => (l.layers[index], l.layers[target]) = (l.layers[target], l.layers[index]));
        }

        private void DuplicateLayer(StageLayer source)
        {
            var clone = source.Copy();
            clone.id = Guid.NewGuid().ToString("N");
            clone.name += " 사본";
            clone.x += 3;
            if (clone.IsOriginal)
            {
                clone.slot = LayerSlot.BehindActors;
                clone.fit = LayerFit.Height;
                clone.width = 28;
            }
            Edit("레이어 복제", (level, ids) =>
            {
                ids.Clear();
                level.layers.Add(clone);
                foreach (var key in level.events.Where(e => e.layerId == source.id).ToArray())
                {
                    var copy = key.Clone();
                    copy.layerId = clone.id;
                    if (copy.property == LayerProperty.Position) copy.value += 3;
                    level.events.Add(copy);
                }
            });
            SetArtTab(ArtTab.Layers, clone.id);
        }

        private void RemoveLayer(StageLayer layer)
        {
            var children = Data.layers.Where(l => l.parentId == layer.id).ToArray();
            if (children.Any(l => l.locked)) { Warn("이 그림을 따라가는 레이어의 잠금을 풀어 주세요."); return; }
            var keys = Data.events.Where(e => e.layerId == layer.id).ToArray();
            if (keys.Any(e => !_doc.CanChange(e))) { Warn("연결된 움직임의 잠금을 풀어 주세요."); return; }
            ShowWindow(layer.IsOriginal ? "기본 그림으로 되돌릴까요?" : "레이어를 지울까요?");
            Help(_modalBody, keys.Length == 0 ? layer.name : $"{layer.name} 레이어에 연결된 움직임 {keys.Length}개도 지웁니다.");
            if (children.Length > 0) Help(_modalBody, $"이 그림을 따라가는 레이어 {children.Length}개는 연결만 풉니다. 위치가 달라질 수 있습니다.");
            ActionButton(_modalBody, "취소", HideWindow);
            ActionButton(_modalBody, layer.IsOriginal ? "원래대로" : "레이어 삭제", () =>
            {
                HideWindow();
                Edit("레이어 삭제", (l, ids) =>
                {
                    foreach (var child in l.layers) if (child.parentId == layer.id) child.parentId = null;
                    l.layers.RemoveAll(a => a.id == layer.id);
                    l.events.RemoveAll(e => e.layerId == layer.id);
                    ids.Clear();
                });
                SetArtTab(ArtTab.Layers);
            }).name = "DeleteAction";
        }
    }
}
