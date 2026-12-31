using System;
using System.Linq;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private static readonly string[] MotionNames = { "위치", "크기", "회전", "불투명도", "색" };
        private static readonly string[] FilterNames =
        {
            "노출", "대비", "채도", "색조", "가장자리 어둡게", "픽셀화", "색 번짐", "빛 번짐", "흐림",
            "주사선", "필름 입자", "물결", "색 단계 줄이기", "색 반전"
        };
        private static readonly string[] FilterLanes = { "밝기와 대비", "색", "화면 가장자리", "픽셀과 주사선", "빛과 초점", "입자와 물결" };
        private static readonly int[] FilterRow = { 0, 0, 1, 1, 2, 3, 2, 4, 4, 3, 5, 5, 3, 1 };
        private static readonly ScreenFilter[] FilterDefaults =
            { ScreenFilter.Exposure, ScreenFilter.Saturation, ScreenFilter.Vignette, ScreenFilter.Pixelate, ScreenFilter.Glow, ScreenFilter.Ripple };
        private ScreenFilter _filter = ScreenFilter.Vignette;
        private LayerProperty _motion;
        private float _span = 2;
        private Transition _curve = Transition.Smooth;

        private void ToggleTrackLayout()
        {
            if (StageTracks) { SelectTab(Tab.Properties); _doc.ExpandTracks = true; }
            else _doc.ExpandTracks = !_doc.ExpandTracks;
            RefreshMenu();
            InvalidateTimeline();
        }

        private static string MarkerName(LevelEvent e) => e.kind switch
        {
            CueKind.LayerMotion => MotionNames[(int)e.property],
            CueKind.PostProcess => FilterNames[(int)e.filter],
            CueKind.Sound => StageSounds.Title(e.preset),
            CueKind.State when e.Checkpoint => CueTitle(CueKind.Checkpoint),
            CueKind.State when e.playDustParticle.HasValue => e.playDustParticle.Value ? "먼지 켜기" : "먼지 끄기",
            CueKind.Weather => e.preset switch
            {
                "Snow" => "눈", "Rain" => "비", "Petal" => "꽃잎", "Embers" => "불씨",
                "Mist" => "물안개", _ => CueTitle(e.kind)
            },
            _ => CueTitle(e.kind)
        };

        private int StageLane(LevelEvent e)
        {
            if (!StageTracks) return (int)e.Track;
            if (_artTab == ArtTab.Screen) return e.kind == CueKind.PostProcess ? FilterRow[(int)e.filter] : -1;
            if (e.kind == CueKind.PostProcess) return 5;
            return e.kind == CueKind.LayerMotion && e.layerId == _layerId ? (int)e.property : -1;
        }

        private string StageLaneTitle(int n) =>
            _artTab == ArtTab.Screen ? FilterLanes[n] : n == 5 ? "화면 효과" : MotionNames[n];

        private void AddInLane(int lane)
        {
            lane = Mathf.Clamp(lane, 0, 5);
            if (_artTab == ArtTab.Screen)
                AddFilterKey(FilterRow[(int)_filter] == lane ? _filter : FilterDefaults[lane]);
            else if (lane == 5) AddFilterKey(_filter);
            else AddMotionKey((LayerProperty)lane);
        }

        private bool SelectStageKey()
        {
            if (_doc.Selection.Count == 0) return false;
            var keys = Data.events.Where(e => _doc.Selection.Contains(e.id)).ToList();
            if (keys.Count != _doc.Selection.Count) return false;
            var key = keys[0];
            if (key.kind != CueKind.LayerMotion && key.kind != CueKind.PostProcess) return false;
            if (keys.Any(k => k.kind != key.kind || (k.kind == CueKind.LayerMotion && k.layerId != key.layerId))) return false;
            if (key.kind == CueKind.LayerMotion)
            {
                _motion = key.property;
                SetArtTab(ArtTab.Motion, key.layerId, false);
            }
            else
            {
                _filter = key.filter;
                SetArtTab(ArtTab.Screen, reset: false);
            }
            return true;
        }

        private void KeyDefaults()
        {
            Number("길이 (박)", _span, v => _span = v, 0, 100000);
            Pick("변화 방식", Curves, (int)_curve, i => _curve = (Transition)i);
        }

        private void MotionFields(StageLayer layer)
        {
            var choices = Data.layers.Where(l => !l.IsClip).ToList();
            var options = choices.Select((l, i) => $"{i+1}  {l.name}").ToArray();
            Pick("레이어", options, choices.IndexOf(layer), i => SetArtTab(ArtTab.Motion, choices[i].id));
            if (Locked(layer))
            {
                Help(_fields, "레이어나 배경 트랙이 잠겨 있습니다.");
                ActionButton(_fields, "레이어 보기", () => SetArtTab(ArtTab.Layers));
            }
            else
            {
                Pick("넣을 움직임", MotionNames, (int)_motion, i => _motion = (LayerProperty)i);
                if (_doc.Selection.Count == 0) KeyDefaults();
                ActionButton(_fields, "현재 박에 움직임 추가", () => AddMotionKey(_motion), "main").name = "AddMotion";
                Help(_fields, "전투 화면에서 그림을 끌어 도착할 위치를 정하세요. 위쪽 원을 끌면 회전하고 모서리로 크기를 바꿉니다.");
            }
            StageKeyFields(CueKind.LayerMotion);
        }

        private void ScreenFields()
        {
            Pick("넣을 효과", FilterNames, (int)_filter, i => _filter = (ScreenFilter)i);
            if (_doc.Selection.Count == 0) KeyDefaults();
            ActionButton(_fields, "현재 박에 화면 효과 추가", () => AddFilterKey(_filter), "main").name = "AddFilter";
            var recipes = Row(_fields);
            ActionButton(recipes, "브라운관", () => FilterRecipe(0)).name = "Crt";
            ActionButton(recipes, "달빛", () => FilterRecipe(1)).name = "Moonlight";
            ActionButton(recipes, "원래대로", () => FilterRecipe(2)).name = "ClearFilters";
            Help(_fields, "화면 효과는 겹쳐 쓸 수 있습니다. ‘원래대로’를 누르면 지금 박부터 효과가 사라집니다.");
            StageKeyFields(CueKind.PostProcess);
        }

        private void StageKeyFields(CueKind kind)
        {
            bool Relevant(LevelEvent e) => e.kind == kind && (kind == CueKind.PostProcess || e.layerId == _layerId);
            var keys = Data.events.Where(Relevant).OrderBy(e => e.TriggerBeat).ToArray();
            var picked = keys.Where(e => _doc.Selection.Contains(e.id)).ToArray();
            if (picked.Length > 0)
            {
                var tools = Row(_fields);
                ActionButton(tools, "시작으로", () => Jump(picked[0].TriggerBeat));
                ActionButton(tools, "끝으로", () => Jump(picked.Max(k => k.EndBeat)));
                ActionButton(tools, "선택 해제", Deselect);
                ActionButton(tools, "삭제", Delete).name = "DeleteAction";
                var editable = picked.Where(_doc.CanChange).ToArray();
                if (editable.Length == 0) Help(_fields, "채보 탭에서 잠금을 풀면 수정할 수 있습니다.");
                else EventFields(editable);
            }
            if (keys.Length == 0) return;
            Fold($"타임라인 목록 ({keys.Length})", () =>
            {
                foreach (var key in keys)
                {
                    var label = key.durationBeats == 0 ? $"{key.TriggerBeat:0.##}박" : $"{key.TriggerBeat:0.##}~{key.EndBeat:0.##}박";
                    ActionButton(_fields, $"{label}   {MarkerName(key)}", () =>
                    {
                        _doc.ChangeSelection(key.id, false, false);
                        Jump(key.TriggerBeat);
                        SelectionChanged();
                    }, _doc.Selection.Contains(key.id) ? "chosen" : null);
                }
            });
        }

        private void AddMotionKey(LayerProperty property)
        {
            var l = ActiveLayer ?? Data.layers.LastOrDefault(l => !l.IsClip);
            if (l == null)
            {
                SetArtTab(ArtTab.Layers);
                Toast("내장 그림을 고르거나 PNG를 추가한 뒤 움직임을 넣으세요.");
                return;
            }
            if (Locked(l)) { Warn("레이어와 배경 트랙의 잠금을 풀어 주세요."); return; }
            _motion = property;
            var point = _game.LayerView.Current(l);
            var e = new LevelEvent { kind = CueKind.LayerMotion, layerId = l.id, property = property,
                durationBeats = _span, easing = _curve, TriggerBeat = InsertAt };
            switch (property)
            {
                case LayerProperty.Position: e.value = Mathf.Min(2000, point.Position.x + 8); e.secondary = point.Position.y; break;
                case LayerProperty.Scale: e.value = Mathf.Min(30, point.Size.x * 1.25f); e.secondary = Mathf.Min(30, point.Size.y * 1.25f); break;
                case LayerProperty.Rotation: e.value = Mathf.Clamp(point.Angle + 90, -10000, 10000); break;
                case LayerProperty.Opacity: e.value = point.Tint.a > .5f ? .2f : 1; break;
                case LayerProperty.Color: e.value = .56f; e.secondary = .82f; e.blue = 1; break;
            }
            AddArtKeys(new[] { e });
        }

        private LevelEvent Filter(ScreenFilter filter, float value, float green = 1, float blue = 1) => new()
        {
            kind = CueKind.PostProcess, filter = filter, value = value, secondary = green, blue = blue,
            durationBeats = _span, easing = _curve, TriggerBeat = InsertAt
        };

        private void AddFilterKey(ScreenFilter filter)
        {
            _filter = filter;
            var key = filter switch
            {
                ScreenFilter.Color => Filter(filter, .58f, .8f, 1.25f),
                ScreenFilter.Pixelate => Filter(filter, .22f),
                ScreenFilter.Saturation => Filter(filter, -1),
                ScreenFilter.Exposure => Filter(filter, -.55f),
                _ => Filter(filter, .6f)
            };
            AddArtKeys(new[] { key });
        }

        private void FilterRecipe(int index)
        {
            var keys = index switch
            {
                0 => new[] { Filter(ScreenFilter.Pixelate, .11f), Filter(ScreenFilter.Scanlines, .62f),
                    Filter(ScreenFilter.Fringe, .32f), Filter(ScreenFilter.Vignette, .68f) },
                1 => new[] { Filter(ScreenFilter.Saturation, -.55f), Filter(ScreenFilter.Color, .49f, .72f, 1.38f),
                    Filter(ScreenFilter.Glow, .35f), Filter(ScreenFilter.Vignette, .76f) },
                _ => Data.events.Where(e => e.kind == CueKind.PostProcess && e.TriggerBeat <= InsertAt)
                    .Select(e => e.filter).Distinct().Select(f => Filter(f, f == ScreenFilter.Color ? 1 : 0)).ToArray()
            };
            if (keys.Length == 0) { Toast("이 박에 적용한 화면 효과가 없습니다."); return; }
            if (index == 2) foreach (var e in keys) e.easing = Transition.Smooth;
            AddArtKeys(keys);
        }

        private void AddArtKeys(LevelEvent[] keys)
        {
            if (ReadOnly) return;
            var first = keys[0];
            if (_doc.IsLocked(first.Track)) { Warn("해당 트랙의 잠금을 풀어 주세요."); return; }
            Edit(MarkerName(first), (level, ids) =>
            {
                ids.Clear();
                foreach (var key in keys)
                {
                    level.events.Add(key);
                    ids.Add(key.id);
                }
            }, first.TriggerBeat + first.durationBeats * (first.easing == Transition.Pulse ? .5f : 1));
            SetArtTab(first.kind == CueKind.LayerMotion ? ArtTab.Motion : ArtTab.Screen, first.layerId, false);
        }

        private void ArtKeyAmounts(LevelEvent[] cues)
        {
            var e = cues[0];
            var motion = e.kind == CueKind.LayerMotion;
            if (cues.Any(k => motion ? k.property != e.property : k.filter != e.filter))
            {
                Help(_fields, "효과 하나를 고르면 강도를 바꿀 수 있습니다. 겹친 효과는 오른쪽 버튼으로 고르세요.");
                return;
            }
            void First(string label, float min, float max) => Number(label, e.value,
                v => EditEvents(key => key.value = v), min, max, cues.Any(k => k.value != e.value));
            void Second(string label, float min, float max) => Number(label, e.secondary,
                v => EditEvents(key => key.secondary = v), min, max, cues.Any(k => k.secondary != e.secondary));
            if (motion) Help(_fields, $"{MarkerName(e)}의 목표 값");
            if ((motion && e.property == LayerProperty.Color) || (!motion && e.filter == ScreenFilter.Color))
            {
                var max = motion ? 3 : 2;
                First("빨강", 0, max);
                Second("초록", 0, max);
                Number("파랑", e.blue, v => EditEvents(key => key.blue = v), 0, max, cues.Any(k => k.blue != e.blue));
                return;
            }
            if (!motion)
            {
                var min = e.filter == ScreenFilter.Exposure ? -2 : e.filter is ScreenFilter.Contrast or ScreenFilter.Saturation ? -1 : 0;
                First(FilterNames[(int)e.filter], min, min < 0 ? 2 : 1);
                Help(_fields, "0이면 이 효과를 끕니다. 길이가 0박이면 즉시 바뀝니다.");
                return;
            }
            switch (e.property)
            {
                case LayerProperty.Position: First("가로 위치 (%)", -2000, 2000); Second("세로 위치 (%)", -2000, 2000); break;
                case LayerProperty.Scale: First("가로 배율", .001f, 30); Second("세로 배율", .001f, 30); break;
                case LayerProperty.Rotation: First("회전 (도)", -10000, 10000); break;
                case LayerProperty.Opacity: First("불투명도", 0, 1); break;
            }
        }
    }
}
