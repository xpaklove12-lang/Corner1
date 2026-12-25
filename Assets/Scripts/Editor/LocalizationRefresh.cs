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

        /// <summary>이전 파일 해시와 현재 내용을 비교해 변경된 번역 표를 임포트하고 성공한 해시를 기록한다.</summary>
        private static void Refresh()
        {
            _queued = false;
            if (EditorApplication.isPlayingOrWillChangePlaymode || !Directory.Exists(ROOT)) return;
            var previous = new HashSet<string>(File.Exists(CACHE) ? File.ReadAllLines(CACHE) : Array.Empty<string>());
            var current = new List<string>();
            foreach (string file in Directory.GetFiles(ROOT, "*.asset").OrderBy(p => p.EndsWith(" Shared Data.asset") ? 0 : 1))
            {
                string path = file.Replace('\\', '/');
                if (!File.Exists(path + ".meta")) continue;
                string data = File.ReadAllText(path);
                string stamp = Hash128.Compute(data + File.ReadAllText(path + ".meta")) + " " + path;
                if (!previous.Contains(stamp))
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
                    if (!asset || (asset is StringTable table && (!table.SharedData ||
                        table.Values.Any(entry => table.SharedData.GetEntry(entry.KeyId) == null) ||
                        (table.LocaleIdentifier.Code == "ko" && table.SharedData.Entries.Any(e => string.IsNullOrWhiteSpace(table.GetEntry(e.Id)?.Value))))))
                    {
                        Debug.LogError($"번역 표를 읽지 못했거나 키 또는 한국어 원문이 없습니다. {path}");
                        continue;
                    }
                }
                current.Add(stamp);
            }
            if (!previous.SetEquals(current)) File.WriteAllLines(CACHE, current);
        }
    }
}
