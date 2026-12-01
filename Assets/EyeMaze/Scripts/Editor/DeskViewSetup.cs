using System.Linq;

using UnityEngine;

using UnityEditor;
using UnityEditor.SceneManagement;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 열린 씬에 책상에 앉은 1인칭 상담실 화면을 한 번 만들어 연결한다.
    /// 만든 뒤의 배치와 값은 제작자가 씬에서 고친다. 이미 책상 화면이 있으면 아무것도 하지 않는다.
    /// </summary>
    public static class DeskViewSetup
    {
        private const string MENU = "EyeMaze/책상 1인칭 상담실 만들기";
        private const string ART = "Assets/EyeMaze/Arts/Desk/";
        private const string TERMINAL_ART = "Assets/EyeMaze/Arts/Navigator/Nav_CommTerminal.png";
        private const float PIXELS_PER_UNIT = 30f;
        private const float SPACE_TILE_WIDTH = 260f / PIXELS_PER_UNIT;

        /// <summary>
        /// 메뉴가 켜질 조건을 확인한다.
        /// 열린 씬의 GameFlow와 DeskView를 사용하며, 흐름이 있고 책상 화면이 아직 없으면 true를 반환한다.
        /// </summary>
        [MenuItem(MENU, true)]
        private static bool CanCreate()
        {
            return !Application.isPlaying
                   && Object.FindAnyObjectByType<GameFlow>() != null
                   && Object.FindAnyObjectByType<DeskView>(FindObjectsInactive.Include) == null;
        }

        /// <summary>
        /// 책상 화면을 만들고 게임 흐름, 상담 손님, 옆모습 필드를 책상 화면에 맞게 바꾼다.
        /// 열린 씬의 GameFlow와 상담 케이스가 있는 FieldNPC를 사용하며, 씬에 오브젝트를 만들고 변경됨으로 표시한다.
        /// </summary>
        [MenuItem(MENU)]
        private static void Create()
        {
            GameFlow flow = Object.FindAnyObjectByType<GameFlow>();
            FieldNPC guest = Object.FindObjectsByType<FieldNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(n => GameFlow.FindCase(n) != null);
            if (guest == null)
            {
                EditorUtility.DisplayDialog("책상 화면", "상담 케이스가 연결된 손님(FieldNPC)을 찾지 못했다.", "확인");
                return;
            }

            PrepareArt();
            Undo.SetCurrentGroupName("책상 1인칭 상담실 만들기");
            int undoGroup = Undo.GetCurrentGroup();

            var flowSo = new SerializedObject(flow);
            var room = flowSo.FindProperty("_room").objectReferenceValue as FieldRoom;
            Transform sideField = room != null ? room.transform.parent : null;

            GameObject root = NewObject("책상 화면 (Desk View)", null, new Vector3(0f, -30f, 0f));
            DeskView view = Undo.AddComponent<DeskView>(root);

            Transform spaceLayer = NewObject("창밖 우주", root.transform, Vector3.zero).transform;
            Transform drift = NewObject("흐름", spaceLayer, new Vector3(0f, 1.833f, 0f)).transform;
            NewSprite("별 1", drift, Vector3.zero, Art("Desk_Space"), -60);
            NewSprite("별 2", drift, new Vector3(SPACE_TILE_WIDTH, 0f, 0f), Art("Desk_Space"), -60);

            Transform wallLayer = NewObject("벽", root.transform, Vector3.zero).transform;
            NewSprite("벽과 창", wallLayer, Vector3.zero, Art("Desk_Wall"), -50);
            NewSprite("유리 반사", wallLayer, new Vector3(0f, 1.833f, 0f), Art("Desk_Glass"), -49);

            Transform seatLayer = NewObject("손님 자리", root.transform, Vector3.zero).transform;
            NewSprite("의자", seatLayer, new Vector3(0f, -1.1f, 0f), Art("Desk_Chair"), -45);
            // 임시 초상화는 그림 가운데가 기준점이다. 머리가 창 아래쪽에 걸리고 가슴 아래가 책상에 가리게 둔다.
            SpriteRenderer guestSprite = NewSprite("손님 모습", seatLayer, new Vector3(0f, -0.36f, 0f), guest.Portrait, -40);
            guestSprite.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            // 임시 초상화에서 보는 사람 기준 오른쪽 눈 자리(그림 가운데 기준). 그림이 바뀌면 씬에서 옮긴다.
            Transform guestEye = NewObject("눈 자리", guestSprite.transform, new Vector3(0.79f, -0.35f, 0f)).transform;

            SpriteRenderer vignette = NewSprite("거짓말 순간 어둠", root.transform, new Vector3(0f, -0.8f, 0f), Art("Desk_Vignette"), -5);
            vignette.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
            vignette.color = new Color(1f, 1f, 1f, 0f);

            Transform deskLayer = NewObject("책상", root.transform, Vector3.zero).transform;
            NewSprite("책상 앞판", deskLayer, new Vector3(0f, -3.667f, 0f), Art("Desk_Table"), -20);
            Sprite terminalArt = AssetDatabase.LoadAllAssetsAtPath(TERMINAL_ART).OfType<Sprite>().FirstOrDefault();
            SpriteRenderer terminalSprite = NewSprite("호출 단말", deskLayer, new Vector3(3.8f, -3.1f, 0f), terminalArt, -19);
            DeskCallTerminal terminal = Undo.AddComponent<DeskCallTerminal>(terminalSprite.gameObject);
            var terminalSo = new SerializedObject(terminal);
            terminalSo.FindProperty("_guest").objectReferenceValue = guest;
            terminalSo.FindProperty("_displayName").stringValue = "호출 단말";
            terminalSo.FindProperty("_blocks").boolValue = false;
            terminalSo.ApplyModifiedProperties();

            // 손님은 얼굴 자리로 옮겨 눈으로 다가가는 줌의 목표가 되게 하고, 옆모습 캡슐 그림은 끈다.
            Undo.SetTransformParent(guest.transform, seatLayer, "손님 옮기기");
            Undo.RecordObject(guest.transform, "손님 옮기기");
            guest.transform.localPosition = new Vector3(0f, -0.8f, 0f);
            foreach (LineRenderer lr in guest.GetComponentsInChildren<LineRenderer>(true))
            {
                Undo.RecordObject(lr, "손님 옆모습 끄기");
                lr.enabled = false;
            }
            var guestSo = new SerializedObject(guest);
            guestSo.FindProperty("_appearsLater").boolValue = true;
            guestSo.FindProperty("_seatPoint").objectReferenceValue = null;
            guestSo.FindProperty("_body").objectReferenceValue = null;
            guestSo.FindProperty("_inner").objectReferenceValue = null;
            guestSo.FindProperty("_marker").objectReferenceValue = null;
            guestSo.ApplyModifiedProperties();

            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("_camera").objectReferenceValue = flow.Cam;
            SetLayers(viewSo.FindProperty("_layers"), (spaceLayer, 0.15f), (wallLayer, 0.3f), (seatLayer, 0.55f), (deskLayer, 1f));
            viewSo.FindProperty("_spaceDrift").objectReferenceValue = drift;
            viewSo.FindProperty("_driftWrap").floatValue = SPACE_TILE_WIDTH;
            viewSo.FindProperty("_guest").objectReferenceValue = guest;
            viewSo.FindProperty("_guestSprite").objectReferenceValue = guestSprite;
            viewSo.FindProperty("_guestEye").objectReferenceValue = guestEye;
            viewSo.FindProperty("_vignette").objectReferenceValue = vignette;
            viewSo.FindProperty("_talkCamOffset").vector2Value = new Vector2(0f, -0.5f);
            SetHotspots(viewSo.FindProperty("_hotspots"), (terminal, terminalSprite), (guest, guestSprite));
            viewSo.ApplyModifiedProperties();

            // 시작 만남을 끄고 책상 화면을 연결해 필드 상태로 시작하게 한다.
            flowSo.FindProperty("_deskView").objectReferenceValue = view;
            flowSo.FindProperty("_startEncounterNpc").objectReferenceValue = null;
            flowSo.FindProperty("_state").enumValueIndex = (int)GameFlow.State.Field;
            flowSo.ApplyModifiedProperties();

            if (sideField != null && sideField != root.transform)
            {
                Undo.RecordObject(sideField.gameObject, "옆모습 필드 끄기");
                sideField.gameObject.SetActive(false);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
        }

        /// <summary>
        /// 책상 화면 그림의 가져오기 설정을 도트 스프라이트로 맞춘다.
        /// ART 폴더의 PNG를 사용하며, 설정이 다르면 고쳐서 다시 가져온다.
        /// </summary>
        private static void PrepareArt()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ART.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = PIXELS_PER_UNIT;
                // 어둠 그림만 가장자리가 부드럽게 번지도록 Bilinear로 둔다.
                imp.filterMode = path.EndsWith("Desk_Vignette.png") ? FilterMode.Bilinear : FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
        }

        /// <summary>
        /// 책상 화면 그림 하나를 불러온다.
        /// name(확장자 없는 파일 이름)을 사용하며, 찾은 Sprite 또는 null을 반환한다.
        /// </summary>
        private static Sprite Art(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(ART + name + ".png");
        }

        /// <summary>
        /// 빈 오브젝트를 만든다.
        /// name, parent, localPosition을 사용하며, Undo에 등록한 새 GameObject를 반환한다.
        /// </summary>
        private static GameObject NewObject(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "책상 화면 만들기");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        /// <summary>
        /// 스프라이트 그림 오브젝트를 만든다.
        /// name, parent, localPosition, sprite, order(그리는 순서)를 사용하며, 새 SpriteRenderer를 반환한다.
        /// </summary>
        private static SpriteRenderer NewSprite(string name, Transform parent, Vector3 localPosition, Sprite sprite, int order)
        {
            var sr = NewObject(name, parent, localPosition).AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>
        /// 패럴랙스 레이어 목록을 채운다.
        /// list와 (레이어, 비중) 쌍을 사용하며, 목록 속성을 바꾼다.
        /// </summary>
        private static void SetLayers(SerializedProperty list, params (Transform target, float weight)[] layers)
        {
            list.arraySize = layers.Length;
            for (int i = 0; i < layers.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("_target").objectReferenceValue = layers[i].target;
                e.FindPropertyRelative("_weight").floatValue = layers[i].weight;
            }
        }

        /// <summary>
        /// 고를 수 있는 대상 목록을 채운다.
        /// list와 (대상, 영역 그림) 쌍을 사용하며, 목록 속성을 바꾼다.
        /// </summary>
        private static void SetHotspots(SerializedProperty list, params (FieldInteractable target, Renderer area)[] spots)
        {
            list.arraySize = spots.Length;
            for (int i = 0; i < spots.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("_target").objectReferenceValue = spots[i].target;
                e.FindPropertyRelative("_area").objectReferenceValue = spots[i].area;
            }
        }
    }
}
