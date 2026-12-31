using System;
using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private VisualElement _stagePad, _layerHandle, _scaleHandle, _rotateHandle;
        private Vector2 _artPivot;
        private bool _movingArt;
        private int _artPointer;
        private Vector2 _artStart, _artInitial;
        private float _artBeat, _dragScale;
        private string _artKey;
        private Rect _artBounds;

        private void BindStageView()
        {
            _stagePad = new VisualElement { name = "StagePad", pickingMode = PickingMode.Ignore };
            _layerHandle = new VisualElement { name = "LayerHandle", pickingMode = PickingMode.Ignore };
            _layerHandle.Add(new VisualElement { pickingMode = PickingMode.Ignore });
            _stagePad.Add(_layerHandle);
            VisualElement Handle(string name)
            {
                var node = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
                node.style.display = DisplayStyle.None;
                _stagePad.Add(node);
                return node;
            }
            _scaleHandle = Handle("ScaleHandle");
            _rotateHandle = Handle("RotateHandle");
            _stagePad.generateVisualContent += DrawSelection;
            _view.Add(_stagePad);
            _stagePad.RegisterCallback<PointerDownEvent>(StartStageDrag);
            _stagePad.RegisterCallback<PointerMoveEvent>(MoveStageDrag);
            _stagePad.RegisterCallback<PointerUpEvent>(FinishStageDrag);
            _stagePad.RegisterCallback<PointerCancelEvent>(AbortStageDrag);
            _stagePad.RegisterCallback<PointerCaptureOutEvent>(StageCaptureOut);
        }

        private void UnbindStageView()
        {
            if (_stagePad == null) return;
            CancelStageDrag();
            _stagePad.UnregisterCallback<PointerDownEvent>(StartStageDrag);
            _stagePad.UnregisterCallback<PointerMoveEvent>(MoveStageDrag);
            _stagePad.UnregisterCallback<PointerUpEvent>(FinishStageDrag);
            _stagePad.UnregisterCallback<PointerCancelEvent>(AbortStageDrag);
            _stagePad.UnregisterCallback<PointerCaptureOutEvent>(StageCaptureOut);
            _stagePad.generateVisualContent -= DrawSelection;
            _stagePad.RemoveFromHierarchy();
            _hasAxes = false;
        }

        private Rect PreviewBounds()
        {
            var view = _panel.worldBound;
            var min = _game.playingViewportStart;
            var max = _game.playingViewportEnd;
            return Rect.MinMaxRect(view.x + min.x * view.width, view.y + (1 - max.y) * view.height,
                view.x + max.x * view.width, view.y + (1 - min.y) * view.height);
        }

        private bool _hasAxes;
        private Vector2 _topLeft, _across, _downward, _spinAnchor, _sizeAnchor, _startRotation;
        private float _direction, _dragSign, _turn, _handleDistance;
        private LayerProperty _transform;

        private void DrawSelection(MeshGenerationContext context)
        {
            if (!_hasAxes) return;
            var p = context.painter2D;
            p.strokeColor = new Color32(166, 227, 255, 181);
            p.lineWidth = 1.1f;
            p.BeginPath();
            p.MoveTo(_topLeft);
            p.LineTo(_topLeft + _across);
            p.LineTo(_topLeft + _across + _downward);
            p.LineTo(_topLeft + _downward);
            p.ClosePath();
            p.MoveTo(_topLeft + _across * .5f);
            p.LineTo(_spinAnchor);
            p.Stroke();
        }

        private void RefreshStageHandle()
        {
            var center = Vector2.zero;
            var visible = StageTracks && !_modalShown && !_busy && !_game.isPlaying &&
                _artTab != ArtTab.Screen && _game.LayerView.TryCenter(_layerId, out center);
            _stagePad.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
            _layerHandle.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            var prev = _hasAxes;
            _hasAxes = false;
            if (visible)
            {
                var rect = PreviewBounds();
                Vector2 Local(Vector2 uv) => _stagePad.WorldToLocal(rect.position + Vector2.Scale(uv, rect.size));
                var at = Local(center);
                _layerHandle.style.left = at.x;
                _layerHandle.style.top = at.y;
                if (_game.LayerView.TryAxes(_layerId, out var u, out var v, out _direction))
                {
                    var layer = ActiveLayer;
                    var a = Local(center + u) - at;
                    var b = Local(center + v) - at;
                    var start = at - a * layer.pivotX - b * layer.pivotY;
                    var spin = start + a * .5f - b.normalized * 21;
                    var size = start + (layer.pivotX <= .5f ? a : Vector2.zero) +
                        (layer.pivotY <= .5f ? b : Vector2.zero);
                    if ((size - at).sqrMagnitude > 182 && (spin - at).sqrMagnitude > 182)
                    {
                        _hasAxes = true;
                        if (!prev || start != _topLeft || _across != a || _downward != b)
                            _stagePad.MarkDirtyRepaint();
                        _topLeft = start;
                        _across = a;
                        _downward = b;
                        _spinAnchor = spin;
                        _sizeAnchor = size;
                        _rotateHandle.style.left = spin.x;
                        _rotateHandle.style.top = spin.y;
                        _scaleHandle.style.left = size.x;
                        _scaleHandle.style.top = size.y;
                    }
                }
            }
            if (_hasAxes == prev) return;
            _rotateHandle.style.display = _scaleHandle.style.display = _hasAxes ? DisplayStyle.Flex : DisplayStyle.None;
            _stagePad.MarkDirtyRepaint();
        }

        private void StartStageDrag(PointerDownEvent e)
        {
            if (_movingArt || ReadOnly || _modalShown || !StageTracks || e.button != 0 || !e.isPrimary) return;
            var layer = ActiveLayer;
            if (Locked(layer)) { Warn("레이어와 배경 트랙의 잠금을 풀어 주세요."); return; }
            _artBounds = PreviewBounds();
            if (!_artBounds.Contains(e.position)) return;
            _artKey = null;
            _artStart = e.position;
            _artBeat = Cursor;
            var here = _stagePad.WorldToLocal(e.position);
            _transform = !_hasAxes ? LayerProperty.Position :
                (here - _spinAnchor).sqrMagnitude < 110 ? LayerProperty.Rotation :
                (here - _sizeAnchor).sqrMagnitude < 110 ? LayerProperty.Scale : LayerProperty.Position;
            _artPivot = _layerHandle.worldBound.center;
            _startRotation = _artStart - _artPivot;
            _handleDistance = Mathf.Max(1, _startRotation.magnitude);
            _turn = 0;
            _dragSign = _direction;
            var initial = _game.LayerView.Current(layer);
            _artInitial = _transform switch
            {
                LayerProperty.Rotation => new Vector2(initial.Angle, 0),
                LayerProperty.Scale => initial.Size,
                _ => initial.Position
            };
            _dragScale = layer.slot == LayerSlot.Screen ? 1 : Mathf.Max(.01f, _game.LayerView.Zoom);
            if (_artTab == ArtTab.Motion)
            {
                var target = Data.events.Find(k => k.kind == CueKind.LayerMotion && k.layerId == layer.id &&
                    k.property == _transform && _doc.Selection.Contains(k.id));
                if (target != null)
                {
                    if (!_doc.CanChange(target)) { Warn("선택한 움직임의 잠금을 풀어 주세요."); return; }
                    _artKey = target.id;
                    _artInitial = new Vector2(target.value, target.secondary);
                    Jump(target.TriggerBeat + target.durationBeats * (target.easing == Transition.Pulse ? .5f : 1), false);
                }
            }
            _artPointer = e.pointerId;
            _movingArt = true;
            _game.LayerView.DragId = layer.id;
            _game.LayerView.DragDelta = Vector2.zero;
            _stagePad.CapturePointer(_artPointer);
            _layerHandle.AddToClassList("dragging");
            _ui.Sound(UiSound.Push);
            e.StopPropagation();
        }

        // 부모가 뒤집힌 경우 회전 방향을 바꿔 포인터가 움직이는 방향으로 돈다.
        private Vector2 StageChange(Vector2 pos, bool snap)
        {
            if (_transform == LayerProperty.Rotation)
            {
                var current = pos - _artPivot;
                if (current.sqrMagnitude > 9)
                {
                    _turn += Vector2.SignedAngle(_startRotation, current) * _dragSign;
                    _startRotation = current;
                }
                var angle = snap ? Mathf.Round(_turn / 15) * 15 : _turn;
                return new Vector2(angle, 0);
            }
            if (_transform == LayerProperty.Scale)
            {
                var scale = (pos - _artPivot).magnitude / _handleDistance;
                if (snap) scale = Mathf.Round(scale * 10) * .1f;
                var low = Mathf.Max(.001f / _artInitial.x, .001f / _artInitial.y);
                var high = Mathf.Min(30 / _artInitial.x, 30 / _artInitial.y);
                return Vector2.one * Mathf.Clamp(scale, low, high);
            }
            var delta = (pos - _artStart) * (100 / _dragScale);
            var local = _game.LayerView.LocalDelta(_layerId,
                new Vector2(delta.x / _artBounds.width, delta.y / _artBounds.height));
            if (snap) local = new Vector2(Mathf.Round(local.x), Mathf.Round(local.y));
            return local;
        }

        private void MoveStageDrag(PointerMoveEvent e)
        {
            if (!_movingArt || e.pointerId != _artPointer) return;
            var delta = StageChange(e.position, e.shiftKey);
            switch (_transform)
            {
                case LayerProperty.Rotation:
                    _game.LayerView.DragRotation = delta.x;
                    _status.text = $"회전 {delta.x:+0.0;-0.0;0}도   Shift로 15도씩 회전   Esc로 취소";
                    break;
                case LayerProperty.Scale:
                    _game.LayerView.DragScale = delta.x;
                    _status.text = $"크기 {delta.x:0.00}배   Shift로 0.1배씩 조절   Esc로 취소";
                    break;
                default:
                    _game.LayerView.DragDelta = delta;
                    _status.text = $"가로 {delta.x:+0.0;-0.0;0}%    세로 {delta.y:+0.0;-0.0;0}%    Shift로 1%씩 이동   Esc로 취소";
                    break;
            }
        }

        private void FinishStageDrag(PointerUpEvent e)
        {
            if (!_movingArt || e.pointerId != _artPointer || e.button != 0) return;
            var delta = StageChange(e.position, e.shiftKey);
            var id = _layerId;
            var mode = _transform;
            var to = mode == LayerProperty.Scale ? Vector2.Scale(_artInitial, delta) : _artInitial + delta;
            EndStageCapture();
            if ((to - _artInitial).sqrMagnitude < .000001f)
            {
                if (_artKey != null) Jump(_artBeat, false);
                return;
            }
            Run(() =>
            {
                var title = MotionNames[(int)mode];
                if (_artTab == ArtTab.Layers)
                {
                    Edit("그림 " + title, (level, ids) =>
                    {
                        var layer = level.layers.Find(l => l.id == id);
                        if (Locked(layer)) return;
                        if (mode == LayerProperty.Scale) { layer.scaleX *= delta.x; layer.scaleY *= delta.y; }
                        else if (mode == LayerProperty.Rotation) layer.angle += delta.x;
                        else { layer.x += delta.x; layer.y += delta.y; }
                        // 기본 그림과 같은 속성의 도착점도 함께 조절한다.
                        foreach (var key in level.events)
                        {
                            if (key.kind != CueKind.LayerMotion || key.layerId != id || key.property != mode) continue;
                            if (!_doc.CanChange(key)) throw new InvalidOperationException("잠긴 움직임이 있습니다. 움직임 탭에서 잠금을 확인하세요.");
                            if (mode == LayerProperty.Scale) { key.value *= delta.x; key.secondary *= delta.y; }
                            else { key.value += delta.x; key.secondary += delta.y; }
                        }
                        ids.Clear();
                    });
                }
                else if (_artKey != null)
                {
                    Edit("목표 " + title, (level, _) =>
                    {
                        var key = level.events.Find(k => k.id == _artKey);
                        if (key == null || !_doc.CanChange(key)) return;
                        key.value = to.x;
                        key.secondary = to.y;
                    });
                }
                else
                {
                    _motion = mode;
                    AddArtKeys(new[] { new LevelEvent { kind = CueKind.LayerMotion, layerId = id,
                        property = mode, value = to.x, secondary = to.y,
                        durationBeats = _span, TriggerBeat = InsertAt, easing = _curve } });
                }
                _ui.Sound(UiSound.Step);
            });
        }

        private void EndStageCapture()
        {
            _movingArt = false;
            if (_game)
            {
                _game.LayerView.DragId = null;
                _game.LayerView.DragDelta = Vector2.zero;
                _game.LayerView.DragScale = 1;
                _game.LayerView.DragRotation = 0;
            }
            _layerHandle.RemoveFromClassList("dragging");
            if (_stagePad.HasPointerCapture(_artPointer)) _stagePad.ReleasePointer(_artPointer);
            Status();
        }

        private void CancelStageDrag()
        {
            if (!_movingArt) return;
            EndStageCapture();
            if (_game && _game.isLoaded && _artKey != null && !_game.isPlaying) Jump(_artBeat, false);
        }

        private void StageCaptureOut(PointerCaptureOutEvent e)
        {
            if (e.pointerId == _artPointer) CancelStageDrag();
        }

        private void AbortStageDrag(PointerCancelEvent e)
        {
            if (e.pointerId == _artPointer) CancelStageDrag();
        }
    }
}
