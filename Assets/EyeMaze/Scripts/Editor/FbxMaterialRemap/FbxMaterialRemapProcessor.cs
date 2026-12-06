using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 대상 폴더의 FBX가 임포트될 때 머티리얼 파일 생성을 막고, 임포트 후 머티리얼 연결을 자동 지정한다.
    /// </summary>
    public class FbxMaterialRemapProcessor : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            // 이미 임포트된 FBX의 설정은 제작자가 바꾼 값일 수 있으므로 처음 임포트할 때만 정한다.
            if (!assetImporter.importSettingsMissing)
            {
                return;
            }

            FbxMaterialRemapSettings settings = FbxMaterialRemapper.LoadSettings();
            if (settings == null || !FbxMaterialRemapper.IsTarget(assetPath, settings))
            {
                return;
            }

            ModelImporter importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }

        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            FbxMaterialRemapSettings settings = null;
            foreach (string path in importedAssets)
            {
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                settings ??= FbxMaterialRemapper.LoadSettings();
                if (settings == null)
                {
                    return;
                }

                // 바뀐 연결이 있을 때만 다시 임포트하므로, 두 번째 임포트에서는 변경이 없어 멈춘다.
                if (FbxMaterialRemapper.IsTarget(path, settings) && FbxMaterialRemapper.Remap(importer, settings, false))
                {
                    importer.SaveAndReimport();
                }
            }
        }
    }
}
