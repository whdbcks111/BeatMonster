using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        // Tools/Art/editor-controls.svg의 8열 7행 순서. 판정 종류는 타임라인 그림을 그대로 쓴다.
        private enum Tool
        {
            Menu, Library, Undo, Redo, Wave, Loop, Click, Auto,
            Lanes, Collapse, Quantize, Join, Hold, Sound, History, Review,
            Map, Chart, Stage, Tempo, Tune, Layers, Motion, Filter,
            Split, Pattern, Insert, Back, Accept, Close, Pen, Folder,
            Search, Boss, Animate, Import, Lock, Unlock, FrameBack, FrameNext,
            Particles, Midi, Keyboard, Monitor, Music, Focus, Flag, Link,
            Camera, Tremor, Speed, Reset, NewFile, Export, Visible, Hidden
        }

        private Label _toolHint;
        private IVisualElementScheduledItem _waitHint;

        private void HideToolHint()
        {
            _waitHint?.Pause();
            _waitHint = null;
            if (_toolHint != null) _toolHint.style.display = DisplayStyle.None;
        }

        // 플레이어 빌드에서도 아이콘 바로 옆에 이름과 단축키를 표시한다.
        private void ToolHint(Button button)
        {
            HideToolHint();
            if (!button.ClassListContains("glyph") || !button.enabledInHierarchy) return;
            _waitHint = button.schedule.Execute(() =>
            {
                if (button.panel == null || button.worldBound.width < 1 || !button.enabledInHierarchy) return;
                var box = _root.WorldToLocal(button.worldBound);
                _toolHint.text = button.tooltip;
                _toolHint.style.display = DisplayStyle.Flex;
                var size = _toolHint.MeasureTextSize(_toolHint.text, 275, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                var width = Mathf.Ceil(size.x) + 24;
                _toolHint.style.width = width;
                _toolHint.style.left = Mathf.Clamp(box.center.x - width / 2, 4, _root.contentRect.width - width - 4);
                _toolHint.style.top = box.yMax + size.y + 24 < _root.contentRect.height ? box.yMax + 6 : box.yMin - size.y - 19;
            }).StartingIn(375);
        }

        private Texture2D _tools;
        private Background _playIcon, _pauseIcon;
        private Image _trackSymbol;

        private static Rect Tile(int index, int rows)
        {
            return new Rect(index % 8 / 8f, 1 - (index / 8 + 1f) / rows, 1 / 8f, 1f / rows);
        }

        private static Image SmallImage(Texture texture, Rect uv, Color tint)
        {
            var picture = new Image
            {
                image = texture, uv = uv, tintColor = tint, pickingMode = PickingMode.Ignore,
                scaleMode = ScaleMode.ScaleToFit
            };
            return picture;
        }

        private static Image WithImage(Button button, Image picture)
        {
            var title = button.text;
            button.text = "";
            button.AddToClassList(string.IsNullOrEmpty(title) ? "image-only" : "with-image");
            picture.AddToClassList("tool-image");
            button.Add(picture);
            if (!string.IsNullOrEmpty(title))
            {
                var caption = new Label(title) { name = "ToolCaption", pickingMode = PickingMode.Ignore, enableRichText = false };
                button.Add(caption);
            }
            return picture;
        }

        private void ToolCaption(string id, string caption)
        {
            Btn(id).Q<Label>("ToolCaption").text = caption;
        }

        private void WithOriginal(Button button, Background image)
        {
            var icon = SmallImage(image.texture, new Rect(0, 0, 1, 1), Color.white);
            // 기존 재생 버튼은 Sprite, 파일 버튼은 Texture2D를 참조한다.
            if (image.sprite != null) icon.sprite = image.sprite;
            WithImage(button, icon);
        }

        private void OriginalWithText(string name)
        {
            var button = Btn(name);
            var art = button.iconImage;
            button.iconImage = default;
            WithOriginal(button, art);
        }

        private static Rect ToolTile(Tool tool) => Tile((int)tool, 7);

        private Image WithTool(Button button, Tool icon, Color? tint = null)
        {
            return WithImage(button, SmallImage(_tools, ToolTile(icon), tint ?? new Color32(221, 227, 235, 255)));
        }

        private Image WithMarker(Button button, int icon, Color tint)
        {
            return WithImage(button, SmallImage(_symbols, Tile(icon, 6), tint));
        }

        private Button InputOption(VisualElement row, int input, Action action)
        {
            var title = input == 0 ? "베기" : input == 1 ? "방어" : "버티기";
            var button = ActionButton(row, title, action, input == 0 ? "attack" : input == 1 ? "defend" : "hold");
            if (input == 2) WithTool(button, Tool.Hold, Sustain);
            else WithMarker(button, input == 0 ? CutIcon : GuardIcon, input == 0 ? Attack : Defend);
            return button;
        }

        private void BindSymbols()
        {
            _toolHint = Label("ToolHint");
            _tools = Resources.Load<Texture2D>("BeatArt/UI/EditorControls");
            _playIcon = _play.iconImage;
            _pauseIcon = Btn("PauseGlyph").iconImage;
            OriginalWithText("PlayInGameButton");
            OriginalWithText("AddEventButton");
            TransportSymbols();
            WithTool(Btn("ModalClose"), Tool.Close);
            WithTool(Btn("Files"), Tool.Menu);
            WithTool(Btn("ExamplesButton"), Tool.Library);
            WithTool(Btn("Undo"), Tool.Undo);
            WithTool(Btn("Redo"), Tool.Redo);
            WithTool(Btn("RhythmView"), Tool.Wave);
            WithTool(Btn("LoopButton"), Tool.Loop);
            WithTool(Btn("ClickButton"), Tool.Click);
            WithTool(Btn("AutoPlayButton"), Tool.Auto);
            _trackSymbol = WithTool(Btn("Expand"), Tool.Lanes);
            WithMarker(Btn("AddNoteButton"), CutIcon, Attack);
            WithMarker(Btn("AddGuard"), GuardIcon, Defend);
            WithTool(Btn("AddHold"), Tool.Hold, Sustain);
            WithTool(Btn("AddSoundButton"), Tool.Sound, new Color32(149, 220, 178, 255));
            WithTool(Btn("Join"), Tool.Join);
            WithTool(Btn("QuantizeBtn"), Tool.Quantize);
            WithTool(Btn("CompareLayers"), Tool.Layers);
            WithTool(Btn("CompareFilters"), Tool.Filter);
            WithTool(Btn("StageKey"), Tool.Motion);
            WithTool(Btn("Practice"), Tool.History);
            WithTool(Btn("Warnings"), Tool.Review);
            for (var i = 0; i < Tabs.Length; i++)
                WithTool(Btn(Tabs[i]), (Tool)((int)Tool.Map + i));
        }

        private void TransportSymbols()
        {
            _play.iconImage = _isPlaying ? _pauseIcon : _playIcon;
            _play.tooltip = _isPlaying ? "일시정지   Space" : "재생   Space";
            _play.EnableInClassList("chosen", _isPlaying);
        }

        private void RefreshTrackSymbol()
        {
            var expanded = !StageTracks && _doc.ExpandTracks;
            _trackSymbol.uv = ToolTile(expanded ? Tool.Collapse : Tool.Lanes);
            Btn("Expand").tooltip = StageTracks ? "모든 트랙 보기" : expanded ? "연출을 한 줄로 접기" : "연출을 종류별로 펼쳐 보기";
            Btn("Expand").EnableInClassList("chosen", expanded);
        }
    }
}
