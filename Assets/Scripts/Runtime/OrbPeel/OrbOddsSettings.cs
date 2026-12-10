using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 구슬의 감정과 숫자가 나올 기본 가중치. 가중치가 클수록 잘 나오고 0이면 나오지 않는다.
    /// 숫자는 적어 둔 것만 가중치가 있고, 적지 않은 숫자는 1로 본다.
    /// </summary>
    [Serializable]
    public class OrbOddsSettings
    {
        /// <summary>숫자 하나의 가중치</summary>
        [Serializable]
        public class NumberWeight
        {
            [SerializeField] private int _value;
            [SerializeField, Min(0f)] private float _weight = 1f;

            public int Value => _value;
            public float Weight => _weight;

            /// <summary>
            /// 숫자와 가중치로 항목 하나를 만든다.
            /// value와 weight를 사용하며, 각 값을 정한다.
            /// </summary>
            public NumberWeight(int value, float weight)
            {
                _value = value;
                _weight = weight;
            }
        }

        // 감정 종류 수
        private const int EMOTION_COUNT = OrbCard.EMOTION_COUNT;
        // 처음 가중치를 적어 두는 숫자 범위
        private const int DEFAULT_FIRST_NUMBER = 1;
        private const int DEFAULT_LAST_NUMBER = 9;

        [Tooltip("기쁨, 신뢰, 두려움, 놀람, 슬픔, 혐오, 분노, 기대 순서의 가중치. 0이면 그 감정 구슬은 나오지 않는다")]
        [SerializeField, Min(0f)] private float[] _emotionWeights = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        [Tooltip("숫자별 가중치. 여기 적지 않은 숫자는 1이다")]
        [SerializeField] private NumberWeight[] _numberWeights = CreateDefaultNumberWeights();

        /// <summary>적어 둔 숫자별 가중치 목록</summary>
        public NumberWeight[] NumberWeights => _numberWeights;

        /// <summary>
        /// 감정의 기본 가중치를 가져온다. 칸이 모자라면 1로 본다.
        /// emotion을 사용하며, 기본 가중치를 반환한다.
        /// </summary>
        public float EmotionWeight(OrbEmotion emotion)
        {
            int index = (int)emotion;
            return index < _emotionWeights.Length ? _emotionWeights[index] : 1f;
        }

        /// <summary>
        /// 숫자의 기본 가중치를 가져온다. 적어 두지 않은 숫자는 1이다.
        /// value를 사용하며, 적혀 있으면 true를 반환하고 weight에 가중치를 쓴다.
        /// </summary>
        public bool TryGetNumberWeight(int value, out float weight)
        {
            foreach (NumberWeight entry in _numberWeights)
            {
                if (entry.Value != value) continue;
                weight = entry.Weight;
                return true;
            }
            weight = 1f;
            return false;
        }

        /// <summary>
        /// 처음 쓸 숫자별 가중치 목록(1~9, 모두 1)을 만든다.
        /// 입력값은 없으며, 가중치 항목 배열을 반환한다.
        /// </summary>
        private static NumberWeight[] CreateDefaultNumberWeights()
        {
            var list = new NumberWeight[DEFAULT_LAST_NUMBER - DEFAULT_FIRST_NUMBER + 1];
            for (int i = 0; i < list.Length; i++) list[i] = new NumberWeight(DEFAULT_FIRST_NUMBER + i, 1f);
            return list;
        }
    }
}
