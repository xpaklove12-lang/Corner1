using System.Collections.Generic;
using System.Linq;

using UnityEngine.Localization.Tables;

using UnityEditor.Localization;

namespace EyeMaze
{
    /// <summary>편집기에서 문구 번호를 실제 번역 표에 연결한다.</summary>
    internal sealed class DialogueTables
    {
        private readonly Dictionary<long, StringTableCollection> _owners;
        private readonly Dictionary<string, long> _ids;

        internal IEnumerable<SharedTableData.SharedTableEntry> Entries => _owners.Values.Distinct().SelectMany(t => t.SharedData.Entries);

        /// <summary>등록된 번역 표의 키와 번호를 읽어 편집용 색인을 만든다.</summary>
        internal DialogueTables()
        {
            _owners = LocalizationEditorSettings.GetStringTableCollections()
                .SelectMany(t => t.SharedData.Entries.Select(e => (e.Id, Table: t)))
                .ToDictionary(pair => pair.Id, pair => pair.Table);
            _ids = Entries.ToDictionary(e => e.Key, e => e.Id);
        }

        /// <summary>키 이름으로 항목 번호를 찾고 없으면 0을 반환한다.</summary>
        internal long GetId(string key) => _ids.TryGetValue(key, out long id) ? id : 0;

        /// <summary>항목 번호로 공용 키와 메타데이터를 반환한다.</summary>
        internal SharedTableData.SharedTableEntry GetEntry(long id) =>
            _owners.TryGetValue(id, out var owner) ? owner.SharedData.GetEntry(id) : null;

        /// <summary>항목 번호 id가 들어 있는 번역 표의 이름을 반환한다.</summary>
        internal string TableName(long id) => _owners[id].SharedData.TableCollectionName;

        /// <summary>직렬화된 표 이름 또는 GUID가 지정한 번호의 소유 표와 일치하는지 반환한다.</summary>
        internal bool Matches(string name, long id) => _owners.TryGetValue(id, out var owner)
            && (name == owner.SharedData.TableCollectionName || name == "GUID:" + owner.SharedData.TableCollectionNameGuid.ToString("N"));

        /// <summary>선택한 언어와 문구 번호에 해당하는 저장 대상 표를 반환한다.</summary>
        internal StringTable Resolve(StringTable language, long id) =>
            (StringTable)_owners[id].GetTable(language.LocaleIdentifier);
    }
}
