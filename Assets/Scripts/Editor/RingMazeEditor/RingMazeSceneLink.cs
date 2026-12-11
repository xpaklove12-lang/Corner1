using System;

using UnityEngine;

using UnityEditor;
using UnityEditor.SceneManagement;

using Object = UnityEngine.Object;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 열린 씬의 링 미로와 에디터를 잇는 도구. 씬의 스테이지 목록을 읽고 고치고, 확인 씬을 열고, 미리보기를 다시 그리게 한다.
    /// </summary>
    public static class RingMazeSceneLink
    {
        public const string PREVIEW_SCENE_PATH = "Assets/Scenes/Experiments/RingMazeEditor.unity";

        /// <summary>열려 있는 씬에서 링 미로를 찾아 반환한다. 없으면 null이다.</summary>
        public static RingMaze FindMaze() => Object.FindFirstObjectByType<RingMaze>(FindObjectsInactive.Include);

        /// <summary>링 미로가 확인 씬에 있는지 확인한다. maze를 사용하며, 확인 씬이면 true를 반환한다.</summary>
        public static bool IsPreviewScene(RingMaze maze) => maze != null && maze.gameObject.scene.path == PREVIEW_SCENE_PATH;

        /// <summary>
        /// 링 미로의 스테이지 목록을 읽는다.
        /// maze를 사용하며, 목록 순서대로 스테이지 배열을 반환한다. 비어 있는 칸은 null이다.
        /// </summary>
        public static RingMazeStage[] GetStages(RingMaze maze)
        {
            SerializedProperty list = new SerializedObject(maze).FindProperty("_stages");
            RingMazeStage[] stages = new RingMazeStage[list.arraySize];
            for (int i = 0; i < stages.Length; i++) stages[i] = list.GetArrayElementAtIndex(i).objectReferenceValue as RingMazeStage;
            return stages;
        }

        /// <summary>
        /// 스테이지가 목록 몇 번째인지 찾는다.
        /// maze, stage를 사용하며, 번호를 반환한다. 없으면 -1이다.
        /// </summary>
        public static int IndexOf(RingMaze maze, RingMazeStage stage) => Array.IndexOf(GetStages(maze), stage);

        /// <summary>
        /// 스테이지를 목록 끝에 더한다.
        /// maze, stage를 사용하며, 씬의 목록을 바꾸고 더한 번호를 반환한다.
        /// </summary>
        public static int AddStage(RingMaze maze, RingMazeStage stage)
        {
            SerializedObject so = new SerializedObject(maze);
            SerializedProperty list = so.FindProperty("_stages");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = stage;
            so.ApplyModifiedProperties();
            return list.arraySize - 1;
        }

        /// <summary>
        /// 목록의 스테이지를 뺀다.
        /// maze, index를 사용하며, 씬의 목록을 바꾼다.
        /// </summary>
        public static void RemoveStage(RingMaze maze, int index)
        {
            SerializedObject so = new SerializedObject(maze);
            SerializedProperty list = so.FindProperty("_stages");
            // 참조 칸은 처음 지울 때 비워지기만 하므로 먼저 비운 뒤 지운다.
            list.GetArrayElementAtIndex(index).objectReferenceValue = null;
            list.DeleteArrayElementAtIndex(index);
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 목록에서 스테이지를 위나 아래로 한 칸 옮긴다.
        /// maze, index, delta(-1 또는 1)를 사용하며, 씬의 목록 순서를 바꾼다.
        /// </summary>
        public static void MoveStage(RingMaze maze, int index, int delta)
        {
            SerializedObject so = new SerializedObject(maze);
            SerializedProperty list = so.FindProperty("_stages");
            int to = index + delta;
            if (to < 0 || to >= list.arraySize) return;
            list.MoveArrayElement(index, to);
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 확인 씬에서 미리보기로 보여 줄 스테이지 번호를 정하고 미리보기를 켠다.
        /// maze, index를 사용하며, 시작 스테이지와 미리보기 옵션을 바꾸고 다시 그리게 한다.
        /// </summary>
        public static void ShowStage(RingMaze maze, int index)
        {
            SerializedObject so = new SerializedObject(maze);
            so.FindProperty("_startStage").intValue = index;
            so.FindProperty("_editPreview").boolValue = true;
            so.ApplyModifiedProperties();
            maze.RequestPreviewRefresh();
        }

        /// <summary>
        /// 확인 씬을 열고 그 씬의 링 미로를 반환한다. 열려 있는 씬에 저장하지 않은 변경이 있으면 먼저 저장할지 묻는다.
        /// 씬을 열지 못하거나 취소하면 null을 반환한다.
        /// </summary>
        public static RingMaze OpenPreviewScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PREVIEW_SCENE_PATH) == null) return null;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            EditorSceneManager.OpenScene(PREVIEW_SCENE_PATH, OpenSceneMode.Single);
            return FindMaze();
        }
    }
}
