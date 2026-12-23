using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 까마귀 사건마다 틀린 횟수, 메시지를 본 여부, 남은 메시지를 기록 쪽에서 읽은 여부, 지도에 온 단서를 본 여부, 해결 여부, 시신에서 알아낸 것을 받은 여부를 씬이 바뀌어도 기억한다. 틀린 횟수는 사건마다 따로 센다.
    /// </summary>
    public static class CrowCaseProgress
    {
        private static readonly Dictionary<string, int> _mistakes = new Dictionary<string, int>();
        private static readonly HashSet<string> _solved = new HashSet<string>();
        private static readonly HashSet<string> _messageSeen = new HashSet<string>();
        private static readonly HashSet<string> _messageRead = new HashSet<string>();
        private static readonly HashSet<string> _cluesRead = new HashSet<string>();
        private static readonly HashSet<string> _bodyExamined = new HashSet<string>();

        /// <summary>
        /// Play를 새로 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 사건마다의 틀린 횟수, 메시지를 본 사건, 메시지를 기록 쪽에서 읽은 사건, 단서를 본 사건, 해결한 사건, 시신을 조사한 사건을 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _mistakes.Clear();
            _solved.Clear();
            _messageSeen.Clear();
            _messageRead.Clear();
            _cluesRead.Clear();
            _bodyExamined.Clear();
        }

        /// <summary>
        /// 새 게임을 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 사건마다의 틀린 횟수, 메시지를 본 사건, 메시지를 기록 쪽에서 읽은 사건, 단서를 본 사건, 해결한 사건, 시신을 조사한 사건을 비운다.
        /// </summary>
        public static void ResetForNewGame() => ResetStatics();

        /// <summary>
        /// 사건에서 지금까지 틀린 횟수를 구한다.
        /// crowCase를 사용하며, 틀린 횟수를 반환한다.
        /// </summary>
        public static int MistakesOf(CrowCase crowCase) => _mistakes.TryGetValue(crowCase.name, out int count) ? count : 0;

        /// <summary>
        /// 사건을 해결했는지 구한다.
        /// crowCase를 사용하며, 해결했으면 참을 반환한다.
        /// </summary>
        public static bool IsSolved(CrowCase crowCase) => _solved.Contains(crowCase.name);

        /// <summary>
        /// 사건의 까마귀 메시지를 끝까지 봤는지 구한다.
        /// crowCase를 사용하며, 봤으면 참을 반환한다.
        /// </summary>
        public static bool IsMessageSeen(CrowCase crowCase) => _messageSeen.Contains(crowCase.name);

        /// <summary>
        /// 사건의 까마귀 메시지를 끝까지 본 것으로 기록한다.
        /// crowCase를 사용하며, 메시지를 본 사건 목록을 바꾼다.
        /// </summary>
        public static void MarkMessageSeen(CrowCase crowCase) => _messageSeen.Add(crowCase.name);

        /// <summary>
        /// 터미널의 기록 쪽에 남은 사건의 메시지를 읽었는지 구한다.
        /// crowCase를 사용하며, 읽었으면 참을 반환한다.
        /// </summary>
        public static bool IsMessageRead(CrowCase crowCase) => _messageRead.Contains(crowCase.name);

        /// <summary>
        /// 터미널의 기록 쪽에 남은 사건의 메시지를 읽은 것으로 기록한다.
        /// crowCase를 사용하며, 메시지를 읽은 사건 목록을 바꾼다.
        /// </summary>
        public static void MarkMessageRead(CrowCase crowCase) => _messageRead.Add(crowCase.name);

        /// <summary>
        /// 터미널의 지도에 온 사건의 단서를 봤는지 구한다.
        /// crowCase를 사용하며, 봤으면 참을 반환한다.
        /// </summary>
        public static bool IsCluesRead(CrowCase crowCase) => _cluesRead.Contains(crowCase.name);

        /// <summary>
        /// 터미널의 지도에 온 사건의 단서를 본 것으로 기록한다.
        /// crowCase를 사용하며, 단서를 본 사건 목록을 바꾼다.
        /// </summary>
        public static void MarkCluesRead(CrowCase crowCase) => _cluesRead.Add(crowCase.name);

        /// <summary>
        /// 사건에서 틀린 횟수를 하나 늘린다.
        /// crowCase를 사용하며, 늘어난 틀린 횟수를 반환한다.
        /// </summary>
        public static int AddMistake(CrowCase crowCase)
        {
            int count = MistakesOf(crowCase) + 1;
            _mistakes[crowCase.name] = count;
            return count;
        }

        /// <summary>
        /// 사건을 해결한 것으로 기록한다.
        /// crowCase를 사용하며, 해결한 사건 목록을 바꾼다.
        /// </summary>
        public static void MarkSolved(CrowCase crowCase) => _solved.Add(crowCase.name);

        /// <summary>
        /// 찾은 시신에서 알아낸 것을 나디아에게 받았는지 구한다.
        /// crowCase를 사용하며, 받았으면 참을 반환한다.
        /// </summary>
        public static bool IsBodyExamined(CrowCase crowCase) => _bodyExamined.Contains(crowCase.name);

        /// <summary>
        /// 찾은 시신에서 알아낸 것을 받은 것으로 기록한다.
        /// crowCase를 사용하며, 시신을 조사한 사건 목록을 바꾼다.
        /// </summary>
        public static void MarkBodyExamined(CrowCase crowCase) => _bodyExamined.Add(crowCase.name);

        /// <summary>
        /// 협력이 끝난 뒤 다시 할 때 그 사건의 틀린 횟수를 지운다.
        /// crowCase를 사용하며, 그 사건의 틀린 횟수를 0으로 바꾼다.
        /// </summary>
        public static void ClearMistakes(CrowCase crowCase) => _mistakes.Remove(crowCase.name);
    }
}
