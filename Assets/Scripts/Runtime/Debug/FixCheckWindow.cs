#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 에디터와 개발 빌드 전용 수정 디버그 창.
    /// 고친 문제마다 그 문제가 일어났던 장면 바로 앞으로 옮겨 직접 확인하게 한다. 실행 시 자동 생성되며 F3 키로 열고 닫는다.
    /// </summary>
    public class FixCheckWindow : MonoBehaviour
    {
        private const int WINDOW_ID = 948202;
        private const float REFERENCE_WIDTH = 1920f;
        private const float REFERENCE_HEIGHT = 1080f;
        private const float WINDOW_WIDTH = 620f;
        private const float WINDOW_HEIGHT = 520f;
        private const float MARGIN = 20f;
        private const float MONOLOGUE_WAIT_SECONDS = 3f;

        private const string FACILITY_CALL = "FacilityCall";
        private const string EYE_MAZE_TEST = "EyeMazeTest";

        private static FixCheckWindow _instance;

        private Fix[] _fixes;
        private bool _visible;
        private bool _openedBlock;
        private bool _moving;
        private Rect _windowRect;
        private Vector2 _scroll;
        private GUIStyle _windowStyle;
        private GUIStyle _boxStyle;
        private Texture2D _bgTex;
        private Texture2D _boxTex;

        /// <summary>
        /// 고친 문제 하나. 창에 보일 이름, 직전 장면에서 볼 것, 그 장면으로 옮기는 동작을 담는다.
        /// </summary>
        private readonly struct Fix
        {
            public readonly string Title;
            public readonly string Check;
            public readonly Func<IEnumerator> Move;

            public Fix(string title, string check, Func<IEnumerator> move)
            {
                Title = title;
                Check = check;
                Move = move;
            }
        }

        /// <summary>
        /// 첫 씬이 로드된 뒤 수정 디버그 창 오브젝트를 자동으로 만들어 씬 전환에도 유지한다.
        /// 입력값은 없으며, _instance를 생성한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[FixCheckWindow]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<FixCheckWindow>();
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            // F1 디버그 창과 겹치지 않게 오른쪽 위에서 시작한다. 그리기 때 화면 안으로 맞춰진다.
            _windowRect = new Rect(REFERENCE_WIDTH, MARGIN, WINDOW_WIDTH, WINDOW_HEIGHT);
            _fixes = new[]
            {
                new Fix("나디아 첫 조우 때 대화창 가로 크기가 줄어듦",
                    "FacilityCall 시작 독백을 넘긴 직후. 나디아가 앉아 첫 줄이 뜰 때 대화판이 처음부터 책상 아래 크기인지 본다.",
                    MoveToFirstEncounter),
                new Fix("미로 완료 후 결론 문장이 눈 밖으로 넘어감",
                    "EyeMazeTest 마지막 스테이지. 풀고 목소리 대화를 넘긴 뒤 Space로 조합하면 가장 긴 결론이 새겨진다. 두 줄로 홍채 안에 들어오는지 본다.",
                    MoveToLongestConclusion),
                new Fix("대화창이 올라올 때 목소리 글이 위아래로 튐",
                    "EyeMazeTest 대화가 있는 첫 세트의 마지막 스테이지. 풀면 목소리 글이 뜬 채 대화창이 오르내린다. 글이 처음부터 대화창 자리 위에 있고 대화창이 오르내려도 움직이지 않는지 본다.",
                    MoveToFirstTalkVoice),
            };
        }

        void OnDestroy()
        {
            if (_openedBlock) ModalInput.Clear(Modal.Debug);
            if (_bgTex != null) Destroy(_bgTex);
            if (_boxTex != null) Destroy(_boxTex);
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) SetVisible(!_visible);
        }

        void OnGUI()
        {
            if (!_visible) return;
            EnsureStyles();

            float scale = Mathf.Clamp(Mathf.Min(Screen.width / REFERENCE_WIDTH, Screen.height / REFERENCE_HEIGHT), 0.5f, 3f);
            float virtualWidth = Screen.width / scale;
            float virtualHeight = Screen.height / scale;
            _windowRect.width = Mathf.Min(WINDOW_WIDTH, virtualWidth - MARGIN * 2f);
            _windowRect.height = Mathf.Min(WINDOW_HEIGHT, virtualHeight - MARGIN * 2f);
            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, virtualWidth - _windowRect.width));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, virtualHeight - _windowRect.height));

            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            _windowRect = GUI.Window(WINDOW_ID, _windowRect, DrawWindow, "수정 디버그 (F3)", _windowStyle);
            GUI.matrix = prevMatrix;
        }

        /// <summary>
        /// 창 표시 상태를 바꾸고 창이 열려 있는 동안 게임 입력을 막는다.
        /// visible을 사용하며, _visible과 ModalInput의 디버그 창 상태를 바꾼다. 다른 디버그 창이 이미 막아 둔 입력은 닫을 때 풀지 않는다.
        /// </summary>
        private void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            if (_visible)
            {
                _openedBlock = !ModalInput.IsOpen(Modal.Debug);
                if (_openedBlock) ModalInput.Open(Modal.Debug);
            }
            else if (_openedBlock)
            {
                ModalInput.Close(Modal.Debug);
                _openedBlock = false;
            }
        }

        /// <summary>
        /// 고친 문제 목록과 줄마다 직전 장면으로 옮기는 버튼을 그린다.
        /// id를 사용하며, 버튼을 누르면 창을 닫고 그 문제의 직전 장면으로 옮기기 시작한다.
        /// </summary>
        private void DrawWindow(int id)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"씬: {SceneManager.GetActiveScene().name}" + (_moving ? "  |  옮기는 중..." : ""));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", GUILayout.Width(26f)))
            {
                SetVisible(false);
                GUILayout.EndHorizontal();
                return;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUI.enabled = !_moving;
            foreach (Fix fix in _fixes)
            {
                GUILayout.BeginVertical(_boxStyle);
                GUILayout.Label($"<b>{fix.Title}</b>");
                GUILayout.Label(fix.Check);
                if (GUILayout.Button("직전 장면으로"))
                {
                    SetVisible(false);
                    StartCoroutine(Run(fix.Move));
                }
                GUILayout.EndVertical();
            }
            GUI.enabled = true;
            GUILayout.EndScrollView();

            GUI.DragWindow(new Rect(0f, 0f, _windowRect.width, 24f));
        }

        /// <summary>
        /// 직전 장면으로 옮기는 동작 하나를 끝까지 돌린다.
        /// move를 사용하며, 도는 동안 _moving을 켜 다른 버튼을 막는다.
        /// </summary>
        private IEnumerator Run(Func<IEnumerator> move)
        {
            _moving = true;
            yield return move();
            _moving = false;
        }

        /// <summary>
        /// 시간 배속과 열린 창을 정리한 뒤 씬을 새로 불러오고, 씬의 Start가 돌 때까지 기다린다.
        /// sceneName을 사용하며, Time.timeScale, ModalInput, 활성 씬을 바꾼다.
        /// </summary>
        private IEnumerator LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            bool debugOpen = ModalInput.IsOpen(Modal.Debug);
            ModalInput.ClearAll();
            if (debugOpen) ModalInput.Open(Modal.Debug);
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
            while (!load.isDone) yield return null;
            // 새 씬 오브젝트의 Start와 첫 Update가 돈 뒤에 장면을 옮긴다.
            yield return null;
            yield return null;
        }

        /// <summary>
        /// FacilityCall을 불러와 시작 독백을 넘긴다. 나디아가 들어와 앉기 직전 장면이 된다.
        /// 입력값은 없으며, 활성 씬과 시작 독백 상태를 바꾼다.
        /// </summary>
        private IEnumerator MoveToFirstEncounter()
        {
            yield return LoadScene(FACILITY_CALL);
            float waited = 0f;
            while (!OpeningMonologue.IsPlaying && waited < MONOLOGUE_WAIT_SECONDS)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (OpeningMonologue.IsPlaying) OpeningMonologue.SkipImmediate();
        }

        /// <summary>
        /// EyeMazeTest를 불러와 링 미로의 마지막 스테이지에서 시작한다. 풀면 마지막 세트의 결론이 새겨진다.
        /// 입력값은 없으며, 활성 씬과 링 미로 스테이지를 바꾼다.
        /// </summary>
        private IEnumerator MoveToLongestConclusion()
        {
            yield return LoadScene(EYE_MAZE_TEST);
            RingMaze maze = FindFirstObjectByType<RingMaze>();
            RingMazePlayer player = FindFirstObjectByType<RingMazePlayer>();
            if (maze == null || player == null) yield break;
            player.JumpToStage(maze.StageCount - 1);
        }

        /// <summary>
        /// EyeMazeTest를 불러와 대화가 있는 첫 세트의 마지막 스테이지에서 시작한다. 풀면 목소리 글이 뜬 채 대화창이 올라온다.
        /// 입력값은 없으며, 활성 씬과 링 미로 스테이지를 바꾼다.
        /// </summary>
        private IEnumerator MoveToFirstTalkVoice()
        {
            yield return LoadScene(EYE_MAZE_TEST);
            RingMaze maze = FindFirstObjectByType<RingMaze>();
            RingMazePlayer player = FindFirstObjectByType<RingMazePlayer>();
            FragmentFusion fusion = FindFirstObjectByType<FragmentFusion>();
            if (maze == null || player == null || fusion == null) yield break;
            for (int stage = 0; stage < maze.StageCount; stage++)
            {
                int step = fusion.StepEndingAt(stage);
                if (step < 0 || fusion.TalkSceneOf(step).Length == 0) continue;
                player.JumpToStage(stage);
                yield break;
            }
        }

        /// <summary>
        /// 어두운 오버레이용 IMGUI 스타일을 처음 한 번 만든다.
        /// GUI.skin을 사용하며, _windowStyle, _boxStyle과 바탕 텍스처를 초기화한다.
        /// </summary>
        private void EnsureStyles()
        {
            if (_windowStyle != null) return;

            _bgTex = MakeTexture(new Color(0.09f, 0.1f, 0.12f, 0.94f));
            _boxTex = MakeTexture(new Color(0.15f, 0.17f, 0.2f, 0.9f));

            _windowStyle = new GUIStyle(GUI.skin.window);
            _windowStyle.normal.background = _bgTex;
            _windowStyle.onNormal.background = _bgTex;
            _windowStyle.normal.textColor = new Color(0.92f, 0.95f, 1f, 1f);
            _windowStyle.padding = new RectOffset(10, 10, 24, 10);

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _boxTex;
            _boxStyle.padding = new RectOffset(8, 8, 6, 6);
            _boxStyle.margin = new RectOffset(0, 0, 0, 8);
        }

        /// <summary>
        /// 단색 1x1 텍스처를 생성한다.
        /// color를 사용하며, 생성한 Texture2D를 반환한다.
        /// </summary>
        private static Texture2D MakeTexture(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
    }
}
#endif
