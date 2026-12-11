using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 유니티 로그를 받아 등록된 출력처에 나눠 주는 정적 관리자.
    /// 씬 오브젝트 없이 첫 씬이 열리기 전에 시작하며, 기본 출력처는 오류를 기록 파일로 넘기는 출력처다.
    /// </summary>
    public static class LogManager
    {
        private static readonly object _lock = new object();
        private static readonly List<ILogSink> _sinks = new List<ILogSink>();
        private static bool _started;

        /// <summary>
        /// 기본 출력처를 붙이고 로그 수신을 시작한다.
        /// 입력값은 없으며, _sinks와 로그 이벤트 구독을 설정한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (_started) return;
            _started = true;

            Application.logMessageReceivedThreaded += OnLogReceived;
            Application.quitting += Shutdown;

            AddSink(new IssueLogSink());
        }

        /// <summary>
        /// 출력처를 열어 목록에 붙인다.
        /// 받은 출력처를 Open하며, 열기에 실패하면 붙이지 않고 게임은 계속 진행한다.
        /// </summary>
        public static void AddSink(ILogSink sink)
        {
            try { sink.Open(); }
            catch (Exception) { return; }

            lock (_lock) { _sinks.Add(sink); }
        }

        /// <summary>
        /// 로그 한 건을 모든 출력처에 넘긴다.
        /// 출력처 하나가 실패해도 다른 출력처에는 계속 넘긴다.
        /// </summary>
        private static void OnLogReceived(string condition, string stackTrace, LogType type)
        {
            lock (_lock)
            {
                foreach (ILogSink sink in _sinks)
                {
                    try { sink.Write(condition, stackTrace, type); }
                    catch (Exception) { }
                }
            }
        }

        /// <summary>
        /// 로그 수신을 멈추고 모든 출력처를 닫는다.
        /// 앱 종료 때 호출되며 _sinks를 비운다.
        /// </summary>
        private static void Shutdown()
        {
            Application.logMessageReceivedThreaded -= OnLogReceived;
            Application.quitting -= Shutdown;

            lock (_lock)
            {
                foreach (ILogSink sink in _sinks)
                {
                    try { sink.Close(); }
                    catch (Exception) { }
                }
                _sinks.Clear();
                _started = false;
            }
        }
    }
}
