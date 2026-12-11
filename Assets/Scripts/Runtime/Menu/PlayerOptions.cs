using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 설정 창에서 바꾸는 전체·배경음·효과음 크기, 전체화면, 해상도를 적용한다.
    /// 소리 크기는 PlayerPrefs에 저장해 켤 때 다시 적용하고, 전체화면과 해상도는 Unity가 저장한다.
    /// </summary>
    public static class PlayerOptions
    {
        private const string VOLUME_KEY = "EyeMaze.MasterVolume";
        private const string MUSIC_KEY = "EyeMaze.MusicVolume";
        private const string EFFECTS_KEY = "EyeMaze.EffectsVolume";

        /// <summary>전체 소리 크기 (0~1). 저장값이 없으면 1이다.</summary>
        public static float MasterVolume => PlayerPrefs.GetFloat(VOLUME_KEY, 1f);
        /// <summary>배경음 크기 (0~1). 저장값이 없으면 1이다.</summary>
        public static float MusicVolume => PlayerPrefs.GetFloat(MUSIC_KEY, 1f);
        /// <summary>효과음 크기 (0~1). 저장값이 없으면 1이다.</summary>
        public static float EffectsVolume => PlayerPrefs.GetFloat(EFFECTS_KEY, 1f);

        /// <summary>
        /// 켤 때 저장된 전체, 배경음, 효과음 크기를 적용한다.
        /// 저장된 세 소리 크기를 사용하며, 전체 음량과 두 묶음 음량을 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplySaved()
        {
            GameSound.SetMasterVolume(MasterVolume);
            GameSound.SetMusicVolume(MusicVolume);
            GameSound.SetEffectsVolume(EffectsVolume);
        }

        /// <summary>
        /// 전체 소리 크기를 바꾸고 저장한다.
        /// volume(0~1)을 사용하며, 전체 음량과 PlayerPrefs를 바꾼다.
        /// </summary>
        public static void SetMasterVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(VOLUME_KEY, volume);
            PlayerPrefs.Save();
            GameSound.SetMasterVolume(volume);
        }

        /// <summary>
        /// 배경음 크기를 바꾸고 저장한다.
        /// volume(0~1)을 사용하며, 배경음 묶음 음량과 PlayerPrefs를 바꾼다.
        /// </summary>
        public static void SetMusicVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MUSIC_KEY, volume);
            PlayerPrefs.Save();
            GameSound.SetMusicVolume(volume);
        }

        /// <summary>
        /// 효과음 크기를 바꾸고 저장한다.
        /// volume(0~1)을 사용하며, 효과음 묶음 음량과 PlayerPrefs를 바꾼다.
        /// </summary>
        public static void SetEffectsVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(EFFECTS_KEY, volume);
            PlayerPrefs.Save();
            GameSound.SetEffectsVolume(volume);
        }

        /// <summary>
        /// 전체화면을 켜고 끈다. 지금 해상도는 그대로 둔다.
        /// on을 사용하며, 화면 모드를 바꾼다.
        /// </summary>
        public static void SetFullscreen(bool on)
        {
            Screen.fullScreenMode = on ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        /// <summary>
        /// 화면 해상도를 바꾼다. 전체화면 여부는 지금 그대로 둔다.
        /// width와 height를 사용하며, 화면 해상도를 바꾼다.
        /// </summary>
        public static void SetResolution(int width, int height)
        {
            Screen.SetResolution(width, height, Screen.fullScreenMode);
        }

        /// <summary>
        /// 게임을 끈다. 에디터에서는 Play를 멈춘다.
        /// 입력값은 없으며, 실행 상태를 바꾼다.
        /// </summary>
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
