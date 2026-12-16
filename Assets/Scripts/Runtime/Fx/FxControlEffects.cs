using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>Reset이 풀어 줄 지속 효과의 종류</summary>
    public enum FxResetScope
    {
        [InspectorName("지속 중인 효과 전부")] All,
        [InspectorName("카메라 효과만")] Camera,
        [InspectorName("화면 효과만")] Screen,
        [InspectorName("소리만")] Sound,
    }

    /// <summary>
    /// Reset: Return을 끈 채 걸려 있는 효과들을 원래대로 되돌린다. 시작 시각에 한 번 풀고, 되돌아가는 시간과 보간은
    /// 효과마다 정한 나가는 시간을 쓰거나 이 상자의 나가는 시간으로 맞춘다. 대상을 요소로 고르면 그 요소에 건 효과만 푼다.
    /// </summary>
    [Serializable]
    public class FxReset : FxEffect
    {
        [Header("효과")]
        [FxLabel("풀 효과")]
        [SerializeField] private FxResetScope _scope = FxResetScope.All;
        [FxLabel("효과마다 정한 나가는 시간 쓰기")]
        [SerializeField] private bool _useOwnTiming = true;

        public override string DisplayName => "Reset";
        public override FxCategory Category => FxCategory.Control;
        public override bool HasReturnOption => false;
        /// <summary>풀리는 효과가 자기 나가는 시간과 보간으로 돌아가는지</summary>
        public bool UseOwnTiming => _useOwnTiming;
        /// <summary>소리 상자가 낸 효과음·음악·환경음도 끄는지. 전부와 소리만일 때 끄고, 요소를 고른 Reset은 소리를 건드리지 않는다</summary>
        public bool StopsSounds => (_scope == FxResetScope.All || _scope == FxResetScope.Sound) && Target != FxTarget.Element;

        /// <summary>
        /// 처음 되돌아가는 시간과 보간을 넣는다. 천천히 출발해 천천히 원래대로 닿는다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxReset()
        {
            SetTiming(0.01f, 0f, 0.3f, 1f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 되돌아가는 시간을 넣는다. 약은 빠르게, 강은 천천히 돌아간다. 고른 시간이 쓰이도록 효과마다 정한 나가는 시간 쓰기를 끈다.
        /// level을 사용하며, 나가는 시간과 _useOwnTiming을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _useOwnTiming = false;
            switch (level)
            {
                case FxLevel.Low: SetTiming(0.01f, 0f, 0.15f, 1f); break;
                case FxLevel.Mid: SetTiming(0.01f, 0f, 0.3f, 1f); break;
                default: SetTiming(0.01f, 0f, 0.6f, 1f); break;
            }
        }

        /// <summary>
        /// 지속 중인 효과가 이 Reset이 풀 대상인지 본다. 종류 범위를 보고, 대상이 요소면 같은 요소에 건 효과만 고른다.
        /// effect를 사용하며, 풀 대상이면 true를 반환한다.
        /// </summary>
        public bool Matches(FxEffect effect)
        {
            if (effect == null || effect is FxReset || !effect.Persists) return false;
            if (_scope == FxResetScope.Camera && !(effect is FxCameraEffect)) return false;
            if (_scope == FxResetScope.Screen && !(effect is FxScreenEffect)) return false;
            if (_scope == FxResetScope.Sound && !(effect is FxSoundEffect)) return false;
            if (Target == FxTarget.Element) return effect.UsesElement && effect.ElementPath == ElementPath;
            return true;
        }
    }

    /// <summary>
    /// 게임 이어가기. 게임 순간에 넣으면 게임이 그 순간부터 이 상자의 시작 시각까지 다음 단계를 기다린다. 화면과 소리에는 아무것도 하지 않는다.
    /// </summary>
    [Serializable]
    public class FxHold : FxEffect
    {
        public override string DisplayName => "게임 이어가기";
        public override FxCategory Category => FxCategory.Game;
        public override bool HasReturnOption => false;
        public override bool SupportsElement => false;

        /// <summary>
        /// 시작 시각 1초로 만든다. 그 밖의 시간 값은 쓰지 않으므로 가장 짧게 둔다.
        /// 입력값은 없으며, 공통 시간 값을 정한다.
        /// </summary>
        public FxHold()
        {
            SetTiming(0.01f, 0f, 0f, 1f);
            Start = 1f;
        }

        /// <summary>
        /// 약·중·강이 없는 상자라 아무것도 바꾸지 않는다.
        /// level을 사용하지 않는다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
        }
    }
}
