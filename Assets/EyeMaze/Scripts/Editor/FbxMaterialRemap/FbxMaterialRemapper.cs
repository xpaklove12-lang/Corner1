using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// FBX의 Max 머티리얼 이름으로 프로젝트 머티리얼을 찾아 Remapped Materials에 지정한다.
    /// </summary>
    public static class FbxMaterialRemapper
    {
        private const string MENU_PATH = "Assets/EmotionTree/Remap FBX Materials";
        private const string LOG_PREFIX = "[FbxMaterialRemap]";

        /// <summary>
        /// 프로젝트에서 설정 애셋을 찾아 반환한다.
        /// 여러 개면 첫 번째를 쓰고 경고를 출력하며, 없으면 null을 반환한다.
        /// </summary>
        public static FbxMaterialRemapSettings LoadSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(FbxMaterialRemapSettings));
            if (guids.Length == 0)
            {
                return null;
            }

            if (guids.Length > 1)
            {
                Debug.LogWarning($"{LOG_PREFIX} 설정 애셋이 여러 개라 첫 번째만 씁니다: "
                    + string.Join(", ", guids.Select(AssetDatabase.GUIDToAssetPath)));
            }

            return AssetDatabase.LoadAssetAtPath<FbxMaterialRemapSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        /// <summary>
        /// assetPath가 설정의 대상 폴더 안에 있는지 확인한다.
        /// settings의 TargetFolders를 사용하며, 포함 여부를 반환한다.
        /// </summary>
        public static bool IsTarget(string assetPath, FbxMaterialRemapSettings settings)
        {
            return settings.TargetFolders.Any(folder =>
                !string.IsNullOrEmpty(folder) && assetPath.StartsWith(folder.TrimEnd('/') + "/"));
        }

        /// <summary>
        /// FBX의 Max 머티리얼마다 같은 이름의 머티리얼이나 대체 머티리얼을 Remap으로 지정한다.
        /// importer, settings, 기존 연결을 무시할지 정하는 force를 사용하며, 지정이 바뀌었는지 반환한다.
        /// </summary>
        public static bool Remap(ModelImporter importer, FbxMaterialRemapSettings settings, bool force)
        {
            Dictionary<string, List<Material>> materialsByName = FindMaterials(settings.MaterialSearchFolders);
            Dictionary<AssetImporter.SourceAssetIdentifier, Object> currentMap = importer.GetExternalObjectMap();
            bool changed = false;

            foreach (AssetImporter.SourceAssetIdentifier source in GetSourceMaterials(importer, currentMap))
            {
                currentMap.TryGetValue(source, out Object current);
                Material currentMaterial = current as Material;

                // 손으로 지정한 연결은 자동 실행에서 유지한다. 삭제된 머티리얼과 대체 머티리얼은 다시 찾는다.
                if (!force && currentMaterial != null && currentMaterial != settings.FallbackMaterial)
                {
                    continue;
                }

                Material target = FindTarget(source.name, materialsByName, settings.FallbackMaterial, out bool isFallback);
                if (target == null || target == currentMaterial)
                {
                    continue;
                }

                importer.AddRemap(source, target);
                changed = true;
                if (isFallback)
                {
                    Debug.LogWarning($"{LOG_PREFIX} {importer.assetPath}: '{source.name}'와 같은 이름의 머티리얼이 없어 {target.name}을 연결했습니다.");
                }
            }

            return changed;
        }

        /// <summary>
        /// 선택한 FBX에 기존 연결을 무시하고 Remap 규칙을 다시 적용한다.
        /// 선택된 에셋과 설정 애셋을 사용하며, 바뀐 FBX를 다시 임포트한다.
        /// </summary>
        [MenuItem(MENU_PATH)]
        private static void RemapSelected()
        {
            FbxMaterialRemapSettings settings = LoadSettings();
            if (settings == null)
            {
                Debug.LogWarning($"{LOG_PREFIX} 설정 애셋이 없습니다. Create > EmotionTree > FBX Material Remap Settings로 만들어 주세요.");
                return;
            }

            foreach (ModelImporter importer in GetSelectedImporters().ToList())
            {
                if (Remap(importer, settings, true))
                {
                    importer.SaveAndReimport();
                    Debug.Log($"{LOG_PREFIX} {importer.assetPath}: 머티리얼 연결을 다시 지정했습니다.");
                }
            }
        }

        /// <summary>
        /// 선택된 에셋 중 FBX가 있을 때만 메뉴를 활성화한다.
        /// 선택된 에셋을 사용하며, 활성화 여부를 반환한다.
        /// </summary>
        [MenuItem(MENU_PATH, true)]
        private static bool ValidateRemapSelected()
        {
            return GetSelectedImporters().Any();
        }

        /// <summary>
        /// 선택된 에셋에서 ModelImporter 목록을 만든다.
        /// Selection의 에셋 GUID를 사용하며, ModelImporter 목록을 반환한다.
        /// </summary>
        private static IEnumerable<ModelImporter> GetSelectedImporters()
        {
            return Selection.assetGUIDs
                .Select(guid => AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ModelImporter)
                .Where(importer => importer != null);
        }

        /// <summary>
        /// FBX의 Max 머티리얼 식별자 목록을 만든다.
        /// 이미 Remap된 항목과 FBX에 내장된 머티리얼을 합쳐 반환한다.
        /// </summary>
        private static List<AssetImporter.SourceAssetIdentifier> GetSourceMaterials(
            ModelImporter importer, Dictionary<AssetImporter.SourceAssetIdentifier, Object> currentMap)
        {
            List<AssetImporter.SourceAssetIdentifier> sources = currentMap.Keys
                .Where(key => key.type == typeof(Material))
                .ToList();

            // Remap되지 않은 Max 머티리얼은 FBX 안에 같은 이름의 내장 머티리얼로 들어 있다.
            foreach (Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(importer.assetPath))
            {
                if (asset is Material && sources.All(source => source.name != asset.name))
                {
                    sources.Add(new AssetImporter.SourceAssetIdentifier(typeof(Material), asset.name));
                }
            }

            return sources;
        }

        /// <summary>
        /// 검색 폴더의 머티리얼을 소문자 이름별로 묶는다.
        /// folders를 사용하며, 경로 순으로 정렬된 이름별 목록을 반환한다.
        /// </summary>
        private static Dictionary<string, List<Material>> FindMaterials(string[] folders)
        {
            string[] validFolders = folders.Where(AssetDatabase.IsValidFolder).ToArray();
            if (validFolders.Length == 0)
            {
                return new Dictionary<string, List<Material>>();
            }

            return AssetDatabase.FindAssets("t:Material", validFolders)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".mat"))
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<Material>)
                .GroupBy(material => material.name.ToLowerInvariant())
                .ToDictionary(group => group.Key, group => group.ToList());
        }

        /// <summary>
        /// Max 머티리얼 이름과 같은 이름의 머티리얼을 찾고, 없으면 대체 머티리얼을 고른다.
        /// sourceName, 이름별 목록, fallback을 사용하며, 고른 머티리얼과 대체 여부를 반환한다.
        /// </summary>
        private static Material FindTarget(
            string sourceName, Dictionary<string, List<Material>> materialsByName, Material fallback, out bool isFallback)
        {
            isFallback = false;
            if (materialsByName.TryGetValue(sourceName.ToLowerInvariant(), out List<Material> matches))
            {
                if (matches.Count > 1)
                {
                    Debug.LogWarning($"{LOG_PREFIX} '{sourceName}' 이름의 머티리얼이 여러 개라 첫 번째를 씁니다: "
                        + string.Join(", ", matches.Select(AssetDatabase.GetAssetPath)));
                }

                return matches[0];
            }

            isFallback = fallback != null;
            if (fallback == null)
            {
                Debug.LogWarning($"{LOG_PREFIX} '{sourceName}'와 같은 이름의 머티리얼이 없고 대체 머티리얼도 비어 있어 연결하지 않았습니다.");
            }

            return fallback;
        }
    }
}
