using System;
using System.Collections.Generic;
using System.IO;
using _02.Scripts.Manager;
using _02.Scripts.ScriptableObjects;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using SFB;
using UnityEngine;
using UnityEngine.UIElements;
using Stage = _02.Scripts.Manager.Level;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private void CloseFileMenu(PointerDownEvent evt)
        {
            if (evt.target != _modal || !_modal.ClassListContains("file-menu")) return;
            evt.StopPropagation();
            HideWindow();
        }

        private void FileCommands()
        {
            ShowWindow("파일");
            _modal.AddToClassList("file-menu");
            Button Item(string name, string label, Action command, Tool? icon, string shortcut = "")
            {
                var item = ActionButton(_modalBody, label, () =>
                {
                    HideWindow();
                    command();
                }, "file-command");
                item.name = name;
                if (icon.HasValue) WithTool(item, icon.Value);
                else WithOriginal(item, Btn(name == "LoadLevel" ? "OpenButton" : "SaveCopyButton").iconImage);
                if (shortcut != "")
                {
                    var keys = new Label(shortcut) { pickingMode = PickingMode.Ignore };
                    keys.AddToClassList("file-shortcut");
                    item.Add(keys);
                }
                return item;
            }

            Item("NewButton", "새 맵", () => ConfirmReplace(() => OpenData(Stage.Empty()).Forget()), Tool.NewFile).Focus();
            Item("LoadLevel", "맵 열기", Open, null, "Ctrl + O");
            Item("LoadContent", "경로로 열기", () => PathDialog(false), Tool.Link, "Ctrl + Shift + O").SetEnabled(!ReadOnly);
            Item("SaveAsButton", "다른 이름으로 저장", () => Save(true), null, "Ctrl + Shift + S").SetEnabled(!ReadOnly);
            Help(_modalBody, "사본 내보내기", "section");
            Item("SaveStage", "그림과 음악 묶기", () => SaveStage(true), Tool.Layers, ".bmstage").SetEnabled(!ReadOnly);
            Item("SaveStageJson", "채보 파일로 저장", () => SaveStage(false), Tool.Chart, ".json").SetEnabled(!ReadOnly);
            Item("ExportSources", "내장 그림까지 꺼내기", ExportWithArtwork, Tool.Export).SetEnabled(!ReadOnly);
        }

        private void Examples()
        {
            ShowWindow("내장 스테이지 열기");
            Help(_modalBody, "다른 이름으로 저장하면 원본과 별개의 플레이 기록을 만듭니다.");
            foreach (var world in StageCatalog.Read())
            foreach (var stage in world.stages)
            {
                var chart = stage.levelData;
                var title = chart.levelName;
                var text = $"{world.DisplayName}    {title}   ({chart.defaultBpm:0.##} BPM, {chart.beatsPerMeasure}/4박자)";
                ActionButton(_modalBody, text, () =>
                {
                    HideWindow();
                    ConfirmReplace(() => OpenData(chart.Copy()).Forget());
                });
            }
            Help(_modalBody, "제작 예제", "section");
            void Sample(string name, string title, Action open)
            {
                ActionButton(_modalBody, title, () =>
                {
                    HideWindow();
                    ConfirmReplace(open);
                }).name = name;
            }
            Sample("NoteExample", "꽃잎 토끼와 숨바꼭질    노트, 파티클과 보스 동작", () => OpenHare().Forget());
            Sample("ForestExample", "달을 감는 숲    배경과 화면 효과", () => OpenForest().Forget());
        }

        private async UniTask OpenHare()
        {
            await ReadPath(LevelFiles.ArtExample);
            if (!this || Data.loadedPath != LevelFiles.ArtExample) return;
            var guard = Data.pattern.Find(n => n.IsGuard && n.Required && Data.ArtFor(n) != null);
            if (guard == null) return;
            _doc.ChangeSelection(guard.id, false, false);
            SelectTab(Tab.Properties);
            Jump(guard.HitBeat - .65f);
        }

        private void Open() => Browse("레벨 파일 선택", new ExtensionFilter("레벨", "json", StagePackage.Extension, "zip"),
            path => ConfirmReplace(() => ReadPath(path).Forget()));

        private void Browse(string title, ExtensionFilter filter, Action<string> chosen)
        {
            if (ReadOnly) return;
            ShowFiles(title, false, filter.Extensions, chosen, filterTitle: filter.Name);
        }

        private void PathDialog(bool save)
        {
            if (ReadOnly || (save && !CheckBeforeUse())) return;
            if (save) ShowSaveDialog();
            else ShowFiles("레벨 묶음, 채보, 음악 또는 악보 열기", false, null, ReadLocal);
        }

        private void ReadLocal(string path)
        {
            var extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension == ".json" || StagePackage.IsPackage(path)) ConfirmReplace(() => ReadPath(path).Forget());
            else if (extension is ".mid" or ".midi")
            {
                OpenScore(path);
                SelectTab(Tab.Analysis);
            }
            else SetMusic(path).Forget();
        }

        private void ShowSaveDialog(bool package = false)
        {
            var ext = package ? StagePackage.Extension : "json";
            var title = package ? "그림과 음악을 레벨에 묶어 저장" : "레벨 사본 저장";
            ShowFiles(title, true, new[] { ext }, path => WriteFile(path, true).Forget());
        }

        private string SuggestedName()
        {
            var name = string.Concat((Data.levelName ?? "").Split(Path.GetInvalidFileNameChars()));
            return string.IsNullOrWhiteSpace(name) ? "BeatMonster" : name.Trim();
        }

        private string StartFolder()
        {
            var path = _doc?.Data.loadedPath;
            if (!string.IsNullOrEmpty(path) && !path.StartsWith("$") && !LevelFiles.IsExample(path) && Directory.Exists(Path.GetDirectoryName(path)))
                return Path.GetDirectoryName(path);
            var workspace = Path.Combine(Application.persistentDataPath, "Levels");
            try { return Directory.CreateDirectory(workspace).FullName; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Warn("작업 폴더를 만들 수 없습니다. 다른 폴더를 골라 주세요.");
            }
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return Directory.Exists(documents) ? documents : null;
        }

        private async UniTask ReadPath(string path)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                var level = await LevelFiles.Read(path);
                if (!this) return;
                _busy = false;
                await OpenData(level);
            }
            catch (Exception ex) { Warn(ex.Message); }
            finally { _busy = false; }
        }

        private async UniTask OpenData(Stage stage)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await _game.LoadLevel(stage);
                if (this) Toast($"{stage.levelName} 열기 완료");
            }
            catch (Exception ex) { Warn(ex.Message); }
            finally
            {
                _busy = false;
                if (this) Changed();
            }
        }

        private void OpenMusic()
        {
            if (!ReadOnly) Browse("음악 파일 선택", new ExtensionFilter("음악 파일", AudioTypeFinder.AvailableExtensions),
                path => SetMusic(path).Forget());
        }

        private async UniTask SetMusic(string path, StageMusic.Song? embedded = null)
        {
            if (_busy || ReadOnly) return;
            var level = Data.Copy();
            if (embedded is { } song) song.ApplyTo(level);
            else
            {
                level.packedSong = null;
                level.musicPath = path;
                level.musicName = Path.GetFileNameWithoutExtension(path);
                level.authorName = "";
            }
            await SwitchMusic(level, 0);
        }

        private async UniTask SwitchMusic(Stage level, int history)
        {
            if (_busy) return;
            var position = Cursor;
            _busy = true;
            try
            {
                if (!await _game.PreparePreviewMusic(level) || !this) return;
                CancelAnalysis();
                if (history != 0) _doc.Navigate(history, position);
                else _doc.Commit("음악 교체", position, level, new HashSet<string>(_doc.Selection), 0);
                _game.Preview(Data, _doc.Cursor);
                ApplyRange();
                _analysis = null;
                _analysisMessage = null;
                ScoreForSong();
                _game.ClickBpm = 0;
                _candidateTempo = Data.defaultBpm;
                _candidateOrigin = Data.startOffset;
                if (_game.MusicClip) BeginAnalysis();
                Toast(history == 0 ? "음악을 바꿨습니다. Ctrl + Z로 되돌릴 수 있습니다." : "이전 편집 상태를 복원했습니다.");
            }
            catch (Exception ex) { Warn(ex.Message); }
            finally
            {
                _busy = false;
                if (this) Changed();
            }
        }

        private void Save(bool saveAs)
        {
            if (!CheckBeforeUse()) return;
            _game.Pause();
            // 압축을 푼 프로젝트에서 Ctrl+S를 눌러도 그림 파일과의 연결을 잃지 않도록 사본을 제안한다.
            var loose = string.Equals(Path.GetFileName(Data.loadedPath), "level.json", StringComparison.OrdinalIgnoreCase) &&
                Data.layers.Exists(l => !string.IsNullOrEmpty(l.linkedPng));
            if (!saveAs && !loose && !LevelFiles.IsExample(Data.loadedPath) && !string.IsNullOrWhiteSpace(Data.loadedPath) && !Data.loadedPath.StartsWith("$") &&
                !string.Equals(Path.GetExtension(Data.loadedPath), ".zip", StringComparison.OrdinalIgnoreCase))
            {
                WriteFile(Data.loadedPath, false).Forget();
                return;
            }
            ShowSaveDialog(StagePackage.IsPackage(Data.loadedPath) || Data.layers.Count > 0);
        }

        private async UniTask WriteFile(string path, bool copy)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                var full = Path.GetFullPath(path);
                var level = Data.Copy();
                if (copy && !string.Equals(full, level.loadedPath, StringComparison.OrdinalIgnoreCase))
                    level.levelUuid = Guid.NewGuid().ToString();
                await LevelFiles.Save(level, full);
                if (!this) return;
                _doc.MarkSaved(level);
                Toast(Path.GetFileName(full) + " 파일을 저장했습니다.");
            }
            catch (Exception ex) { Warn("저장 실패   " + ex.Message); }
            finally
            {
                _busy = false;
                if (this) Changed();
            }
        }
    }
}
