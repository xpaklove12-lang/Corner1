using System.Text;

using UnityEditor;
using UnityEngine;

public static class EnvMaterialSetup
{
    private const string DIR = "Assets/EyeMaze/Arts/FBX/Level/";
    private const string GRAPH_PATH = DIR + "SG_EnvironmentParts.shadergraph";
    private const string OLD_PARENT_PATH = DIR + "MI_EnvironmentParts.mat";
    private const string PARENT_PATH = DIR + "M_EnvironmentParts.mat";

    private static readonly string[] CHILD_NAMES = { "M_desk", "M_Cavinet", "M_Corridor", "M_LevelTile_01", "T_wide_monitor" };

    /// <summary>
    /// 부모 머티리얼 이름을 바꾸고 기본값을 설정한 뒤, 기존 머티리얼을 Variant로 전환한다.
    /// 상수 경로를 사용하며, 처리 결과를 문자열로 반환한다.
    /// </summary>
    public static string Run()
    {
        StringBuilder sb = new StringBuilder();
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(GRAPH_PATH);

        if (AssetDatabase.LoadAssetAtPath<Material>(OLD_PARENT_PATH) != null)
        {
            string moveError = AssetDatabase.MoveAsset(OLD_PARENT_PATH, PARENT_PATH);
            sb.AppendLine($"rename parent: {(string.IsNullOrEmpty(moveError) ? "ok" : moveError)}");
        }

        Material parent = AssetDatabase.LoadAssetAtPath<Material>(PARENT_PATH);
        parent.shader = shader;
        parent.SetFloat("_NormalStrength", 1f);
        parent.SetFloat("_Metallic", 0f);
        parent.SetFloat("_Smoothness", 0.2f);
        parent.SetColor("_BaseColor", Color.white);
        parent.SetColor("_EmissionColor", Color.black);
        parent.SetColor("_GlobalTint", Color.white);
        parent.SetFloat("_Saturation", 1f);
        parent.SetFloat("_Brightness", 1f);
        parent.SetVector("_PixelCount", new Vector4(128f, 128f, 0f, 0f));
        parent.SetFloat("_POINT_SAMPLING", 1f);
        parent.EnableKeyword("_POINT_SAMPLING");
        parent.SetFloat("_PIXELATE", 0f);
        parent.DisableKeyword("_PIXELATE");
        EditorUtility.SetDirty(parent);
        sb.AppendLine($"parent guid {AssetDatabase.AssetPathToGUID(PARENT_PATH)} shader {parent.shader.name}");

        foreach (string childName in CHILD_NAMES)
        {
            sb.AppendLine(ConvertChild(childName, parent));
        }

        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    /// <summary>
    /// 기존 3ds Max Physical 머티리얼 하나를 부모의 Variant로 전환한다.
    /// childName과 parent를 사용하며, 옮긴 값 요약을 반환한다.
    /// </summary>
    private static string ConvertChild(string childName, Material parent)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(DIR + childName + ".mat");
        if (mat.parent == parent)
        {
            return $"{childName}: already variant";
        }

        // 셰이더를 바꾸기 전에 기존 값을 읽어 둔다.
        Texture baseMap = mat.HasProperty("_BASE_COLOR_MAP") ? mat.GetTexture("_BASE_COLOR_MAP") : null;
        Texture normalMap = mat.HasProperty("_BUMP_MAP") ? mat.GetTexture("_BUMP_MAP") : null;
        float normalStrength = mat.HasProperty("_BUMP_MAP_STRENGTH") ? mat.GetFloat("_BUMP_MAP_STRENGTH") : 1f;
        Color baseColor = mat.HasProperty("_BASE_COLOR") ? mat.GetColor("_BASE_COLOR") : Color.white;

        mat.parent = parent;
        mat.RevertAllPropertyOverrides();

        StringBuilder sb = new StringBuilder($"{childName}:");
        if (baseMap != null)
        {
            mat.SetTexture("_BaseMap", baseMap);
            sb.Append($" BaseMap={baseMap.name}");
        }

        if (normalMap != null)
        {
            mat.SetTexture("_NormalMap", normalMap);
            mat.SetFloat("_NormalStrength", normalStrength);
            sb.Append($" NormalMap={normalMap.name} NormalStrength={normalStrength}");
            sb.Append(EnsureNormalMapImport(normalMap));
        }

        if (baseColor != Color.white)
        {
            mat.SetColor("_BaseColor", baseColor);
            sb.Append($" BaseColor={baseColor}");
        }

        EditorUtility.SetDirty(mat);
        return sb.ToString();
    }

    /// <summary>
    /// 노멀 텍스처의 임포트 타입이 Normal map인지 확인하고 아니면 바꾼다.
    /// texture를 사용하며, 변경 여부 문자열을 반환한다.
    /// </summary>
    private static string EnsureNormalMapImport(Texture texture)
    {
        string path = AssetDatabase.GetAssetPath(texture);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null || importer.textureType == TextureImporterType.NormalMap)
        {
            return "";
        }

        importer.textureType = TextureImporterType.NormalMap;
        importer.SaveAndReimport();
        return $" (import type -> NormalMap: {path})";
    }
}
