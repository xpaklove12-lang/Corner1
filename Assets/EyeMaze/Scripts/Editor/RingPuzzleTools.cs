using UnityEngine;

using UnityEditor;
using UnityEditor.SceneManagement;

namespace EyeMaze.EditorTools
{
    /// <summary>층 맞추기 퍼즐을 씬에 한 번 만들어 파편에 연결하는 메뉴.</summary>
    public static class RingPuzzleTools
    {
        private const string MENU = "EyeMaze/층 맞추기 퍼즐 만들기 (선택한 파편)";
        private const float IRIS_PADDING = 0.2f;

        /// <summary>
        /// 선택한 파편에 붙일 층 맞추기 퍼즐을 미로 옆에 만든다. 미로 중심에 두고, 미로 바깥 반지름으로 퍼즐과 눈동자 크기를 채운 뒤 피아노 건반 그림을 넣는다.
        /// Selection의 MemoryFragment를 사용하며, 새 퍼즐 오브젝트를 만들고 파편의 퍼즐 참조를 바꾼다.
        /// </summary>
        [MenuItem(MENU)]
        private static void CreateForSelected()
        {
            MemoryFragment fragment = Selection.activeGameObject.GetComponent<MemoryFragment>();
            IrisMaze maze = fragment.GetComponentInParent<IrisMaze>(true);
            if (maze == null)
            {
                EditorUtility.DisplayDialog("층 맞추기 퍼즐", "파편이 미로(IrisMaze) 아래에 있어야 한다.", "확인");
                return;
            }

            var go = new GameObject($"층 맞추기 퍼즐 · {fragment.name}");
            Undo.RegisterCreatedObjectUndo(go, "층 맞추기 퍼즐 만들기");
            // 미로 층과 함께 돌지 않도록 미로와 같은 부모 아래, 미로 중심에 둔다.
            go.transform.SetParent(maze.transform.parent, false);
            go.transform.position = maze.transform.position;
            RingPuzzle puzzle = go.AddComponent<RingPuzzle>();
            // 퍼즐이 눈을 가득 메우도록 미로 바깥 반지름(부모 기준)을 쓴다.
            // 퍼즐과 눈동자 원은 홍채 바탕과 맞추도록 미로 바깥 반지름보다 조금 크게 둔다.
            float radius = maze.OuterRadius * maze.transform.localScale.x;
            puzzle.Setup(maze, radius + IRIS_PADDING, radius + IRIS_PADDING);
            puzzle.FillPiano();

            var so = new SerializedObject(fragment);
            so.FindProperty("_puzzle").objectReferenceValue = puzzle;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
        }

        /// <summary>
        /// 메뉴를 쓸 수 있는지 본다.
        /// Selection을 사용하며, 에디트 모드에서 파편 하나를 골랐으면 true를 반환한다.
        /// </summary>
        [MenuItem(MENU, true)]
        private static bool CanCreateForSelected()
        {
            return !Application.isPlaying && Selection.activeGameObject != null && Selection.activeGameObject.GetComponent<MemoryFragment>() != null;
        }
    }
}
