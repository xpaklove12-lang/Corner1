using System.Linq;

using UnityEngine;

using UnityEditor;
using UnityEditor.SceneManagement;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 열린 씬의 항로 관리자 상담 뒤에 이어지는 반란 미로 상담을 한 번 만들어 연결한다.
    /// 첫 상담 케이스를 본떠 새 상담 케이스, 층마다 파편 묶음, 캡슐 배치도 퍼즐을 만든다. 만든 뒤의 배치와 값은 제작자가 씬에서 고친다.
    /// </summary>
    public static class NavigatorMutinySetup
    {
        private const string MENU = "EyeMaze/항로 관리자 반란 미로 만들기";
        private const string FIRST_CSV = "Navigator_Day1";
        private const string MUTINY_CSV_PATH = "Assets/EyeMaze/Data/Dialogue/Navigator_Day1_Mutiny.csv";
        private const string CASE_NAME = "상담 2 · 항로 관리자 (반란)";
        private const string GROUP_NAME = "파편 · 항로 관리자 (반란)";
        private const string PUZZLE_NAME = "층 맞추기 퍼즐 · 캡슐 배치도";
        private const int MAZE_SEED = 11;

        /// <summary>새로 놓을 파편 하나의 층, 칸, 플래그, 색.</summary>
        private readonly struct FragmentSpec
        {
            public readonly int Layer;
            public readonly string Title;
            public readonly string Flag;
            public readonly int Ring;
            public readonly int Sector;
            public readonly Color Color;
            public readonly bool Puzzle;

            /// <summary>
            /// 파편 하나의 설정을 만든다.
            /// layer, title, flag, ring, sector, color, puzzle을 사용하며, 각 필드를 채운다.
            /// </summary>
            public FragmentSpec(int layer, string title, string flag, int ring, int sector, Color color, bool puzzle = false)
            {
                Layer = layer;
                Title = title;
                Flag = flag;
                Ring = ring;
                Sector = sector;
                Color = color;
                Puzzle = puzzle;
            }
        }

        // 1층은 기록(회색과 종이색), 2층은 경보(붉은색), 3층은 캡슐(차가운 파랑) 톤이다.
        private static readonly FragmentSpec[] FRAGMENTS =
        {
            new FragmentSpec(0, "출발 화물 목록", "nav2_cargo_list", 1, 10, new Color(0.82f, 0.78f, 0.66f, 1f)),
            new FragmentSpec(0, "폭발 지점 기록", "nav2_blast_sites", 1, 3, new Color(0.66f, 0.66f, 0.7f, 1f)),
            new FragmentSpec(1, "명단에 없는 캡슐", "nav2_unlisted_capsule", 2, 8, new Color(1f, 0.32f, 0.26f, 1f)),
            new FragmentSpec(1, "수술 경과 기록", "nav2_surgery_log", 2, 13, new Color(0.95f, 0.5f, 0.38f, 1f)),
            new FragmentSpec(2, "회사의 명령문", "nav2_company_order", 4, 4, new Color(0.55f, 0.72f, 1f, 1f)),
            new FragmentSpec(2, "응답 없음", "nav2_no_reply", 5, 12, new Color(0.45f, 0.6f, 0.95f, 1f)),
            new FragmentSpec(2, "작은 캡슐", "nav2_small_capsule", 5, 3, new Color(0.72f, 0.86f, 1f, 1f)),
            new FragmentSpec(2, "깨워진 한 사람", "nav2_woken_one", 5, 8, new Color(0.88f, 0.95f, 1f, 1f), true),
        };

        private static readonly string[] GATE_FLAGS = { "nav2_gate_1", "nav2_gate_2", "nav2_gate_3" };

        /// <summary>
        /// 메뉴가 켜질 조건을 확인한다.
        /// 열린 씬의 상담 케이스를 사용하며, 항로 관리자 첫 상담이 있고 반란 상담이 아직 없으면 true를 반환한다.
        /// </summary>
        [MenuItem(MENU, true)]
        private static bool CanCreate()
        {
            ClientCase[] cases = AllCases();
            return !Application.isPlaying
                   && cases.Any(c => CsvName(c) == FIRST_CSV)
                   && !cases.Any(c => CsvName(c) == System.IO.Path.GetFileNameWithoutExtension(MUTINY_CSV_PATH));
        }

        /// <summary>
        /// 첫 상담을 본떠 반란 미로 상담을 만들고, 첫 상담의 진짜 엔딩 뒤에 이어지도록 연결한다.
        /// 열린 씬의 항로 관리자 첫 상담, 그 파편과 퍼즐, 반란 대화 CSV를 사용하며, 씬에 오브젝트를 만들고 변경됨으로 표시한다.
        /// </summary>
        [MenuItem(MENU)]
        private static void Create()
        {
            ClientCase first = AllCases().First(c => CsvName(c) == FIRST_CSV);
            var csv = AssetDatabase.LoadAssetAtPath<TextAsset>(MUTINY_CSV_PATH);
            MemoryFragment template = first.Fragments().FirstOrDefault();
            // 파편 퍼즐 칸이 공통 바탕이 되어 고리 퍼즐이 붙은 파편만 고름
            MemoryFragment puzzleSource = first.Fragments().FirstOrDefault(f => f.Puzzle is RingPuzzle);
            if (csv == null || template == null || puzzleSource == null || first.FragmentGroups.Count < 3)
            {
                EditorUtility.DisplayDialog("반란 미로", "반란 대화 CSV, 첫 상담의 파편 묶음 셋, 층 맞추기 퍼즐이 붙은 파편이 모두 있어야 한다.", "확인");
                return;
            }

            Undo.SetCurrentGroupName("항로 관리자 반란 미로 만들기");
            int undoGroup = Undo.GetCurrentGroup();

            ClientCase mutiny = CreateCase(first, csv);
            // 공통 바탕 칸을 고리 퍼즐로 바꿔 읽음
            RingPuzzle puzzle = CreatePuzzle((RingPuzzle)puzzleSource.Puzzle);
            GameObject[] groups = new GameObject[3];
            for (int layer = 0; layer < groups.Length; layer++)
                groups[layer] = CreateGroup(first.FragmentGroups[layer]);
            foreach (FragmentSpec spec in FRAGMENTS)
                CreateFragment(template, groups[spec.Layer].transform, spec, spec.Puzzle ? puzzle : null);

            var caseSo = new SerializedObject(mutiny);
            SerializedProperty list = caseSo.FindProperty("_fragmentGroups");
            list.arraySize = groups.Length;
            for (int i = 0; i < groups.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = groups[i];
            caseSo.ApplyModifiedPropertiesWithoutUndo();

            var firstSo = new SerializedObject(first);
            firstSo.FindProperty("_continueCase").objectReferenceValue = mutiny;
            firstSo.FindProperty("_continueEnding").stringValue = EndingScript.TRUTH;
            firstSo.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(first.gameObject.scene);
            Selection.activeGameObject = mutiny.gameObject;
        }

        /// <summary>
        /// 첫 상담의 설정을 그대로 옮긴 새 상담 케이스를 만들고 반란 미로에 맞게 고친다.
        /// first(본뜰 상담)와 csv(반란 대화)를 사용하며, Undo에 등록한 새 ClientCase를 반환한다.
        /// </summary>
        private static ClientCase CreateCase(ClientCase first, TextAsset csv)
        {
            var go = new GameObject(CASE_NAME);
            Undo.RegisterCreatedObjectUndo(go, "반란 상담 만들기");
            go.transform.SetParent(first.transform.parent, false);
            var mutiny = go.AddComponent<ClientCase>();
            EditorUtility.CopySerialized(first, mutiny);

            var so = new SerializedObject(mutiny);
            so.FindProperty("_order").intValue = first.Order + 1;
            so.FindProperty("_dialogueCsv").objectReferenceValue = csv;
            so.FindProperty("_mazeSeed").intValue = MAZE_SEED;
            SerializedProperty gates = so.FindProperty("_gateFlags");
            gates.arraySize = GATE_FLAGS.Length;
            for (int i = 0; i < GATE_FLAGS.Length; i++) gates.GetArrayElementAtIndex(i).stringValue = GATE_FLAGS[i];
            so.FindProperty("_continueCase").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            return mutiny;
        }

        /// <summary>
        /// 원래 퍼즐의 설정을 옮긴 새 층 맞추기 퍼즐을 같은 자리에 만들고 캡슐 배치도로 채운다.
        /// source(본뜰 퍼즐)를 사용하며, Undo에 등록한 새 RingPuzzle을 반환한다.
        /// </summary>
        private static RingPuzzle CreatePuzzle(RingPuzzle source)
        {
            var go = new GameObject(PUZZLE_NAME);
            Undo.RegisterCreatedObjectUndo(go, "캡슐 배치도 퍼즐 만들기");
            go.transform.SetParent(source.transform.parent, false);
            go.transform.localPosition = source.transform.localPosition;
            go.transform.localRotation = source.transform.localRotation;
            go.transform.localScale = source.transform.localScale;
            var puzzle = go.AddComponent<RingPuzzle>();
            EditorUtility.CopySerialized(source, puzzle);
            puzzle.FillCapsuleMap();
            EditorUtility.SetDirty(puzzle);
            return puzzle;
        }

        /// <summary>
        /// 첫 상담의 층 파편 묶음과 같은 자리에 반란 미로의 파편 묶음을 만든다. 상담을 불러올 때 켜지도록 처음에는 꺼 둔다.
        /// source(같은 층의 첫 상담 묶음)를 사용하며, Undo에 등록한 새 GameObject를 반환한다.
        /// </summary>
        private static GameObject CreateGroup(GameObject source)
        {
            var go = new GameObject(GROUP_NAME);
            Undo.RegisterCreatedObjectUndo(go, "반란 파편 묶음 만들기");
            go.transform.SetParent(source.transform.parent, false);
            go.transform.localPosition = source.transform.localPosition;
            go.transform.localRotation = source.transform.localRotation;
            go.transform.localScale = source.transform.localScale;
            go.SetActive(false);
            return go;
        }

        /// <summary>
        /// 본뜰 파편을 복제해 묶음 아래에 놓고 반란 미로의 플래그, 칸, 색, 퍼즐로 바꾼다.
        /// template, parent, spec, puzzle을 사용하며, 새 파편 오브젝트를 만든다.
        /// </summary>
        private static void CreateFragment(MemoryFragment template, Transform parent, FragmentSpec spec, RingPuzzle puzzle)
        {
            GameObject go = Object.Instantiate(template.gameObject, parent, false);
            Undo.RegisterCreatedObjectUndo(go, "반란 파편 만들기");
            go.name = "기억 조각 · " + spec.Title;
            var so = new SerializedObject(go.GetComponent<MemoryFragment>());
            so.FindProperty("_title").stringValue = "";
            so.FindProperty("_text").stringValue = "";
            so.FindProperty("_ring").intValue = spec.Ring;
            so.FindProperty("_sector").intValue = spec.Sector;
            so.FindProperty("_collected").boolValue = false;
            so.FindProperty("_flag").stringValue = spec.Flag;
            so.FindProperty("_appearAfter").stringValue = "";
            so.FindProperty("_puzzle").objectReferenceValue = puzzle;
            so.FindProperty("_color").colorValue = spec.Color;
            so.FindProperty("_seenSprite").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 열린 씬의 상담 케이스를 모두 찾는다.
        /// 입력값은 없으며, 꺼진 것을 포함한 ClientCase 배열을 반환한다.
        /// </summary>
        private static ClientCase[] AllCases()
        {
            return Object.FindObjectsByType<ClientCase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        /// <summary>
        /// 상담 케이스에 연결된 대화 CSV의 이름을 구한다.
        /// c를 사용하며, 확장자 없는 파일 이름 또는 (없으면) 빈 문자열을 반환한다.
        /// </summary>
        private static string CsvName(ClientCase c)
        {
            return c.DialogueCsv != null ? c.DialogueCsv.name : "";
        }
    }
}
