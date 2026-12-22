using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 가져오기 도구가 만든 FMOD 객체의 GUID를 이름별로 기억한다. 같은 이름을 다시 가져오면 같은 GUID를 써서
    /// 이벤트를 덮어쓰고, 게임과 Unity가 가진 이벤트 연결이 끊기지 않게 한다. FMOD 프로젝트 폴더의 json 파일에 저장한다.
    /// </summary>
    public class FmodGuidTable
    {
        private const string FILE_NAME = "SoundImportGuids.json";

        private readonly Dictionary<string, string> _guids = new Dictionary<string, string>();

        public static string FilePath => Path.Combine(FmodEventWriter.ProjectDir, FILE_NAME);

        [Serializable]
        private class Entry
        {
            [SerializeField] private string _key;
            [SerializeField] private string _guid;

            public string Key => _key;
            public string Guid => _guid;

            /// <summary>
            /// 이름 key와 GUID 한 쌍을 만든다. key와 guid를 받아 저장할 칸에 넣는다.
            /// </summary>
            public Entry(string key, string guid)
            {
                _key = key;
                _guid = guid;
            }
        }

        [Serializable]
        private class EntryList
        {
            [SerializeField] private List<Entry> _entries = new List<Entry>();

            public List<Entry> Entries => _entries;
        }

        /// <summary>
        /// 저장된 표를 파일에서 읽는다. 파일이 없으면 빈 표를 돌려준다.
        /// </summary>
        public static FmodGuidTable Load()
        {
            var table = new FmodGuidTable();
            if (!File.Exists(FilePath)) return table;

            EntryList list = JsonUtility.FromJson<EntryList>(File.ReadAllText(FilePath, Encoding.UTF8));
            if (list == null) return table;
            foreach (Entry entry in list.Entries) table._guids[entry.Key] = entry.Guid;
            return table;
        }

        /// <summary>
        /// key의 GUID를 돌려준다. 없으면 새 GUID를 만들어 표에 넣고 돌려준다.
        /// </summary>
        public string Get(string key)
        {
            if (!_guids.TryGetValue(key, out string guid))
            {
                guid = "{" + System.Guid.NewGuid().ToString() + "}";
                _guids[key] = guid;
            }
            return guid;
        }

        /// <summary>
        /// key의 GUID를 돌려준다. 없으면 null을 돌려주며 표를 바꾸지 않는다.
        /// </summary>
        public string Find(string key)
        {
            return _guids.TryGetValue(key, out string guid) ? guid : null;
        }

        /// <summary>
        /// 표를 key 순서로 정렬해 json 파일에 쓴다. 줄바꿈은 LF, 인코딩은 BOM 없는 UTF-8이다.
        /// </summary>
        public void Save()
        {
            var list = new EntryList();
            var keys = new List<string>(_guids.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string key in keys) list.Entries.Add(new Entry(key, _guids[key]));

            string json = JsonUtility.ToJson(list, true).Replace("\r\n", "\n") + "\n";
            File.WriteAllText(FilePath, json, new UTF8Encoding(false));
        }
    }
}
