using UnityEngine;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// FBX 머티리얼 자동 연결에 쓰는 폴더와 대체 머티리얼을 보관한다.
    /// </summary>
    [CreateAssetMenu(fileName = "FbxMaterialRemapSettings", menuName = "EmotionTree/FBX Material Remap Settings")]
    public class FbxMaterialRemapSettings : ScriptableObject
    {
        [Header("Folders")]
        [SerializeField] private string[] _targetFolders = { "Assets/EyeMaze/Arts/FBX/Level" };
        [SerializeField] private string[] _materialSearchFolders = { "Assets/EyeMaze/Arts/FBX/Level" };

        [Header("Fallback")]
        [SerializeField] private Material _fallbackMaterial;

        public string[] TargetFolders => _targetFolders;
        public string[] MaterialSearchFolders => _materialSearchFolders;
        public Material FallbackMaterial => _fallbackMaterial;
    }
}
