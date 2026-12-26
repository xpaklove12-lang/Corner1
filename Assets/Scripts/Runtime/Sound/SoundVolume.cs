using UnityEngine;

using FMODUnity;

namespace EyeMaze
{
    /// <summary>플레이어가 크기를 따로 정하는 소리 종류</summary>
    public enum SoundChannel
    {
        Master,
        Music,
        Effects,
        Ambience,
    }

    /// <summary>
    /// 소리 종류별 크기를 맡는다. 정한 값(0~1)은 PlayerPrefs에 저장하고, FMOD 프로젝트의 VCA에 넣는다.
    /// 효과음은 순간마다 나는 소리(SFX)와 화면 조작 소리(UI)를 함께 조절한다.
    /// 첫 씬이 불러와지면 저장된 값을 한 번 넣어 어느 씬에서 시작해도 같은 크기로 난다.
    /// </summary>
    public static class SoundVolume
    {
        private const string PREF_PREFIX = "EyeMaze.SoundVolume.";
        private const string PREF_BEFORE_MUTE = "EyeMaze.SoundVolume.BeforeMute";
        private const float DEFAULT_BEFORE_MUTE = 0.5f;

        private static readonly string[][] VcaPaths =
        {
            new[] { "vca:/Master" },
            new[] { "vca:/BGM" },
            new[] { "vca:/SFX", "vca:/UI" },
            new[] { "vca:/AMB" },
        };

        private static readonly float[] _values = { -1f, -1f, -1f, -1f };

        /// <summary>
        /// channel의 지금 크기를 돌려준다. 처음 물을 때 저장된 값을 읽고, 저장된 값이 없으면 1이다.
        /// channel을 사용하며, 0~1 사이의 크기를 반환한다.
        /// </summary>
        public static float Get(SoundChannel channel)
        {
            int i = (int)channel;
            if (_values[i] < 0f) _values[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_PREFIX + channel, 1f));
            return _values[i];
        }

        /// <summary>
        /// channel의 크기를 바꾸고 저장한 뒤 VCA에 바로 넣는다.
        /// channel과 value(0~1)를 사용하며, 저장된 크기와 FMOD VCA 크기를 바꾼다.
        /// </summary>
        public static void Set(SoundChannel channel, float value)
        {
            _values[(int)channel] = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PREF_PREFIX + channel, _values[(int)channel]);
            PlayerPrefs.Save();
            Apply(channel);
        }

        /// <summary>
        /// 전체 음량을 0으로 끄거나, 이미 0이면 끄기 전 크기로 되돌린다. 끄기 전 크기는 저장해 게임을 다시 켜도 남는다.
        /// 입력값은 없으며, 저장된 전체 음량과 FMOD VCA 크기를 바꾼다.
        /// </summary>
        public static void ToggleMute()
        {
            float volume = Get(SoundChannel.Master);
            if (volume > 0f) PlayerPrefs.SetFloat(PREF_BEFORE_MUTE, volume);
            Set(SoundChannel.Master, volume > 0f ? 0f : PlayerPrefs.GetFloat(PREF_BEFORE_MUTE, DEFAULT_BEFORE_MUTE));
        }

        /// <summary>
        /// Play를 새로 시작할 때 읽어 둔 값을 버린다.
        /// 입력값은 없으며, _values를 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < _values.Length; i++) _values[i] = -1f;
        }

        /// <summary>
        /// 첫 씬이 불러와진 뒤 저장된 크기를 모든 소리 종류의 VCA에 넣는다.
        /// 입력값은 없으며, FMOD VCA 크기를 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyAll()
        {
            for (int i = 0; i < VcaPaths.Length; i++) Apply((SoundChannel)i);
        }

        /// <summary>
        /// channel의 크기를 그 종류에 묶인 VCA들에 넣는다. VCA를 찾지 못하면 경고만 남기고 넘어간다.
        /// channel과 Get(channel)을 사용하며, FMOD VCA 크기를 바꾼다.
        /// </summary>
        private static void Apply(SoundChannel channel)
        {
            float volume = Get(channel);
            foreach (string path in VcaPaths[(int)channel])
            {
                if (RuntimeManager.StudioSystem.getVCA(path, out FMOD.Studio.VCA vca) != FMOD.RESULT.OK)
                {
                    Debug.LogWarning($"소리 크기를 넣을 VCA를 찾지 못함: {path}");
                    continue;
                }
                vca.setVolume(volume);
            }
        }
    }
}
