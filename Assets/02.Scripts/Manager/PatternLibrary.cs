using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace _02.Scripts.Manager
{
    // 기존 Patterns.json의 배열 형식을 유지한다. 파일에 문제가 있어도 채보 편집은 계속할 수 있다.
    public sealed class PatternLibrary
    {
        public static string Location => Path.Combine(Application.persistentDataPath, "Patterns.json");
        public IReadOnlyList<PatternBundle> Items => _items;
        private readonly string _path;
        private readonly List<PatternBundle> _items;
        private string _snapshot;

        public PatternLibrary(string path)
        {
            _path = path;
            _snapshot = Read();
            _items = _snapshot == null ? new List<PatternBundle>() :
                JsonConvert.DeserializeObject<List<PatternBundle>>(_snapshot) ??
                throw new InvalidDataException("보관함의 내용을 확인하세요.");
            foreach (var item in _items)
            {
                if (item?.notes == null || item.cues == null || item.Count == 0)
                    throw new InvalidDataException("비어 있거나 손상된 패턴이 있습니다.");
                var data = Level.Empty();
                data.pattern = item.notes;
                data.events = item.cues;
                data.layers = item.layers;
                data.CheckData();
            }
        }

        private string Read() => File.Exists(_path) ? File.ReadAllText(_path) : null;

        private void Save(List<PatternBundle> items)
        {
            if (Read() != _snapshot)
                throw new IOException("다른 곳에서 보관함을 고쳤습니다. 다시 열어 주세요.");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path)));
            var temp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var json = JsonConvert.SerializeObject(items, Formatting.Indented);
            try
            {
                File.WriteAllText(temp, json);
                if (_snapshot == null) File.Move(temp, _path);
                else File.Replace(temp, _path, null);
                _snapshot = json;
                _items.Clear();
                _items.AddRange(items);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private string UniqueName(string requested, PatternBundle current = null)
        {
            var stem = string.IsNullOrWhiteSpace(requested) ? "새 패턴" : requested.Trim();
            var name = stem;
            var suffix = 2;
            while (_items.Any(b => b != current && b.name == name)) name = $"{stem} {suffix++}";
            return name;
        }

        public void Add(PatternBundle bundle)
        {
            if (bundle == null || bundle.Count == 0 || _items.Contains(bundle))
                throw new InvalidOperationException("새 패턴을 선택하세요.");
            bundle.name = UniqueName(bundle.name);
            Save(new List<PatternBundle>(_items) { bundle });
        }

        public void Rename(PatternBundle bundle, string name)
        {
            if (!_items.Contains(bundle)) throw new InvalidOperationException("패턴을 다시 선택하세요.");
            var previous = bundle.name;
            bundle.name = UniqueName(name, bundle);
            try { Save(new List<PatternBundle>(_items)); }
            catch
            {
                bundle.name = previous;
                throw;
            }
        }

        public void Remove(PatternBundle bundle)
        {
            if (!_items.Contains(bundle)) throw new InvalidOperationException("패턴을 다시 선택하세요.");
            Save(_items.Where(b => b != bundle).ToList());
        }
    }
}
