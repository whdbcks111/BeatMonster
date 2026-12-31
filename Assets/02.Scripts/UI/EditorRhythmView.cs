using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Mathf;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private bool RhythmOnly => _doc?.RhythmOnly == true;
        private float RhythmHeight => Max(1, NoteHeight / 3);
        private float RhythmCenter(int lane) => NotesTop + RhythmHeight * (lane + .5f);

        private void ToggleRhythm()
        {
            if (ReadOnly || _drag != Drag.None || _movingArt) return;
            ClearMarkerPreview();
            if (_tab == Tab.Stage) SelectTab(Tab.Properties);
            _doc.ShowRhythm(!RhythmOnly);
            SetRhythmLayout();
            _timeline.Focus();
            _ui.Reveal(_timeline, y: 4);
            Changed();
        }

        private void SetRhythmLayout()
        {
            _root.EnableInClassList("rhythm-only", RhythmOnly);
            _game.Mix.RhythmOnly = RhythmOnly;
            _viewDirty = true;
            ToolCaption("RhythmView", RhythmOnly ? "전투 보기" : "채보만 보기");
            Btn("RhythmView").EnableInClassList("chosen", RhythmOnly);
            InvalidateTimeline();
        }

        private void RhythmLabels()
        {
            TimelineText("베기", 14, RhythmCenter(0), 60, Attack, 15);
            TimelineText("방어", 14, RhythmCenter(1), 60, Defend, 15);
            TimelineText("버티기", 14, RhythmCenter(2), 76, Sustain, 15);
            if (_analysis == null)
                TimelineText(_game.MusicClip ? _analysisMessage : "음악을 불러오세요.", Gutter + 16,
                    Ruler + WaveHeight * .5f, 360, Neutral);
        }

        private void PaintInput(Painter2D p, Glyph g, float x, float span, bool selected)
        {
            var y = g.Y;
            var radius = Min(g.Height * .5f, 21);
            var half = Clamp(_doc.Zoom * .1f, 2, 9);
            var c = g.Color;
            var top = y - radius;
            var bottom = y + radius;
            // 파형의 세로선과 노트의 가운데가 같은 시각이다.
            RectFill(p, x, Ruler + 2, 1, WaveHeight - 4, Fade(c, selected ? .94f : .27f));
            if (selected)
            {
                RectFill(p, x, NotesTop, 1, Max(0, top - NotesTop), Fade(c, .76f));
                RectFill(p, x - half - 3, top - 3, 2 * half + span + 6, radius * 2 + 6, Color.white);
            }
            if (span > 0)
            {
                RectFill(p, x, y - 6, span, 12, c);
                RectFill(p, x + span - half, top, 2 * half, bottom - top, c);
                RectFill(p, x + span - 1, top + 5, 2, bottom - top - 10, Dark);
            }
            RectFill(p, x - half, top, 2 * half, bottom - top, g.Locked ? Fade(c, .42f) : c);
            RectFill(p, x - 1, top + 5, 2, bottom - top - 10, Dark);
        }
    }
}
