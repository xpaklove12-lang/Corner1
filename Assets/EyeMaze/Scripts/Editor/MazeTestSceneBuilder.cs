using System.IO;

using UnityEngine;

using UnityEditor;
using UnityEditor.SceneManagement;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 홍채 자리, 떠돌기, 플레이어를 따라가며 미로를 비추는 홍채를 비교하는 미로 실험 씬을 한 번 만든다. 이미 있으면 덮어쓰지 않는다.
    /// 만든 뒤의 배치와 값은 씬에서 직접 고친다.
    /// </summary>
    public static class MazeTestSceneBuilder
    {
        private const string SCENE_PATH = "Assets/Scenes/MAZETEST_DIFF.unity";
        private const string LINE_MATERIAL_PATH = "Assets/EyeMaze/Materials/EyeLine.mat";
        private const string SCLERA_MATERIAL_PATH = "Assets/EyeMaze/Materials/EyeScleraStencil.mat";
        private const string IRIS_MATERIAL_PATH = "Assets/EyeMaze/Materials/EyeIrisMasked.mat";
        private const int LASH_COUNT = 7;
        private const float EYE_SPACING_X = 14f;
        private const float EYE_SPACING_Y = 11f;
        private const int EYE_COLUMNS = 3;
        private const string WINDOW_MATERIAL_PATH = "Assets/EyeMaze/Materials/EyeIrisWindow.mat";
        private const string IN_WINDOW_MATERIAL_PATH = "Assets/EyeMaze/Materials/EyeMazeInWindow.mat";
        private const float WINDOW_MAZE_OUTER_RADIUS = 4.4f;
        private const float WINDOW_SCLERA_WIDTH = 13f;
        private const float WINDOW_SCLERA_HEIGHT = 9.4f;
        private const float WINDOW_RADIUS = 3.4f;

        /// <summary>실험 씬에 놓을 눈 하나의 처음 값.</summary>
        private readonly struct EyeSetting
        {
            public EyeSetting(string name, Vector2 irisPosition, int seed, bool drift = false, Vector2 driftRange = default, float driftSpeed = 0f, bool window = false)
            {
                Window = window;
                Name = name;
                IrisPosition = irisPosition;
                Seed = seed;
                Drift = drift;
                DriftRange = driftRange;
                DriftSpeed = driftSpeed;
            }

            public string Name { get; }
            public Vector2 IrisPosition { get; }
            public int Seed { get; }
            public bool Drift { get; }
            public Vector2 DriftRange { get; }
            public float DriftSpeed { get; }
            public bool Window { get; }
        }

        /// <summary>
        /// 다섯 눈을 배치한 실험 씬을 만들어 저장한다. 파일이 이미 있으면 알리고 멈춘다.
        /// SCENE_PATH와 LINE_MATERIAL_PATH를 사용하며, 새 씬 파일을 만들고 연다.
        /// </summary>
        [MenuItem("EyeMaze/테스트 씬 MAZETEST_DIFF 만들기")]
        public static void Build()
        {
            if (File.Exists(SCENE_PATH))
            {
                EditorUtility.DisplayDialog("MAZETEST_DIFF", SCENE_PATH + " 이 이미 있다. 덮어쓰지 않는다.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateScene();
        }

        /// <summary>
        /// 열린 씬을 묻지 않고 닫은 뒤 다섯 눈을 배치한 실험 씬을 만들어 SCENE_PATH에 저장한다.
        /// LINE_MATERIAL_PATH의 재질을 사용하며, 새 씬 파일을 만들고 연다.
        /// </summary>
        private static void CreateScene()
        {
            Material line = AssetDatabase.LoadAssetAtPath<Material>(LINE_MATERIAL_PATH);
            Material sclera = AssetDatabase.LoadAssetAtPath<Material>(SCLERA_MATERIAL_PATH);
            Material iris = AssetDatabase.LoadAssetAtPath<Material>(IRIS_MATERIAL_PATH);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 12.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            EyeSetting[] settings =
            {
                new EyeSetting("A 기준", Vector2.zero, 7),
                new EyeSetting("B 비켜 둔 홍채", new Vector2(1.2f, -0.5f), 11),
                new EyeSetting("C 떠도는 홍채", Vector2.zero, 23, true, new Vector2(1.2f, 0.6f), 0.1f),
                new EyeSetting("D 위로 비켜 떠도는 홍채", new Vector2(-0.8f, 0.8f), 41, true, new Vector2(0.8f, 0.8f), 0.2f),
                new EyeSetting("E 미로를 비추는 홍채", Vector2.zero, 53, window: true),
            };

            var controllerObject = new GameObject("미로 실험 조작 (Maze Test)");
            MazeTestController controller = controllerObject.AddComponent<MazeTestController>();
            var eyes = new MazeTestController.TestEye[settings.Length];
            for (int i = 0; i < settings.Length; i++)
            {
                var position = new Vector3((i % EYE_COLUMNS - 1) * EYE_SPACING_X, (0.5f - i / EYE_COLUMNS) * EYE_SPACING_Y, 0f);
                eyes[i] = settings[i].Window
                    ? BuildWindowEye(settings[i], position, line, sclera)
                    : BuildEye(settings[i], position, line, sclera, iris, i);
            }
            controller.Eyes = eyes;
            controller.StartEye = eyes.Length - 1;
            EditorUtility.SetDirty(controller);

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SCENE_PATH);
        }

        /// <summary>
        /// 흰자, 눈꺼풀, 속눈썹과 홍채 묶음(홍채 바탕, 테두리, 미로, 동공)을 가진 눈 하나를 만든다.
        /// 흰자는 스텐실에 표시를 쓰는 재질, 홍채 묶음은 그 표시 안에만 그리는 재질, 눈꺼풀과 속눈썹은 일반 선 재질을 쓴다.
        /// setting, position, 세 재질, noiseSeed를 사용하며, 조작 연결을 담은 TestEye를 반환한다.
        /// </summary>
        private static MazeTestController.TestEye BuildEye(EyeSetting setting, Vector3 position, Material lineMaterial, Material scleraMaterial, Material irisMaterial, int noiseSeed)
        {
            var eyeObject = new GameObject("눈 (Eye) " + setting.Name);
            eyeObject.transform.position = position;
            EyeVisual eye = eyeObject.AddComponent<EyeVisual>();

            LineRenderer sclera = CreateLine("흰자", eyeObject.transform, scleraMaterial, 0);
            LineRenderer upperLid = CreateLine("윗눈꺼풀", eyeObject.transform, lineMaterial, 2);
            var lashes = new LineRenderer[LASH_COUNT];
            for (int i = 0; i < LASH_COUNT; i++) lashes[i] = CreateLine("속눈썹 " + (i + 1), eyeObject.transform, lineMaterial, 2);

            var irisObject = new GameObject("홍채 묶음 (Iris)");
            irisObject.transform.SetParent(eyeObject.transform, false);
            irisObject.transform.localPosition = setting.IrisPosition;
            LineRenderer irisDisc = CreateLine("홍채", irisObject.transform, irisMaterial, 8);
            LineRenderer irisRim = CreateLine("홍채 테두리", irisObject.transform, irisMaterial, 0);

            var mazeObject = new GameObject("미로 (Iris Maze)");
            mazeObject.transform.SetParent(irisObject.transform, false);
            IrisMaze maze = mazeObject.AddComponent<IrisMaze>();
            var mazeSo = new SerializedObject(maze);
            mazeSo.FindProperty("_lineMaterial").objectReferenceValue = irisMaterial;
            mazeSo.FindProperty("_wallWidth").floatValue = 0.06f;
            mazeSo.FindProperty("_wallColorBase").colorValue = Color.white;
            mazeSo.ApplyModifiedPropertiesWithoutUndo();

            for (int i = 0; i < maze.LayerCount; i++)
            {
                var layerObject = new GameObject("층 " + (i + 1));
                layerObject.transform.SetParent(mazeObject.transform, false);
                var layerSo = new SerializedObject(layerObject.AddComponent<MazeLayer>());
                layerSo.FindProperty("_index").intValue = i;
                layerSo.FindProperty("_displayName").stringValue = "층 " + (i + 1);
                layerSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var gazeObject = new GameObject("시선 (Gaze)");
            gazeObject.transform.SetParent(mazeObject.transform, false);
            GazeCursor gaze = gazeObject.AddComponent<GazeCursor>();
            var gazeSo = new SerializedObject(gaze);
            gazeSo.FindProperty("_line").objectReferenceValue = Shapes.Ensure(gazeObject, irisMaterial, 8);
            gazeSo.ApplyModifiedPropertiesWithoutUndo();

            var pupilObject = new GameObject("동공 (Pupil)");
            pupilObject.transform.SetParent(irisObject.transform, false);
            Pupil pupil = pupilObject.AddComponent<Pupil>();
            var pupilSo = new SerializedObject(pupil);
            pupilSo.FindProperty("_line").objectReferenceValue = Shapes.Ensure(pupilObject, irisMaterial, 8);
            pupilSo.FindProperty("_catchlight").objectReferenceValue = CreateLine("반사광", pupilObject.transform, irisMaterial, 8);
            pupilSo.ApplyModifiedPropertiesWithoutUndo();

            var eyeSo = new SerializedObject(eye);
            eyeSo.FindProperty("_maze").objectReferenceValue = maze;
            eyeSo.FindProperty("_sclera").objectReferenceValue = sclera;
            eyeSo.FindProperty("_irisDisc").objectReferenceValue = irisDisc;
            eyeSo.FindProperty("_irisRim").objectReferenceValue = irisRim;
            eyeSo.FindProperty("_upperLid").objectReferenceValue = upperLid;
            SerializedProperty lashProperty = eyeSo.FindProperty("_lashes");
            lashProperty.arraySize = LASH_COUNT;
            for (int i = 0; i < LASH_COUNT; i++) lashProperty.GetArrayElementAtIndex(i).objectReferenceValue = lashes[i];
            eyeSo.ApplyModifiedPropertiesWithoutUndo();

            IrisDrift drift = irisObject.AddComponent<IrisDrift>();
            var driftSo = new SerializedObject(drift);
            driftSo.FindProperty("_eye").objectReferenceValue = eye;
            driftSo.FindProperty("_driftEnabled").boolValue = setting.Drift;
            if (setting.Drift)
            {
                driftSo.FindProperty("_driftRange").vector2Value = setting.DriftRange;
                driftSo.FindProperty("_driftSpeed").floatValue = setting.DriftSpeed;
            }
            driftSo.FindProperty("_noiseSeed").floatValue = noiseSeed * 13.7f;
            driftSo.ApplyModifiedPropertiesWithoutUndo();

            maze.Generate(setting.Seed);
            gaze.SnapTo(0, 4);

            var testEye = new MazeTestController.TestEye();
            testEye.Setup(eye, maze, gaze);
            return testEye;
        }

        /// <summary>
        /// 흰자 전체에 고정된 미로와 그 미로를 비추며 플레이어를 따라가는 홍채 창을 가진 눈을 만든다.
        /// 눈 윤곽, 미로, 동공, 홍채 창을 형제로 두어 홍채 창만 움직이게 한다. 동공은 미로 가운데 목표로 고정하고 항상 보이게 그린다.
        /// 미로 선과 시선은 홍채 창 안에만 그린다.
        /// setting, position, lineMaterial, scleraMaterial을 사용하며, 조작 연결을 담은 TestEye를 반환한다.
        /// </summary>
        private static MazeTestController.TestEye BuildWindowEye(EyeSetting setting, Vector3 position, Material lineMaterial, Material scleraMaterial)
        {
            Material windowMaterial = AssetDatabase.LoadAssetAtPath<Material>(WINDOW_MATERIAL_PATH);
            Material inWindowMaterial = AssetDatabase.LoadAssetAtPath<Material>(IN_WINDOW_MATERIAL_PATH);

            var root = new GameObject("눈 " + setting.Name);
            root.transform.position = position;

            var eyeObject = new GameObject("눈 윤곽 (Eye)");
            eyeObject.transform.SetParent(root.transform, false);
            EyeVisual eye = eyeObject.AddComponent<EyeVisual>();
            LineRenderer sclera = CreateLine("흰자", eyeObject.transform, scleraMaterial, 0);
            LineRenderer upperLid = CreateLine("윗눈꺼풀", eyeObject.transform, lineMaterial, 2);
            var lashes = new LineRenderer[LASH_COUNT];
            for (int i = 0; i < LASH_COUNT; i++) lashes[i] = CreateLine("속눈썹 " + (i + 1), eyeObject.transform, lineMaterial, 2);

            var mazeObject = new GameObject("미로 (Iris Maze)");
            mazeObject.transform.SetParent(root.transform, false);
            IrisMaze maze = mazeObject.AddComponent<IrisMaze>();
            var mazeSo = new SerializedObject(maze);
            mazeSo.FindProperty("_lineMaterial").objectReferenceValue = inWindowMaterial;
            mazeSo.FindProperty("_outerRadius").floatValue = WINDOW_MAZE_OUTER_RADIUS;
            mazeSo.FindProperty("_wallWidth").floatValue = 0.06f;
            mazeSo.FindProperty("_wallColorBase").colorValue = Color.white;
            mazeSo.FindProperty("_shapeEye").objectReferenceValue = eye;
            mazeSo.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < maze.LayerCount; i++)
            {
                var layerObject = new GameObject("층 " + (i + 1));
                layerObject.transform.SetParent(mazeObject.transform, false);
                var layerSo = new SerializedObject(layerObject.AddComponent<MazeLayer>());
                layerSo.FindProperty("_index").intValue = i;
                layerSo.FindProperty("_displayName").stringValue = "층 " + (i + 1);
                layerSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var gazeObject = new GameObject("시선 (Gaze)");
            gazeObject.transform.SetParent(mazeObject.transform, false);
            GazeCursor gaze = gazeObject.AddComponent<GazeCursor>();
            var gazeSo = new SerializedObject(gaze);
            gazeSo.FindProperty("_line").objectReferenceValue = Shapes.Ensure(gazeObject, inWindowMaterial, 8);
            gazeSo.ApplyModifiedPropertiesWithoutUndo();

            var windowObject = new GameObject("홍채 (Iris Window)");
            windowObject.transform.SetParent(root.transform, false);
            IrisWindow window = windowObject.AddComponent<IrisWindow>();
            var windowSo = new SerializedObject(window);
            windowSo.FindProperty("_eye").objectReferenceValue = eye;
            windowSo.FindProperty("_gaze").objectReferenceValue = gaze;
            windowSo.FindProperty("_disc").objectReferenceValue = CreateLine("홍채 바탕", windowObject.transform, windowMaterial, 8);
            windowSo.FindProperty("_rim").objectReferenceValue = CreateLine("홍채 테두리", windowObject.transform, windowMaterial, 0);
            windowSo.FindProperty("_radius").floatValue = WINDOW_RADIUS;
            windowSo.FindProperty("_maze").objectReferenceValue = maze;
            windowSo.FindProperty("_outerWall").objectReferenceValue = CreateLine("미로 바깥 벽", mazeObject.transform, inWindowMaterial, 2);
            windowSo.FindProperty("_followEnabled").boolValue = true;

            var pupilObject = new GameObject("동공 (Pupil)");
            pupilObject.transform.SetParent(root.transform, false);
            Pupil pupil = pupilObject.AddComponent<Pupil>();
            var pupilSo = new SerializedObject(pupil);
            pupilSo.FindProperty("_line").objectReferenceValue = Shapes.Ensure(pupilObject, lineMaterial, 8);
            pupilSo.FindProperty("_catchlight").objectReferenceValue = CreateLine("반사광", pupilObject.transform, lineMaterial, 8);
            pupilSo.ApplyModifiedPropertiesWithoutUndo();

            windowSo.FindProperty("_anchor").objectReferenceValue = pupilObject.transform;
            windowSo.ApplyModifiedPropertiesWithoutUndo();

            // 홍채 바탕과 테두리는 홍채 창이 그리므로 눈 윤곽에는 연결하지 않는다.
            var eyeSo = new SerializedObject(eye);
            eyeSo.FindProperty("_maze").objectReferenceValue = maze;
            eyeSo.FindProperty("_sclera").objectReferenceValue = sclera;
            eyeSo.FindProperty("_upperLid").objectReferenceValue = upperLid;
            SerializedProperty lashProperty = eyeSo.FindProperty("_lashes");
            lashProperty.arraySize = LASH_COUNT;
            for (int i = 0; i < LASH_COUNT; i++) lashProperty.GetArrayElementAtIndex(i).objectReferenceValue = lashes[i];
            eyeSo.FindProperty("_scleraWidth").floatValue = WINDOW_SCLERA_WIDTH;
            eyeSo.FindProperty("_scleraHeight").floatValue = WINDOW_SCLERA_HEIGHT;
            eyeSo.ApplyModifiedPropertiesWithoutUndo();

            maze.Generate(setting.Seed);
            gaze.SnapTo(0, 4);

            var testEye = new MazeTestController.TestEye();
            testEye.Setup(eye, maze, gaze);
            return testEye;
        }

        /// <summary>
        /// 이름을 가진 자식 오브젝트를 만들고 기본 LineRenderer를 붙인다.
        /// objectName, parent, material, caps를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private static LineRenderer CreateLine(string objectName, Transform parent, Material material, int caps)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            return Shapes.Ensure(go, material, caps);
        }
    }
}
