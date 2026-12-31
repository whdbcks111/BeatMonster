using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using _02.Scripts.Manager;
using _02.Scripts.Utils;
using Cysharp.Threading.Tasks;
using SFB;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private string _folder;

        private readonly struct LocalFile
        {
            public readonly string Path;
            public readonly bool Folder;
            public LocalFile(string path, bool isFolder)
            {
                Path = path;
                Folder = isFolder;
            }
        }

        private static readonly string[] OpenExtensions = new[] { "json", StagePackage.Extension, "zip", "mid", "midi" }
            .Concat(AudioTypeFinder.AvailableExtensions).ToArray();

        private static bool AcceptFile(string path, string[] extensions) =>
            extensions.Contains(Path.GetExtension(path).TrimStart('.'), StringComparer.OrdinalIgnoreCase);

        // 한 폴더만 읽는다. 긴 목록은 현재 화면에 필요한 행만 UI Toolkit에서 만든다.
        private static List<LocalFile> ReadFolder(string path, string[] extensions, CancellationToken token)
        {
            var files = new List<LocalFile>();
            if (path == null)
            {
                foreach (var drive in Directory.GetLogicalDrives()) files.Add(new LocalFile(drive, true));
                return files;
            }
            foreach (var item in new DirectoryInfo(path).EnumerateFileSystemInfos())
            {
                token.ThrowIfCancellationRequested();
                if ((item.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                var folder = (item.Attributes & FileAttributes.Directory) != 0;
                if (folder || AcceptFile(item.FullName, extensions)) files.Add(new LocalFile(item.FullName, folder));
            }
            files.Sort((a, b) => a.Folder == b.Folder ? StringComparer.OrdinalIgnoreCase.Compare(a.Path, b.Path)
                : a.Folder ? -1 : 1);
            return files;
        }

        private void ShowFiles(string title, bool save, string[] extensions, Action<string> accept,
            string defaultName = null, string filterTitle = null)
        {
            ShowWindow(title);
            extensions ??= OpenExtensions;
            var suffix = save ? "." + extensions[0] : "";
            var initial = defaultName ?? SuggestedName();
            if (save && !initial.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) initial += suffix;
            var shortcuts = Row(_modalBody);
            var directory = Help(_modalBody, "");
            var list = new ListView { name = "LocalFiles", fixedItemHeight = 35, selectionType = SelectionType.None };
            list.style.display = DisplayStyle.None;
            _modalBody.Add(list);
            var blank = Help(_modalBody, "폴더를 열고 있습니다.", "file-empty");
            blank.name = "EmptyFiles";
            var detail = Help(_modalBody, "");
            var field = new TextField { name = "LocalPath" };
            field.AddToClassList("field");
            field.textEdition.placeholder = "파일 이름 또는 전체 경로";
            _modalBody.Add(field);
            var actions = Row(_modalBody);
            if (save) field.SetValueWithoutNotify(initial);
            var current = Directory.Exists(_folder) ? _folder : StartFolder();
            CancellationTokenSource reading = null;
            void StopReading()
            {
                reading?.Cancel();
                reading?.Dispose();
                reading = null;
            }
            list.RegisterCallback<DetachFromPanelEvent>(_ => StopReading());
            async UniTask Show(string path)
            {
                StopReading();
                reading = new CancellationTokenSource();
                var token = reading.Token;
                list.SetEnabled(false);
                detail.text = "목록을 읽고 있습니다.";
                try
                {
                    var items = await UniTask.RunOnThreadPool(() => ReadFolder(path, extensions, token),
                        cancellationToken: token);
                    if (!this || token.IsCancellationRequested || list.panel == null || !_modalShown) return;
                    current = path;
                    if (path != null) _folder = path;
                    directory.tooltip = path;
                    directory.text = string.IsNullOrEmpty(path) ? "드라이브" : path.Length <= 56 ? path :
                        "… " + Path.GetFileName(Path.GetDirectoryName(path)) + Path.DirectorySeparatorChar + Path.GetFileName(path);
                    blank.style.display = items.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    list.style.display = items.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    blank.text = save ? "같은 형식으로 저장한 파일이 없습니다." : "이 폴더에는 열 수 있는 파일이 없습니다.";
                    list.itemsSource = items;
                    list.Rebuild();
                    if (items.Count > 0) list.ScrollToItem(0);
                    var count = items.Count(f => !f.Folder);
                    detail.text = items.Count == 0 ? save ? "아래에 저장할 이름을 입력하세요." : "다른 폴더를 선택하거나 경로를 입력하세요." :
                        path == null ? "드라이브를 선택하세요." : $"폴더 {items.Count - count}개, 파일 {count}개";
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    if (this && !token.IsCancellationRequested)
                    {
                        blank.text = "다른 폴더를 선택하세요.";
                        detail.text = "폴더를 열 수 없습니다. " + ex.Message;
                    }
                }
                finally
                {
                    if (this && !token.IsCancellationRequested && list.panel != null) list.SetEnabled(true);
                }
            }
            void Navigate(string path)
            {
                field.SetValueWithoutNotify(save ? Path.GetFileName(field.value) : "");
                Show(path).Forget();
            }
            list.makeItem = () =>
            {
                var button = new Button { enableRichText = false };
                button.AddToClassList("file-item");
                button.clicked += () => Run(() =>
                {
                    if (button.userData is not LocalFile item) return;
                    if (item.Folder) Navigate(item.Path);
                    else
                    {
                        field.value = Path.GetFileName(item.Path);
                        detail.text = Path.GetFileName(item.Path);
                    }
                });
                button.RegisterCallback<ClickEvent>(evt =>
                {
                    if (evt.clickCount == 2 && !save && !_busy && _modalShown &&
                        button.userData is LocalFile file && !file.Folder && field.value == Path.GetFileName(file.Path))
                        Run(Submit);
                });
                return button;
            };
            list.bindItem = (element, index) =>
            {
                var button = (Button)element;
                var file = (LocalFile)list.itemsSource[index];
                button.userData = file;
                var name = Path.GetFileName(file.Path);
                button.text = file.Folder ? "폴더    " + (name.Length == 0 ? file.Path : name) :
                    Path.GetExtension(name).TrimStart('.').ToUpperInvariant() + "    " + name;
                button.EnableInClassList("directory", file.Folder);
                button.EnableInClassList("selected-file", !file.Folder && field.value == name);
                button.tooltip = file.Path;
            };
            field.RegisterValueChangedCallback(_ => list.RefreshItems());

            ActionButton(shortcuts, "상위", () => Navigate(current == null ? null : Directory.GetParent(current)?.FullName));
            ActionButton(shortcuts, "작업 폴더", () => Navigate(StartFolder()));
            void Place(string label, Environment.SpecialFolder folder)
            {
                var path = Environment.GetFolderPath(folder);
                if (!string.IsNullOrEmpty(path)) ActionButton(shortcuts, label, () => Navigate(path));
            }
            Place("문서", Environment.SpecialFolder.MyDocuments);
            Place("음악", Environment.SpecialFolder.MyMusic);
            Place("바탕 화면", Environment.SpecialFolder.DesktopDirectory);
            // 목록과 시스템 창은 같은 확장자 검사와 덮어쓰기 확인을 거친다.
            void OnChosen(string path)
            {
                // macOS와 Linux에서는 선택 결과가 창을 닫거나 다른 맵을 연 뒤에 올 수도 있다.
                if (!this || !isActiveAndEnabled || !_modalShown || field.panel == null ||
                    _busy || string.IsNullOrWhiteSpace(path)) return;
                field.value = path;
                Run(Submit);
            }
            void PickFile()
            {
                try
                {
                    var filter = new ExtensionFilter(filterTitle ?? title, extensions);
                    if (save)
                    {
                        var file = Path.GetFileName(field.value?.Trim().Trim('"'));
                        if (string.IsNullOrWhiteSpace(file)) file = initial;
                        if (file.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                            file = file.Substring(0, file.Length - suffix.Length);
                        StandaloneFileBrowser.SaveFilePanelAsync(title, current, file, new[] { filter }, OnChosen);
                    }
                    else
                    {
                        StandaloneFileBrowser.OpenFilePanelAsync(title, current, new[] { filter }, false,
                            paths => OnChosen(paths is { Length: > 0 } ? paths[0] : null));
                    }
                }
                catch (Exception)
                {
                    detail.text = "시스템 창을 열 수 없습니다. 위 목록에서 파일을 고르세요.";
                    field.Focus();
                }
            }
#if UNITY_STANDALONE || UNITY_EDITOR
            ActionButton(actions, "시스템 창", PickFile, icon: Tool.Folder).name = "SystemPicker";
#endif
            void Submit()
            {
                var value = field.value?.Trim().Trim('"');
                if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("폴더나 파일을 선택하세요.");
                if (!list.enabledSelf && !Path.IsPathRooted(value))
                    throw new InvalidOperationException("폴더를 열고 있습니다. 잠시 후 다시 시도하세요.");
                if (current == null && !Path.IsPathRooted(value)) throw new InvalidOperationException("드라이브부터 선택하세요.");
                var path = Path.GetFullPath(Path.IsPathRooted(value) ? value : Path.Combine(current, value));
                if (Directory.Exists(path))
                {
                    if (save) field.SetValueWithoutNotify(initial);
                    Navigate(path);
                    return;
                }
                if (save && string.IsNullOrEmpty(Path.GetExtension(path))) path += suffix;
                if (!AcceptFile(path, extensions))
                    throw new InvalidDataException(save ? $"저장할 파일의 확장자는 {suffix}입니다." : "선택한 종류에 맞는 파일을 여세요.");
                if (!Directory.Exists(Path.GetDirectoryName(path))) throw new DirectoryNotFoundException("폴더를 확인하세요.");
                if (!save && !File.Exists(path)) throw new FileNotFoundException("파일을 찾지 못했습니다.", path);
                ChoosePath(path, save, accept, () =>
                    ShowFiles(title, save, extensions, accept, Path.GetFileName(path), filterTitle));
            }
            field.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) return;
                evt.StopImmediatePropagation();
                if (!_busy && _modalShown)
                {
                    _ui.Sound(UiSound.Confirm);
                    Run(Submit);
                }
            }, TrickleDown.TrickleDown);
            ActionButton(actions, save ? "저장" : "열기", Submit, "main", save ? Tool.Export : Tool.Accept).name = "ConfirmPath";
            Show(current).Forget();
            field.Focus();
        }

        private void ChoosePath(string path, bool save, Action<string> accept, Action rename)
        {
            _folder = Path.GetDirectoryName(path);
            if (save && File.Exists(path))
            {
                ShowWindow("같은 이름의 파일이 있습니다");
                Help(_modalBody, path);
                _returnToSheet = rename;
                ActionButton(_modalBody, "이름 바꾸기", rename, "main").name = "RenamePath";
                ActionButton(_modalBody, "덮어쓰기", () => { HideWindow(); accept(path); }).name = "OverwritePath";
                return;
            }
            HideWindow();
            accept(path);
        }
    }
}
