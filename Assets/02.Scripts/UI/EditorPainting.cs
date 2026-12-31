using System;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private enum PaintTool { Pen, Eraser, Sample, Pan }
        private PaintBuffer _paint;
        private PaintTool _paintTool, _gesture;
        private VisualElement _paper, _surface, _nib, _paintOptions;
        private Label _paintMessage;
        private TextField _inkText, _widthText;
        private Button _pen, _erase, _sample, _pan, _undoPaint, _redoPaint, _usePaint;
        private Color32 _ink = new(31, 38, 59, 255);
        private int _diameter = 6, _paintPointer = -1;
        private float _paintZoom;
        private Vector2 _paperOrigin, _lastPoint;
        private string _paintTarget, _paintName;
        private bool _discard;

        private void OpenPaint(StageLayer layer, bool trace)
        {
            if (Locked(layer) || ReadOnly) return;
            var source = _game.Artwork.Picture(layer);
            if (!source) { Warn("편집할 그림이 없습니다. 먼저 PNG를 넣으세요."); return; }
            var readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                var png = layer.Picture ?? StageArtwork.Export(source);
                if (!readable.LoadImage(png)) throw new InvalidOperationException("그림을 읽지 못했습니다.");
                _paint = new PaintBuffer(readable, trace);
            }
            finally { Object.Destroy(readable); }
            _paintTarget = layer.id;
            _paintName = layer.fileName ?? layer.name + ".png";
            _discard = false;
            _paintPointer = -1;
            ShowWindow($"{layer.name}    {source.width} × {source.height} px");
            _modal.Q("Panel").AddToClassList("paint-window");
            var tools = Row(_modalBody);
            _pen = ActionButton(tools, "붓  B", () => ChooseTool(PaintTool.Pen));
            _erase = ActionButton(tools, "지우개  E", () => ChooseTool(PaintTool.Eraser));
            _sample = ActionButton(tools, "색 추출  I", () => ChooseTool(PaintTool.Sample));
            _pan = ActionButton(tools, "화면 이동", () => ChooseTool(PaintTool.Pan));
            _pen.name = "PaintPen";
            _erase.name = "PaintErase";
            _sample.name = "PaintSample";
            _pan.name = "PaintPan";
            _undoPaint = ActionButton(tools, "되돌리기", () => StepPaint(false));
            _redoPaint = ActionButton(tools, "다시 실행", () => StepPaint(true));
            _undoPaint.name = "PaintUndo";
            _redoPaint.name = "PaintRedo";
            ActionButton(tools, "화면에 맞추기", FitPaint).name = "PaintFit";
            _paintOptions = Row(_modalBody);
            _paintOptions.name = "PaintOptions";
            _widthText = new TextField("굵기 (px)") { name = "InkWidth", maxLength = 3, isDelayed = true };
            _widthText.AddToClassList("field");
            _widthText.SetValueWithoutNotify(_diameter.ToString());
            _widthText.RegisterValueChangedCallback(e =>
            {
                if (int.TryParse(e.newValue, out var n)) _diameter = Mathf.Clamp(n, 1, 160);
                _widthText.SetValueWithoutNotify(_diameter.ToString());
            });
            _paintOptions.Add(_widthText);
            _inkText = new TextField("색 코드") { name = "InkColor", isDelayed = true, maxLength = 9, tooltip = "#RRGGBB 또는 #RRGGBBAA" };
            _inkText.AddToClassList("field");
            _inkText.RegisterValueChangedCallback(e =>
            {
                if (ColorUtility.TryParseHtmlString("#" + e.newValue.Trim().TrimStart('#'), out var color)) SelectInk(color);
                else _inkText.SetValueWithoutNotify("#" + ColorUtility.ToHtmlStringRGBA(_ink));
            });
            _paintOptions.Add(_inkText);
            foreach (var hex in new[] { "1F263B", "5A6476", "FFFFFF", "FFEAC5", "DE9560", "EB5455", "FFD258",
                         "88CC88", "72DDD9", "5194EF", "8F78D6", "FD94BE" })
            {
                if (!ColorUtility.TryParseHtmlString("#" + hex, out var c)) continue;
                var swatch = ActionButton(_paintOptions, "", () => SelectInk(c), "swatch");
                swatch.name = "Ink_" + hex;
                swatch.tooltip = "#" + hex;
                swatch.RemoveFromClassList("flex");
                swatch.style.backgroundColor = c;
            }
            _surface = new VisualElement { name = "PaintSurface" };
            _paper = new VisualElement { name = "PaintPaper", pickingMode = PickingMode.Ignore };
            _surface.generateVisualContent += DrawChecks;
            var underlay = new Image { name = "Underlay", image = source, scaleMode = ScaleMode.StretchToFill,
                pickingMode = PickingMode.Ignore };
            underlay.style.opacity = .27f;
            underlay.style.display = trace ? DisplayStyle.Flex : DisplayStyle.None;
            _paper.Add(underlay);
            if (trace)
            {
                var ghost = new Toggle("밑그림 표시") { name = "PaintReference", value = true };
                ghost.AddToClassList("field");
                ghost.RegisterValueChangedCallback(e => underlay.style.display = e.newValue ? DisplayStyle.Flex : DisplayStyle.None);
                _paintOptions.Add(ghost);
            }
            _paper.Add(new Image { name = "PaintPhoto", image = _paint.Texture, scaleMode = ScaleMode.StretchToFill,
                pickingMode = PickingMode.Ignore });
            _surface.Add(_paper);
            _nib = new VisualElement { name = "BrushSize", pickingMode = PickingMode.Ignore };
            _nib.style.display = DisplayStyle.None;
            _surface.Add(_nib);
            _surface.RegisterCallback<GeometryChangedEvent>(_ => FitPaint());
            _surface.RegisterCallback<WheelEvent>(ZoomPaint);
            _surface.RegisterCallback<PointerDownEvent>(BeginPaint);
            _surface.RegisterCallback<PointerMoveEvent>(MovePaint);
            _surface.RegisterCallback<PointerUpEvent>(EndPaint);
            _surface.RegisterCallback<PointerCaptureOutEvent>(e => { if (e.pointerId == _paintPointer) ReleasePaint(true); });
            _surface.RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == _paintPointer) ReleasePaint(true); });
            _surface.RegisterCallback<PointerLeaveEvent>(_ => _nib.style.display = DisplayStyle.None);
            _modalBody.Add(_surface);
            var footer = Row(_modalBody);
            footer.name = "PaintFooter";
            _paintMessage = new Label { name = "PaintMessage" };
            footer.Add(_paintMessage);
            var discard = ActionButton(footer, "변경 버리기", () => { _discard = true; HideWindow(); });
            discard.name = "PaintDiscard";
            discard.style.display = DisplayStyle.None;
            ActionButton(footer, "취소", HideWindow).name = "PaintCancel";
            _usePaint = ActionButton(footer, "레이어에 적용", ApplyPaint, "main");
            _usePaint.name = "PaintApply";
            SelectInk(_ink);
            UpdatePaint();
            _ui.Reveal(_surface, y: 5);
        }

        private void UpdatePaint()
        {
            if (_paint == null) return;
            _undoPaint.SetEnabled(_paint.CanUndo);
            _redoPaint.SetEnabled(_paint.CanRedo);
            _usePaint.SetEnabled(_paint.Dirty);
            var discard = _modalBody.Q<Button>("PaintDiscard");
            if (discard != null) discard.style.display = DisplayStyle.None;
            _paintMessage.text = "휠로 확대하거나 축소하세요. 가운데 버튼으로 이동하고 오른쪽 버튼으로 색을 고릅니다.";
        }

        private void PaintKeys(Keyboard key)
        {
            if (_paintPointer >= 0) return;
            if (key.ctrlKey.isPressed || key.leftMetaKey.isPressed || key.rightMetaKey.isPressed)
            {
                if (key.zKey.wasPressedThisFrame || key.yKey.wasPressedThisFrame)
                {
                    var redo = key.yKey.wasPressedThisFrame || key.shiftKey.isPressed;
                    _ui.Activate(redo ? _redoPaint : _undoPaint);
                    StepPaint(redo);
                }
                else if (key.sKey.wasPressedThisFrame && _paint.Dirty) { _ui.Activate(_usePaint); ApplyPaint(); }
            }
            else if (key.bKey.wasPressedThisFrame) { _ui.Activate(_pen); ChooseTool(PaintTool.Pen); }
            else if (key.eKey.wasPressedThisFrame) { _ui.Activate(_erase); ChooseTool(PaintTool.Eraser); }
            else if (key.iKey.wasPressedThisFrame) { _ui.Activate(_sample); ChooseTool(PaintTool.Sample); }
        }

        private void ChooseTool(PaintTool tool)
        {
            _paintTool = tool;
            _pen.EnableInClassList("chosen", tool == PaintTool.Pen);
            _erase.EnableInClassList("chosen", tool == PaintTool.Eraser);
            _sample.EnableInClassList("chosen", tool == PaintTool.Sample);
            _pan.EnableInClassList("chosen", tool == PaintTool.Pan);
        }

        private void SelectInk(Color32 c)
        {
            _ink = c;
            var hex = ColorUtility.ToHtmlStringRGBA(c);
            _inkText.SetValueWithoutNotify("#" + hex);
            _inkText.style.borderLeftColor = (Color)c;
            _inkText.style.borderLeftWidth = 6;
            var id = "Ink_" + hex.Substring(0, 6);
            foreach (var b in _paintOptions.Children())
                if (b.ClassListContains("swatch")) b.EnableInClassList("chosen", b.name == id);
            ChooseTool(PaintTool.Pen);
        }

        private void StepPaint(bool redo)
        {
            _paint.Step(redo);
            UpdatePaint();
            _ui.Pulse(_paper, .008f);
        }

        private void ApplyPaint()
        {
            if (_paint == null || _paintPointer >= 0 || !_paint.Dirty) return;
            _paint.Flush();
            var bytes = _paint.Texture.EncodeToPNG();
            StageLayer.InspectPng(bytes, out _, out _);
            EditLayer(_paintTarget, "그림 편집", layer => layer.ReplacePicture(bytes, _paintName));
            if (ActiveLayer?.Picture != bytes) return;
            _discard = true;
            HideWindow();
            Toast("그림을 적용했습니다. Ctrl + Z로 이전 그림으로 돌릴 수 있습니다.");
        }

        private bool ConfirmPaintClose()
        {
            if (_paint == null) return false;
            if (_paintPointer >= 0)
            {
                ReleasePaint(true);
                return true;
            }
            if (!_discard && _paint.Dirty)
            {
                var discard = _modalBody.Q<Button>("PaintDiscard");
                discard.style.display = DisplayStyle.Flex;
                _ui.Reveal(discard, y: 3);
                _paintMessage.text = "적용하지 않은 그림이 있습니다. 변경을 버리거나 계속 그릴 수 있습니다.";
                return true;
            }
            DisposePaint();
            return false;
        }

        private void DisposePaint()
        {
            if (_paint == null) return;
            _paintPointer = -1;
            _modal.Q("Panel")?.RemoveFromClassList("paint-window");
            _paint.Dispose();
            _paint = null;
        }
    }
}
