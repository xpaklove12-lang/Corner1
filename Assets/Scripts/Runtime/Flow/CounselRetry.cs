using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상담에 실패해 실패 씬으로 넘어갈 때, 실패가 난 씬과 그 씬에 들어올 때의 플래그와 상담 기록을 기억한다.
    /// 실패 씬에서 기록을 다 쓴 뒤 게임오버 창의 "다시 하기"를 고르면 그 상태로 되돌려 실패가 난 씬을 다시 부른다.
    /// 씬이 처음이 아닌 자리부터 다시 하게 하려면 그 자리 번호를 함께 기억하고, 다시 부른 씬이 TakeResumePoint로 가져간다.
    /// </summary>
    public static class CounselRetry
    {
        private static string _scene;
        private static bool _enterMaze;
        private static HashSet<string> _flags;
        private static HologramRecords.State _records;
        // 실패할 때 기억한 이어 할 자리 번호와, 다시 하기로 되돌린 뒤 다시 부른 씬이 가져갈 번호. -1이면 처음부터다.
        private static int _resumePoint = -1;
        private static int _pendingResumePoint = -1;

        /// <summary>다시 할 실패한 씬을 기억하고 있는지</summary>
        public static bool HasScene => !string.IsNullOrEmpty(_scene);

        /// <summary>
        /// Play를 새로 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 기억한 씬과 상태를 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Forget();
            _pendingResumePoint = -1;
        }

        /// <summary>
        /// 새 게임을 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 기억한 씬과 상태, 이어 할 자리 번호를 비운다.
        /// </summary>
        public static void ResetForNewGame() => ResetStatics();

        /// <summary>
        /// 실패가 난 씬과 그 씬에 들어올 때의 상태를 기억한다.
        /// scene, enterMaze(그 씬에 미로로 바로 들어왔는지), flags, records, resumePoint(그 씬이 이어 할 자리 번호, -1이면 처음부터)를 사용하며, 기억한 씬과 상태를 바꾼다.
        /// </summary>
        public static void Remember(string scene, bool enterMaze, HashSet<string> flags, HologramRecords.State records, int resumePoint = -1)
        {
            _scene = scene;
            _enterMaze = enterMaze;
            _flags = flags;
            _records = records;
            _resumePoint = resumePoint;
        }

        /// <summary>
        /// 기억한 씬과 상태를 지운다. 실패 씬에서 그대로 진행할 때 쓴다.
        /// 입력값은 없으며, 기억한 씬과 상태를 비운다.
        /// </summary>
        public static void Forget()
        {
            _scene = null;
            _enterMaze = false;
            _flags = null;
            _records = null;
            _resumePoint = -1;
        }

        /// <summary>
        /// 플래그와 상담 기록을 실패가 난 씬에 들어올 때로 되돌리고 기억을 지운다.
        /// 기억한 상태를 사용하며, 플래그, 상담 기록, 다시 부른 씬이 가져갈 이어 할 자리 번호를 바꾸고, 다시 부를 씬 이름과 enterMaze(미로로 바로 들어갈지)를 반환한다.
        /// </summary>
        public static string Restore(out bool enterMaze)
        {
            string scene = _scene;
            enterMaze = _enterMaze;
            Flags.Restore(_flags);
            HologramRecords.Restore(_records);
            _pendingResumePoint = _resumePoint;
            Forget();
            return scene;
        }

        /// <summary>
        /// 다시 하기로 부른 씬이 이어 할 자리 번호를 가져가고 지운다. 한 번만 가져갈 수 있다.
        /// 다시 하기로 되돌린 이어 할 자리 번호를 사용하며, 그 번호(없으면 -1)를 반환하고 비운다.
        /// </summary>
        public static int TakeResumePoint()
        {
            int point = _pendingResumePoint;
            _pendingResumePoint = -1;
            return point;
        }
    }
}
