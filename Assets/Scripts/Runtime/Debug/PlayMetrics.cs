using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 장면 전환, 퍼즐, 대사 줄의 시간과 조작 횟수를 Metric 표시가 붙은 로그 한 줄로 남기는 정적 도우미.
    /// 로그는 Debug.Log로 찍히므로 LogManager의 출력처에 그대로 남는다. 게임 동작에는 영향을 주지 않는다.
    /// </summary>
    public static class PlayMetrics
    {
        private const string TAG = "[Metric] ";

        // 무엇을 잴지 정할 때까지 측정을 꺼 둔다. 꺼져 있어도 오류는 기록 파일에 남는다.
        private static readonly bool _measuring = false;

        /// <summary>퍼즐 한 번의 시작 시각과 조작 횟수</summary>
        private class PuzzleSession
        {
            public float StartTime;
            public int Moves;
            public int Space;
        }

        private static readonly Dictionary<string, PuzzleSession> _puzzles = new Dictionary<string, PuzzleSession>();
        private static string _sceneName;
        private static float _sceneStartTime;
        private static float _prologueStartTime = -1f;
        private static int _lineCount;
        private static string _sessionId;
        private static StreamWriter _jsonWriter;
        private static bool _quitting;
        private static readonly object _jsonLock = new object();
        private static bool _sessionStarted;
        private static float _choiceShownAt = -1f;

        /// <summary>
        /// 씬 로드 이벤트를 구독해 장면 전환 시각을 남기도록 시작한다.
        /// 입력값은 없으며, 현재 씬 이름과 시작 시각을 기록한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            _puzzles.Clear();
            _sceneName = null;
            _prologueStartTime = -1f;
            _lineCount = 0;
            _sessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
            _jsonWriter = null;
            _quitting = false;
            _sessionStarted = false;
            _choiceShownAt = -1f;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.quitting += OnQuitting;
        }

        /// <summary>
        /// 첫 씬은 로드 이벤트를 놓칠 수 있어, 첫 씬이 열린 뒤 아직 시작이 기록되지 않았으면 지금 씬을 시작으로 남긴다.
        /// 입력값은 없으며, 현재 씬 이름과 시작 시각을 기록한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LogFirstScene()
        {
            if (!string.IsNullOrEmpty(_sceneName)) return;
            Scene scene = SceneManager.GetActiveScene();
            _sceneName = scene.name;
            _sceneStartTime = Time.realtimeSinceStartup;
            EmitSessionStart();
            Emit($"Scene start {scene.name}", "scene", "start", ("scene", scene.name));
        }

        /// <summary>
        /// 씬이 새로 로드되면 이전 씬에서 머문 시간과 새 씬 이름을 남긴다.
        /// scene과 mode를 받으며, 단독 로드일 때만 현재 씬 이름과 시작 시각을 바꾼다.
        /// </summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            float now = Time.realtimeSinceStartup;
            if (string.IsNullOrEmpty(_sceneName))
            {
                EmitSessionStart();
            Emit($"Scene start {scene.name}", "scene", "start", ("scene", scene.name));
            }
            else
            {
                Emit($"Scene change {_sceneName} -> {scene.name} stayed={(now - _sceneStartTime):F1}s", "scene", "change", ("from", _sceneName), ("to", scene.name), ("sec", now - _sceneStartTime));
            }
            _sceneName = scene.name;
            _sceneStartTime = now;
            _puzzles.Clear();
        }

        /// <summary>
        /// 앱이 끝날 때 마지막 씬에서 머문 시간을 남긴다.
        /// 입력값은 없으며, 이벤트 구독을 해제한다.
        /// </summary>
        private static void OnQuitting()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.quitting -= OnQuitting;
            if (!string.IsNullOrEmpty(_sceneName))
            {
                float stayed = Time.realtimeSinceStartup - _sceneStartTime;
                Emit($"Scene end {_sceneName} stayed={stayed:F1}s", "scene", "end", ("scene", _sceneName), ("sec", stayed));
            }
            Emit("Session end", "session", "end", ("sec", Time.realtimeSinceStartup));
            if (_jsonWriter != null)
            {
                _jsonWriter.Dispose();
                _jsonWriter = null;
            }
            _quitting = true;
        }

        /// <summary>
        /// 실행 시작 기록을 한 번만 남긴다. 빌드 버전, 플랫폼, 유니티 버전을 담는다.
        /// 이미 남겼으면 아무것도 하지 않는다.
        /// </summary>
        private static void EmitSessionStart()
        {
            if (_sessionStarted) return;
            _sessionStarted = true;
            Emit($"Session start {Application.version} {Application.platform}", "session", "start",
                ("platform", Application.platform.ToString()), ("unity", Application.unityVersion), ("debug_build", Debug.isDebugBuild));
        }

        /// <summary>
        /// 선택지가 다 나타나 고를 수 있게 된 순간을 기록한다. 고르는 데 걸린 시간을 재는 시작점이다.
        /// 이미 시작한 상태면 처음 시각을 유지한다.
        /// </summary>
        public static void ChoiceShown()
        {
            if (_choiceShownAt < 0f) _choiceShownAt = Time.realtimeSinceStartup;
        }

        /// <summary>
        /// 선택지를 고른 순간을 남긴다. 고른 내용은 남기지 않고 번호와 걸린 시간만 남긴다.
        /// source(선택지를 낸 곳), index(고른 번호), optionCount(화면에 있던 선택지 수, 모르면 -1)를 사용하며, 시작점이 없으면 시간은 -1로 남긴다.
        /// </summary>
        public static void ChoiceMade(string source, int index, int optionCount)
        {
            float sec = _choiceShownAt >= 0f ? Time.realtimeSinceStartup - _choiceShownAt : -1f;
            _choiceShownAt = -1f;
            Emit($"Choice {source} #{index}/{optionCount} {sec:F1}s", "dialogue", "choice", ("source", source), ("choice_index", index), ("option_count", optionCount), ("sec", sec));
        }

        /// <summary>
        /// 프롤로그(시작 독백)가 시작된 순간을 남긴다.
        /// 입력값은 없으며, 시작 시각을 기록한다.
        /// </summary>
        public static void PrologueBegin()
        {
            _prologueStartTime = Time.realtimeSinceStartup;
            Emit("Prologue start", "flow", "prologue_start");
        }

        /// <summary>
        /// 프롤로그가 끝난 순간과 걸린 시간을 남긴다.
        /// 시작이 기록되지 않았으면 아무것도 하지 않는다.
        /// </summary>
        public static void PrologueEnd()
        {
            if (_prologueStartTime < 0f) return;
            float took = Time.realtimeSinceStartup - _prologueStartTime;
            Emit($"Prologue end took={took:F1}s", "flow", "prologue_end", ("sec", took));
            _prologueStartTime = -1f;
        }

        /// <summary>
        /// 퍼즐 한 번의 기록을 시작하고 진입 줄을 남긴다. 같은 이름이 이미 진행 중이면 먼저 중도 포기로 끝낸다.
        /// name을 사용하며, 조작 횟수를 0으로 두고 시작 시각을 기록한다.
        /// </summary>
        public static void PuzzleBegin(string name)
        {
            if (_puzzles.ContainsKey(name)) PuzzleEnd(name, false);
            _puzzles[name] = new PuzzleSession { StartTime = Time.realtimeSinceStartup };
            Emit($"Puzzle {name} enter", "puzzle", "enter", ("name", name));
        }

        /// <summary>
        /// 진행 중인 퍼즐의 움직임 횟수를 1 올린다. 진행 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public static void PuzzleMove(string name)
        {
            if (_puzzles.TryGetValue(name, out PuzzleSession s)) s.Moves++;
        }

        /// <summary>
        /// 진행 중인 퍼즐의 스페이스바 횟수를 1 올린다. 진행 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public static void PuzzleSpace(string name)
        {
            if (_puzzles.TryGetValue(name, out PuzzleSession s)) s.Space++;
        }

        /// <summary>
        /// 퍼즐 기록을 끝내고 결과 한 줄을 남긴다. 진행 중이 아니면 아무것도 하지 않는다.
        /// name과 cleared(풀었으면 true)를 사용하며, 걸린 초, 움직임, 스페이스바 횟수를 로그로 남기고 기록을 지운다.
        /// </summary>
        public static void PuzzleEnd(string name, bool cleared)
        {
            if (!_puzzles.TryGetValue(name, out PuzzleSession s)) return;
            _puzzles.Remove(name);
            string result = cleared ? "cleared" : "left";
            float sec = Time.realtimeSinceStartup - s.StartTime;
            Emit($"Puzzle {name} {result} {sec:F1}s moves={s.Moves} space={s.Space}", "puzzle", cleared ? "clear" : "left", ("name", name), ("sec", sec), ("moves", s.Moves), ("space", s.Space));
        }

        /// <summary>
        /// 대사 한 줄의 표시 결과를 남긴다. 내용은 남기지 않고 줄 번호와 글 칸 이름만 남긴다.
        /// source(글 칸 이름), total(나온 뒤 넘어갈 때까지 초), typing(글자가 다 찍힌 때까지 초), skipped(찍는 도중 건너뛰었는지)를 사용한다.
        /// </summary>
        public static void Line(string source, float total, float typing, bool skipped)
        {
            _lineCount++;
            Emit($"Line #{_lineCount} {source} {total:F1}s typing={typing:F1}s skipped={(skipped ? "true" : "false")}", "dialogue", "line", ("index", _lineCount), ("source", source), ("sec", total), ("typing_sec", typing), ("wait_sec", Mathf.Max(0f, total - typing)), ("skipped", skipped));
        }

        /// <summary>
        /// 기록 한 건을 콘솔 로그 한 줄과 분석용 JSON 한 줄로 함께 남긴다. 측정을 꺼 뒀으면 아무것도 남기지 않는다.
        /// text(로그 문장), category(큰 분류), eventName(세부 종류), fields(이름과 값 묶음)를 사용하며, Metrics 파일에 한 줄을 더한다.
        /// </summary>
        private static void Emit(string text, string category, string eventName, params (string key, object value)[] fields)
        {
            if (!_measuring) return;
            // 종료 중에는 시간이 되돌아가 값이 어긋나므로 새로 남기지 않는다.
            if (_quitting) return;
            Debug.Log(TAG + text);
            WriteJson(category, eventName, fields);
        }

        /// <summary>
        /// 오류, 예외, 단언 실패 한 건을 분석용 파일에 남긴다. 글 길이는 2000자까지 자른다.
        /// type(로그 종류), condition(메시지), stackTrace(발생 위치)를 사용하며, 일반 로그와 경고는 남기지 않는다.
        /// </summary>
        public static void LogIssue(LogType type, string condition, string stackTrace)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            if (_quitting) return;
            WriteJson("log", type.ToString().ToLowerInvariant(), ("message", Trim(condition)), ("stack", Trim(stackTrace)));
        }

        /// <summary>
        /// 글이 너무 길면 앞부분만 남긴다.
        /// text를 사용하며, 2000자 이하의 글을 반환한다.
        /// </summary>
        private static string Trim(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Length > 2000 ? text.Substring(0, 2000) : text;
        }

        /// <summary>
        /// 분석용 파일에 JSON 한 줄을 쓴다. 다른 스레드에서 불려도 줄이 섞이지 않게 잠근다.
        /// category(큰 분류), eventName(세부 종류), fields(이름과 값 묶음)를 사용하며, 파일을 쓰지 못해도 게임은 계속 진행한다.
        /// </summary>
        private static void WriteJson(string category, string eventName, params (string key, object value)[] fields)
        {
            lock (_jsonLock)
            {
                try
                {
                    if (_jsonWriter == null) OpenJsonFile();
                    var sb = new StringBuilder(160);
                    sb.Append("{\"t\":\"").Append(DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fffzzz", CultureInfo.InvariantCulture)).Append('"');
                    sb.Append(",\"session\":\"").Append(_sessionId).Append('"');
                    sb.Append(",\"version\":").Append(Quote(Application.version));
                    sb.Append(",\"category\":").Append(Quote(category));
                    sb.Append(",\"event\":").Append(Quote(eventName));
                    foreach ((string key, object value) in fields) sb.Append(',').Append(Quote(key)).Append(':').Append(ToJson(value));
                    sb.Append('}');
                    _jsonWriter.WriteLine(sb.ToString());
                }
                catch (Exception)
                {
                    // 분석용 파일을 쓰지 못해도 게임은 계속 진행한다.
                }
            }
        }

        /// <summary>
        /// 분석용 JSON Lines 파일을 연다. 임시로 바탕화면의 Logs 폴더에 시작 시각 이름으로 만들고, 지우지 않고 계속 쌓는다.
        /// _jsonWriter를 설정하며, 저장 위치를 바꿀 때는 이 메서드만 고친다.
        /// </summary>
        private static void OpenJsonFile()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Logs");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "Metrics_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".jsonl");
            _jsonWriter = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite), new UTF8Encoding(false)) { AutoFlush = true };
        }

        /// <summary>
        /// 값을 JSON 조각으로 바꾼다. 글은 따옴표로 감싸고, 참거짓과 숫자는 그대로 쓴다.
        /// value를 사용하며, JSON 문자열을 반환한다.
        /// </summary>
        private static string ToJson(object value)
        {
            switch (value)
            {
                case bool b: return b ? "true" : "false";
                case float f: return f.ToString("F2", CultureInfo.InvariantCulture);
                case int i: return i.ToString(CultureInfo.InvariantCulture);
                default: return Quote(value?.ToString() ?? "");
            }
        }

        /// <summary>
        /// 글을 JSON 문자열로 감싸고 따옴표, 역슬래시, 줄바꿈을 이스케이프한다.
        /// text를 사용하며, 따옴표를 포함한 JSON 문자열을 반환한다.
        /// </summary>
        private static string Quote(string text)
        {
            var sb = new StringBuilder(text.Length + 2);
            sb.Append('"');
            foreach (char c in text)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }
    }
}
