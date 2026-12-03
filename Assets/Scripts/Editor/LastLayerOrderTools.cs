using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEngine;

using UnityEditor;
using UnityEditor.SceneManagement;

namespace EyeMaze.EditorTools
{
    /// <summary>마지막 층 순서가 정해진 손님마다 순서를 지키는 마지막 층 구조 씨앗을 골라 넣는 메뉴.</summary>
    public static class LastLayerOrderTools
    {
        private const string MENU = "EyeMaze/마지막 층 순서 구조 고르기";
        private const int POOL_SIZE = 50;
        private const int FIRST_SEED = 1;
        private const int TRIES = 20000;

        /// <summary>
        /// 메뉴에서 구조 고르기를 실행하고 결과를 콘솔에 적는다.
        /// 입력값은 없으며, 열린 씬의 손님 설정을 바꾼다.
        /// </summary>
        [MenuItem(MENU)]
        private static void PickFromMenu()
        {
            Debug.Log(PickAll());
        }

        /// <summary>
        /// 메뉴를 쓸 수 있는지 본다.
        /// 입력값은 없으며, 에디트 모드면 true를 반환한다.
        /// </summary>
        [MenuItem(MENU, true)]
        private static bool CanPick()
        {
            return !Application.isPlaying;
        }

        /// <summary>
        /// 열린 씬에서 마지막 층 순서가 적힌 손님마다 순서를 지키는 구조 씨앗을 POOL_SIZE개 골라 넣는다.
        /// 입구 칸마다 고르게 나눠 담아, 문을 연 자리에 입구를 둬야 할 때도 고를 구조가 남게 한다.
        /// 손님의 순서 플래그, 파편 자리, 홍채 무늬, 미로 생성 설정을 사용하며, 손님의 구조 씨앗 목록을 바꾸고 결과 요약을 반환한다.
        /// </summary>
        public static string PickAll()
        {
            var log = new StringBuilder("[마지막 층 순서 구조]\n");
            IrisMaze maze = Object.FindFirstObjectByType<IrisMaze>(FindObjectsInactive.Include);
            if (maze == null) return log.Append("열린 씬에 미로가 없다.").ToString();
            int layer = maze.LayerCount - 1;
            foreach (ClientCase c in Object.FindObjectsByType<ClientCase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c.LastLayerOrder == null || c.LastLayerOrder.Length == 0) continue;
                List<Vector2Int> cells = OrderedCells(c, maze, layer, log);
                if (cells == null) continue;
                int abyssGateAfter = string.IsNullOrEmpty(c.AbyssGateAfter) ? -1 : System.Array.IndexOf(c.LastLayerOrder, c.AbyssGateAfter);
                if (!string.IsNullOrEmpty(c.AbyssGateAfter) && abyssGateAfter < 0)
                {
                    log.AppendLine($"{c.name}: 빨간 문 앞 파편 '{c.AbyssGateAfter}'가 순서 목록에 없다.");
                    continue;
                }

                // 디렉터가 미로를 만들 때와 같은 무늬 설정으로 따진다.
                maze.SetPatternSheets(c.IrisPattern);
                maze.ComplexityStages = c.Fragments().Count;
                List<(int seed, int gate)> found = maze.FindOrderedLayerSeeds(layer, cells, abyssGateAfter, FIRST_SEED, TRIES);
                // 맞는 구조가 없으면 있던 씨앗을 지우지 않고 그대로 둔다.
                if (found.Count == 0)
                {
                    log.AppendLine($"{c.name}: {TRIES}개 중 순서를 지키는 구조가 없다. 있던 씨앗 {c.LastLayerSeeds.Length}개를 그대로 둔다.");
                    continue;
                }
                int[] picked = SpreadByGate(found, POOL_SIZE);

                var so = new SerializedObject(c);
                SerializedProperty seeds = so.FindProperty("_lastLayerSeeds");
                seeds.arraySize = picked.Length;
                for (int i = 0; i < picked.Length; i++) seeds.GetArrayElementAtIndex(i).intValue = picked[i];
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(c.gameObject.scene);

                string perGate = string.Join(" ", found.GroupBy(f => f.gate).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"));
                log.AppendLine($"{c.name}: {TRIES}개 중 {found.Count}개가 순서를 지킴, {picked.Length}개를 넣음. 입구 칸별 후보 수 {perGate}");
            }
            return log.ToString();
        }

        /// <summary>
        /// 손님의 순서 플래그마다 파편을 찾아 (고리, 칸) 자리로 바꾼다. 파편이 없거나 마지막 층이 아니면 log에 적고 null을 반환한다.
        /// c, maze, layer, log를 사용하며, 순서대로의 칸 목록을 반환한다.
        /// </summary>
        private static List<Vector2Int> OrderedCells(ClientCase c, IrisMaze maze, int layer, StringBuilder log)
        {
            var cells = new List<Vector2Int>();
            List<MemoryFragment> fragments = c.Fragments();
            foreach (string flag in c.LastLayerOrder)
            {
                MemoryFragment f = fragments.FirstOrDefault(x => x.Flag == flag);
                if (f == null)
                {
                    log.AppendLine($"{c.name}: 순서 플래그 '{flag}'의 파편이 없다.");
                    return null;
                }
                if (maze.LayerOfRing(f.Ring) != layer)
                {
                    log.AppendLine($"{c.name}: '{flag}' 파편이 마지막 층에 있지 않다 (고리 {f.Ring}).");
                    return null;
                }
                // 게임과 같이 칸 번호를 칸 수 안으로 돌려 쓴다.
                cells.Add(new Vector2Int(f.Ring, maze.Mod(f.Sector)));
            }
            return cells;
        }

        /// <summary>
        /// 순서를 지키는 구조를 입구 칸마다 돌아가며 하나씩 담아 count개를 고른다.
        /// found(씨앗과 입구 칸)와 count를 사용하며, 고른 씨앗 배열을 반환한다.
        /// </summary>
        private static int[] SpreadByGate(List<(int seed, int gate)> found, int count)
        {
            List<List<int>> groups = found.GroupBy(f => f.gate).OrderBy(g => g.Key).Select(g => g.Select(f => f.seed).ToList()).ToList();
            var picked = new List<int>();
            for (int round = 0; picked.Count < count && groups.Any(g => g.Count > round); round++)
            {
                foreach (List<int> g in groups)
                {
                    if (picked.Count >= count) break;
                    if (g.Count > round) picked.Add(g[round]);
                }
            }
            return picked.ToArray();
        }
    }
}
