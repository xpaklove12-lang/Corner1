using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 링 미로 스테이지 에셋에 벽, 안쪽 길, 노드, 워프홀을 쓰는 조작 모음.
    /// SerializedObject로 고쳐 에디터 Undo에 한 단계씩 기록된다.
    /// </summary>
    public static class RingMazeEditOps
    {
        /// <summary>
        /// 정수 배열에 값이 있으면 빼고 없으면 더한다.
        /// array, value를 사용하며, 배열을 바꾼다.
        /// </summary>
        private static void ToggleInt(SerializedProperty array, int value)
        {
            for (int i = 0; i < array.arraySize; i++)
            {
                if (array.GetArrayElementAtIndex(i).intValue != value) continue;
                array.DeleteArrayElementAtIndex(i);
                return;
            }
            array.arraySize++;
            array.GetArrayElementAtIndex(array.arraySize - 1).intValue = value;
        }

        /// <summary>
        /// 층의 벽을 켜고 끈다.
        /// so, ring, wallIndex(층 기준 칸 s와 다음 칸 사이)를 사용하며, 그 층의 벽 목록을 바꾼다.
        /// </summary>
        public static void ToggleWall(SerializedObject so, int ring, int wallIndex)
        {
            so.Update();
            ToggleInt(so.FindProperty("_layout._rings.Array.data[" + ring + "]._walls"), wallIndex);
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 층의 안쪽 길(뚫린 칸)을 켜고 끈다.
        /// so, ring, gapSector를 사용하며, 그 층의 뚫린 칸 목록을 바꾼다.
        /// </summary>
        public static void ToggleGap(SerializedObject so, int ring, int gapSector)
        {
            so.Update();
            ToggleInt(so.FindProperty("_layout._rings.Array.data[" + ring + "]._gaps"), gapSector);
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 노드를 새로 놓는다.
        /// so, kind, ring, sector(회전 노드는 층 기준, 고정 노드는 화면 기준), 날아갈 방향 direction을 사용하며, 노드 목록 끝에 더한다.
        /// </summary>
        public static void AddNode(SerializedObject so, RingNodeKind kind, int ring, int sector, RingFlyDirection direction)
        {
            so.Update();
            SerializedProperty nodes = so.FindProperty("_layout._nodes");
            nodes.arraySize++;
            SerializedProperty n = nodes.GetArrayElementAtIndex(nodes.arraySize - 1);
            n.FindPropertyRelative("_kind").enumValueIndex = (int)kind;
            n.FindPropertyRelative("_ring").intValue = ring;
            n.FindPropertyRelative("_sector").intValue = sector;
            n.FindPropertyRelative("_direction").enumValueIndex = (int)direction;
            n.FindPropertyRelative("_oneShot").boolValue = false;
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 노드를 지운다. 시작 노드가 지워지면 0번으로, 뒤 번호면 하나 당긴다.
        /// so, index를 사용하며, 노드 목록과 시작 노드를 바꾼다.
        /// </summary>
        public static void RemoveNode(SerializedObject so, int index)
        {
            so.Update();
            so.FindProperty("_layout._nodes").DeleteArrayElementAtIndex(index);
            SerializedProperty start = so.FindProperty("_layout._startNode");
            if (start.intValue == index) start.intValue = 0;
            else if (start.intValue > index) start.intValue--;
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 노드의 날아갈 방향을 바꾼다.
        /// so, index, direction을 사용하며, 그 노드의 방향 값을 바꾼다.
        /// </summary>
        public static void SetDirection(SerializedObject so, int index, RingFlyDirection direction)
        {
            so.Update();
            so.FindProperty("_layout._nodes.Array.data[" + index + "]._direction").enumValueIndex = (int)direction;
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 시작 노드를 정한다.
        /// so, index를 사용하며, 시작 노드 번호를 바꾼다.
        /// </summary>
        public static void SetStartNode(SerializedObject so, int index)
        {
            so.Update();
            so.FindProperty("_layout._startNode").intValue = index;
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 워프홀 한 쌍을 놓는다. 칸은 층 기준이다.
        /// so, 두 구멍의 층과 칸을 사용하며, 워프홀 목록 끝에 더한다.
        /// </summary>
        public static void AddWarp(SerializedObject so, int ringA, int sectorA, int ringB, int sectorB)
        {
            so.Update();
            SerializedProperty warps = so.FindProperty("_layout._warps");
            warps.arraySize++;
            SerializedProperty w = warps.GetArrayElementAtIndex(warps.arraySize - 1);
            w.FindPropertyRelative("_ringA").intValue = ringA;
            w.FindPropertyRelative("_sectorA").intValue = sectorA;
            w.FindPropertyRelative("_ringB").intValue = ringB;
            w.FindPropertyRelative("_sectorB").intValue = sectorB;
            so.ApplyModifiedProperties();
        }

        /// <summary>
        /// 워프홀 한 쌍을 지운다.
        /// so, index를 사용하며, 워프홀 목록을 바꾼다.
        /// </summary>
        public static void RemoveWarp(SerializedObject so, int index)
        {
            so.Update();
            so.FindProperty("_layout._warps").DeleteArrayElementAtIndex(index);
            so.ApplyModifiedProperties();
        }
    }
}
