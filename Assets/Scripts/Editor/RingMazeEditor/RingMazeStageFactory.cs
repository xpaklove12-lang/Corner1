using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>링 미로 스테이지 에셋을 새로 만드는 도구.</summary>
    public static class RingMazeStageFactory
    {
        public const string DEFAULT_FOLDER = "Assets/Data/RingMaze";

        /// <summary>
        /// 빈 격자 스테이지 에셋을 만든다. 벽, 안쪽 길, 노드, 워프홀은 모두 비어 있고 시작 회전은 0이다.
        /// 에셋 이름 name, 층 수 rings, 칸 수 sectors를 사용하며, 기본 폴더에 에셋 파일을 만들고 그 스테이지를 반환한다.
        /// </summary>
        public static RingMazeStage Create(string name, int rings, int sectors)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(DEFAULT_FOLDER + "/" + name + ".asset");
            RingMazeStage stage = ScriptableObject.CreateInstance<RingMazeStage>();
            AssetDatabase.CreateAsset(stage, path);

            SerializedObject so = new SerializedObject(stage);
            so.FindProperty("_layout._sectors").intValue = sectors;
            SerializedProperty ringList = so.FindProperty("_layout._rings");
            ringList.arraySize = rings;
            for (int r = 0; r < rings; r++)
            {
                SerializedProperty ring = ringList.GetArrayElementAtIndex(r);
                ring.FindPropertyRelative("_gaps").arraySize = 0;
                ring.FindPropertyRelative("_walls").arraySize = 0;
                ring.FindPropertyRelative("_startTurn").intValue = 0;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(stage);
            AssetDatabase.SaveAssets();
            return stage;
        }
    }
}
