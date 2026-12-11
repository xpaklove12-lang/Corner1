#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 에디터와 개발 빌드 전용 수정 디버그 창.
    /// 고친 문제와 할 일마다 그 문제가 일어나는 장면 바로 앞으로 옮겨 직접 확인하게 한다. 실행 시 자동 생성되며 F3 키로 열고 닫는다.
    /// </summary>
    public class FixCheckWindow : MonoBehaviour
    {
        private const int WINDOW_ID = 948202;
        private const float REFERENCE_WIDTH = 1920f;
        private const float REFERENCE_HEIGHT = 1080f;
        private const float WINDOW_WIDTH = 620f;
        private const float WINDOW_HEIGHT = 520f;
        private const float MARGIN = 20f;
        // 창 머리(제목, 씬 줄, 분류 탭, 쪽 넘김)가 차지하는 높이. 남은 높이로 한 쪽에 들어갈 항목 수를 정한다.
        private const float HEADER_HEIGHT = 150f;
        private const float ROW_HEIGHT = 104f;
        private const float MONOLOGUE_WAIT_SECONDS = 3f;
        private const float ENCOUNTER_WAIT_SECONDS = 20f;

        private const string FACILITY_CALL = "FacilityCall";
        private const string EYE_MAZE_TEST = "EyeMazeTest";
        private const string FACILITY_END = "FacilityEnd";
        private const string FACILITY_FAIL = "FacilityFail";

        private static readonly string[] GROUPS = { "고친 문제", "독백", "대화", "퍼즐", "전환·결말" };

        private static FixCheckWindow _instance;

        private Fix[] _fixes;
        private readonly List<Fix> _shown = new List<Fix>();
        private bool _visible;
        private bool _openedBlock;
        private bool _moving;
        private int _group;
        private int _page;
        private Rect _windowRect;
        private GUIStyle _windowStyle;
        private GUIStyle _boxStyle;
        private GUIStyle _checkStyle;
        private Texture2D _bgTex;
        private Texture2D _boxTex;

        /// <summary>
        /// 확인할 문제 하나. 분류, 창에 보일 이름, 직전 장면에서 볼 것, 그 장면으로 옮기는 동작을 담는다.
        /// </summary>
        private readonly struct Fix
        {
            public readonly int Group;
            public readonly string Title;
            public readonly string Check;
            public readonly Func<IEnumerator> Move;

            public Fix(int group, string title, string check, Func<IEnumerator> move)
            {
                Group = group;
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
            _fixes = BuildFixes();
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
        /// 창에 보일 항목 목록을 만든다. 고친 문제와 할 일 목록의 장면을 분류별로 담는다.
        /// 입력값은 없으며, 항목 배열을 반환한다.
        /// </summary>
        private Fix[] BuildFixes()
        {
            return new[]
            {
                new Fix(0, "나디아 첫 조우 때 대화창 가로 크기가 줄어듦",
                    "FacilityCall 시작 독백을 넘긴 직후. 나디아가 앉아 첫 줄이 뜰 때 대화판이 처음부터 책상 아래 크기인지 본다.",
                    MoveToFirstEncounter),
                new Fix(0, "미로 완료 후 결론 문장이 눈 밖으로 넘어감",
                    "EyeMazeTest 마지막 스테이지. 풀고 목소리 대화를 넘긴 뒤 Space로 조합하면 가장 긴 결론이 새겨진다. 어두운 배경 위 원 중앙에 한 줄로 나오고, 완성 후 문장 전체가 다시 튀지 않는지 본다.",
                    MoveToLongestConclusion),
                new Fix(0, "대화창이 올라올 때 목소리 글이 위아래로 튐",
                    "EyeMazeTest 대화가 있는 첫 세트의 마지막 스테이지. 풀면 목소리 글이 뜬 채 대화창이 오르내린다. 글이 처음부터 대화창 자리 위에 있고, 대화창이 오르내려도 움직이지 않는지 본다.",
                    MoveToFirstTalkVoice),

                new Fix(1, "시작 독백 처음부터",
                    "FacilityCall 시작 독백 첫 줄. 줄바꿈, 따옴표 통일, 신체 상태 서술을 처음부터 훑는다.",
                    () => MoveToMonologueLine("")),
                new Fix(1, "의자 서술 (독백)",
                    "\"더 만져보니 의자인 것 같다\" 줄. 실제 씬의 의자 배치와 맞는지 본다.",
                    () => MoveToMonologueLine("의자인 것 같다")),
                new Fix(1, "두통·목 잠김 서술",
                    "\"깨질 듯한 두통\" 줄. 다음 줄 \"목이 잠겨\"까지 신체 상태를 직접 규정하는 서술을 본다.",
                    () => MoveToMonologueLine("두통")),
                new Fix(1, "\"여긴가…?\" 화자 구별",
                    "문밖 목소리 줄. 주인공의 생각과 구별되는지 본다.",
                    () => MoveToMonologueLine("여긴가")),
                new Fix(1, "천장의 전등이 켜진다 문구",
                    "\"얼마 지나지 않아 천장의 전등이 켜진다\" 줄. 글 대신 연출로 전달할 자리다.",
                    () => MoveToMonologueLine("천장의 전등")),

                new Fix(2, "나디아 첫 만남과 맞은편 의자",
                    "독백을 넘긴 직후 나디아가 들어와 앉는다. 대화창 크기, 문장 위치 튐, \"맞은편 의자\" 서술을 본다.",
                    MoveToFirstEncounter),
                new Fix(2, "선택지를 오갈 때 끊김",
                    "FacilityCall 몸 상태 질문(greet_check). 선택지를 위아래로 여러 번 오가며 끊김이 있는지 본다.",
                    () => MoveToNode(FACILITY_CALL, "greet_check")),
                new Fix(2, "지시어 반복과 \"일렁인다\"",
                    "FacilityCall 거짓말 순간(lie). \"그 사고 때\" 선택지와 \"눈 속에서 무언가가 일렁인다\" 줄을 본다.",
                    () => MoveToNode(FACILITY_CALL, "lie")),
                new Fix(2, "미로 안 대화와 손톱 습관",
                    "EyeMazeTest 대화가 있는 첫 세트의 마지막 스테이지. 풀고 조합하면 나디아 대화가 이어진다. 손톱 밑 문지르기, 바깥 대화와의 연결을 본다.",
                    MoveToFirstTalkVoice),
                new Fix(2, "FacilityEnd 사고 원인과 상처 질문",
                    "FacilityEnd 사고 원인(cause) 장면. \"그 사고\", \"그 상처\" 같은 지시어 반복을 본다.",
                    () => MoveToNode(FACILITY_END, "cause")),
                new Fix(2, "FacilityEnd 의자 등받이",
                    "FacilityEnd 규칙(rule) 장면. \"의자 등받이에 몸을 기대며\" 서술이 씬과 맞는지 본다.",
                    () => MoveToNode(FACILITY_END, "rule")),

                new Fix(3, "첫 스테이지: 시작 위치, 벽, 방향 표시선",
                    "EyeMazeTest 첫 스테이지. 시작 위치 표시, 벽 흰색 대비, 벽에 붙었을 때 발사 방향, 6시 방향 회전, 공 속도를 본다.",
                    () => MoveToStage(0)),
                new Fix(3, "초록 노드 스테이지: 노란 표시, 발광, 노드 크기",
                    "EyeMazeTest 둘째 스테이지. 안쪽 층을 골라 초록 칸에 노란 표시가 붙는지, 회전할 때 흰색 발광, 고른 층 노드 크기를 본다.",
                    () => MoveToStage(1)),
                new Fix(3, "단서 조합: 회오리, 조합 문장, 상단 안내",
                    "EyeMazeTest 대화가 있는 첫 세트의 마지막 스테이지. 풀면 조합 화면이 열린다. 회오리 안쪽 각짐, 문장의 흰자 넘침, 상단 안내, 노란 결론 등장을 본다.",
                    MoveToFirstTalkVoice),

                new Fix(4, "미로 진입: 페이드, 파동, 사운드, 눈 들여다보기 온보딩",
                    "FacilityCall 거짓말 순간(lie). 선택지를 고르면 눈으로 들어간다. 페이드와 파동 시작 타이밍, 빠진 소리를 본다.",
                    () => MoveToNode(FACILITY_CALL, "lie")),
                new Fix(4, "미로 종료 후 깜빡임 전환",
                    "마지막 결론 문장이 모두 나온 상태로 이동한다. Space를 한 번 눌러 다음 씬으로 넘어갈 때 화면이 여러 번 깜빡이는지 본다.",
                    MoveToMazeExit),
                new Fix(4, "상담 종료 후 씬 전환",
                    "FacilityEnd 컴퓨터(computer) 장면. 고르면 엔딩, 혼자 남은 독백, 모니터 기록으로 이어진다. 전환 오류와 \"의자가 비뚤어진 채\" 서술을 본다.",
                    () => MoveToNode(FACILITY_END, "computer")),
                new Fix(4, "나디아 배드 엔딩",
                    "FacilityFail 떠남(leave) 장면. 플레이어가 밀려나가는 연출이 들어갈 자리다.",
                    () => MoveToNode(FACILITY_FAIL, "leave")),
                new Fix(4, "FacilityEnd 첫 화면 (씬별 글자 크기 비교)",
                    "FacilityEnd를 처음부터 불러온다. FacilityCall과 대화 글자 크기, 위치를 비교한다.",
                    () => LoadScene(FACILITY_END)),
            };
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
        /// 분류 탭, 고른 분류의 한 쪽 항목, 쪽 넘김 버튼을 그린다. 한 쪽 항목 수는 창 높이에 맞춰 정해 항목이 창 밖으로 잘리지 않는다.
        /// id를 사용하며, 탭과 쪽 버튼은 _group과 _page를, 항목 버튼은 창을 닫고 그 장면으로 옮기기 시작한다.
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

            int group = GUILayout.Toolbar(_group, GROUPS);
            if (group != _group)
            {
                _group = group;
                _page = 0;
            }

            _shown.Clear();
            foreach (Fix fix in _fixes)
                if (fix.Group == _group) _shown.Add(fix);
            int perPage = Mathf.Max(1, Mathf.FloorToInt((_windowRect.height - HEADER_HEIGHT) / ROW_HEIGHT));
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(_shown.Count / (float)perPage));
            _page = Mathf.Clamp(_page, 0, pageCount - 1);

            GUILayout.Space(6f);
            GUI.enabled = !_moving;
            int end = Mathf.Min(_shown.Count, (_page + 1) * perPage);
            for (int i = _page * perPage; i < end; i++)
            {
                Fix fix = _shown[i];
                GUILayout.BeginVertical(_boxStyle, GUILayout.Height(ROW_HEIGHT - _boxStyle.margin.bottom));
                GUILayout.Label($"<b>{fix.Title}</b>");
                GUILayout.Label(fix.Check, _checkStyle);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("직전 장면으로"))
                {
                    SetVisible(false);
                    StartCoroutine(Run(fix.Move));
                }
                GUILayout.EndVertical();
            }
            GUI.enabled = true;

            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUI.enabled = _page > 0;
            if (GUILayout.Button("◀ 이전", GUILayout.Width(90f))) _page--;
            GUI.enabled = true;
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{_page + 1} / {pageCount}  ({_shown.Count}개)");
            GUILayout.FlexibleSpace();
            GUI.enabled = _page < pageCount - 1;
            if (GUILayout.Button("다음 ▶", GUILayout.Width(90f))) _page++;
            GUI.enabled = true;
            GUILayout.EndHorizontal();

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
        /// 시작 독백이 재생을 시작할 때까지 잠깐 기다린다.
        /// 입력값은 없으며, 상태는 바꾸지 않는다.
        /// </summary>
        private IEnumerator WaitMonologue()
        {
            float waited = 0f;
            while (!OpeningMonologue.IsPlaying && waited < MONOLOGUE_WAIT_SECONDS)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>
        /// FacilityCall을 불러와 시작 독백을 넘긴다. 나디아가 들어와 앉기 직전 장면이 된다.
        /// 입력값은 없으며, 활성 씬과 시작 독백 상태를 바꾼다.
        /// </summary>
        private IEnumerator MoveToFirstEncounter()
        {
            yield return LoadScene(FACILITY_CALL);
            yield return WaitMonologue();
            if (OpeningMonologue.IsPlaying) OpeningMonologue.SkipImmediate();
        }

        /// <summary>
        /// FacilityCall을 불러와 시작 독백을 text가 들어간 줄까지 넘긴다. text가 비어 있으면 첫 줄에서 멈춘다.
        /// text를 사용하며, 활성 씬과 시작 독백 진행 위치를 바꾼다.
        /// </summary>
        private IEnumerator MoveToMonologueLine(string text)
        {
            yield return LoadScene(FACILITY_CALL);
            yield return WaitMonologue();
            if (OpeningMonologue.IsPlaying) OpeningMonologue.SkipToLine(text);
        }

        /// <summary>
        /// 씬을 불러와 시작 독백이 있으면 넘기고, 만남에 들어가면 지정한 대화 장면으로 바로 옮긴다.
        /// sceneName과 nodeId를 사용하며, 활성 씬, 시작 독백 상태, 대화 장면을 바꾼다. 정한 시간 안에 만남에 들어가지 않으면 그대로 둔다.
        /// </summary>
        private IEnumerator MoveToNode(string sceneName, string nodeId)
        {
            yield return LoadScene(sceneName);
            yield return WaitMonologue();
            if (OpeningMonologue.IsPlaying) OpeningMonologue.SkipImmediate();

            GameFlow flow = FindFirstObjectByType<GameFlow>();
            if (flow == null || flow.Director == null) yield break;
            float waited = 0f;
            while (flow.CurrentState != GameFlow.State.Encounter && waited < ENCOUNTER_WAIT_SECONDS)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (flow.CurrentState != GameFlow.State.Encounter) yield break;
            flow.Director.Dialogue.JumpToNode(nodeId);
        }

        /// <summary>
        /// EyeMazeTest를 불러와 링 미로의 지정한 스테이지에서 시작한다. 스테이지 수를 넘으면 마지막 스테이지로 맞춘다.
        /// stage를 사용하며, 활성 씬과 링 미로 스테이지를 바꾼다.
        /// </summary>
        private IEnumerator MoveToStage(int stage)
        {
            yield return LoadScene(EYE_MAZE_TEST);
            RingMaze maze = FindFirstObjectByType<RingMaze>();
            RingMazePlayer player = FindFirstObjectByType<RingMazePlayer>();
            if (maze == null || player == null) yield break;
            player.JumpToStage(Mathf.Clamp(stage, 0, maze.StageCount - 1));
        }

        /// <summary>
        /// EyeMazeTest를 불러와 링 미로의 마지막 스테이지에서 시작한다. 풀면 마지막 세트의 결론이 새겨진다.
        /// 입력값은 없으며, 활성 씬과 링 미로 스테이지를 바꾼다.
        /// </summary>
        private IEnumerator MoveToLongestConclusion()
        {
            yield return MoveToStage(int.MaxValue);
        }

        /// <summary>
        /// EyeMazeTest를 불러와 마지막 결론 문장을 넘기기 직전에서 기다린다.
        /// 입력값은 없으며, 활성 씬과 링 미로의 완료 상태, 조합의 결론 표시를 바꾼다.
        /// </summary>
        private IEnumerator MoveToMazeExit()
        {
            yield return LoadScene(EYE_MAZE_TEST);
            RingMazePlayer player = FindFirstObjectByType<RingMazePlayer>();
            if (player != null) player.JumpToExitConclusion();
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
        /// GUI.skin을 사용하며, _windowStyle, _boxStyle, _checkStyle과 바탕 텍스처를 초기화한다.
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

            // 설명은 줄을 바꿔 칸 안에 담고, 칸 높이를 넘는 부분은 잘라 다음 항목을 밀어내지 않는다.
            _checkStyle = new GUIStyle(GUI.skin.label);
            _checkStyle.wordWrap = true;
            _checkStyle.clipping = TextClipping.Clip;
            _checkStyle.fontSize = 12;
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
