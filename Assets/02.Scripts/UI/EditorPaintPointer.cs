using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private void DrawChecks(MeshGenerationContext context)
        {
            if (_paint == null || _paintZoom <= 0) return;
            var rect = _surface.contentRect;
            var xmin = Mathf.Max(rect.xMin, _paperOrigin.x);
            var ymin = Mathf.Max(rect.yMin, _paperOrigin.y);
            var xmax = Mathf.Min(rect.xMax, _paperOrigin.x + _paint.Width * _paintZoom);
            var ymax = Mathf.Min(rect.yMax, _paperOrigin.y + _paint.Height * _paintZoom);
            if (xmin >= xmax || ymin >= ymax) return;
            var p = context.painter2D;
            void Box(float x, float y, float right, float bottom)
            {
                p.MoveTo(new Vector2(x, y));
                p.LineTo(new Vector2(right, y));
                p.LineTo(new Vector2(right, bottom));
                p.LineTo(new Vector2(x, bottom));
                p.ClosePath();
            }
            p.fillColor = new Color32(68, 73, 80, 255);
            p.BeginPath();
            Box(xmin, ymin, xmax, ymax);
            p.Fill();
            p.fillColor = new Color32(76, 81, 88, 255);
            p.BeginPath();
            var row = 0;
            const int step = 16;
            for (var y = ymin; y < ymax; y += step, row++)
                for (var x = xmin + (row % 2) * step; x < xmax; x += step * 2)
                    Box(x, y, Mathf.Min(x + step, xmax), Mathf.Min(y + step, ymax));
            p.Fill();
        }

        private float PaintScale()
        {
            var view = _surface.contentRect;
            return Mathf.Max(.001f, Mathf.Min((view.width - 24) / _paint.Width, (view.height - 24) / _paint.Height));
        }

        private void FitPaint()
        {
            if (_paint == null) return;
            _paintZoom = Mathf.Min(32, PaintScale());
            _paperOrigin = (_surface.contentRect.size - new Vector2(_paint.Width, _paint.Height) * _paintZoom) * .5f;
            PlacePaper();
        }

        private void PlacePaper()
        {
            var w = _paint.Width * _paintZoom;
            var h = _paint.Height * _paintZoom;
            var minX = Mathf.Min(w, 28);
            var minY = Mathf.Min(h, 28);
            _paperOrigin.x = Mathf.Clamp(_paperOrigin.x, minX - w, _surface.contentRect.width - minX);
            _paperOrigin.y = Mathf.Clamp(_paperOrigin.y, minY - h, _surface.contentRect.height - minY);
            _paper.style.left = _paperOrigin.x;
            _paper.style.top = _paperOrigin.y;
            _paper.style.width = w;
            _paper.style.height = h;
            _surface.MarkDirtyRepaint();
        }

        private void ZoomPaint(WheelEvent e)
        {
            if (_paint == null || _paintPointer >= 0 || _paintZoom <= 0) return;
            var at = _surface.WorldToLocal(e.mousePosition);
            var image = (at - _paperOrigin) / _paintZoom;
            var max = Mathf.Min(48, 32768f / Mathf.Max(_paint.Width, _paint.Height));
            _paintZoom = Mathf.Clamp(_paintZoom * (e.delta.y < 0 ? 1.23f : 1 / 1.23f),
                Mathf.Min(max, PaintScale() * .48f), max);
            _paperOrigin = at - image * _paintZoom;
            PlacePaper();
            ShowNib(at);
            e.StopPropagation();
        }

        private void ShowNib(Vector2 at)
        {
            var visible = _paint.Contains((at - _paperOrigin) / _paintZoom) &&
                _paintTool is PaintTool.Pen or PaintTool.Eraser;
            _nib.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;
            var width = Mathf.Max(5, _diameter * _paintZoom);
            _nib.style.left = at.x;
            _nib.style.top = at.y;
            _nib.style.width = width;
            _nib.style.height = width;
        }

        private void BeginPaint(PointerDownEvent e)
        {
            if (_paint == null || _paintPointer >= 0 || _paintZoom <= 0 || !e.isPrimary) return;
            var at = _surface.WorldToLocal(e.position);
            _gesture = e.button switch { 1 => PaintTool.Sample, 2 => PaintTool.Pan, _ => _paintTool };
            var pixel = (at - _paperOrigin) / _paintZoom;
            if (!_paint.Contains(pixel) && _gesture != PaintTool.Pan) return;
            e.StopPropagation();
            if (_gesture == PaintTool.Sample)
            {
                var color = _paint.Sample(pixel);
                if (color.a == 0) _paintMessage.text = "투명한 곳입니다. 색이 있는 부분을 눌러 주세요.";
                else SelectInk(color);
                _ui.Sound(UiSound.Step);
                return;
            }
            _paintPointer = e.pointerId;
            _lastPoint = at;
            _surface.CapturePointer(e.pointerId);
            if (_gesture != PaintTool.Pan)
            {
                _paint.Begin();
                _paint.Line(pixel, pixel, _diameter, _ink, _gesture == PaintTool.Eraser);
            }
            _ui.Sound(UiSound.Push);
        }

        private void DrawTo(Vector2 at)
        {
            if (at == _lastPoint) return;
            if (_gesture == PaintTool.Pan)
            {
                _paperOrigin += at - _lastPoint;
                PlacePaper();
            }
            else
            {
                _paint.Line((_lastPoint - _paperOrigin) / _paintZoom, (at - _paperOrigin) / _paintZoom,
                    _diameter, _ink, _gesture == PaintTool.Eraser);
            }
            _lastPoint = at;
        }

        private void MovePaint(PointerMoveEvent e)
        {
            if (_paint == null || _paintZoom <= 0) return;
            var at = _surface.WorldToLocal(e.position);
            ShowNib(at);
            if (_paintPointer == e.pointerId) DrawTo(at);
        }

        private void EndPaint(PointerUpEvent e)
        {
            if (_paint == null || _paintPointer != e.pointerId) return;
            DrawTo(_surface.WorldToLocal(e.position));
            ReleasePaint(false);
            e.StopPropagation();
        }

        private void ReleasePaint(bool cancel)
        {
            var pointer = _paintPointer;
            _paintPointer = -1;
            if (_surface.HasPointerCapture(pointer)) _surface.ReleasePointer(pointer);
            if (_gesture != PaintTool.Pan)
            {
                _paint.Finish(cancel);
                UpdatePaint();
            }
        }
    }
}
