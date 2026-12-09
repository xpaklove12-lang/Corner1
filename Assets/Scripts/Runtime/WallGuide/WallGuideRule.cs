using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 층을 돌리는 동안 길을 어디까지 다시 그려 보일지. None은 손을 뗀 뒤에만, HeldLayer는 돌리고 있는 층을 빠져나갈 때까지만, Full은 끝까지 보인다.
    /// </summary>
    public enum WallGuidePreview { None, HeldLayer, Full }

    /// <summary>
    /// 깊이 하나에서 쓰는 규칙 묶음. 플레이어가 쓸 수 있는 손길(층 돌리기, 벽 세우기, 틈 내기)과 눈의 반응(깜빡일 때 뒤바뀌는 자리),
    /// 판을 만드는 값을 담는다. 깊이마다 다른 묶음을 두어 같은 판에서 푸는 방식을 바꾼다.
    /// </summary>
    [Serializable]
    public class WallGuideRule
    {
        [Header("층 돌리기")]
        [Tooltip("바깥 층부터 차례로, 플레이어가 돌릴 수 있는 층인지. 목록보다 안쪽 층은 돌릴 수 있다")]
        [SerializeField] private bool[] _turnable = { true, true, true };
        [Tooltip("층을 돌리는 동안 길을 어디까지 다시 그려 보일지. None은 손을 뗀 뒤에만, HeldLayer는 돌리고 있는 층을 빠져나갈 때까지만, Full은 끝까지")]
        [SerializeField] private WallGuidePreview _preview = WallGuidePreview.None;

        [Header("손길")]
        [Tooltip("눈을 꾹 감기 전까지 댈 수 있는 손길의 여유. 풀이에 드는 손길 수에 이만큼을 더한다. 음수이면 손길을 세지 않는다")]
        [SerializeField, Min(-1)] private int _spareTouches = 2;
        [Tooltip("눈을 꾹 감았다 뜰 때마다 더 얹어 주는 손길의 수")]
        [SerializeField, Min(0)] private int _extraPerSqueeze = 1;
        [Tooltip("눈을 꾹 감아 얹어 주는 손길이 이 수를 넘지 않는다")]
        [SerializeField, Min(0)] private int _maxExtraTouches = 6;

        [Header("벽")]
        [Tooltip("시선이 지나는 길 위에 세울 수 있는 벽의 수")]
        [SerializeField, Min(0)] private int _walls;
        [Tooltip("시선을 막는 벽에 낼 수 있는 틈의 수")]
        [SerializeField, Min(0)] private int _opens;

        [Header("눈의 반응")]
        [Tooltip("시선이 기억을 스쳐 눈을 깜빡일 때마다 열림과 닫힘이 뒤바뀌는 자리의 수")]
        [SerializeField, Min(0)] private int _flips;

        [Header("판 만들기")]
        [Tooltip("고리 하나에 내는 틈의 수")]
        [SerializeField, Min(1)] private int _gapsPerRing = 3;
        [Tooltip("같은 고리의 틈 사이에 두는 가장 짧은 거리(칸)")]
        [SerializeField, Min(1)] private int _gapSpacing = 3;
        [Tooltip("판 전체에 더 세우는 가로막는 벽의 수. 고리 하나에 하나까지만 선다")]
        [SerializeField, Min(0)] private int _barriers = 2;
        [Tooltip("풀이가 되는 길에 벽에 닿아 돌아서는 구간을 넣을지. 끄면 풀이는 한쪽으로만 돌며 안쪽으로 떨어진다")]
        [SerializeField] private bool _bounces = true;
        [Tooltip("알맞은 판이 나올 때까지 다시 만들어 보는 횟수")]
        [SerializeField, Min(1)] private int _tries = 30;
        [Tooltip("층만 돌려 풀리는 맞춤이 이 수보다 많은 판은 너무 쉬운 판으로 보고 다시 만든다")]
        [SerializeField, Min(1)] private int _maxEasySolutions = 2000;

        [Header("안내 글")]
        [Tooltip("이 깊이에서 처음 손댈 수 있게 되었을 때 띄우는 한마디")]
        [SerializeField, TextArea] private string _hint;

        public WallGuidePreview Preview => _preview;
        public bool PreviewWhileTurning => _preview == WallGuidePreview.Full;
        public int SpareTouches => _spareTouches;
        public bool CountsTouches => _spareTouches >= 0;
        public int ExtraPerSqueeze => _extraPerSqueeze;
        public int MaxExtraTouches => _maxExtraTouches;
        public int Walls => _walls;
        public int Opens => _opens;
        public int Flips => _flips;
        public int GapsPerRing => _gapsPerRing;
        public int GapSpacing => _gapSpacing;
        public int Barriers => _barriers;
        public bool Bounces => _bounces;
        public int Tries => _tries;
        public int MaxEasySolutions => _maxEasySolutions;
        public string Hint => _hint;

        /// <summary>
        /// 규칙 묶음 하나를 만든다.
        /// turnable(층마다 돌릴 수 있는지), walls, opens, flips, spareTouches(손길의 여유, 음수이면 세지 않음), hint를 사용하며, 각 필드를 채운다.
        /// </summary>
        public WallGuideRule(bool[] turnable, int walls, int opens, int flips, int spareTouches, string hint)
        {
            _turnable = turnable;
            _spareTouches = spareTouches;
            _walls = walls;
            _opens = opens;
            _flips = flips;
            _hint = hint;
        }

        /// <summary>
        /// 판을 만드는 값까지 정해 규칙 묶음 하나를 만든다.
        /// turnable, walls, opens, flips, spareTouches, preview(돌리는 동안 길을 어디까지 보일지), gapsPerRing(고리마다 내는 틈의 수),
        /// barriers(더 세우는 가로막는 벽의 수), bounces(풀이에 돌아서는 구간을 넣을지), hint,
        /// maxEasySolutions(층만 돌려 풀리는 맞춤을 이 수 이하로 고른다)를 사용하며, 각 필드를 채운다.
        /// </summary>
        public WallGuideRule(bool[] turnable, int walls, int opens, int flips, int spareTouches, WallGuidePreview preview, int gapsPerRing,
            int barriers, bool bounces, string hint, int maxEasySolutions = 2000) : this(turnable, walls, opens, flips, spareTouches, hint)
        {
            _preview = preview;
            _gapsPerRing = gapsPerRing;
            _barriers = barriers;
            _bounces = bounces;
            _maxEasySolutions = maxEasySolutions;
        }

        /// <summary>
        /// 플레이어가 돌릴 수 있는 층인지 확인한다.
        /// band(바깥부터 센 층 번호)를 사용하며, 돌릴 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanTurn(int band) => band >= 0 && (_turnable == null || band >= _turnable.Length || _turnable[band]);
    }
}
