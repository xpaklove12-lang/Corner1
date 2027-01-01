using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.Localization.Tables;

using UnityEditor;

namespace EyeMaze
{
    /// <summary>외부에서 바뀐 번역 표만 다시 읽고 저장되지 않은 편집은 유지한다.</summary>
    internal sealed class LocalizationRefresh : AssetPostprocessor
    {
        private const string ROOT = "Assets/Localization/Tables/";
        private const string CACHE = "Library/LocalizationTableHashes.txt";
        private static bool _queued;
        private static bool _importing;

        /// <summary>에디터 시작과 포커스 복귀 시 디스크 변경 확인을 예약한다.</summary>
        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.focusChanged += focused => { if (focused) Queue(); };
            EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.EnteredEditMode) Queue(); };
            Queue();
        }

        /// <summary>임포트된 경로 중 번역 파일이 있으면 다음 편집기 갱신에 검사를 예약한다.</summary>
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] previous)
        {
            if (imported.Concat(deleted).Concat(moved).Concat(previous).Any(p => p.StartsWith(ROOT, StringComparison.Ordinal)))
                Queue();
        }

        /// <summary>여러 파일의 변경 요청을 한 번의 지연 실행으로 합친다.</summary>
        private static void Queue()
        {
            if (_queued || _importing) return;
            _queued = true;
            EditorApplication.delayCall += Refresh;
        }

        /// <summary>임포트한 asset에서 공유 키와 번역을 대조해 문제가 있는 파일 경로 path와 항목을 알리고 사용 가능 여부를 반환한다.</summary>
        private static bool ValidateTable(UnityEngine.Object asset, string path)
        {
            if (!asset)
            {
                Debug.LogError($"번역 에셋을 읽을 수 없습니다. {path}");
                return false;
            }
            if (asset is not StringTable table) return true;
            if (!table.SharedData)
            {
                Debug.LogError($"공유 키 표가 연결되지 않았습니다. {path}", table);
                return false;
            }
            foreach (var entry in table.Values)
            {
                if (table.SharedData.GetEntry(entry.KeyId) != null) continue;
                Debug.LogError($"공유 표에 없는 번호 {entry.KeyId} · {path}", table);
                return false;
            }
            foreach (var key in table.SharedData.Entries)
            {
                if (!string.IsNullOrWhiteSpace(table.GetEntry(key.Id)?.Value)) continue;
                string message = $"빈 번역 {key.Key} ({key.Id}) · {path}";
                if (table.LocaleIdentifier.Code == "ko")
                {
                    Debug.LogError(message, table);
                    return false;
                }
                Debug.LogWarning(message, table);
            }
            return true;
        }

        /// <summary>공유 키나 언어 표의 해시가 바뀌면 연결된 표를 순서대로 다시 읽고 성공한 해시를 기록한다.</summary>
        private static void Refresh()
        {
            _queued = false;
            if (EditorApplication.isPlayingOrWillChangePlaymode || !Directory.Exists(ROOT)) return;
            var previous = new HashSet<string>(File.Exists(CACHE) ? File.ReadAllLines(CACHE) : Array.Empty<string>());
            var current = new List<string>();
            var changedCollections = new HashSet<string>();
            foreach (string file in Directory.GetFiles(ROOT, "*.asset").OrderBy(p => p.EndsWith(" Shared Data.asset") ? 0 : 1))
            {
                string path = file.Replace('\\', '/');
                if (!File.Exists(path + ".meta")) continue;
                string data = File.ReadAllText(path);
                string stamp = Hash128.Compute(data + File.ReadAllText(path + ".meta")) + " " + path;
                string name = Path.GetFileNameWithoutExtension(path);
                int separator = name.LastIndexOf('_');
                if (!previous.Contains(stamp) || (separator > 0 && changedCollections.Contains(name[..separator])))
                {
                    var asset = AssetDatabase.LoadMainAssetAtPath(path);
                    if (asset && EditorUtility.IsDirty(asset))
                    {
                        Debug.LogWarning($"저장하지 않은 번역 표는 다시 읽지 않았습니다. {path}", asset);
                        continue;
                    }
                    if (Regex.Matches(data, @"(?m)^  references:").Count != 1 ||
                        Regex.IsMatch(data, @"(?m)^(<<<<<<<|=======|>>>>>>>|  references:[\s\S]*?^  - m_Id:)"))
                    {
                        Debug.LogError($"번역 표의 병합 상태와 references 위치를 확인하세요. {path}");
                        continue;
                    }
                    _importing = true;
                    try
                    {
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                    }
                    finally
                    {
                        _importing = false;
                    }
                    asset = AssetDatabase.LoadMainAssetAtPath(path);
                    if (!ValidateTable(asset, path)) continue;
                    if (asset is SharedTableData shared) changedCollections.Add(shared.TableCollectionName);
                }
                current.Add(stamp);
            }
            if (!previous.SetEquals(current)) File.WriteAllLines(CACHE, current);
        }
    }
}
