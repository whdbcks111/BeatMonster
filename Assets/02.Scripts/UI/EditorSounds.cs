using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Manager;
using _02.Scripts.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private bool _listening;
        private string _soundQuery = "";
        private string _soundCategory = "전체";

        private void ListenToCue(LevelEvent cue)
        {
            if (_game.isPlaying) { Warn("재생을 멈추면 이 소리만 들을 수 있습니다."); return; }
            if (!_game.Mix.Enabled(cue.Track)) { Warn("트랙의 음소거나 단독 재생을 해제하세요."); return; }
            if (cue.value <= 0 || _game.HitVolume <= 0 || GameSettings.settings.Sound == 0)
            {
                Warn("효과음이나 타격음의 음량을 올려 주세요.");
                return;
            }
            if (SoundManager.instance) SoundManager.instance.StopUi();
            _game.AuditionCue(cue);
            _listening = _modalShown;
        }

        private void StopListening()
        {
            if (!_listening) return;
            _listening = false;
            if (!_game.isPlaying && SoundManager.instance) SoundManager.instance.StopAllSfx();
        }

        private void AddSound() => SoundPicker(null);

        private void SoundPicker(LevelEvent[] replace)
        {
            if (ReadOnly) return;
            if (_doc.IsLocked(CueTrack.Sound)) { Warn("효과음 트랙의 잠금을 풀어 주세요."); return; }
            var swapping = replace != null;
            var first = swapping ? replace[0] : null;
            var beat = first?.TriggerBeat ?? InsertAt;
            ShowWindow(swapping ? "효과음 바꾸기" : $"{beat:0.###}박에 효과음 추가");
            var all = StageSounds.All;
            var used = new HashSet<string>(Data.events.Where(x => x.kind == CueKind.Sound).Select(x => x.preset));
            var groups = new List<string> { "전체", "이 맵에서 사용" };
            groups.AddRange(all.Select(x => x.group).Distinct());
            var filters = Row(_modalBody);
            var group = new DropdownField(groups, Math.Max(0, groups.IndexOf(_soundCategory))) { name = "SoundGroup" };
            group.AddToClassList("field");
            filters.Add(group);
            var search = new TextField { name = "SoundSearch", maxLength = 80 };
            search.AddToClassList("flex");
            search.AddToClassList("field");
            search.textEdition.placeholder = "이름이나 동작으로 검색";
            search.SetValueWithoutNotify(_soundQuery);
            filters.Add(search);
            var status = Help(_modalBody, "");
            status.name = "SoundCount";
            var list = new ListView
            {
                name = "SoundChoices", selectionType = SelectionType.None, fixedItemHeight = 40,
                showAlternatingRowBackgrounds = AlternatingRowBackground.None
            };
            _modalBody.Add(list);
            var empty = Help(_modalBody, "검색 결과가 없습니다. 분류나 검색어를 바꿔 보세요.");
            empty.name = "SoundEmpty";
            var reset = ActionButton(filters, "초기화", () =>
            {
                group.SetValueWithoutNotify(groups[0]);
                search.SetValueWithoutNotify("");
                Refresh();
                search.Focus();
            });
            reset.RemoveFromClassList("flex");
            reset.name = "ResetSounds";

            list.makeItem = () =>
            {
                var row = new VisualElement();
                row.AddToClassList("row");
                row.AddToClassList("sound-row");
                var play = ActionButton(row, "듣기", () =>
                {
                    if (row.userData is not StageSounds.Entry x) return;
                    var example = first?.Copy() ?? new LevelEvent { kind = CueKind.Sound, value = .5f, secondary = 1 };
                    example.preset = x.Preset;
                    ListenToCue(example);
                }, "audition");
                play.RemoveFromClassList("flex");
                play.name = "Hear";
                Help(row, "", "sound-title").AddToClassList("flex");
                Help(row, "", "sound-group");
                Help(row, "", "sound-length");
                var choose = ActionButton(row, swapping ? "바꾸기" : "추가", () =>
                {
                    if (row.userData is not StageSounds.Entry x) return;
                    HideWindow();
                    if (swapping)
                    {
                        EditEvents(e => { if (e.kind == CueKind.Sound) e.preset = x.Preset; });
                        return;
                    }
                    PlaceSound(x.Preset, beat);
                });
                choose.name = "Choose";
                choose.RemoveFromClassList("flex");
                return row;
            };
            list.bindItem = (row, index) =>
            {
                var x = (StageSounds.Entry)list.itemsSource[index];
                row.userData = x;
                row.name = "Sound_" + x.Preset;
                row.Q<Label>(className: "sound-title").text = x.title;
                row.Q<Label>(className: "sound-group").text = x.group;
                row.Q<Label>(className: "sound-length").text = $"{_game.PreviewLength(x):0.00}초";
                row.EnableInClassList("current", x.Preset == first?.preset);
            };

            void Refresh()
            {
                _soundCategory = group.value;
                _soundQuery = search.value ?? "";
                var words = _soundQuery.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(StageSounds.Normalize).ToArray();
                var choices = all.Where(x => (group.index == 0 || (group.index == 1 ? used.Contains(x.Preset) : x.group == group.value))
                    && words.All(w => x.SearchText.Contains(w))).ToList();
                list.itemsSource = choices;
                list.Q<ScrollView>().scrollOffset = Vector2.zero;
                list.style.display = choices.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
                empty.style.display = choices.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                status.text = swapping ? $"선택한 {replace.Length}개의 위치, 음량과 음높이를 유지합니다." :
                    $"효과음 {choices.Count}개";
            }

            search.RegisterValueChangedCallback(_ => Refresh());
            group.RegisterValueChangedCallback(_ => Refresh());
            Refresh();
            search.Focus();
            search.SelectAll();
        }

        private void PlaceSound(string preset, float beat)
        {
            if (ReadOnly || _doc.IsLocked(CueTrack.Sound)) return;
            var sound = new LevelEvent
            {
                TriggerBeat = beat, kind = CueKind.Sound, preset = preset, value = .5f, secondary = 1
            };
            // 선택된 노트가 있어도 다른 박에 놓은 소리가 뜻하지 않게 따라오지 않는다.
            Edit("효과음 추가", (level, selection) =>
            {
                level.events.Add(sound);
                selection.Clear();
                selection.Add(sound.id);
            }, beat);
            _doc.ExpandTracks = true;
            SelectTab(Tab.Properties);
            Jump(beat, false);
            _ui.Sound(UiSound.Add);
        }

        private void SoundFields(LevelEvent[] cues)
        {
            var first = cues[0];
            var same = cues.All(x => x.preset == first.preset);
            var row = Row(_fields);
            var pick = ActionButton(row, same ? StageSounds.Title(first.preset) + " 바꾸기" : "효과음 바꾸기",
                () => SoundPicker(cues));
            pick.name = "ReplaceSound";
            if (same)
            {
                var play = ActionButton(row, "미리 듣기", () => ListenToCue(first), "audition");
                play.RemoveFromClassList("flex");
                play.name = "HearSound";
            }
        }
    }
}
