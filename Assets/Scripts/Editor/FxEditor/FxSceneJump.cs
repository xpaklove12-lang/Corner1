using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기의 "그 장면으로"와 멈춤을 맡는다. 고른 씬으로 Play를 시작해 시작 독백은 넘기고 대화 전 구간은 빨리 감은 뒤,
    /// 대화가 시작되면 그 장면으로 옮기고 같은 장면 안의 앞 줄은 저절로 넘긴다. 답 줄이면 그 답으로 이어지는 선택지를 저절로 고른다.
    /// 고른 줄이 화면에 뜨면 게임 시간을 멈춘다. Play에 들어가며 도메인을 다시 불러도 이어지게 기다릴 일은 SessionState에 둔다.
    /// </summary>
    [InitializeOnLoad]
    public static class FxSceneJump
    {
        private const string PENDING_NODE = "EyeMaze.Fx.PendingNode";
        private const string PENDING_LINE = "EyeMaze.Fx.PendingLine";
        private const string PENDING_CHOICE = "EyeMaze.Fx.PendingChoice";
        private const string PENDING_FILE = "EyeMaze.Fx.PendingFile";
        private const string RESTART_SCENE = "EyeMaze.Fx.RestartScene";
        private const double JUMP_WAIT_SECONDS = 60.0;
        private const double SETTLE_SECONDS = 0.35;
        private const double STEP_SECONDS = 0.12;
        private const double CATCH_UP_SECONDS = 1.0;
        private const double STUCK_SECONDS = 2.5;
        private const float FAST_FORWARD_SCALE = 10f;

        private static readonly Dictionary<string, List<string>> SCENES = new Dictionary<string, List<string>>();
        // 씬과 대사 파일마다 그 씬이 대화 칸에 띄우는 장면 id. null이면 모든 장면을 띄우는 씬이다.
        private static readonly Dictionary<string, HashSet<string>> SHOWABLE = new Dictionary<string, HashSet<string>>();
        // 링 미로 씬의 조합 차례마다 이어지는 대화의 첫 장면. 빈 값(대화 없는 차례)은 잡지 않는다.
        private static readonly Regex TALK_SCENE = new Regex(@"_talkScene:[ \t]*(\S+)");
        private static readonly Regex DIALOGUE_CSV = new Regex(@"_dialogueCsv:[ \t]*\{[^}]*guid:[ \t]*([0-9a-f]+)");

        private enum Stage { None, Prepare, Choose, Advance }

        [Header("기다리는 일")]
        private static string _pauseLine;
        private static string _pauseNode;
        private static string _pauseChoice;
        private static string _jumpNode;
        private static string _jumpChoice;
        private static string _jumpFile = "";
        private static Stage _stage;
        private static double _jumpUntil;
        private static double _readySince = -1.0;
        private static double _nextStepAt;
        private static double _stuckSince = -1.0;
        private static double _advancedAt;
        private static string _advancedFrom;
        private static bool _chosen;
        private static bool _flagsGiven;
        // 일시 정지나 읽는 창이 열린 때. 그동안 흐른 시간만큼 기다림 기준 시각을 뒤로 민다.
        private static double _heldSince = -1.0;
        // 앞 대화로 돌아가려고 씬을 다시 부른 경우, 다시 부르기 전 씬과 이미 다시 불렀는지
        private static int _reloadFrom;
        // Play를 켤 때의 대사 CSV 변경 번호. 달라지면 진행 중인 대화가 예전 글을 쓰고 있다
        private static int _playVersion;
        private static bool _reloadWaiting;
        private static bool _reloaded;

        [Header("게임 시간")]
        private static float _savedTimeScale = 1f;
        private static float _fastSavedScale = 1f;
        private static bool _fastForward;
        // 빨리 감는 동안 독백 빨리 감기가 켜진 적이 있는지. 그것이 끝나며 1배로 돌려 놓으면 다시 빨리 감는다.
        private static bool _cutsceneFast;
        // 게임 창이 시간을 멈춘 채 계속하거나 빨리 감기를 풀었을 때, 그 창이 닫힌 뒤 돌릴 빠르기. 0이면 없다.
        private static float _restoreScale;
        // 멈출 때 시간을 멈추는 게임 창이 이미 열려 있었는지. 그 창이 닫히며 되돌리는 빠르기가 원래 빠르기다.
        private static bool _pausedOverWindow;
        // 멈춘 씬. 멈춘 동안 씬이 바뀌면 앞 씬의 빠르기를 새 씬에 되돌리지 않고 멈춤을 푼다.
        private static int _pausedScene;
        // 멈출 때 화면에 떠 있던 줄. 플레이어가 줄을 넘기거나 대화를 끝내 줄이 바뀌면 멈춤을 푼다.
        private static string _pausedLine = "";

        private static bool _paused;

        /// <summary>편집기 멈춤이 켜지거나 풀린 때 알린다. 인자는 멈췄는지다</summary>
        public static event System.Action<bool> PauseChanged;
        /// <summary>"그 장면으로"나 직접 넘기기로 고른 줄에 닿아 멈춘 때 알린다. 인자는 그 줄의 글이다</summary>
        public static event System.Action<string> JumpArrived;

        /// <summary>편집기가 게임 시간을 멈춰 둔 상태인지. 바뀌면 PauseChanged로 알린다</summary>
        public static bool Paused
        {
            get => _paused;
            private set
            {
                if (_paused == value) return;
                _paused = value;
                PauseChanged?.Invoke(value);
            }
        }
        /// <summary>대화 기록, 단서, 상담 기록, 단서 조합처럼 플레이어가 읽는 게임 창이 열려 있는지</summary>
        public static bool ReadingWindowOpen
        {
            get
            {
                if (!Application.isPlaying) return false;
                if (ModalInput.IsOpen(Modal.DialogueLog | Modal.Clues | Modal.Hologram)) return true;
                ClueCombiner combiner = Object.FindAnyObjectByType<ClueCombiner>();
                return combiner != null && combiner.IsOpen;
            }
        }
        /// <summary>장면으로 가는 중에 창에 보일 진행 글. 할 일이 없으면 빈 글이다</summary>
        public static string Status { get; private set; } = "";
        /// <summary>지금 알리는 도착이 장면을 옮기지 않은 제자리 도착인지. 화면과 소리가 이미 그 줄의 상태라 앞 줄 상태를 다시 깔지 않는다</summary>
        public static bool ArrivedInPlace { get; private set; }

        /// <summary>
        /// Play 상태 변화와 화면에 뜬 줄을 받도록 등록한다.
        /// 입력값은 없으며, 편집기 이벤트를 구독한다.
        /// </summary>
        static FxSceneJump()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            GameFx.LineShown -= OnLineShown;
            GameFx.LineShown += OnLineShown;
            EditorApplication.update -= GuardTime;
            EditorApplication.update += GuardTime;
        }

        /// <summary>
        /// 고른 줄로 간다. Play 중이고 같은 씬이면 그 자리에서 장면을 옮기고, 다른 씬이면 Play를 껐다가 그 씬으로 다시 켠다. Play가 아니면 고른 씬을 열어 Play를 시작한다.
        /// scenePath(Play할 씬), fileName(줄이 있는 대사 CSV 이름), nodeId(대사 CSV의 장면 id), line(멈출 줄의 원래 글), choice(답 줄이면 그 답으로 이어지는 선택지 글)를 사용하며, 알릴 글을 반환한다.
        /// </summary>
        public static string Go(string scenePath, string fileName, string nodeId, string line, string choice)
        {
            // 같은 장면 id가 다른 대사 파일에도 있으므로, 고른 줄의 대사 파일을 함께 기억해 그 파일의 장면으로만 옮긴다.
            _jumpFile = fileName ?? "";
            if (!Application.isPlaying) return StartPlay(scenePath, nodeId, line, choice);
            // 진행 중인 대화는 시작할 때 읽은 대사를 쓰므로, Play 중 대사 파일이 바뀌었으면 Play를 다시 켜서 새 글로 간다.
            if (FxLineSource.Version != _playVersion)
            {
                SessionState.SetString(RESTART_SCENE, scenePath);
                Remember(nodeId, line, choice);
                EditorApplication.ExitPlaymode();
                return "대사 파일이 바뀌어 Play를 다시 켜서 간다";
            }
            // 같은 글이 다른 장면에도 있으므로 글과 장면이 함께 맞을 때만 지금 줄로 본다.
            if (IsCurrentLine(line) && !IsOtherScene(scenePath) && IsCurrentNode(nodeId) && IsCurrentChoice(choice))
            {
                End("");
                // 제자리 도착은 화면과 소리가 이미 그 줄의 상태라, 도착을 받는 쪽이 앞 줄 상태를 다시 깔지 않게 알린다.
                ArrivedInPlace = true;
                Arrive();
                ArrivedInPlace = false;
                return "지금 화면의 줄이라 바로 멈췄다";
            }
            if (IsOtherScene(scenePath))
            {
                // 다른 씬의 줄은 Play를 끈 뒤 그 씬으로 다시 켜서 옮긴다. 끄는 사이에도 남도록 SessionState에 둔다.
                SessionState.SetString(RESTART_SCENE, scenePath);
                Remember(nodeId, line, choice);
                EditorApplication.ExitPlaymode();
                return "Play를 다시 켜서 " + Path.GetFileNameWithoutExtension(scenePath) + "으로 간다";
            }
            Begin(nodeId, line, choice);
            return "그 장면으로 가는 중이다. 그 줄이 뜨면 멈춘다";
        }

        /// <summary>
        /// 대사 파일을 쓰는 씬들을 찾는다. 씬 파일 안에 그 CSV 애셋 연결이 있는지로 찾고, 빌드에 켜진 씬을 빌드 순서대로 앞에 둔다.
        /// dialogueFile(대사 CSV 이름, 확장자 없음)을 사용하며, 씬 경로 목록을 반환한다. 한 번 찾은 결과는 기억한다.
        /// </summary>
        public static List<string> ScenesFor(string dialogueFile)
        {
            if (string.IsNullOrEmpty(dialogueFile)) return new List<string>();
            if (SCENES.TryGetValue(dialogueFile, out List<string> cached)) return cached;
            List<string> found = new List<string>();
            string guid = AssetDatabase.AssetPathToGUID(FxLineSource.FOLDER + "/" + dialogueFile + ".csv");
            if (!string.IsNullOrEmpty(guid))
            {
                List<string> scenes = new List<string>();
                foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                {
                    if (scene.enabled) scenes.Add(scene.path);
                }
                foreach (string sceneGuid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(sceneGuid);
                    if (!scenes.Contains(path)) scenes.Add(path);
                }
                foreach (string path in scenes)
                {
                    if (File.Exists(path) && File.ReadAllText(path).Contains(guid)) found.Add(path);
                }
            }
            SCENES[dialogueFile] = found;
            return found;
        }

        /// <summary>
        /// 대사 파일마다 찾아 둔 씬 목록을 지운다. 씬의 대사 파일 연결을 바꾼 뒤 다시 찾게 한다.
        /// 입력값은 없으며, 기억한 씬 목록을 비운다.
        /// </summary>
        public static void ForgetScenes()
        {
            SCENES.Clear();
            SHOWABLE.Clear();
        }

        /// <summary>
        /// Play할 씬이 대사 파일의 그 장면을 대화 칸에 띄우는지 본다. 링 미로 씬은 조합 차례의 대화에서 선택지로 닿는 장면과 그 선택지가 여는 엔딩만 띄운다.
        /// 그 밖의 씬은 그 대사를 쓰면 모든 장면을 띄우는 것으로 보고, 그 대사를 쓰는 씬이 따로 있는데 이 씬이 쓰지 않으면 어느 장면도 띄우지 않는다.
        /// scenePath, fileName, nodeId를 사용하며, 띄우면 true를 반환한다. 씬이나 장면을 모르면 true다.
        /// </summary>
        public static bool CanShow(string scenePath, string fileName, string nodeId)
        {
            if (string.IsNullOrEmpty(scenePath) || string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(nodeId)) return true;
            if (!UsesFile(scenePath, fileName)) return false;
            HashSet<string> nodes = ShowableNodes(scenePath, fileName);
            return nodes == null || nodes.Contains(nodeId);
        }

        /// <summary>
        /// 씬이 그 대사 파일을 쓰는지 본다. 씬 고르기 목록이 "이 대사를 쓰지 않는 씬"으로 내리는 판정과 같다.
        /// scenePath, fileName을 사용하며, 쓰거나 그 대사를 쓰는 씬이 하나도 없으면 true를 반환한다.
        /// </summary>
        public static bool UsesFile(string scenePath, string fileName)
        {
            List<string> users = ScenesFor(fileName);
            return users.Count == 0 || users.Contains(scenePath);
        }

        /// <summary>
        /// 씬 파일에 저장된 링 미로의 대화 시작 장면과 대화 CSV로, 그 씬이 대화 칸에 띄우는 장면 id를 모은다. 조합 장면, 문 질문처럼 다른 씬에서만 대화 칸에 뜨는 장면은 빠진다.
        /// scenePath, fileName, 대사 CSV를 사용하며, 장면 id 모음을 반환한다. 링 미로 씬이 아니면 null이다.
        /// </summary>
        private static HashSet<string> ShowableNodes(string scenePath, string fileName)
        {
            string key = scenePath + "|" + fileName;
            if (SHOWABLE.TryGetValue(key, out HashSet<string> cached)) return cached;
            HashSet<string> result = null;
            string text = File.Exists(scenePath) ? File.ReadAllText(scenePath) : "";
            MatchCollection talks = TALK_SCENE.Matches(text);
            string csvPath = FxLineSource.FOLDER + "/" + fileName + ".csv";
            string guid = AssetDatabase.AssetPathToGUID(csvPath);
            bool talkFile = false;
            foreach (Match match in DIALOGUE_CSV.Matches(text)) talkFile |= match.Groups[1].Value == guid;
            TextAsset csv = talkFile ? AssetDatabase.LoadAssetAtPath<TextAsset>(csvPath) : null;
            // 링 미로의 대화가 이 대사 파일을 읽을 때만 장면을 가린다. 다른 대사 파일은 이 판정으로 알 수 없어 막지 않는다.
            if (talks.Count > 0 && csv != null)
            {
                result = new HashSet<string>();
                DialogueScript script = DialogueScript.Get(csv);
                Queue<DialogueScript.Node> open = new Queue<DialogueScript.Node>();
                foreach (Match match in talks)
                {
                    DialogueScript.Node start = script.Find(match.Groups[1].Value);
                    if (start != null && result.Add(start.Id)) open.Enqueue(start);
                }
                while (open.Count > 0)
                {
                    DialogueScript.Node node = open.Dequeue();
                    foreach (DialogueScript.Choice choice in node.Choices)
                    {
                        if (!string.IsNullOrEmpty(choice.Ending)) result.Add(choice.Ending);
                        DialogueScript.Node next = script.Find(choice.Goto);
                        if (next != null && result.Add(next.Id)) open.Enqueue(next);
                    }
                }
            }
            SHOWABLE[key] = result;
            return result;
        }

        /// <summary>
        /// 게임 시간을 멈춘다. 효과 미리보기는 실제 시간으로 돌아 멈춘 동안에도 보인다. 플레이어가 줄을 넘기면 저절로 풀린다.
        /// 지금 화면의 줄을 사용하며, Time.timeScale과 Paused, 멈춘 줄을 바꾼다.
        /// </summary>
        public static void Pause()
        {
            if (Paused || !Application.isPlaying) return;
            StopFastForward();
            _pausedOverWindow = GameHoldsTime();
            _pausedScene = SceneManager.GetActiveScene().handle;
            _pausedLine = GameFx.CurrentLine;
            // 지금 빠르기를 원래 빠르기로 기억한다. 게임 창이 멈춘 0이면 그 창이 닫히며 되돌리는 값으로 나중에 고치고,
            // 게임 창 없이 0이면 디버그 창 등으로 멈춘 것이라 0을 그대로 지킨다.
            if (_restoreScale > 0f) _savedTimeScale = _restoreScale;
            else _savedTimeScale = Mathf.Max(Time.timeScale, 0f);
            // 빨리 감다 남긴 값을 기억한 게임 창이 아직 열려 있으면, 그 창이 닫힌 뒤 고치도록 남긴다.
            if (!_pausedOverWindow) _restoreScale = 0f;
            Time.timeScale = 0f;
            Paused = true;
        }

        /// <summary>
        /// 멈춰 둔 게임 시간을 원래대로 푼다.
        /// 입력값은 없으며, Time.timeScale과 Paused를 바꾸고, 풀었으면 true를 반환한다.
        /// </summary>
        public static bool Resume()
        {
            if (!Paused) return false;
            Paused = false;
            if (!Application.isPlaying) return true;
            bool overWindow = _pausedOverWindow;
            _pausedOverWindow = false;
            if (!GameHoldsTime())
            {
                Time.timeScale = _savedTimeScale;
                return true;
            }
            // 시간을 멈추는 게임 창이 열려 있으면 그 창이 닫힐 때까지 멈춘 채 둔다. 멈추기 전부터 열린 창은 닫히며 원래 빠르기를 스스로 되돌리고,
            // 멈춘 동안 열린 창은 편집기의 0을 기억했으므로 닫힌 뒤 원래 빠르기로 돌린다.
            if (!overWindow) _restoreScale = _savedTimeScale;
            return true;
        }

        /// <summary>
        /// 장면으로 가는 일을 시작한다. 멈춰 있으면 풀고, 매 편집기 틀마다 진행을 살핀다.
        /// nodeId, line, choice를 사용하며, 기다리는 일과 진행 글을 바꾼다.
        /// </summary>
        private static void Begin(string nodeId, string line, string choice)
        {
            Resume();
            _pauseLine = string.IsNullOrEmpty(line) ? null : line.Trim();
            _pauseNode = nodeId;
            _pauseChoice = string.IsNullOrEmpty(choice) ? null : choice;
            _jumpNode = nodeId;
            _jumpChoice = string.IsNullOrEmpty(choice) ? null : choice;
            _stage = string.IsNullOrEmpty(nodeId) ? Stage.None : Stage.Prepare;
            _jumpUntil = EditorApplication.timeSinceStartup + JUMP_WAIT_SECONDS;
            _readySince = -1.0;
            _stuckSince = -1.0;
            _chosen = false;
            _flagsGiven = false;
            _heldSince = -1.0;
            _reloadWaiting = false;
            _reloaded = false;
            Status = _stage == Stage.None ? "" : "대화가 시작되기를 기다리는 중 (앞부분 빨리 감기)";
            EditorApplication.update -= Drive;
            if (_stage != Stage.None) EditorApplication.update += Drive;
        }

        /// <summary>
        /// 장면으로 가는 일을 끝낸다. 빨리 감기를 풀고 진행 글을 바꾼다. 멈출 줄은 남겨 두어 직접 넘기다 그 줄이 뜨면 멈춘다.
        /// status(남길 진행 글)를 사용하며, 기다리는 일과 게임 시간을 바꾼다.
        /// </summary>
        private static void End(string status)
        {
            StopFastForward();
            _stage = Stage.None;
            _jumpNode = null;
            _jumpChoice = null;
            Status = status;
            EditorApplication.update -= Drive;
        }

        /// <summary>
        /// 장면으로 가는 일을 한 틀씩 진행한다. 독백 넘기기와 빨리 감기, 장면 옮기기, 선택지 고르기, 앞 줄 넘기기 순서다.
        /// 기다리는 일, 씬의 디렉터와 게임 흐름, 지금 화면의 줄을 사용하며, 대화 진행과 게임 시간을 바꾼다.
        /// </summary>
        private static void Drive()
        {
            double now = EditorApplication.timeSinceStartup;
            if (!Application.isPlaying)
            {
                End("");
                return;
            }
            // Unity의 일시 정지 버튼으로 멈추거나 대화 기록, 단서, 상담 기록, 단서 조합 창을 읽는 동안에는 진행하지 않고 기다림 시간도 세지 않는다.
            if (EditorApplication.isPaused || ReadingWindowOpen)
            {
                if (_heldSince < 0.0) _heldSince = now;
                return;
            }
            if (_heldSince >= 0.0)
            {
                ShiftTimes(now - _heldSince);
                _heldSince = -1.0;
            }
            if (Paused)
            {
                End(_pauseLine == null ? "그 줄에서 멈췄다" : "");
                return;
            }
            if (now > _jumpUntil)
            {
                End("제한 시간 안에 그 장면에 닿지 못했다. 그 줄까지 직접 넘기면 멈춘다");
                return;
            }
            EyeMazeDirector director = Object.FindAnyObjectByType<EyeMazeDirector>();
            switch (_stage)
            {
                case Stage.Prepare: DrivePrepare(director, now); break;
                case Stage.Choose: DriveChoose(director, now); break;
                case Stage.Advance: DriveAdvance(director, now); break;
            }
        }

        /// <summary>
        /// 시작 독백을 넘기고, 대화가 시작돼 그 장면이 불러와질 때까지 게임 시간을 빨리 감는다. 준비되면 잠깐 기다렸다 장면을 옮긴다.
        /// director와 now를 사용하며, 독백 상태, 게임 시간, 대화 장면, 진행 단계를 바꾼다.
        /// </summary>
        private static void DrivePrepare(EyeMazeDirector director, double now)
        {
            // 게임 창 없이 게임 시간이 0이면 디버그 창 등으로 멈춘 것이라 게임이 진행되지 않으므로, 독백도 건드리지 않고 알린다.
            if (Time.timeScale <= 0f && !GameHoldsTime())
            {
                End("게임 시간이 0배로 멈춰 있어 옮기지 못했다. 디버그 창에서 빠르기를 되돌린 뒤 다시 누른다");
                return;
            }
            if (OpeningMonologue.IsPlaying && !OpeningMonologue.IsFinishing) OpeningMonologue.SkipImmediate();
            // 미로 씬처럼 상담실 디렉터가 없는 씬은 링 미로의 대화로 그 장면을 시작한다.
            if (director == null)
            {
                PrepareRingTalk(now);
                return;
            }
            GameFlow flow = Object.FindAnyObjectByType<GameFlow>();
            bool started = director.AcceptInput && (flow == null || flow.CurrentState == GameFlow.State.Encounter);
            if (!started)
            {
                StartFastForward();
                _readySince = -1.0;
                return;
            }
            // 대화가 시작되면 상황 창이 빨라진 시간을 기억하지 않도록 바로 원래 빠르기로 돌린다.
            StopFastForward();
            // 대화가 막 시작된 틀에는 첫 장면을 세우는 중이라, 잠깐 기다린 뒤 옮긴다.
            if (_readySince < 0.0) _readySince = now;
            if (now - _readySince < SETTLE_SECONDS) return;
            // 엔딩 줄이나 다른 상대의 대사처럼 지금 대화에 없는 장면이면 더 기다리지 않고 알린다.
            if (!HasNode(director, _jumpNode))
            {
                End("이 씬의 대화에서 바로 갈 수 없는 줄이다(엔딩 줄이나 다른 대사 파일). 그 줄까지 직접 플레이하면 멈춘다");
                return;
            }
            // 미로 안의 계기로만 나오는 장면은 미로 스테이지를 먼저 시작해, 대화가 끝나면 미로로 돌아가게 한다.
            DialogueScript.Node node = director.Client.Script.Find(_jumpNode);
            if (!director.MazeStage && node != null && !string.IsNullOrEmpty(node.Trigger) && Object.FindAnyObjectByType<IrisMaze>() != null)
            {
                director.Explorer.StartMazeNow();
            }
            director.Dialogue.JumpToNode(_jumpNode);
            BeginStepping(now);
        }

        /// <summary>
        /// 상담실 디렉터가 없는 미로 씬에서 링 미로의 대화로 그 장면을 시작한다. 씬이 막 시작된 뒤 잠깐 기다렸다 옮기고, 옮길 수 없으면 기다리지 않고 알린다.
        /// now와 씬의 링 미로를 사용하며, 링 미로의 대화, 진행 단계, 진행 글을 바꾼다.
        /// </summary>
        private static void PrepareRingTalk(double now)
        {
            // 씬을 다시 부르는 중이면 새 씬이 뜰 때까지 기다린다.
            if (_reloadWaiting)
            {
                if (SceneManager.GetActiveScene().handle == _reloadFrom) return;
                _reloadWaiting = false;
                _readySince = -1.0;
            }
            // 씬이 막 시작된 틀에는 미로가 첫 스테이지를 세우는 중이라, 잠깐 기다린 뒤 옮긴다.
            if (_readySince < 0.0) _readySince = now;
            if (now - _readySince < SETTLE_SECONDS) return;
            RingMazePlayer ring = Object.FindAnyObjectByType<RingMazePlayer>();
            if (ring == null)
            {
                End("이 씬에는 대사를 진행하는 대화가 없다. Play할 씬을 그 대사를 쓰는 씬으로 고른다");
                return;
            }
            ClientTalk talk = Object.FindAnyObjectByType<ClientTalk>();
            // 실패 엔딩 뒤 씬을 떠나는 중에 대화를 멈추면 씬 전환이 끊기므로 옮기지 않는다.
            if (talk != null && talk.IsLeaving)
            {
                End("실패 엔딩 뒤 씬을 떠나는 중이라 옮기지 않았다. 다음 씬이 뜬 뒤 다시 누른다");
                return;
            }
            // 이 씬의 대화가 다른 대사 파일을 쓰면 같은 장면 id라도 다른 대화라 옮기지 않는다.
            if (talk != null && !IsJumpFile(talk.ScriptName))
            {
                End("이 씬의 대화에서 바로 갈 수 없는 줄이다(엔딩 줄이나 다른 대사 파일). 그 줄까지 직접 플레이하면 멈춘다");
                return;
            }
            string scene = _jumpNode;
            string choice = _jumpChoice;
            int step = ring.TalkStepOf(scene);
            // 엔딩 줄이면 그 엔딩으로 이어지는 선택지가 있는 장면으로 가서 그 선택지를 고른다.
            if (step < 0 && talk != null && talk.FindEndingChoice(_jumpNode, out string endingScene, out string endingChoice))
            {
                scene = endingScene;
                choice = endingChoice;
                step = ring.TalkStepOf(scene);
            }
            if (step < 0)
            {
                End("이 씬의 미로 대화에는 나오지 않는 장면이다. Play할 씬을 바꾸거나 그 줄까지 직접 플레이하면 멈춘다");
                return;
            }
            // 그 대화보다 뒤 세트의 단서를 이미 얻었으면, 씬을 새로 불러 그 대화 때의 단서 상태에서 시작한다.
            if (!_reloaded && ring.IsPastTalk(step))
            {
                Scene active = SceneManager.GetActiveScene();
                _reloadFrom = active.handle;
                _reloadWaiting = true;
                _reloaded = true;
                Status = "앞 대화로 돌아가려고 씬을 다시 부르는 중";
                EditorSceneManager.LoadSceneInPlayMode(active.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
            if (!ring.JumpToTalk(scene))
            {
                End("이 대화 뒤에 이어질 미로 스테이지가 없어 바로 갈 수 없다. 그 줄까지 직접 플레이하면 멈춘다");
                return;
            }
            _jumpNode = scene;
            _jumpChoice = choice;
            BeginStepping(now);
        }

        /// <summary>
        /// 기다림의 기준 시각들을 gap만큼 뒤로 민다. 일시 정지나 읽는 창이 열린 동안 흐른 시간이 제한 시간에 들어가지 않게 한다.
        /// gap(초)을 사용하며, 제한 시각, 준비 시각, 막힘 시각, 다음 진행 시각, 넘긴 시각을 바꾼다.
        /// </summary>
        private static void ShiftTimes(double gap)
        {
            _jumpUntil += gap;
            _nextStepAt += gap;
            _advancedAt += gap;
            if (_readySince >= 0.0) _readySince += gap;
            if (_stuckSince >= 0.0) _stuckSince += gap;
        }

        /// <summary>
        /// 장면을 옮긴 뒤 선택지 고르기나 앞 줄 넘기기 단계로 넘어간다.
        /// now와 고를 선택지를 사용하며, 진행 단계, 다음 진행 시각, 넘긴 기록, 진행 글을 바꾼다.
        /// </summary>
        private static void BeginStepping(double now)
        {
            _stage = _jumpChoice != null ? Stage.Choose : Stage.Advance;
            _nextStepAt = now + SETTLE_SECONDS;
            _stuckSince = -1.0;
            _advancedFrom = null;
            Status = _jumpChoice != null ? "선택지를 고르는 중" : "그 줄까지 넘기는 중";
        }

        /// <summary>
        /// 답 줄로 이어지는 선택지를 고른다. 장면 글이 남아 있으면 먼저 넘기고, 선택지가 보이면 같은 글의 선택지를 고른다.
        /// director와 now를 사용하며, 대화 진행과 진행 단계를 바꾼다.
        /// </summary>
        private static void DriveChoose(EyeMazeDirector director, double now)
        {
            if (now < _nextStepAt) return;
            if (director == null)
            {
                ChooseInRingTalk(now);
                return;
            }
            DialogueRunner runner = director.Dialogue;
            if (runner.IsReadingResponse)
            {
                if (_chosen)
                {
                    _stage = Stage.Advance;
                    _stuckSince = -1.0;
                    Status = "그 줄까지 넘기는 중";
                    return;
                }
                StepResponse(runner, null, now);
                return;
            }
            IReadOnlyList<DialogueRunner.ChoiceView> choices = runner.CurrentChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                if (!SameText(choices[i].Text, _jumpChoice)) continue;
                if (!choices[i].Available)
                {
                    if (_flagsGiven)
                    {
                        End("조건(" + choices[i].Missing + ")을 채울 수 없는 선택지다. 직접 고르면 그 줄에서 멈춘다");
                        return;
                    }
                    // 앞 장면에서 얻는 단서가 필요한 선택지는 이번 Play에서만 그 단서를 켜고 고른다.
                    GiveFlags(choices[i].Missing);
                    _nextStepAt = now + STEP_SECONDS;
                    return;
                }
                runner.ChooseOption(i);
                _chosen = true;
                _nextStepAt = now + STEP_SECONDS;
                return;
            }
            if (_stuckSince < 0.0) _stuckSince = now;
            else if (now - _stuckSince > STUCK_SECONDS) End("그 선택지를 찾지 못했다. 직접 고르고 넘기면 그 줄에서 멈춘다");
        }

        /// <summary>
        /// 미로 대화에서 답 줄로 이어지는 선택지를 고른다. 상황 글 앞 줄이 남아 있으면 먼저 넘기고, 선택지가 다 나타나면 같은 글의 선택지를 고른다.
        /// now와 씬의 미로 대화를 사용하며, 대화 진행과 진행 단계를 바꾼다.
        /// </summary>
        private static void ChooseInRingTalk(double now)
        {
            ClientTalk talk = Object.FindAnyObjectByType<ClientTalk>();
            if (talk == null)
            {
                End("이 씬에서 미로 대화를 찾지 못했다");
                return;
            }
            if (_chosen && !talk.IsChoosing)
            {
                _stage = Stage.Advance;
                _stuckSince = -1.0;
                Status = "그 줄까지 넘기는 중";
                return;
            }
            if (talk.IsShowingLine)
            {
                // 대화 판이 다 올라와 줄이 보인 뒤에만 넘겨, 화면에 보이지 않은 줄을 건너뛰지 않는다.
                if (talk.CanSkipLine) StepResponse(null, talk, now);
                return;
            }
            if (talk.IsChoosing)
            {
                for (int i = 0; i < talk.ChoiceTexts.Count; i++)
                {
                    if (!SameText(talk.ChoiceTexts[i], _jumpChoice)) continue;
                    // 선택지는 상황 글이 다 써진 뒤에 나타나므로, 글을 끝까지 보이고 나타나기를 기다린다.
                    if (!talk.ChoicesReady)
                    {
                        Typewriter.SkipAll();
                        _stuckSince = -1.0;
                        return;
                    }
                    talk.PickChoice(i);
                    _chosen = true;
                    _nextStepAt = now + STEP_SECONDS;
                    return;
                }
            }
            if (_stuckSince < 0.0) _stuckSince = now;
            else if (now - _stuckSince > STUCK_SECONDS) End("그 선택지를 찾지 못했다. 직접 고르고 넘기면 그 줄에서 멈춘다");
        }

        /// <summary>
        /// 고른 줄이 뜰 때까지 같은 장면의 앞 줄을 넘긴다. 화면이 앞 줄을 다 띄운 뒤에만 넘겨 고른 줄을 건너뛰지 않는다.
        /// director와 now를 사용하며, 대화 진행을 바꾸고 그 줄이 뜨면 게임 시간을 멈춘다.
        /// </summary>
        private static void DriveAdvance(EyeMazeDirector director, double now)
        {
            if (IsCurrentLine(_pauseLine))
            {
                Arrive();
                End("그 줄에서 멈췄다");
                return;
            }
            if (now < _nextStepAt) return;
            if (director != null && director.Dialogue.IsReadingResponse)
            {
                StepResponse(director.Dialogue, null, now);
                return;
            }
            // 미로 씬은 상담실 디렉터 대신 링 미로의 대화가 줄을 보인다.
            ClientTalk talk = director == null ? Object.FindAnyObjectByType<ClientTalk>() : null;
            if (talk != null && talk.IsShowingLine)
            {
                // 대화 판이 다 올라와 줄이 보인 뒤에만 넘겨, 화면에 보이지 않은 줄을 건너뛰지 않는다.
                if (talk.CanSkipLine) StepResponse(null, talk, now);
                return;
            }
            if (_stuckSince < 0.0) _stuckSince = now;
            else if (now - _stuckSince > STUCK_SECONDS) End("장면은 옮겼다. 그 줄까지 직접 넘기면 멈춘다");
        }

        /// <summary>
        /// 넘기는 중인 줄을 한 줄 넘긴다. 화면이 바로 전에 넘긴 줄을 아직 띄우지 않았으면 기다린다.
        /// runner(상담실 대화)나 talk(미로 대화) 중 있는 쪽과 now를 사용하며, 대화 칸 글과 넘긴 기록을 바꾼다.
        /// </summary>
        private static void StepResponse(DialogueRunner runner, ClientTalk talk, double now)
        {
            string shown = GameFx.CurrentLine;
            // 넘긴 줄이 그대로이거나 다음 줄이 뜨기 전 빈 칸이면, 다음 줄이 화면에 뜰 때까지 기다린다.
            bool waiting = shown == _advancedFrom || shown.Length == 0;
            if (_advancedFrom != null && waiting && now - _advancedAt < CATCH_UP_SECONDS) return;
            // 장면을 옮긴 뒤 첫 줄이 아직 화면에 뜨지 않았으면 넘기지 않아, 첫 줄을 보지 않고 건너뛰지 않는다.
            if (_advancedFrom == null && shown.Length == 0) return;
            _advancedFrom = shown;
            _advancedAt = now;
            _stuckSince = -1.0;
            if (runner != null) runner.NextResponseLine();
            else talk.SkipLine();
            _nextStepAt = now + STEP_SECONDS;
        }

        /// <summary>
        /// 선택지에 모자란 플래그를 켠다. 계산 플래그는 직접 켤 수 없어 건너뛴다. Play를 끄면 함께 사라지는 이번 Play의 상태만 바꾼다.
        /// missing(쉼표로 이은 모자란 플래그 이름)을 사용하며, 플래그를 켜고 진행 글을 바꾼다.
        /// </summary>
        private static void GiveFlags(string missing)
        {
            _flagsGiven = true;
            foreach (string flag in missing.Split(','))
            {
                string id = flag.Trim();
                if (id.Length > 0 && !Flags.IsComputed(id)) Flags.Set(id);
            }
            Status = "선택지 조건(" + missing + ")을 이번 Play에서만 켜고 고르는 중";
        }

        /// <summary>
        /// 대화가 시작되기 전 구간을 빨리 감는다. 상대가 문으로 들어와 앉는 연출처럼 게임 시간으로 도는 구간이 빨리 지나간다.
        /// 이미 빨리 감는 중이면 독백 빨리 감기가 끝나며 돌려 놓은 빠르기만 다시 빨리 감는다.
        /// 입력값은 없으며, Time.timeScale을 바꾸고 원래 값을 기억한다.
        /// </summary>
        private static void StartFastForward()
        {
            if (_fastForward)
            {
                if (CutsceneFastForward.IsFastForwarding) _cutsceneFast = true;
                else if (_cutsceneFast)
                {
                    // 독백 빨리 감기가 끝나며 1배로 돌려 놓았으면 다시 빨리 감는다. 디버그 창 등으로 바꾼 빠르기와 게임 창이 멈춘 시간은 건드리지 않는다.
                    _cutsceneFast = false;
                    if (Time.timeScale > 0f) Time.timeScale = FAST_FORWARD_SCALE;
                }
                return;
            }
            // 상황 창이나 대화 기록처럼 게임이 시간을 멈춘 동안에는 빨리 감지 않는다. 그 창이 빨라진 시간을 기억했다 되돌리지 않게 한다.
            if (Paused || Time.timeScale <= 0f) return;
            // 독백 빨리 감기는 손을 떼면 1배로 돌아가므로, 그 배속 대신 1배를 기억한다.
            _fastSavedScale = CutsceneFastForward.IsFastForwarding ? 1f : Time.timeScale;
            _cutsceneFast = CutsceneFastForward.IsFastForwarding;
            Time.timeScale = FAST_FORWARD_SCALE;
            _fastForward = true;
        }

        /// <summary>
        /// 빨리 감기를 풀어 게임 시간을 원래 빠르기로 돌린다.
        /// 입력값은 없으며, Time.timeScale을 바꾼다.
        /// </summary>
        private static void StopFastForward()
        {
            if (!_fastForward) return;
            _fastForward = false;
            if (!Application.isPlaying) return;
            float scale = _fastSavedScale > 0f ? _fastSavedScale : 1f;
            // 빨리 감는 중에 열린 게임 창은 빨라진 빠르기를 기억했으므로, 그 창이 닫힌 뒤 원래 빠르기로 돌린다.
            if (GameHoldsTime()) _restoreScale = scale;
            // 디버그 창 등이 빨리 감는 사이에 바꾼 빠르기는 그대로 둔다.
            else if (Mathf.Approximately(Time.timeScale, FAST_FORWARD_SCALE)) Time.timeScale = scale;
        }

        /// <summary>
        /// 편집기의 멈춤과 빨리 감기가 게임 창의 시간 멈춤과 엇갈리지 않게 지킨다. 멈춘 동안 게임 창이 시간을 되돌리면 다시 멈추고,
        /// 게임 창이 열린 채 계속하거나 빨리 감기를 풀었으면 그 창이 닫힌 뒤 창이 되돌린 값 대신 원래 빠르기로 둔다. 멈춘 동안 플레이어가 줄을 넘겨 화면의 줄이 바뀌면 멈춤을 푼다.
        /// Paused, _restoreScale, 게임 창 상태, 지금 화면의 줄을 사용하며, Time.timeScale과 기억한 빠르기, Paused, 진행 글을 바꾼다.
        /// </summary>
        private static void GuardTime()
        {
            if (!Application.isPlaying)
            {
                _restoreScale = 0f;
                return;
            }
            if (Paused)
            {
                // 멈춘 동안 씬이 바뀌면 새 씬은 처음 빠르기로 시작하게 멈춤을 푼다.
                if (SceneManager.GetActiveScene().handle != _pausedScene)
                {
                    Paused = false;
                    _pauseLine = null;
                    _pausedOverWindow = false;
                    _restoreScale = 0f;
                    if (Time.timeScale <= 0f && !GameHoldsTime()) Time.timeScale = 1f;
                    return;
                }
                // 대화 칸은 실제 시간으로 돌아 멈춘 동안에도 넘어가므로, 플레이어가 줄을 넘기거나 대화를 끝내면 게임을 이어 가게 멈춤을 푼다.
                // 그대로 두면 대화 뒤 미로가 나타나는 장면처럼 게임 시간으로 도는 다음 단계가 멈춘 채 남는다.
                if (GameFx.CurrentLine != _pausedLine)
                {
                    Resume();
                    Status = "게임에서 줄을 넘겨 멈춤을 풀었다";
                    return;
                }
                // 멈추기 전부터 열려 있던 게임 창이 닫히며 되돌린 빠르기를 원래 빠르기로 받는다. 빨리 감다 남긴 값이 있을 때의 10배는 창이 남긴 것이라 받지 않는다.
                if (_pausedOverWindow && !GameHoldsTime())
                {
                    _pausedOverWindow = false;
                    bool fastLeft = _restoreScale > 0f && Mathf.Approximately(Time.timeScale, FAST_FORWARD_SCALE);
                    if (Time.timeScale > 0f && !fastLeft) _savedTimeScale = Time.timeScale;
                    _restoreScale = 0f;
                }
                // 그 밖에 멈춘 동안 게임이 바꾼 빠르기(독백 빨리 감기 등)는 받지 않고 다시 멈춘다.
                if (Time.timeScale > 0f) Time.timeScale = 0f;
                return;
            }
            if (_restoreScale <= 0f || GameHoldsTime()) return;
            if (Time.timeScale <= 0f || Mathf.Approximately(Time.timeScale, FAST_FORWARD_SCALE)) Time.timeScale = _restoreScale;
            _restoreScale = 0f;
        }

        /// <summary>
        /// 게임 시간을 멈추는 게임 창(대화 기록, 상황 창, 상담 기록, 단서 조합)이 열려 있는지 본다.
        /// 창 열림 상태와 씬의 단서 조합 화면을 사용하며, 열려 있으면 true를 반환한다.
        /// </summary>
        private static bool GameHoldsTime()
        {
            // 대화 기록과 상황 창은 시간을 멈추도록 설정된 경우만 센다.
            if (ModalInput.IsOpen(Modal.DialogueLog))
            {
                DialogueLogUI log = Object.FindAnyObjectByType<DialogueLogUI>();
                if (log == null || log.PausesGame) return true;
            }
            if (ModalInput.IsOpen(Modal.Situation))
            {
                SituationPopupUI popup = Object.FindAnyObjectByType<SituationPopupUI>();
                if (popup == null || popup.PausesGame) return true;
            }
            if (ModalInput.IsOpen(Modal.Hologram)) return true;
            ClueCombiner combiner = Object.FindAnyObjectByType<ClueCombiner>();
            return combiner != null && combiner.IsOpen;
        }

        /// <summary>
        /// 고른 씬을 열고 Play를 시작한다. 시작하면 기다리던 장면과 줄을 이어받는다. 다른 씬을 열어야 하고 열린 씬에 저장하지 않은 변경이 있을 때만 저장을 묻는다.
        /// scenePath, nodeId, line, choice를 사용하며, 열린 씬과 Play 상태를 바꾸고 알릴 글을 반환한다.
        /// </summary>
        private static string StartPlay(string scenePath, string nodeId, string line, string choice)
        {
            // 같은 씬으로 켤 때는 Play 단추처럼 저장하지 않은 변경을 그대로 들고 들어가므로, 다른 씬을 열 때만 저장을 묻는다.
            bool otherScene = !string.IsNullOrEmpty(scenePath) && EditorSceneManager.GetActiveScene().path != scenePath;
            if (otherScene && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                // 씬 저장을 취소하면 기다리던 장면 옮기기도 지워, 다음에 Play를 직접 켤 때 이어받지 않게 한다.
                Forget();
                return "씬 저장을 취소했다";
            }
            if (otherScene) EditorSceneManager.OpenScene(scenePath);
            Remember(nodeId, line, choice);
            EditorApplication.EnterPlaymode();
            return "Play를 시작한다. 앞부분을 넘기고 그 줄로 간다";
        }

        /// <summary>
        /// Play를 새로 켜는 동안 이어받을 장면, 줄, 선택지, 대사 파일을 SessionState에 적는다.
        /// nodeId, line, choice를 사용하며, SessionState 값을 바꾼다.
        /// </summary>
        private static void Remember(string nodeId, string line, string choice)
        {
            SessionState.SetString(PENDING_NODE, nodeId ?? "");
            SessionState.SetString(PENDING_LINE, line ?? "");
            SessionState.SetString(PENDING_CHOICE, choice ?? "");
            SessionState.SetString(PENDING_FILE, _jumpFile ?? "");
        }

        /// <summary>
        /// Play를 새로 켜는 동안 이어받으려고 적어 둔 장면, 줄, 선택지, 대사 파일과 다시 켤 씬을 지운다. 편집기 창이 Play를 취소할 때도 부른다.
        /// 입력값은 없으며, SessionState 값을 지운다.
        /// </summary>
        public static void Forget()
        {
            SessionState.EraseString(PENDING_NODE);
            SessionState.EraseString(PENDING_LINE);
            SessionState.EraseString(PENDING_CHOICE);
            SessionState.EraseString(PENDING_FILE);
            SessionState.EraseString(RESTART_SCENE);
        }

        /// <summary>
        /// 대사가 지금 옮기려는 줄의 대사 파일과 같은지 본다. 고른 대사 파일이 없으면 같다고 본다.
        /// scriptName과 _jumpFile을 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private static bool IsJumpFile(string scriptName)
        {
            return string.IsNullOrEmpty(_jumpFile) || scriptName == _jumpFile;
        }

        /// <summary>
        /// 줄이 지금 화면에 떠 있는 줄인지 본다.
        /// line과 GameFx.CurrentLine을 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private static bool IsCurrentLine(string line)
        {
            return !string.IsNullOrEmpty(line) && GameFx.CurrentLine == line.Trim();
        }

        /// <summary>
        /// 지금 대화가 그 장면에 있고 고른 줄의 대사 파일을 읽는지 본다. 장면 판정은 멈출 때와 같은 IsAtNode를 쓴다.
        /// nodeId와 씬의 대화를 사용하며, 같은 장면이거나 알 수 없으면 true를 반환한다.
        /// </summary>
        private static bool IsCurrentNode(string nodeId)
        {
            // 같은 글이 다른 장면이나 다른 대사 파일에도 있어, 장면과 대사 파일이 함께 맞아야 지금 줄로 본다.
            return IsAtNode(nodeId) && IsShowingJumpFile();
        }

        /// <summary>
        /// 고른 씬이 지금 Play 중인 씬과 다른지 본다.
        /// scenePath와 지금 씬을 사용하며, 다르면 true를 반환한다. 고른 씬이 없으면 false를 반환한다.
        /// </summary>
        private static bool IsOtherScene(string scenePath)
        {
            return !string.IsNullOrEmpty(scenePath) && SceneManager.GetActiveScene().path != scenePath;
        }

        /// <summary>
        /// 선택지 글이 같은지 본다. 큰따옴표, 공백, 색 태그 차이는 무시한다.
        /// a와 b를 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private static bool SameText(string a, string b)
        {
            return Normalize(a) == Normalize(b);
        }

        /// <summary>
        /// 비교용으로 글에서 색 태그, 큰따옴표, 공백을 뺀다.
        /// text를 사용하며, 다듬은 글을 반환한다.
        /// </summary>
        private static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string plain = Regex.Replace(text, "<[^>]+>", "");
            return Regex.Replace(plain, "[\\s\"“”]", "");
        }

        /// <summary>
        /// Play에 들어가면 기다리던 장면 옮기기를 이어받고, Play를 나가면 멈춤과 기다리는 일을 지운다. 다른 씬으로 가려고 끈 것이면 그 씬으로 다시 켠다.
        /// state를 사용하며, 기다릴 일과 Paused를 바꾼다.
        /// </summary>
        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _playVersion = FxLineSource.Version;
                string line = SessionState.GetString(PENDING_LINE, "");
                string node = SessionState.GetString(PENDING_NODE, "");
                string choice = SessionState.GetString(PENDING_CHOICE, "");
                _jumpFile = SessionState.GetString(PENDING_FILE, "");
                SessionState.EraseString(PENDING_LINE);
                SessionState.EraseString(PENDING_NODE);
                SessionState.EraseString(PENDING_CHOICE);
                SessionState.EraseString(PENDING_FILE);
                if (node.Length > 0 || line.Length > 0) Begin(node, line, choice);
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                End("");
                Paused = false;
                _pausedOverWindow = false;
                _pauseLine = null;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                string scene = SessionState.GetString(RESTART_SCENE, "");
                if (scene.Length == 0) return;
                SessionState.EraseString(RESTART_SCENE);
                string node = SessionState.GetString(PENDING_NODE, "");
                string line = SessionState.GetString(PENDING_LINE, "");
                string choice = SessionState.GetString(PENDING_CHOICE, "");
                _jumpFile = SessionState.GetString(PENDING_FILE, "");
                // Play를 끈 처리가 다 끝난 뒤에 씬을 열도록 한 번 미룬다.
                EditorApplication.delayCall += () => StartPlay(scene, node, line, choice);
            }
        }

        /// <summary>
        /// 디렉터가 불러온 대사에 그 장면이 있는지 본다.
        /// director와 nodeId를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private static bool HasNode(EyeMazeDirector director, string nodeId)
        {
            if (director == null || string.IsNullOrEmpty(nodeId) || director.Client == null || director.Client.Script == null) return false;
            if (!IsJumpFile(director.Client.Script.Name)) return false;
            foreach (DialogueScript.Node node in director.Client.Script.Nodes)
            {
                if (node != null && node.Id == nodeId) return true;
            }
            return false;
        }

        /// <summary>
        /// 지금 줄을 띄우는 대화가 고른 줄의 대사 파일을 읽는지 본다. 미로 씬은 링 미로의 대화를, 그 밖의 씬은 디렉터의 대사를 본다.
        /// _jumpFile과 씬의 대화를 사용하며, 같거나 알 수 없으면 true를 반환한다.
        /// </summary>
        private static bool IsShowingJumpFile()
        {
            if (string.IsNullOrEmpty(_jumpFile)) return true;
            return !CurrentPlace(out string fileName, out _) || IsJumpFile(fileName);
        }

        /// <summary>
        /// 같은 답이 여러 선택지에 있을 때, 지금 읽는 답이 그 선택지에서 나온 것인지 본다. 선택지를 주지 않았거나 지금 선택지를 모르면 같다고 본다.
        /// choice와 지금 대화의 선택지를 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private static bool IsCurrentChoice(string choice)
        {
            if (string.IsNullOrEmpty(choice)) return true;
            string current = CurrentChoice();
            return current.Length == 0 || current == choice;
        }

        /// <summary>
        /// 지금 대화의 자리(대사 파일/장면)를 글 하나로 돌려준다. 자리가 바뀌었는지 비교하는 데 쓴다.
        /// 씬의 대화를 사용하며, "대사 파일/장면" 글을 반환한다. 대화가 없으면 빈 글이다.
        /// </summary>
        public static string CurrentPlaceKey()
        {
            return CurrentPlace(out string fileName, out string nodeId) ? fileName + "/" + nodeId : "";
        }

        /// <summary>
        /// 지금 읽는 답이 나온 선택지 글을 구한다. 미로 씬은 링 미로의 대화를, 그 밖의 씬은 디렉터의 대화를 본다.
        /// 씬의 대화를 사용하며, 선택지 글을 반환한다. 답을 읽는 중이 아니거나 모르면 빈 글이다.
        /// </summary>
        public static string CurrentChoice()
        {
            if (!Application.isPlaying) return "";
            ClientTalk talk = Object.FindAnyObjectByType<ClientTalk>();
            if (talk != null && talk.IsPlaying) return talk.ChoiceText;
            EyeMazeDirector director = Object.FindAnyObjectByType<EyeMazeDirector>();
            if (director == null || director.Dialogue == null || !director.Dialogue.IsReadingResponse) return "";
            return director.Dialogue.LastChoiceText;
        }

        /// <summary>
        /// 지금 줄을 띄우는 대화의 대사 파일과 장면을 구한다. 미로 씬은 링 미로의 대화를, 그 밖의 씬은 디렉터의 대사를 본다.
        /// 씬의 대화를 사용하며, 찾으면 true와 함께 대사 파일 이름과 장면 id(모르면 빈 글)를 넘긴다.
        /// </summary>
        public static bool CurrentPlace(out string fileName, out string nodeId)
        {
            fileName = "";
            nodeId = "";
            if (!Application.isPlaying) return false;
            ClientTalk talk = Object.FindAnyObjectByType<ClientTalk>();
            if (talk != null && talk.IsPlaying)
            {
                fileName = talk.ScriptName;
                nodeId = talk.SceneId;
                return true;
            }
            EyeMazeDirector director = Object.FindAnyObjectByType<EyeMazeDirector>();
            if (director == null || director.Client == null || director.Client.Script == null) return false;
            fileName = director.Client.Script.Name;
            DialogueScript.Node node = director.Dialogue != null ? director.Dialogue.CurrentNode : null;
            nodeId = node != null ? node.Id : "";
            return true;
        }

        /// <summary>
        /// 지금 대화의 장면이 멈출 줄의 장면인지 본다. 같은 대사 파일 안에서도 같은 글이 여러 장면에 있어 장면까지 맞춘다.
        /// _pauseNode와 씬의 대화를 사용하며, 맞거나 알 수 없으면 true를 반환한다.
        /// </summary>
        private static bool IsShowingPauseNode()
        {
            return IsAtNode(_pauseNode);
        }

        /// <summary>
        /// 지금 대화가 nodeId 장면에 있는지 본다. 엔딩 줄은 선택지를 고른 장면에 머문 채 떠서, 대사 파일의 장면이 아닌 id(엔딩 id 등)는 장면을 따지지 않는다.
        /// nodeId와 씬의 대화를 사용하며, 맞거나 알 수 없으면 true를 반환한다.
        /// </summary>
        private static bool IsAtNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return true;
            ClientTalk talk = Object.FindAnyObjectByType<ClientTalk>();
            if (talk != null && talk.IsPlaying) return !talk.HasScene(nodeId) || talk.SceneId == nodeId;
            EyeMazeDirector director = Object.FindAnyObjectByType<EyeMazeDirector>();
            if (director == null || director.Dialogue == null || director.Client == null || director.Client.Script == null) return true;
            DialogueScript.Node node = director.Dialogue.CurrentNode;
            if (node == null || director.Client.Script.Find(nodeId) == null) return true;
            return node.Id == nodeId;
        }

        /// <summary>
        /// 화면에 뜬 줄이 멈출 줄이면 게임 시간을 멈춘다.
        /// line을 사용하며, 멈출 줄을 비우고 Paused를 바꾼다.
        /// </summary>
        private static void OnLineShown(string line)
        {
            if (string.IsNullOrEmpty(_pauseLine) || line != _pauseLine.Trim()) return;
            // 같은 글이 다른 대사 파일에도 있으므로, 고른 줄의 대사 파일을 읽는 대화에서 뜬 때만 멈춘다.
            if (!IsShowingJumpFile() || !IsShowingPauseNode() || !IsCurrentChoice(_pauseChoice)) return;
            // 장면을 옮기기 전이나 선택지를 고르기 전에 같은 글이 먼저 떠도 멈추지 않는다.
            if (_stage == Stage.Prepare || (_stage == Stage.Choose && !_chosen)) return;
            Arrive();
        }

        /// <summary>
        /// 고른 줄에 닿았을 때 게임 시간을 멈추고 닿았다고 알린다.
        /// 지금 화면의 줄을 사용하며, 멈출 줄을 비우고 Paused를 바꾸고 JumpArrived를 알린다.
        /// </summary>
        private static void Arrive()
        {
            _pauseLine = null;
            Pause();
            if (!ArrivedInPlace) RestoreScreen(GameFx.CurrentLine);
            JumpArrived?.Invoke(GameFx.CurrentLine);
        }

        /// <summary>
        /// 닿은 줄 앞의 줄들이 건 지속 화면 효과를 다시 건다. 앞 줄을 건너뛰고 왔어도 직접 진행한 것과 같은 화면이 되게 한다.
        /// 앞 줄의 지속 효과는 남기고, Reset은 그보다 먼저 걸린 맞는 효과를 지운다. 소리 상자는 소리 되살리기가 맡는다.
        /// line(닿은 줄), 지금 대화의 대사 파일과 장면, 연출 표를 사용하며, 연출 재생기의 지속 화면 효과를 바꾼다.
        /// </summary>
        private static void RestoreScreen(string line)
        {
            if (string.IsNullOrWhiteSpace(line) || !FxPlayer.HasInstance || !CurrentPlace(out string fileName, out string nodeId)) return;
            FxCueTable table = Resources.Load<FxCueTable>(FxCueTable.RESOURCE_PATH);
            if (table == null) return;
            string key = line.Trim();
            List<string> before = FxLineSource.LinesBefore(FxLineSource.Load(), fileName, nodeId, key);
            if (before == null) return;
            FxPlayer.Instance.RestoreLingering(key, LingeringAfter(table, before));
        }

        /// <summary>
        /// 앞 줄들을 차례로 지나왔을 때 남아 있을 지속 화면 효과를 모은다. 지속 효과는 남기고, Reset은 그보다 먼저 걸린 맞는 효과를 지운다.
        /// table과 before(앞 줄 글, 적힌 순서)를 사용하며, 남은 효과와 그 효과를 건 줄의 목록을 건 순서대로 반환한다.
        /// </summary>
        private static List<KeyValuePair<FxEffect, string>> LingeringAfter(FxCueTable table, List<string> before)
        {
            List<KeyValuePair<FxEffect, string>> lingering = new List<KeyValuePair<FxEffect, string>>();
            List<KeyValuePair<FxEffect, string>> added = new List<KeyValuePair<FxEffect, string>>();
            foreach (string earlier in before)
            {
                FxCue cue = table.Find(earlier);
                if (cue == null) continue;
                added.Clear();
                foreach (FxEffect effect in cue.Effects)
                {
                    if (effect != null && effect.Enabled && effect.Persists && !(effect is FxSoundEffect)) added.Add(new KeyValuePair<FxEffect, string>(effect, earlier));
                }
                foreach (FxEffect effect in cue.Effects)
                {
                    if (!(effect is FxReset reset) || !reset.Enabled) continue;
                    lingering.RemoveAll(item => reset.Matches(item.Key));
                    // 같은 줄에서는 Reset보다 늦게 시작하는 효과를 풀지 않는다.
                    added.RemoveAll(item => reset.Matches(item.Key) && item.Key.Start <= reset.Start);
                }
                lingering.AddRange(added);
            }
            return lingering;
        }
    }
}
