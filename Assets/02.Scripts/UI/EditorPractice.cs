using System;
using System.Linq;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private int _shownPractice = -1;
        private static readonly Color MissColor = new Color32(255, 119, 130, 255);

        private static string PracticeResult(PracticeLog.Row row)
        {
            if (row.ReleasedEarlyMs > 0) return $"끝 {row.ReleasedEarlyMs:0}ms 전 해제";
            if (row.LastMiss) return "놓침";
            return $"{row.LastOffsetMs:+0;-0;0}ms";
        }

        private void RefreshPractice()
        {
            var log = _doc.Practice;
            _shownPractice = log.Count;
            var button = Btn("Practice");
            button.SetEnabled(_draft == null);
            ToolCaption("Practice", log.Count == 0 ? "연주 기록" : $"연주 기록   {log.Count}");
            if (_draft == null && !_game.player.autoPlay && !_game.PreviewFailure)
            {
                var row = log.Latest;
                _viewHint.text = row == null ? "F  방어     J  베기" :
                    $"{row.Beat:0.##}박    {(row.Hold ? "버티기" : row.Guard ? "방어" : "베기")}    {PracticeResult(row)}";
            }
            InvalidateTimeline();
        }

        private void PaintPractice(Painter2D painter, Glyph glyph)
        {
            if (_draft != null || _drag != Drag.None || !_doc.Practice.TryGet(glyph.Id, out var row)) return;
            var x = X(glyph.Beat);
            var y = glyph.Y - glyph.Height * .5f - 5;
            var end = float.IsNegativeInfinity(row.LastInputBeat) ? x : X(row.LastInputBeat);
            var color = row.LastMiss ? MissColor : Mint;
            RectFill(painter, Mathf.Min(x, end), y, Mathf.Abs(end-x), 2, color);
            RectFill(painter, end - 2, y - 2, 4, 6, color);
            if (row.LastMiss) RectFill(painter, x - 5, y, 10, 2, color);
        }

        private static string PracticeSummary(string title, PracticeLog.Summary data)
        {
            var prefix = $"{title}    {data.Attempts}타 중 {data.Hits}타 성공";
            return data.Hits == 0 ? prefix :
                $"{prefix}      평균 {data.MeanOffsetMs:+0;-0;0}ms      절대 오차 {data.MeanErrorMs:0}ms";
        }

        private void ContinuePractice()
        {
            HideWindow();
            if (_game.PreviewFailure) SetFailurePreview(false);
            if (_game.player.autoPlay) ToggleAuto();
            if (!_game.isPlaying) TogglePlay();
        }

        private void ShowPractice()
        {
            if (_draft != null || _doc == null) return;
            ShowWindow("연주 기록");
            var log = _doc.Practice;
            if (log.Count == 0)
            {
                Help(_modalBody, "자동 연주를 끄고 F와 J로 직접 연주하거나 F5로 시험하세요. 편집기로 돌아오면 이곳에서 놓친 탄과 입력 오차를 확인할 수 있습니다.");
                ActionButton(_modalBody, "현재 위치부터 직접 연주", ContinuePractice, "main");
                return;
            }
            Help(_modalBody, PracticeSummary("J   베기", log.Cuts), "section");
            Help(_modalBody, PracticeSummary("F   방어", log.Guards), "section");
            Help(_modalBody, "정박보다 빠르면 음수, 늦으면 양수입니다. 평균은 성공한 입력만 셉니다. 버티기는 처음 누른 시각을 씁니다.");
            var rows = log.Rows.OrderByDescending(r => r.Misses).ThenByDescending(r => r.MeanErrorMs)
                .ThenBy(r => r.Beat).ToArray();
            var graph = new VisualElement { name = "PracticeDistribution" };
            graph.style.height = 74;
            graph.style.flexShrink = 0;
            graph.generateVisualContent += ctx =>
            {
                var paint = ctx.painter2D;
                var w = graph.contentRect.width;
                var h = graph.contentRect.height;
                RectFill(paint, 0, 0, w, h, Dark);
                RectFill(paint, 0, h * .5f, w, 1, Guide);
                RectFill(paint, w * .5f, 0, 1, h, Neutral);
                for (var i = 0; i < rows.Length; i++)
                {
                    var row = rows[i];
                    if (row.LastMiss) continue;
                    var x = w * (.5f + Mathf.Clamp(row.LastOffsetMs, -310, 310) / 640);
                    var y = h * (row.Guard ? .75f : .25f);
                    // 1열은 베기, 2열은 방어다. 오차가 같을 때도 여러 번 친 흔적이 보인다.
                    y += ((i * 7) % 5 - 2) * 4;
                    RectFill(paint, x - 2, y - 2, 4, 5, row.Guard ? Defend : Attack);
                }
            };
            _modalBody.Add(graph);
            var key = Row(_modalBody);
            Help(key, "빠름   -320ms");
            key.Add(new VisualElement { style = { flexGrow = 1 } });
            Help(key, "정박");
            key.Add(new VisualElement { style = { flexGrow = 1 } });
            Help(key, "+320ms   늦음");
            Help(_modalBody, "마지막에 맞힌 탄을 표시합니다. 위쪽은 베기, 아래쪽은 방어입니다. 목록에서 탄을 누르면 해당 박으로 이동합니다.");
            var controls = Row(_modalBody);
            ActionButton(controls, "기록 비우기", () =>
            {
                log.Clear();
                HideWindow();
                RefreshPractice();
                _rebuild = true;
            });
            ActionButton(controls, "직접 연주 계속", ContinuePractice, "main");
            Help(_modalBody, "연주 기록은 채보를 바꾸거나 되돌리면 비워집니다. 파일에 저장하지 않습니다.");
            foreach (var row in rows.Take(120))
            {
                var kind = row.Hold ? "버티기" : row.Guard ? "방어" : "베기";
                var summary = $"{row.Beat:0.###}박 {kind}    {row.Attempts}회 중 {row.Misses}회 놓침    최근 {PracticeResult(row)}";
                var jump = ActionButton(_modalBody, summary, () =>
                {
                    HideWindow();
                    _doc.ChangeSelection(row.Id, false, false);
                    Jump(row.Beat);
                    SelectionChanged();
                });
                if (row.Misses > 0) jump.style.color = MissColor;
            }
            if (rows.Length > 120) Help(_modalBody, $"총 {rows.Length}개 중 상위 120개를 표시했습니다.");
        }
    }
}
