using System;
using System.IO;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using Cysharp.Threading.Tasks;
using SFB;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private void BrowseClip(LayerSlot slot, StageLayer original, string label, Action<string> choose)
        {
            var back = _returnToSheet;
            if (original != null) back = () => SheetEditor(original, label, choose);
            Browse(ShelfTitle(slot) + " 불러오기", new ExtensionFilter("그림과 시트", "png", "json"),
                path => Read(path).Forget());
            _returnToSheet = back;
            async UniTask Read(string path)
            {
                await ImportClip(path, slot, original, label, choose);
                if (!this || back == null) return;
                if (_modalShown) _returnToSheet = back;
                else back();
            }
        }

        private async UniTask ImportClip(string path, LayerSlot slot, StageLayer original, string label, Action<string> choose)
        {
            if (ReadOnly) return;
            _game.Pause();
            _busy = true;
            try
            {
                var sheet = await UniTask.RunOnThreadPool(() =>
                {
                    var raw = Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase)
                        ? PixelFxSheet.Read(path, 0) : null;
                    var draft = original?.Copy() ?? new StageLayer
                    {
                        slot = slot, name = Path.GetFileNameWithoutExtension(path), framesPerBeat = 8,
                        trail = slot == LayerSlot.Projectile ? ProjectileTrail.Sparks : ProjectileTrail.Default
                    };
                    if (raw == null)
                    {
                        draft.ReplacePicture(StagePackage.ReadPng(path), path);
                        draft.linkedPng = Path.GetFullPath(path);
                    }
                    else
                    {
                        draft.ReplacePicture(raw.Picture, raw.fileName);
                        draft.linkedPng = raw.linkedPng;
                        draft.columns = raw.columns;
                        draft.rows = raw.rows;
                        draft.frames = raw.frames;
                        draft.framesPerSecond = raw.framesPerSecond;
                        draft.pixelArt = raw.pixelArt;
                    }
                    return draft;
                });
                if (!this) return;
                _busy = false;
                SheetEditor(sheet, label, choose);
            }
            catch (Exception e) { Warn(e.Message); }
            finally { _busy = false; }
        }

        private void SaveClip(StageLayer draft, Action<string> choose)
        {
            draft.name = draft.name?.Trim();
            if (string.IsNullOrWhiteSpace(draft.name)) { Warn("그림 이름을 입력하세요."); return; }
            var saved = draft.Copy();
            Edit(ShelfTitle(draft.slot), (level, _) =>
            {
                var at = level.layers.FindIndex(l => l.id == saved.id);
                if (at < 0) level.layers.Add(saved);
                else level.layers[at] = saved;
            });
            if (!Data.layers.Contains(saved)) return;
            HideWindow();
            choose?.Invoke(saved.id);
        }

        // 800ms짜리 비행을 반복한다. 파티클은 전투에서와 같은 수명과 시트 순서를 쓴다.
        private void TrailPreview(StageLayer draft, Texture2D texture)
        {
            var view = new VisualElement { name = "FlightPreview", pickingMode = PickingMode.Ignore };
            view.AddToClassList("trail-preview");
            _fields.Add(view);
            var clock = _game.Chart.Clock;
            var first = Cursor;
            var origin = clock.SecondsAt(first);
            var epoch = Time.unscaledTime;
            var guard = Data.pattern.Find(n => _doc.Selection.Contains(n.id))?.IsGuard ?? false;
            var tint = guard ? new Color(.31f, .9f, 1) : new Color(1, .56f, .12f);
            var full = new Rect(0, 0, 1, 1);
            var dot = _game.Artwork["Dot"];
            var glow = _game.Artwork["Flare"];
            view.generateVisualContent += context =>
            {
                if (!texture || view.contentRect.width <= 1) return;
                var width = view.contentRect.width;
                var y = view.contentRect.height * .5f;
                var now = Mathf.Repeat(Time.unscaledTime - epoch, 1.22f);
                const float time = .8f;
                var life = StageLayer.ParticleLife(time);
                var step = life / draft.particleCount;
                float X(float t) => Mathf.Lerp(width - 43, 40, t / time);
                var last = Mathf.FloorToInt(Mathf.Min(now, time) / step);
                var particle = _game.Artwork.Clip(draft.particleId);
                for (var i = Mathf.Max(0, last - draft.particleCount + 1); i <= last; i++)
                {
                    var born = step * i;
                    var age = Mathf.Clamp01((now - born) / life);
                    if (age >= 1) continue;
                    var x = X(born) + 12 * age;
                    var py = y + Mathf.Sin((i + 1) * 2.4f) * 18 * age;
                    var scale = draft.particleSize * (1 - .62f * age);
                    var fade = 1 - age * age;
                    var ink = Fade(tint, fade);
                    var white = Fade(Color.white, fade);
                    switch (draft.trail)
                    {
                        case ProjectileTrail.Sparks:
                            Picture(context, dot, full, x, py, 17 * scale, 4 * scale, ink, 0);
                            Picture(context, dot, full, x, py, 9 * scale, 2 * scale, white, 0);
                            break;
                        case ProjectileTrail.Stars:
                            Picture(context, dot, full, x, py, 14 * scale, 4 * scale, ink, 0);
                            Picture(context, dot, full, x, py, 3 * scale, 16 * scale, white, 0);
                            break;
                        case ProjectileTrail.Mist:
                            var d = 24 * draft.particleSize * (1 + age);
                            Picture(context, glow, full, x, py - 21 * age, d * 1.8f, d, Fade(ink, .53f * fade), 0);
                            break;
                        case ProjectileTrail.Picture when particle != null:
                            var image = _game.Artwork.Picture(particle);
                            var rect = particle.FrameUV(particle.PoseFrame(age));
                            var w = 21 * scale;
                            Picture(context, image, rect, x, py, w, w * image.height * rect.height / (image.width * rect.width),
                                white, 0);
                            break;
                    }
                }
                var h = 58f * texture.height * draft.columns / (texture.width * draft.rows);
                var shape = draft.FrameUV(draft.LoopFrame(clock, first, clock.BeatAt(origin + now)));
                Picture(context, texture, shape, X(now), y, 58, h, Color.white, 0);
            };
            view.schedule.Execute(view.MarkDirtyRepaint).Every(25);
        }

        private void TrailFields(StageLayer draft, Action reopen)
        {

            void Link(string id)
            {
                draft.trail = ProjectileTrail.Picture;
                draft.particleId = id;
                reopen();
            }
            var names = new[] { "공격에 맞게", "없음", "불티", "별빛", "안개", "내 그림" };
            Pick("꼬리", names, (int)draft.trail, i =>
            {
                if (i == (int)ProjectileTrail.Picture)
                {
                    ShowClips(LayerSlot.Particle, "꼬리에 쓰기", Link);
                    _returnToSheet = reopen;
                    return;
                }
                draft.trail = (ProjectileTrail)i;
                draft.particleId = null;
                reopen();
            });
            if (draft.trail == ProjectileTrail.Picture)
            {
                ChooseClip("파티클", LayerSlot.Particle, draft.particleId, null, Link);
                ActionButton(_fields, "파티클 그림 관리", () =>
                {
                    ShowClips(LayerSlot.Particle, "꼬리에 쓰기", Link);
                    _returnToSheet = reopen;
                }).name = "ParticleLibrary";
            }
            else
                ActionButton(_fields, "파티클 그림 불러오기", () =>
                {
                    BrowseClip(LayerSlot.Particle, null, "꼬리에 쓰기", Link);
                    _returnToSheet = reopen;
                }).name = "ImportParticle";
            if (draft.trail is ProjectileTrail.Default or ProjectileTrail.None) return;
            Number("입자 수", draft.particleCount, v => draft.particleCount = Mathf.RoundToInt(v), 1, 12).name = "TrailCount";
            Number("크기 배율", draft.particleSize, v => draft.particleSize = v, .25f, 3).name = "TrailSize";
        }

        // 설정은 저장할 때만 문서에 반영한다. 취소하거나 다른 파일을 고르면 임시 그림도 함께 놓아준다.
        private void SheetEditor(StageLayer draft, string label, Action<string> choose) =>
            ShowSheet(draft, label, choose, false);

        private void ShowSheet(StageLayer draft, string label, Action<string> choose, bool particles)
        {
            var texture = StageArtwork.Decode(draft.Picture, draft.name);
            ShowWindow(ShelfTitle(draft.slot));
            var body = new VisualElement();
            _modalBody.Add(body);
            body.RegisterCallback<DetachFromPanelEvent>(_ => Object.Destroy(texture));
            // 그림과 파티클을 오갈 때 큰 시트를 다시 풀지 않는다. 다른 창에서 돌아올 때만 새로 연다.
            void Switch(bool trail)
            {
                if (body.panel == null || !texture)
                {
                    ShowSheet(draft, label, choose, trail);
                    return;
                }
                body.Clear();
                SheetFields(body, draft, label, choose, texture, trail, Switch);
            }
            Switch(particles);
        }

        private void SheetFields(VisualElement body, StageLayer draft, string label, Action<string> choose,
            Texture2D texture, bool particles, Action<bool> changeTab)
        {
            var fields = _fields;
            _fields = body;
            try
            {
                var actions = Row(body);
                ActionButton(actions, "그림 교체", () => BrowseClip(draft.slot, draft, label, choose));
                ActionButton(actions, "PNG 저장", () => ExportPicture(draft));
                ActionButton(actions, label, () => SaveClip(draft, choose), "main").name = "SaveClip";
                Entry("이름", draft.name, s => draft.name = s).name = "ClipName";
                if (draft.slot == LayerSlot.Projectile)
                {
                    var tabs = Row(body);
                    tabs.AddToClassList("subtabs");
                    ActionButton(tabs, "그림", () => changeTab(false),
                        particles ? null : "chosen").name = "ClipGrid";
                    ActionButton(tabs, "파티클", () => changeTab(true),
                        particles ? "chosen" : null).name = "ClipTrail";
                }
                texture.filterMode = draft.pixelArt ? FilterMode.Point : FilterMode.Bilinear;
                if (particles)
                {
                    TrailPreview(draft, texture);
                    TrailFields(draft, () => changeTab(true));
                    return;
                }
                var layout = Row(body);
                layout.AddToClassList("clip-layout");
                var preview = new VisualElement();
                preview.AddToClassList("clip-preview");
                layout.Add(preview);
                var image = new Image { image = texture, scaleMode = ScaleMode.ScaleToFit };
                image.AddToClassList("sheet-picture");
                preview.Add(image);
                var counter = Help(preview, "");
                counter.AddToClassList("clip-caption");
                var nav = Row(preview);
                var paused = false;
                var frame = 0;
                var start = Time.unscaledTime;
                var clock = _game.Chart.Clock;
                var first = Cursor;
                var at = clock.SecondsAt(first);
                Button play = null;
                var last = -1;
                void Draw()
                {
                    if (!texture) return;
                    frame = Mathf.Clamp(frame, 0, draft.frames - 1);
                    if (!paused)
                    {
                        var elapsed = Time.unscaledTime - start;
                        frame = draft.slot == LayerSlot.Particle
                            ? draft.PoseFrame(Mathf.Repeat(elapsed, 1))
                            : draft.LoopFrame(clock, first, clock.BeatAt(at + elapsed));
                    }
                    if (last == frame) return;
                    last = frame;
                    image.uv = draft.FrameUV(frame);
                    image.MarkDirtyRepaint();
                    counter.text = $"{frame + 1} / {draft.frames}칸    {texture.width / draft.columns} × {texture.height / draft.rows}";
                }
                void Step(int by)
                {
                    paused = true;
                    play.text = "재생";
                    frame = (frame + draft.frames + by) % draft.frames;
                    Draw();
                }
                ActionButton(nav, "이전", () => Step(-1));
                play = ActionButton(nav, "정지", () =>
                {
                    if (!paused) Step(0);
                    else { paused = false; start = Time.unscaledTime; play.text = "정지"; }
                });
                ActionButton(nav, "다음", () => Step(1));
                Draw();
                image.schedule.Execute(Draw).Every(33);

                var form = new VisualElement();
                form.AddToClassList("flex");
                layout.Add(form);
                _fields = form;
                TextField amount = null;
                void Grid(int cols, int rows)
                {
                    draft.columns = cols;
                    draft.rows = rows;
                    draft.frames = cols * rows;
                    last = -1;
                    amount?.SetValueWithoutNotify(draft.frames.ToString());
                    Draw();
                }
                Number("가로 칸 수", draft.columns, v => Grid(Mathf.RoundToInt(v), draft.rows),
                    1, Mathf.Min(64, texture.width)).name = "ClipColumns";
                Number("세로 칸 수", draft.rows, v => Grid(draft.columns, Mathf.RoundToInt(v)),
                    1, Mathf.Min(64, texture.height)).name = "ClipRows";
                amount = Number("사용할 칸 수", draft.frames, v =>
                {
                    draft.frames = Mathf.Clamp(Mathf.RoundToInt(v), 1, draft.columns * draft.rows);
                    amount?.SetValueWithoutNotify(draft.frames.ToString());
                    last = -1;
                    Draw();
                }, 1, 4096);
                amount.name = "ClipFrames";
                if (draft.slot != LayerSlot.Particle)
                {
                    var seconds = draft.framesPerSecond > 0;
                    TextField speed = null;
                    Pick("속도 기준", new[] { "한 박당", "1초당" }, seconds ? 1 : 0, i =>
                    {
                        if (i == 1) draft.framesPerSecond = Mathf.Clamp(draft.framesPerBeat / clock.PeriodAt(first), .01f, 240);
                        else
                        {
                            draft.framesPerBeat = Mathf.Clamp(draft.framesPerSecond * clock.PeriodAt(first), .01f, 128);
                            draft.framesPerSecond = 0;
                        }
                        seconds = i == 1;
                        speed?.SetValueWithoutNotify((seconds ? draft.framesPerSecond : draft.framesPerBeat)
                            .ToString("0.####", System.Globalization.CultureInfo.InvariantCulture));
                    });
                    speed = Number("재생 칸 수", seconds ? draft.framesPerSecond : draft.framesPerBeat, v =>
                    {
                        if (seconds) draft.framesPerSecond = v;
                        else draft.framesPerBeat = Mathf.Min(128, v);
                    }, .01f, 240);
                    speed.name = "ClipSpeed";
                }
                Check("픽셀 그대로", draft.pixelArt, b =>
                {
                    draft.pixelArt = b;
                    texture.filterMode = b ? FilterMode.Point : FilterMode.Bilinear;
                    image.MarkDirtyRepaint();
                });
                _fields = body;
                Help(body, draft.slot switch
                {
                    LayerSlot.Particle => "입자가 사라질 때까지 시트를 한 번 재생합니다. 여기서는 1초로 늘려 보여 줍니다.",
                    LayerSlot.BossAnimation => "대기와 반복 동작은 위 속도로 재생합니다. 단발 동작은 길이에 맞춰 끝까지 재생합니다.",
                    _ => "왼쪽 위에서 오른쪽으로 한 줄씩 읽습니다. 빈칸이 남으면 사용할 칸 수를 줄이세요."
                });
                var existing = Data.layers.Find(l => l.id == draft.id);
                if (existing != null)
                {
                    Section("이 맵에서 사용");
                    if (ClipInUse(existing.id))
                        Help(body, "저장하면 이 그림을 쓰는 곳이 모두 바뀝니다. 연결을 해제하면 그림을 지울 수 있습니다.");
                    else ActionButton(body, "그림 삭제", () =>
                    {
                        Edit("그림 삭제", (data, _) => data.layers.RemoveAll(l => l.id == existing.id));
                        if (!ClipInUse(existing.id)) HideWindow();
                    });
                }
            }
            finally { _fields = fields; }
        }
    }
}
