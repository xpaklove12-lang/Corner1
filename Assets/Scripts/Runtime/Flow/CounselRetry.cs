using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상담에 실패해 실패 씬으로 넘어갈 때, 실패가 난 씬과 그 씬에 들어올 때의 플래그와 상담 기록을 기억한다.
    /// 실패 씬에서 기록을 다 쓴 뒤 게임오버 창의 "다시 하기"를 고르면 그 상태로 되돌려 실패가 난 씬을 다시 부른다.
    /// </summary>
    public static class CounselRetry
    {
        private static string _scene;
        private static bool _enterMaze;
        private static HashSet<string> _flags;
        private static HologramRecords.State _records;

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
        }

        /// <summary>
        /// 실패가 난 씬과 그 씬에 들어올 때의 상태를 기억한다.
        /// scene, enterMaze(그 씬에 미로로 바로 들어왔는지), flags, records를 사용하며, 기억한 씬과 상태를 바꾼다.
        /// </summary>
        public static void Remember(string scene, bool enterMaze, HashSet<string> flags, HologramRecords.State records)
        {
            _scene = scene;
            _enterMaze = enterMaze;
            _flags = flags;
            _records = records;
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
        }

        /// <summary>
        /// 플래그와 상담 기록을 실패가 난 씬에 들어올 때로 되돌리고 기억을 지운다.
        /// 기억한 상태를 사용하며, 플래그와 상담 기록을 바꾸고, 다시 부를 씬 이름과 enterMaze(미로로 바로 들어갈지)를 반환한다.
        /// </summary>
        public static string Restore(out bool enterMaze)
        {
            string scene = _scene;
            enterMaze = _enterMaze;
            Flags.Restore(_flags);
            HologramRecords.Restore(_records);
            Forget();
            return scene;
        }
    }
}
