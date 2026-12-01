using System.Text;

using UnityEditor;
using UnityEngine;

public static class EnvShaderCheck
{
    private const string GRAPH_PATH = "Assets/EyeMaze/Arts/FBX/Level/SG_EnvironmentParts.shadergraph";

    /// <summary>
    /// 셰이더 그래프를 다시 임포트하고 컴파일 메시지와 프로퍼티 목록을 문자열로 반환한다.
    /// GRAPH_PATH를 사용하며, 에셋 데이터베이스를 갱신한다.
    /// </summary>
    public static string Run()
    {
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(GRAPH_PATH, ImportAssetOptions.ForceUpdate);
        StringBuilder sb = new StringBuilder();
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(GRAPH_PATH);
        if (shader == null)
        {
            return "shader load failed";
        }

        sb.AppendLine($"name={shader.name} supported={shader.isSupported} passes={shader.passCount}");
        foreach (ShaderMessage m in ShaderUtil.GetShaderMessages(shader))
        {
            sb.AppendLine($"[{m.severity}] {m.message} ({m.file}:{m.line})");
        }

        for (int i = 0; i < shader.GetPropertyCount(); i++)
        {
            sb.AppendLine($"prop {shader.GetPropertyName(i)} {shader.GetPropertyType(i)}");
        }

        foreach (string k in shader.keywordSpace.keywordNames)
        {
            sb.AppendLine($"keyword {k}");
        }

        return sb.ToString();
    }
}
