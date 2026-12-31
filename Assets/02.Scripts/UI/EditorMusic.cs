using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Manager;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Song = _02.Scripts.Manager.StageMusic.Song;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private AudioSource _songPlayer;
        private int _songRequest;
        private bool _loadingSong;
        private string _listeningTo;
        private string _songQuery = "";
        private int _songFilter, _songSort;
        private ListView _songs;
        private Label _songStatus;

        private void SongPicker()
        {
            if (ReadOnly) return;
            var library = StageMusic.Browse().ToList();
            ShowWindow("내장곡 선택");
            _modal.AddToClassList("song-picker");
            var filters = Row(_modalBody);
            var groups = new List<string>
            {
                "전체", "추가곡 (CC0)", "기본 스테이지", "MIDI 포함", "150 BPM 이상", "1분 30초 이상"
            };
            groups.AddRange(library.Where(s => s.stage == null).Select(s => s.style).Distinct());
            var group = new DropdownField(groups, _songFilter) { name = "SongGroup" };
            var order = new DropdownField(new List<string>
            {
                "추천순", "빠른 순", "느린 순", "긴 순", "제목순"
            }, _songSort) { name = "SongOrder" };
            var search = new TextField { name = "SongSearch", maxLength = 80 };
            search.textEdition.placeholder = "제목, 작곡가, 분위기, BPM 검색";
            search.SetValueWithoutNotify(_songQuery);
            search.AddToClassList("flex");
            foreach (var field in new VisualElement[] { group, search, order })
            {
                field.AddToClassList("field");
                filters.Add(field);
            }

            _songStatus = Help(_modalBody, "");
            _songStatus.name = "SongStatus";
            var list = _songs = new ListView
            {
                name = "SongChoices", selectionType = SelectionType.None, fixedItemHeight = 54,
                showAlternatingRowBackgrounds = AlternatingRowBackground.None
            };
            _modalBody.Add(list);
            var empty = Help(_modalBody, "일치하는 곡이 없습니다. 검색어나 분류를 바꿔 보세요.");
            empty.name = "SongEmpty";
            list.makeItem = () =>
            {
                var row = new VisualElement();
                row.AddToClassList("row");
                row.AddToClassList("sound-row");
                row.AddToClassList("song-row");
                var play = ActionButton(row, "", () =>
                {
                    if (row.userData is not Song song) return;
                    var stop = song.address == _listeningTo;
                    StopSong();
                    if (!stop) HearSong(song, _songRequest).Forget();
                }, "audition");
                play.name = "HearSong";
                play.AddToClassList("glyph");
                play.RemoveFromClassList("flex");
                var info = new VisualElement();
                info.AddToClassList("flex");
                info.AddToClassList("song-info");
                row.Add(info);
                Help(info, "", "song-title");
                var byline = Row(info);
                byline.AddToClassList("song-byline");
                Help(byline, "", "song-detail");
                Help(byline, "MIDI", "song-score");
                Help(row, "", "song-style");
                Help(row, "", "song-tempo");
                Help(row, "", "sound-length");
                var choose = ActionButton(row, "사용", () =>
                {
                    if (row.userData is not Song song) return;
                    HideWindow();
                    SetMusic(song.address, song).Forget();
                });
                choose.name = "UseSong";
                choose.RemoveFromClassList("flex");
                return row;
            };

            list.bindItem = (row, index) =>
            {
                var song = (Song)list.itemsSource[index];
                row.userData = song;
                row.name = "Song_" + song.address.Substring(1);
                var current = song.address == Data.musicPath;
                row.EnableInClassList("current", current);
                row.Q<Button>("UseSong").text = current ? "다시 적용" : "사용";
                var title = row.Q<Label>(className: "song-title");
                title.tooltip = title.text = song.title;
                var detail = row.Q<Label>(className: "song-detail");
                detail.tooltip = detail.text = song.artist;
                row.Q<Label>(className: "song-score").style.display = song.score ? DisplayStyle.Flex : DisplayStyle.None;
                var style = row.Q<Label>(className: "song-style");
                style.text = song.stage == null ? song.style : "기본 맵";
                style.tooltip = song.stage ?? song.tags;
                var tempo = row.Q<Label>(className: "song-tempo");
                tempo.text = $"{song.bpm:0.###} BPM";
                tempo.tooltip = $"{song.bpm:0.###} BPM    한 마디에 {song.meter}박";
                var seconds = Mathf.RoundToInt(song.seconds);
                row.Q<Label>(className: "sound-length").text = $"{seconds / 60}:{seconds % 60:00}";
                SongIcon(row.Q<Button>("HearSong"), song);
            };

            void Refresh()
            {
                StopSong();
                _songQuery = search.value ?? "";
                _songFilter = group.index;
                _songSort = order.index;
                var words = _songQuery.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(StageSounds.Normalize).ToArray();
                var choices = library.Where(song => SongMatches(song, _songFilter, group.value, words));
                choices = _songSort switch
                {
                    1 => choices.OrderByDescending(s => s.bpm),
                    2 => choices.OrderBy(s => s.bpm),
                    3 => choices.OrderByDescending(s => s.seconds),
                    4 => choices.OrderBy(s => s.title, StringComparer.OrdinalIgnoreCase),
                    _ => choices
                };
                var visible = choices.ToList();
                list.itemsSource = visible;
                list.Q<ScrollView>().scrollOffset = Vector2.zero;
                list.style.display = visible.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
                empty.style.display = visible.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                SongCount();
            }

            search.RegisterValueChangedCallback(_ => Refresh());
            group.RegisterValueChangedCallback(_ => Refresh());
            order.RegisterValueChangedCallback(_ => Refresh());
            Refresh();
            search.Focus();
            search.SelectAll();
        }

        private static bool SongMatches(Song song, int filter, string category, string[] words)
        {
            var match = filter switch
            {
                1 => song.IsBonus,
                2 => song.stage != null,
                3 => song.score,
                4 => song.bpm >= 150,
                5 => song.seconds >= 90,
                0 => true,
                _ => song.style == category
            };
            if (!match || words.Length == 0) return match;
            var source = song.IsBonus ? "추가곡" : song.stage == null ? "이전 곡" : "기본 맵";
            var terms = StageSounds.Normalize($"{song.title} {song.artist} {song.style} {song.tags} {song.stage} {song.bpm:0.###} BPM" +
                $" {source} CC0" + (song.score ? " MIDI 악보" : ""));
            return words.All(terms.Contains);
        }

        private void SongIcon(Button button, Song song)
        {
            var playing = _listeningTo == song.address;
            button.iconImage = playing ? Btn("StopButton").iconImage : _playIcon;
            button.tooltip = playing ? "미리 듣기 정지" : "미리 듣기";
        }

        private void SongCount()
        {
            if (_songs?.itemsSource == null) return;
            Label("ModalTitle").text = $"내장곡 선택 ({_songs.itemsSource.Count}곡)";
            _songStatus.text = "곡을 바꿔도 노트와 연출은 원래 박에 남습니다.";
        }

        private void RefreshSongIcons()
        {
            _songs?.Query<Button>("HearSong").ForEach(button =>
            {
                if (button.parent.userData is Song song) SongIcon(button, song);
            });
        }

        private async UniTask HearSong(Song song, int request)
        {
            _listeningTo = song.address;
            _songStatus.text = song.title + " 불러오는 중";
            RefreshSongIcons();
            AudioClip clip = null;
            try
            {
                // 긴 곡을 연달아 눌러도 디코딩 중인 한 곡과 마지막 선택만 처리한다.
                while (_loadingSong && request == _songRequest) await UniTask.NextFrame();
                if (!this || !isActiveAndEnabled || request != _songRequest) return;
                _loadingSong = true;
                try
                {
                    clip = await LevelFiles.LoadAudio(new _02.Scripts.Manager.Level { musicPath = song.address });
                }
                finally
                {
                    _loadingSong = false;
                }
                if (!this || !isActiveAndEnabled || request != _songRequest) return;
                if (!_songPlayer)
                {
                    _songPlayer = gameObject.AddComponent<AudioSource>();
                    _songPlayer.playOnAwake = false;
                    _songPlayer.outputAudioMixerGroup = _game.GetComponent<AudioSource>().outputAudioMixerGroup;
                }

                _songPlayer.clip = clip;
                clip = null;
                var start = Mathf.Clamp(song.preview, 0, _songPlayer.clip.length - 1);
                var end = Mathf.Min(start + 18, _songPlayer.clip.length);
                var gain = Mathf.Clamp01(_game.MusicVolume * LevelFiles.TrackGain(song.address));
                _songPlayer.time = start;
                _songPlayer.volume = 0;
                _songPlayer.Play();
                _songStatus.text = song.title + " 미리 듣는 중";
                while (request == _songRequest && _songPlayer && _songPlayer.isPlaying)
                {
                    var now = _songPlayer.time;
                    if (now >= end) break;
                    _songPlayer.volume = gain * Mathf.Clamp01(Mathf.Min((now - start) / .06f, (end - now) / .32f));
                    await UniTask.NextFrame();
                }
            }
            catch (Exception ex)
            {
                if (request == _songRequest && this) Warn(ex.Message);
            }
            finally
            {
                // 다른 곡을 누르거나 창을 닫은 뒤 늦게 도착한 파일은 재생하지 않고 돌려준다.
                LevelFiles.Release(clip, true);
                if (request == _songRequest && this) StopSong();
            }
        }

        private void StopSong()
        {
            if (_listeningTo == null) return;
            _songRequest++;
            _listeningTo = null;
            if (_songPlayer)
            {
                _songPlayer.Stop();
                var clip = _songPlayer.clip;
                _songPlayer.clip = null;
                LevelFiles.Release(clip, true);
            }
            RefreshSongIcons();
            SongCount();
        }

        private void CloseSongPicker()
        {
            if (_songs == null) return;
            StopSong();
            _songs = null;
            _songStatus = null;
            _modal.RemoveFromClassList("song-picker");
        }
    }
}
