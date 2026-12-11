using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대화 글이 찍히는 배속을 맡는다. 고른 단계는 PlayerPrefs에 저장한다.
    /// </summary>
    public static class TextSpeed
    {
        private const string PREF_KEY = "EyeMaze.TextSpeedLevel";

        private static readonly float[] _multipliers = { 1f, 1.5f, 2f };
        private static int _level = -1;

        /// <summary>지금 배속 단계(0부터). 처음 물을 때 저장된 값을 읽는다</summary>
        public static int Level
        {
            get
            {
                if (_level < 0) _level = Mathf.Clamp(PlayerPrefs.GetInt(PREF_KEY, 0), 0, _multipliers.Length - 1);
                return _level;
            }
        }

        /// <summary>지금 배속</summary>
        public static float Multiplier => _multipliers[Level];

        /// <summary>배속 단계 수</summary>
        public static int LevelCount => _multipliers.Length;

        /// <summary>
        /// 배속 단계를 level로 바꾸고 저장한다. 범위를 벗어나면 가장 가까운 단계로 맞춘다.
        /// level을 사용하며, 배속 단계와 PlayerPrefs를 바꾼다.
        /// </summary>
        public static void Set(int level)
        {
            _level = Mathf.Clamp(level, 0, _multipliers.Length - 1);
            PlayerPrefs.SetInt(PREF_KEY, _level);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 다음 배속 단계로 바꾼다. 마지막 단계 다음은 처음이다.
        /// 입력값은 없으며, 배속 단계와 PlayerPrefs를 바꾼다.
        /// </summary>
        public static void Next()
        {
            _level = (Level + 1) % _multipliers.Length;
            PlayerPrefs.SetInt(PREF_KEY, _level);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Play를 새로 시작할 때 읽어 둔 값을 버린다.
        /// 입력값은 없으며, _level을 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _level = -1;
    }
}
