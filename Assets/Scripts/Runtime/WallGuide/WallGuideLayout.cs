using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 깊이 하나의 육각 길 판을 글로 적어 둔다. 위에서부터 일곱 줄이고, 줄마다 4·5·6·7·6·5·4칸을 띄어 쓴다. 가운데 줄의 가운데 칸이 동공 문이다.
    /// 칸 글: 'o' 길, '.' 빈자리, 'S' 출발, 'D' 동공 문, 'E' 처음에 뜬 눈꺼풀, 'e' 처음에 감긴 눈꺼풀,
    /// 'A0'처럼 글자와 숫자 둘은 기억이다. 글자(A~C)는 기억이고, 숫자(0~2)는 그 기억이 실패할 때마다 물러나는 단계다. 기억 자리 칸은 길이다.
    /// </summary>
    [Serializable]
    public class WallGuideLayout
    {
        [Tooltip("위에서부터 일곱 줄. 줄마다 4·5·6·7·6·5·4칸을 띄어 쓴다")]
        [SerializeField] private string[] _rows;
        [Tooltip("처음 받는 실. 길을 한 칸 이을 때마다 하나씩 쓴다")]
        [SerializeField, Min(1)] private int _thread = 4;
        [Tooltip("기억마다 길이 그 기억에 닿을 때 더 주는 실. A, B, C 순서다")]
        [SerializeField] private int[] _gifts;
        [Tooltip("이 깊이에 처음 들어왔을 때 한 번 띄우는 한마디. 비우면 띄우지 않는다")]
        [SerializeField, TextArea(1, 3)] private string _hint;

        public string[] Rows => _rows;
        public int Thread => _thread;
        public int[] Gifts => _gifts;
        public string Hint => _hint;

        /// <summary>
        /// 판 하나를 글로 만든다. rows, thread, gifts, hint를 사용하며, 값을 담는다.
        /// </summary>
        public WallGuideLayout(string[] rows, int thread, int[] gifts, string hint)
        {
            _rows = rows;
            _thread = thread;
            _gifts = gifts;
            _hint = hint;
        }

        /// <summary>
        /// 설비관리자 상담의 세 깊이 판을 만든다. 모든 판은 검사기로 세 단계 모두 풀리는 것과, 처음 실을 하나만 덜 주어도 풀리지 않는 것을 확인했다. 첫 판은 막히는 칸이 없어 물러나지 않으므로 세 단계 자리를 한 칸에 둔다.
        /// 깊이마다 규칙을 하나씩 더한다. 첫 깊이는 실과 기억이 주는 실, 둘째는 깜빡일 때마다 바뀌는 눈꺼풀, 셋째는 깜빡일 때마다 번지는 상처다.
        /// 둘째 판은 가까운 큰 기억부터 가면 감긴 눈에 막히고, 먼 작은 기억을 먼저 읽어 그 눈이 뜰 때 지나야 풀린다. 기억이 물러난 단계에서도 처음 감긴 눈을 뜬 때 지나야 풀린다.
        /// 입력값은 없으며, 깊이 순서의 판 배열을 반환한다.
        /// </summary>
        public static WallGuideLayout[] Defaults() => new[]
        {
            new WallGuideLayout(new[]
            {
                "o  o  o  o",
                "o  B0B1B2 o  o  S",
                "o  o  o  o  o  o",
                "o  o  o  D  o  o  o",
                "o  .  o  o  A0A1A2 o",
                "o  .  o  o  o",
                "o  .  o  o",
            }, 3, new[] { 2, 4 }, "흰 고리에서 마우스를 끌어 길을 그린다."),
            new WallGuideLayout(new[]
            {
                "o  S  o  B0",
                "C0 o  o  .  o",
                ".  e  o  o  o  E",
                "o  A0 o  D  o  B1 B2",
                "C1 o  o  o  e  o",
                "o  .  C2 A1 E",
                "o  .  E  A2",
            }, 5, new[] { 3, 4, 1 }, "이제 기억을 읽을 때마다 그녀가 깜빡이고, 그때마다 뜬 눈은 감기고 감긴 눈은 뜬다. 감긴 눈에 막히면 기억이 멀어지고 아래 흰 점이 하나 꺼진다."),
            new WallGuideLayout(new[]
            {
                "o  o  B0 o",
                "o  B1 o  e  o",
                "B2 E  A1 o  A0 o",
                "o  A2 o  D  1  o  S",
                ".  C2 3  2  2  o",
                "E  .  C1 3  C0",
                ".  o  e  .",
            }, 5, new[] { 2, 1, 3 }, "깜빡일 때마다 상처 위 붉은 점이 하나씩 꺼지고, 다 꺼진 상처는 번져 길을 막는다. 번진 상처는 돌아오지 않는다."),
        };
    }
}
