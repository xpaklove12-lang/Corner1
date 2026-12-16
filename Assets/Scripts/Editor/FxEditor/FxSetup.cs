using System.Collections.Generic;

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기가 쓰는 애셋을 찾고 만든다. 연출 표, 묶음, URP 렌더러의 연출 패스 등록을 맡는다.
    /// 만드는 일은 편집기 창의 버튼을 눌렀을 때만 한다.
    /// </summary>
    public static class FxSetup
    {
        public const string TABLE_PATH = "Assets/Resources/Fx/FxCues.asset";
        public const string PRESET_FOLDER = "Assets/Data/Fx/Presets";

        private const string COLOR_OVERLAY_SHADER = "Hidden/EyeMaze/Fx/ColorOverlay";
        private const string BLUR_SHADER = "Hidden/EyeMaze/Fx/Blur";
        private const string ZOOM_BLUR_SHADER = "Hidden/EyeMaze/Fx/ZoomBlur";
        private const string RADIAL_BLUR_SHADER = "Hidden/EyeMaze/Fx/RadialBlur";
        private const string MASK_SHADER = "Hidden/EyeMaze/Fx/Mask";
        private const string LENS_SHADER = "Hidden/EyeMaze/Fx/Lens";
        private static readonly string[] SHADER_FIELDS = { "_colorOverlay", "_blur", "_zoomBlur", "_radialBlur", "_mask", "_lens" };

        /// <summary>
        /// 연출 표 애셋을 읽는다.
        /// 입력값은 없으며, 연출 표를 반환한다. 없으면 null을 반환한다.
        /// </summary>
        public static FxCueTable LoadTable()
        {
            return AssetDatabase.LoadAssetAtPath<FxCueTable>(TABLE_PATH);
        }

        /// <summary>
        /// 빈 연출 표 애셋을 Resources/Fx에 만든다.
        /// 입력값은 없으며, 만든 연출 표를 반환한다.
        /// </summary>
        public static FxCueTable CreateTable()
        {
            EnsureFolder("Assets/Resources/Fx");
            FxCueTable table = ScriptableObject.CreateInstance<FxCueTable>();
            AssetDatabase.CreateAsset(table, TABLE_PATH);
            AssetDatabase.SaveAssets();
            return table;
        }

        /// <summary>
        /// 저장한 묶음을 모두 읽는다.
        /// Assets 안의 FxPreset 애셋을 사용하며, 이름 순 목록을 반환한다.
        /// </summary>
        public static List<FxPreset> LoadPresets()
        {
            List<FxPreset> presets = new List<FxPreset>();
            foreach (string guid in AssetDatabase.FindAssets("t:FxPreset", new[] { "Assets" }))
            {
                FxPreset preset = AssetDatabase.LoadAssetAtPath<FxPreset>(AssetDatabase.GUIDToAssetPath(guid));
                if (preset != null) presets.Add(preset);
            }
            presets.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return presets;
        }

        /// <summary>
        /// 효과들을 이름 붙인 묶음 애셋으로 저장한다. 같은 이름이 있으면 overwrite가 참일 때 그 묶음을 고쳐 쓰고, 아니면 번호를 붙여 새로 만든다.
        /// presetName, effects, overwrite를 사용하며, 저장한 묶음을 반환한다.
        /// </summary>
        public static FxPreset SavePreset(string presetName, IReadOnlyList<FxEffect> effects, bool overwrite)
        {
            EnsureFolder(PRESET_FOLDER);
            // 묶음은 Assets 어디에 옮겨 두어도 목록에 보이므로 이름도 Assets 전체에서 찾는다.
            List<FxPreset> presets = LoadPresets();
            FxPreset existing = FindPreset(presetName);
            if (overwrite && existing != null)
            {
                existing.SetEffects(effects);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }
            FxPreset preset = ScriptableObject.CreateInstance<FxPreset>();
            preset.SetEffects(effects);
            // 다른 폴더의 묶음과도 이름이 겹치지 않게 뒤에 번호를 붙인다. 묶음 수보다 많이 돌지 않는다.
            string uniqueName = presetName;
            for (int number = 1; presets.Exists(item => item.name == uniqueName); number++) uniqueName = presetName + " " + number;
            string path = AssetDatabase.GenerateUniqueAssetPath(PRESET_FOLDER + "/" + uniqueName + ".asset");
            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            return preset;
        }

        /// <summary>
        /// 같은 이름의 묶음이 이미 있는지 본다.
        /// presetName을 사용하며, 있으면 true를 반환한다.
        /// </summary>
        public static bool PresetExists(string presetName)
        {
            return FindPreset(presetName) != null;
        }

        /// <summary>
        /// 이름이 같은 묶음을 찾는다. 기본 저장 폴더의 묶음을 먼저 고르고, 없으면 경로 순서로 첫 묶음을 고른다.
        /// presetName을 사용하며, 찾은 묶음을 반환하고 없으면 null을 반환한다.
        /// </summary>
        public static FxPreset FindPreset(string presetName)
        {
            FxPreset found = null;
            foreach (FxPreset preset in LoadPresets())
            {
                if (preset.name != presetName) continue;
                string path = AssetDatabase.GetAssetPath(preset);
                if (path == PRESET_FOLDER + "/" + presetName + ".asset") return preset;
                if (found == null || string.CompareOrdinal(path, AssetDatabase.GetAssetPath(found)) < 0) found = preset;
            }
            return found;
        }

        /// <summary>
        /// 연출 패스가 없거나 연출 패스의 셰이더 칸이 빈 URP 렌더러를 찾는다.
        /// Assets 안의 UniversalRendererData 애셋을 사용하며, 고칠 렌더러 목록을 반환한다.
        /// </summary>
        public static List<UniversalRendererData> MissingRenderers()
        {
            List<UniversalRendererData> missing = new List<UniversalRendererData>();
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets" }))
            {
                UniversalRendererData data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null) continue;
                FxRendererFeature feature = FindFeature(data);
                // 연출 패스가 꺼져 있어도 화면 효과가 그려지지 않으므로 고칠 렌더러로 본다.
                if (feature == null || !feature.isActive || HasEmptyShader(feature)) missing.Add(data);
            }
            return missing;
        }

        /// <summary>
        /// 연출 패스가 없는 렌더러에는 하위 애셋으로 넣고, 있는 렌더러는 빈 셰이더 칸을 채운다. URP 렌더러 인스펙터의 기능 추가와 같은 방법이다.
        /// 고칠 렌더러와 연출 셰이더를 사용하며, 렌더러 애셋을 바꾸고 고친 수를 반환한다. 셰이더를 못 찾으면 0을 반환한다.
        /// </summary>
        public static int RegisterRendererFeatures()
        {
            Shader[] shaders =
            {
                Shader.Find(COLOR_OVERLAY_SHADER), Shader.Find(BLUR_SHADER), Shader.Find(ZOOM_BLUR_SHADER),
                Shader.Find(RADIAL_BLUR_SHADER), Shader.Find(MASK_SHADER), Shader.Find(LENS_SHADER),
            };
            foreach (Shader shader in shaders)
            {
                if (shader == null) return 0;
            }
            int fixedCount = 0;
            foreach (UniversalRendererData data in MissingRenderers())
            {
                FxRendererFeature feature = FindFeature(data);
                if (feature == null) feature = AddFeature(data);
                feature.SetActive(true);
                SerializedObject featureObject = new SerializedObject(feature);
                for (int i = 0; i < SHADER_FIELDS.Length; i++) featureObject.FindProperty(SHADER_FIELDS[i]).objectReferenceValue = shaders[i];
                featureObject.ApplyModifiedPropertiesWithoutUndo();
                data.SetDirty();
                EditorUtility.SetDirty(data);
                fixedCount++;
            }
            AssetDatabase.SaveAssets();
            return fixedCount;
        }

        /// <summary>
        /// 렌더러에 연출 패스를 하위 애셋으로 넣고 기능 목록에 더한다.
        /// data를 사용하며, 렌더러 애셋을 바꾸고 넣은 연출 패스를 반환한다.
        /// </summary>
        private static FxRendererFeature AddFeature(UniversalRendererData data)
        {
            FxRendererFeature feature = ScriptableObject.CreateInstance<FxRendererFeature>();
            feature.name = "Fx";
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);
            SerializedObject dataObject = new SerializedObject(data);
            SerializedProperty features = dataObject.FindProperty("m_RendererFeatures");
            SerializedProperty map = dataObject.FindProperty("m_RendererFeatureMap");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            dataObject.ApplyModifiedPropertiesWithoutUndo();
            return feature;
        }

        /// <summary>
        /// 렌더러의 연출 패스를 찾는다.
        /// data를 사용하며, 연출 패스를 반환한다. 없으면 null을 반환한다.
        /// </summary>
        private static FxRendererFeature FindFeature(UniversalRendererData data)
        {
            foreach (ScriptableRendererFeature feature in data.rendererFeatures)
            {
                if (feature is FxRendererFeature fx) return fx;
            }
            return null;
        }

        /// <summary>
        /// 연출 패스의 셰이더 칸 중 빈 칸이 있는지 본다.
        /// feature를 사용하며, 빈 칸이 있으면 true를 반환한다.
        /// </summary>
        private static bool HasEmptyShader(FxRendererFeature feature)
        {
            SerializedObject featureObject = new SerializedObject(feature);
            foreach (string field in SHADER_FIELDS)
            {
                SerializedProperty property = featureObject.FindProperty(field);
                if (property == null || property.objectReferenceValue == null) return true;
            }
            return false;
        }

        /// <summary>
        /// 폴더가 없으면 위에서부터 차례로 만든다.
        /// path(Assets로 시작하는 폴더 경로)를 사용하며, 프로젝트에 폴더를 만든다.
        /// </summary>
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
