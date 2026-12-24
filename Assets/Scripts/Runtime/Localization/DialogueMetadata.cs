using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Tables;
using UnityEngine.Scripting;

namespace EyeMaze
{
    [Serializable, Preserve]
    [Metadata(AllowedTypes = MetadataType.AllSharedTableEntries, AllowMultiple = false)]
    public sealed class DialogueMetadata : IMetadata
    {
        [Serializable]
        private sealed class Setting
        {
            [SerializeField] private string _key;
            [SerializeField] private string _value;

            public string Key => _key;
            public string Value => _value;

            /// <summary>설정 이름과 값을 받아 공통 설정 한 칸을 만든다.</summary>
            public Setting(string key, string value)
            {
                _key = key;
                _value = value;
            }
        }

        [Header("대사 순서")]
        [SerializeField] private string _document;
        [SerializeField] private int _order;
        [SerializeField] private bool _continuation;
        [SerializeField] private string _section;
        [SerializeField] private string _id;
        [SerializeField] private List<Setting> _settings = new List<Setting>();

        public string Document => _document;
        public int Order => _order;
        public bool Continuation => _continuation;
        public string Section => _section;
        public string Id => _id;
        public IEnumerable<string> Keys => _settings.Select(item => item.Key);

        /// <summary>설정 이름을 받아 해당 값이나 빈 문자열을 반환한다.</summary>
        public string Get(string key) => _settings.Find(item => item.Key == key)?.Value ?? "";

        /// <summary>표와 문서 이름으로 줄별 키와 공통 정보를 게임 순서로 반환한다.</summary>
        public static IEnumerable<(string Key, DialogueMetadata Data)> Rows(SharedTableData shared, string document)
        {
            return shared.Entries.Select(entry => (Key: entry.Key, Data: entry.Metadata.GetMetadata<DialogueMetadata>()))
                .Where(row => row.Data != null && row.Data.Document == document)
                .OrderBy(row => row.Data.Order);
        }

        /// <summary>공통 표에서 파편 조건과 문구 키를 읽어 판정 목록을 반환한다.</summary>
        public static List<FlagDefinitions.Definition> FlagsOf(SharedTableData shared)
        {
            var result = new List<FlagDefinitions.Definition>();
            foreach (var row in Rows(shared, "Flags"))
            {
                string prefix = "flag." + row.Data.Id + ".";
                var definition = new FlagDefinitions.Definition();
                definition.Set(row.Data.Id, row.Data.Get("condition"), prefix + "title", row.Key, prefix + "voice");
                result.Add(definition);
            }
            return result;
        }

#if UNITY_EDITOR
        /// <summary>문서와 줄 순서, 종류, ID, 설정으로 공통 정보를 갱신한다.</summary>
        public void Set(string document, int order, bool continuation, string section, string id, IDictionary<string, string> settings)
        {
            _document = document;
            _order = order;
            _continuation = continuation;
            _section = section;
            _id = id;
            _settings.Clear();
            foreach (var pair in settings) _settings.Add(new Setting(pair.Key, pair.Value));
        }
#endif
    }
}
