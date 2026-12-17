using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>음성 기록에 쌓인 말과 그 순서, 눈마다 주인으로 적은 이름을 기억한다. 눈 속에 다녀오느라 씬을 떠났다 와도 이어 간다. 눈 번호는 음성을 추출하는 눈들 가운데의 순서다.</summary>
    public static class VoiceRecordProgress
    {
        private const int NONE = -1;

        /// <summary>추출한 말들. 위에서부터 보이는 순서이고, x가 눈 번호, y가 그 눈의 몇 번째 말인지다</summary>
        public static List<Vector2Int> Lines { get; } = new List<Vector2Int>();
        /// <summary>눈마다 주인으로 적은 이름 번호. 적지 않았으면 -1이다</summary>
        public static int[] Picks { get; private set; } = new int[0];
        /// <summary>적은 이름이 모두 맞아 승인됐는지</summary>
        public static bool Approved { get; set; }

        /// <summary>
        /// Play를 새로 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 추출한 말과 적은 이름, 승인을 비운다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Lines.Clear();
            Picks = new int[0];
            Approved = false;
        }

        /// <summary>
        /// 새 게임을 시작할 때 기억을 지운다.
        /// 입력값은 없으며, 추출한 말과 적은 이름, 승인을 비운다.
        /// </summary>
        public static void ResetForNewGame() => ResetStatics();

        /// <summary>
        /// 눈마다 이름을 적을 자리를 만든다. 이미 있으면 그대로 둔다.
        /// count(눈의 수)를 사용하며, Picks를 바꾼다.
        /// </summary>
        public static void Prepare(int count)
        {
            if (Picks.Length == count) return;
            Picks = new int[count];
            Array.Fill(Picks, NONE);
        }

        /// <summary>
        /// 그 눈의 말을 추출했는지 알려 준다.
        /// eye(눈 번호)를 사용하며, 추출했으면 true를 반환한다.
        /// </summary>
        public static bool IsExtracted(int eye) => Lines.Exists(line => line.x == eye);
    }
}
