using System;
using System.IO;
using System.Linq;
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
        private static readonly string[] Categories = { "배경", "바닥", "전투", "탄막", "동작", "방어 물결", "도형" };

        private async UniTask OpenForest()
        {
            if (ReadOnly) return;
            await ReadPath(LevelFiles.StageExample);
            if (!this || Data.loadedPath != LevelFiles.StageExample) return;
            var moon = Data.layers.Find(l => l.id == "moon");
            SetArtTab(ArtTab.Layers, moon?.id);
            Jump(39);
        }

        private void Gallery(string category)
        {
            ShowWindow("내장 그림");
            var tabs = Row(_modalBody);
            foreach (var group in Categories)
                ActionButton(tabs, group, () => Gallery(group), group == category ? "chosen" : null);
            Help(_modalBody, "원래 자리를 고르면 이 맵에서 쓰는 그림을 바꿀 수 있습니다. 추가를 누르면 별도로 움직일 수 있는 레이어가 생깁니다.");
            var used = _game.Artwork.InLevel(_game.Chart);
            foreach (var source in _game.Artwork.Sources.Where(a => a.Group == category)
                         .OrderByDescending(a => used.Contains(a.Id)).ThenBy(a => a.Title))
            {
                var line = Row(_modalBody);
                line.AddToClassList("gallery-row");
                var icon = new Image { image = source.Texture, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                icon.AddToClassList("art-image");
                line.Add(icon);
                var size = source.Group is "동작" or "방어 물결" ? source.Texture.name :
                    $"{source.Texture.width} × {source.Texture.height}";
                var title = used.Contains(source.Id) ? source.Title + "   (이 맵)" : source.Title;
                Help(line, $"{title}\n{size}").AddToClassList("flex");
                var old = Data.layers.Find(l => l.IsOriginal && _game.Artwork.Source(l.source) == source);
                var edit = ActionButton(line, old == null ? "원래 자리" : "편집 중", () =>
                {
                    HideWindow();
                    if (old != null) SetArtTab(ArtTab.Layers, old.id);
                    else AddLayer(Original(source));
                });
                var add = ActionButton(line, "추가", () =>
                {
                    HideWindow();
                    AddLayer(PlaceSource(source));
                });
                add.name = "Add_" + source.Id;
                edit.name = "Original_" + source.Id;
                if (!source.CanReplace) edit.style.display = DisplayStyle.None;
                var export = ActionButton(line, "저장", () => SavePicture(source.Title, () => StageArtwork.Export(source.Texture)));
                export.name = "ExportPng";
                foreach (var button in new[] { edit, add, export }) button.RemoveFromClassList("flex");
            }
        }

        private static StageLayer PlaceSource(StageImage src)
        {
            if (src.Id == PixelFxSheet.BladeImage) return PixelFxSheet.BladeLock();
            if (src.Id == PixelFxSheet.HurtImage) return PixelFxSheet.Hurt();
            var l = new StageLayer { name = src.Title, source = src.Id, fit = LayerFit.Height, width = 25, y = -18 };
            if (src.Group == "바닥") Arrange(l, LayerSlot.Floor);
            else if (src.Id == "Sky") Arrange(l, LayerSlot.Horizon);
            else if (src.Id is "Ridge" or "Woods" or "Turrets" or "Carnival" or "Furnace")
            {
                Arrange(l, LayerSlot.Distance);
                l.red = .33f;
                l.green = .34f;
                l.blue = .49f;
                l.opacity = .72f;
            }
            else if (src.Id == "Pennants")
            {
                l.width = 17;
                l.y = -43;
                l.repeatX = true;
                l.travel = .12f;
            }
            else if (src.Id is "Stars" or "SkyFade")
            {
                l.width = 80;
                l.y = -10;
                l.repeatX = true;
                l.opacity = .78f;
                l.slot = LayerSlot.Horizon;
            }
            else if (src.Id is "Gear" or "Wheel" or "ClockFace")
            {
                l.slot = LayerSlot.Horizon;
                l.opacity = .7f;
                l.spin = src.Id == "Gear" ? 12 : src.Id == "Wheel" ? 3 : 0;
            }
            else if (src.Id == "Shimmer")
            {
                l.width = 12;
                l.y = 19;
                l.repeatX = true;
                l.travel = .38f;
                l.opacity = .65f;
            }
            return l;
        }

        private static StageLayer Original(StageImage source) => new()
        {
            slot = LayerSlot.Original, source = source.Id, name = source.Title
        };

        private void AddLayer(StageLayer layer)
        {
            if (ReadOnly || _doc.IsLocked(CueTrack.Background)) { Warn("배경 트랙의 잠금을 먼저 풀어 주세요."); return; }
            Edit("레이어 추가", (level, ids) =>
            {
                level.layers.Add(layer);
                ids.Clear();
            });
            SetArtTab(ArtTab.Layers, layer.id);
        }

        private void PickPicture(StageLayer target)
        {
            if (_doc.IsLocked(CueTrack.Background)) { Warn("배경 트랙의 잠금을 먼저 풀어 주세요."); return; }
            var filter = target == null ? new ExtensionFilter("그림과 애니메이션", "png", "json") : new ExtensionFilter("그림", "png");
            Browse(target == null ? "그림 불러오기   PNG 또는 시트 JSON" : "현재 그림 바꾸기", filter,
                path => ImportPicture(path, target?.id).Forget());
        }

        private async UniTask ImportPicture(string path, string target)
        {
            if (ReadOnly) return;
            _busy = true;
            try
            {
                var info = new FileInfo(path);
                if (target == null && info.Extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
                {
                    _game.Pause();
                    var start = InsertAt;
                    var sheet = await UniTask.RunOnThreadPool(() => PixelFxSheet.Read(path, start));
                    if (!this) return;
                    Object.Destroy(StageArtwork.Decode(sheet.Picture, sheet.name));
                    _busy = false;
                    _unfolded.Add("스프라이트 시트");
                    AddLayer(sheet);
                    if (ActiveLayer?.id != sheet.id) return;
                    Jump(start, false);
                    _ui.Sound(UiSound.Add);
                    Toast($"{start:0.###}박에 애니메이션을 넣었습니다.");
                    return;
                }
                if (info.Length > StageLayer.MaxFileBytes) throw new InvalidDataException("16MB 이하의 PNG를 선택하세요.");
                var bytes = await File.ReadAllBytesAsync(path);
                if (!this) return;
                // 잘못된 PNG가 현재 작업의 이력에 들어가기 전에 실제로 읽어 본다.
                var test = StageArtwork.Decode(bytes, info.Name);
                Object.Destroy(test);
                _busy = false;
                if (target == null)
                {
                    var layer = new StageLayer { name = Path.GetFileNameWithoutExtension(path), fit = LayerFit.Height, width = 28, y = -15 };
                    layer.ReplacePicture(bytes, info.Name);
                    layer.linkedPng = info.FullName;
                    AddLayer(layer);
                }
                else EditLayer(target, "그림 교체", l =>
                {
                    l.ReplacePicture(bytes, info.Name);
                    l.linkedPng = info.FullName;
                });
                _ui.Sound(UiSound.Add);
            }
            catch (Exception e) { Warn(e.Message); }
            finally { _busy = false; }
        }

        // 채보에서는 노트와 꼬리만, 보스 설정에서는 동작만, 무대에서는 연결된 모든 그림을 다시 읽는다.
        private static bool LinkedPng(StageLayer layer, LayerSlot? scope) =>
            !string.IsNullOrEmpty(layer.linkedPng) && (!scope.HasValue || scope == layer.slot ||
                scope == LayerSlot.Projectile && layer.slot == LayerSlot.Particle);

        private void LinkedPngButton(LayerSlot? scope = null)
        {
            if (Data.layers.Any(l => LinkedPng(l, scope)))
                ActionButton(_fields, "연결한 PNG 새로고침", () => RefreshPngs(scope).Forget()).name = "ReloadPng";
        }

        private async UniTask RefreshPngs(LayerSlot? scope)
        {
            if (ReadOnly) return;
            bool LockedPng(StageLayer layer) => layer.locked || (layer.slot switch
            {
                LayerSlot.Projectile or LayerSlot.Particle => _doc.LockNotes,
                LayerSlot.BossAnimation => _doc.IsLocked(CueTrack.Boss),
                _ => _doc.IsLocked(CueTrack.Background)
            });
            var layers = Data.layers.Where(l => LinkedPng(l, scope) && !LockedPng(l)).ToArray();
            if (layers.Length == 0) { Warn("그림이나 트랙의 잠금을 풀어 주세요."); return; }
            _game.Pause();
            _busy = true;
            try
            {
                var replacements = new System.Collections.Generic.Dictionary<string, byte[]>();
                var changed = await UniTask.RunOnThreadPool(() =>
                {
                    long total = 0;
                    foreach (var layer in layers)
                    {
                        var path = layer.linkedPng;
                        if (!replacements.TryGetValue(path, out var png))
                        {
                            png = StagePackage.ReadPng(path);
                            total += png.Length;
                            if (total > 48 * 1024 * 1024) throw new InvalidDataException("연결한 그림의 합계가 48MB를 넘습니다.");
                            replacements.Add(path, png);
                        }
                    }
                    return layers.Where(l => !l.Picture.SequenceEqual(replacements[l.linkedPng])).ToArray();
                });
                if (!this) return;
                if (changed.Length == 0) { Toast("바뀐 그림이 없습니다. 잠긴 그림과 트랙은 건너뜁니다."); return; }
                foreach (var item in changed)
                {
                    Object.Destroy(StageArtwork.Decode(replacements[item.linkedPng], item.name));
                    await UniTask.NextFrame();
                    if (!this) return;
                }
                _busy = false;
                Edit("그림 새로고침", (data, _) =>
                {
                    foreach (var l in changed)
                    {
                        var layer = data.layers.Find(p => p.id == l.id);
                        layer.ReplacePicture(replacements[l.linkedPng], l.fileName);
                        layer.linkedPng = l.linkedPng;
                    }
                });
                if (Data.layers.Exists(l => l.Picture == replacements[changed[0].linkedPng]))
                    Toast($"그림 {changed.Length}개를 다시 불러왔습니다.");
            }
            catch (Exception ex) { Warn(ex.Message); }
            finally { _busy = false; }
        }

        private void ExportPicture(StageLayer layer) =>
            SavePicture(layer.name, () => layer.Picture ?? StageArtwork.Export(_game.Artwork.Picture(layer)));

        private void SavePicture(string name, Func<byte[]> data)
        {
            var stem = string.Concat(name.Split(Path.GetInvalidFileNameChars()));
            if (string.IsNullOrWhiteSpace(stem)) stem = "Layer";
            ShowFiles("그림 저장", true, new[] { "png" }, file => WritePicture(file, data()).Forget(), stem);
        }

        private async UniTask WritePicture(string path, byte[] bytes)
        {
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            _busy = true;
            try
            {
                if (!string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("그림은 PNG로 저장하세요.");
                var assets = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
                if (File.Exists(path) && Path.GetFullPath(path).StartsWith(assets, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("게임 원본을 보존하려면 다른 폴더에 저장하세요.");
                await File.WriteAllBytesAsync(temp, bytes);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                if (this) Toast(Path.GetFileName(path) + " 그림을 저장했습니다.");
            }
            catch (Exception e) { Warn(e.Message); }
            finally
            {
                _busy = false;
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private void SaveStage(bool package)
        {
            if (!CheckBeforeUse()) return;
            _game.Pause();
            ShowSaveDialog(package);
        }

        private void ExportWithArtwork()
        {
            if (!CheckBeforeUse()) return;
            ShowWindow("그림을 포함해 사본 만들기");
            Help(_modalBody, "묶음을 풀면 images 폴더에 PNG가 들어 있습니다. 파일 이름을 유지한 채 덧그린 다음 level.json을 여세요. 지금 편집하는 레벨은 바뀌지 않습니다.");
            void Group(string title, Func<StageImage, bool> include)
            {
                var pictures = _game.Artwork.Sources.Where(a => a.CanReplace && include(a)).ToArray();
                ActionButton(_modalBody, $"{title}   ({pictures.Length}장)", () =>
                    ShowFiles("그림을 담은 사본 저장", true, new[] { StagePackage.Extension },
                        file => WriteArtPackage(file, pictures).Forget(), SuggestedName() + " 그림"));
            }
            var used = _game.Artwork.InLevel(_game.Chart);
            Group("이 맵에서 쓰는 그림", a => used.Contains(a.Id));
            Group("배경과 바닥", a => a.Group == "배경" || a.Group == "바닥");
            Group("보스와 탄막", a => a.Group == "전투" || a.Group == "탄막");
            Group("동작과 방어 물결", a => a.Group == "동작" || a.Group == "방어 물결");
            Group("모든 그림", a => true);
        }

        private async UniTask WriteArtPackage(string path, StageImage[] sources)
        {
            if (ReadOnly) return;
            _busy = true;
            try
            {
                if (string.Equals(path, Data.loadedPath, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("현재 작업과 다른 이름으로 저장하세요.");
                var copy = Data.Copy();
                copy.levelUuid = Guid.NewGuid().ToString();
                for (var i = 0; i < sources.Length; i++)
                {
                    var src = sources[i];
                    var original = copy.layers.Find(l => l.IsOriginal && _game.Artwork.Source(l.source) == src);
                    if (original == null)
                    {
                        original = Original(src);
                        copy.layers.Add(original);
                    }
                    if (original.Picture == null) original.ReplacePicture(StageArtwork.Export(src.Texture), src.Title + ".png");
                    if (i % 4 == 0)
                    {
                        _status.text = $"그림 {sources.Length}장 중 {i + 1}장 저장 중";
                        await UniTask.NextFrame();
                        if (!this) return;
                    }
                }
                await LevelFiles.Save(copy, path);
                if (this) Toast($"{sources.Length}장의 그림을 {Path.GetFileName(path)}에 담았습니다.");
            }
            catch (Exception e) { Warn(e.Message); }
            finally
            {
                _busy = false;
                if (this) Status();
            }
        }
    }
}
